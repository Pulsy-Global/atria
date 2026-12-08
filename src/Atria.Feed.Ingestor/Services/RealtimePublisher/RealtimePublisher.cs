using Atria.Common.Messaging.ServiceBus;
using Atria.Common.Models.Options;
using Atria.Contracts.Events.Blockchain;
using Atria.Contracts.Subjects.Blockchain;
using Atria.Feed.Ingestor.Config.Options;
using Atria.Feed.Ingestor.Interfaces;
using Atria.Feed.Ingestor.Models;
using Atria.Feed.Ingestor.Observability;
using Atria.Pipeline.Stores;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Diagnostics;
using System.Numerics;
using System.Threading.Channels;

namespace Atria.Feed.Ingestor.Services.RealtimePublisher;

public class RealtimePublisher : BackgroundService
{
    private readonly Channel<bool> _newBlockSignal = Channel.CreateBounded<bool>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });
    private readonly ILogger<RealtimePublisher> _logger;
    private readonly IServiceBus _serviceBus;
    private readonly IChainBlockSource _blockSource;
    private readonly IReadOnlyList<IHeadSignalSource> _headSignals;
    private readonly ChainStateStore _stateStore;
    private readonly NetworkOptions _chainOptions;
    private readonly IngestorOptions _ingestorOptions;
    private readonly BlockProcessor _blockProcessor;
    private readonly ServiceStateManager _stateManager;
    private readonly IngestorMetricsRecorder _metrics;

    public RealtimePublisher(
        ILogger<RealtimePublisher> logger,
        IServiceBus serviceBus,
        IChainBlockSource blockSource,
        IEnumerable<IHeadSignalSource> headSignals,
        IOptions<IngestorOptions> ingestorOptions,
        IOptions<IngestorNetworkOptions> networksOptions,
        ChainStateStore stateStore,
        BlockProcessor blockProcessor,
        ServiceStateManager stateManager,
        IngestorMetricsRecorder metrics)
    {
        _logger = logger;
        _serviceBus = serviceBus;
        _blockSource = blockSource;
        _headSignals = headSignals.ToList();
        _chainOptions = networksOptions.Value.NetworkOptions;
        _ingestorOptions = ingestorOptions.Value;
        _stateStore = stateStore;
        _blockProcessor = blockProcessor;
        _stateManager = stateManager;
        _metrics = metrics;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        if (!_ingestorOptions.EnableRealtimeIngestion)
        {
            _logger.LogInformation("Realtime ingestion is disabled for {Chain}", _chainOptions.Id);
            return;
        }

        if (_headSignals.Count == 0)
        {
            _logger.LogInformation("No head signal sources for {Chain}, using polling only", _chainOptions.Id);
            await RunProcessingLoopAsync(ct);
        }
        else
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);

            var processingTask = RunProcessingLoopAsync(cts.Token);
            var signalTask = RunHeadSignalsLoopAsync(cts.Token);

            await Task.WhenAny(processingTask, signalTask);
            await cts.CancelAsync();

            await Task.WhenAll(processingTask, signalTask);
        }
    }

    private async Task RunProcessingLoopAsync(CancellationToken ct)
    {
        var state = await _stateManager.LoadCurrentStateAsync(ct);
        var lastProcessed = state.LastProcessedBlock;
        _metrics.SetLastProcessed(lastProcessed);

        _logger.LogInformation(
            "Starting realtime processing for {Chain} from block {Block}",
            _chainOptions.Id,
            lastProcessed + 1);

        while (!ct.IsCancellationRequested)
        {
            lastProcessed = await ProcessPendingBlocksAsync(lastProcessed, ct);

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(_ingestorOptions.BlockPollIntervalSec));

            try
            {
                await _newBlockSignal.Reader.ReadAsync(cts.Token);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                _logger.LogWarning("No head signal received, polling for {Chain}", _chainOptions.Id);
            }
        }
    }

    private async Task RunHeadSignalsLoopAsync(CancellationToken ct)
    {
        await Task.WhenAll(_headSignals.Select(signal => RunHeadSignalLoopAsync(signal, ct)));
    }

    private async Task RunHeadSignalLoopAsync(IHeadSignalSource signalSource, CancellationToken ct)
    {
        var inactivityTimeout = TimeSpan.FromSeconds(_ingestorOptions.HeadSignalInactivityTimeoutSec);

        while (!ct.IsCancellationRequested)
        {
            try
            {
                await signalSource.ListenAsync(_newBlockSignal.Writer, inactivityTimeout, ct);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                _metrics.RecordHeadSignalEvent("timeout");
                _logger.LogWarning("Head signal inactivity timeout for {Chain}, reconnecting...", _chainOptions.Id);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                _metrics.RecordHeadSignalEvent("error");
                _logger.LogWarning(ex, "Head signal disconnected for {Chain}, reconnecting...", _chainOptions.Id);

                await Task.Delay(TimeSpan.FromSeconds(_ingestorOptions.HeadSignalReconnectDelaySec), ct);
            }
        }
    }

    private async Task<BigInteger> ProcessPendingBlocksAsync(BigInteger lastProcessed, CancellationToken ct)
    {
        var chainHead = await _blockSource.GetChainHeadAsync(ct);
        _metrics.SetChainHead(chainHead);

        var mode = BlockFetchMode.Live;

        while (lastProcessed < chainHead && !ct.IsCancellationRequested)
        {
            var gap = (int)(chainHead - lastProcessed);
            var batchSize = Math.Min(gap, _ingestorOptions.CatchUpBatchSize);

            if (batchSize <= 1)
            {
                var block = await _blockSource.FetchBlockAsync(lastProcessed + 1, mode, ct);
                var result = await ProcessFetchedBlockAsync(lastProcessed + 1, lastProcessed, block, ct);

                if (result.RequiresRewind)
                {
                    lastProcessed = result.RewindTo;
                    mode = BlockFetchMode.ReorgScan;
                    continue;
                }

                lastProcessed++;
                _metrics.SetLastProcessed(lastProcessed);
            }
            else
            {
                var fetchTasks = Enumerable.Range(1, batchSize)
                    .Select(i => _blockSource.FetchBlockAsync(lastProcessed + i, mode, ct))
                    .ToList();

                var blocks = await Task.WhenAll(fetchTasks);
                var batchStart = lastProcessed;

                for (var i = 0; i < blocks.Length; i++)
                {
                    var blockNumber = batchStart + i + 1;
                    var prevBlock = batchStart + i;
                    var result = await ProcessFetchedBlockAsync(blockNumber, prevBlock, blocks[i], ct);

                    if (result.RequiresRewind)
                    {
                        lastProcessed = result.RewindTo;
                        mode = BlockFetchMode.ReorgScan;
                        break;
                    }

                    lastProcessed = blockNumber;
                    _metrics.SetLastProcessed(lastProcessed);
                }
            }
        }

        return lastProcessed;
    }

    private async Task<(bool RequiresRewind, BigInteger RewindTo)> ProcessFetchedBlockAsync(
        BigInteger nextBlock,
        BigInteger lastProcessed,
        FetchedBlock block,
        CancellationToken ct)
    {
        var currentHash = block.Ref.Hash;
        var parentHash = block.Ref.ParentHash;

        if (nextBlock > 0)
        {
            var reorgResult = await CheckForReorgAsync(nextBlock, parentHash, lastProcessed, ct);
            if (reorgResult.RequiresRewind)
            {
                return reorgResult;
            }
        }

        var savedHash = await _stateStore.GetBlockHashAsync(_chainOptions.Id, nextBlock, ct);

        if (savedHash == null)
        {
            await ProcessBlockAsync(block, nextBlock, isReorg: false, ct);
        }
        else if (currentHash == savedHash)
        {
            await _stateStore.UpdateHeadAsync(_chainOptions.Id, nextBlock, ct);
            _logger.LogDebug("Block {Block} already processed, updated head", nextBlock);
        }
        else
        {
            await ProcessBlockAsync(block, nextBlock, isReorg: true, ct);
        }

        return (false, BigInteger.Zero);
    }

    private async Task<(bool RequiresRewind, BigInteger RewindTo)> CheckForReorgAsync(
        BigInteger nextBlock,
        string parentHash,
        BigInteger lastProcessed,
        CancellationToken ct)
    {
        var savedParentHash = await _stateStore.GetBlockHashAsync(
            _chainOptions.Id,
            nextBlock - 1,
            ct);

        if (savedParentHash == null || parentHash == savedParentHash)
        {
            return (false, BigInteger.Zero);
        }

        try
        {
            var rewindTo = await RewindToCommonAncestorAsync(lastProcessed, ct);
            _metrics.RecordReorganization(succeeded: true, lastProcessed - rewindTo);

            var reorgEvent = new ReorgEvent(
                ChainId: _chainOptions.Id,
                FromBlock: (ulong)lastProcessed,
                ToBlock: (ulong)rewindTo);

            await _serviceBus.PublishAsync(
                Blockchain.Subjects.ReorgDetected(_chainOptions.Id),
                reorgEvent,
                ct);

            return (true, rewindTo);
        }
        catch (InvalidOperationException ex)
        {
            _metrics.RecordReorganization(succeeded: false, BigInteger.Zero);
            _logger.LogCritical(
                ex,
                "Deep reorg detected for {Chain}, stopping realtime processing",
                _chainOptions.Id);
            throw;
        }
    }

    private async Task<BigInteger> RewindToCommonAncestorAsync(BigInteger from, CancellationToken ct)
    {
        for (var i = from; i > from - _ingestorOptions.MaxReorgDepth && i >= 0; i--)
        {
            var block = await _blockSource.FetchBlockAsync(i, BlockFetchMode.ReorgScan, ct);
            var savedHash = await _stateStore.GetBlockHashAsync(_chainOptions.Id, i, ct);

            if (savedHash != null && block.Ref.Hash == savedHash)
            {
                _logger.LogWarning(
                    "Reorg detected for {Chain}, rewinding from {From} to ancestor {Ancestor}",
                    _chainOptions.Id,
                    from,
                    i);
                return i;
            }
        }

        throw new InvalidOperationException(
            $"Reorg depth exceeds maximum of {_ingestorOptions.MaxReorgDepth} for {_chainOptions.Id}");
    }

    private async Task ProcessBlockAsync(
        FetchedBlock block,
        BigInteger blockNumber,
        bool isReorg,
        CancellationToken ct)
    {
        var startedAt = Stopwatch.GetTimestamp();
        var succeeded = false;
        _metrics.StoreStarted();

        try
        {
            await _blockProcessor.ExecuteWithRetryAsync(
                () => _blockProcessor.StoreBlockAsync(block, isReorg, ct),
                $"Process block {blockNumber}",
                ct);

            _logger.LogInformation(
                "Processed block {BlockNumber} for {Chain} | Reorg: {IsReorg}",
                blockNumber,
                _chainOptions.Id,
                isReorg);
            succeeded = true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process block {BlockNumber} for {Chain}", blockNumber, _chainOptions.Id);
            throw;
        }
        finally
        {
            _metrics.StoreCompleted(succeeded, isReorg, Stopwatch.GetElapsedTime(startedAt));
        }
    }
}
