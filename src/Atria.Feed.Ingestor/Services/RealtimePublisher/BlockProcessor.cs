using Atria.Common.Models.Options;
using Atria.Feed.Ingestor.Config.Options;
using Atria.Feed.Ingestor.Interfaces;
using Atria.Feed.Ingestor.Models;
using Atria.Pipeline.Options;
using Atria.Pipeline.Stores;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Numerics;

namespace Atria.Feed.Ingestor.Services.RealtimePublisher;

public class BlockProcessor
{
    private readonly ILogger<BlockProcessor> _logger;
    private readonly BlockKvStore _blockStore;
    private readonly ChainStateStore _stateStore;
    private readonly NetworkOptions _chainOptions;
    private readonly IngestorOptions _ingestorOptions;
    private readonly BlockProviderOptions _blockProviderOptions;
    private readonly IIngestorChainModule _chainModule;

    public BlockProcessor(
        ILogger<BlockProcessor> logger,
        IOptions<IngestorNetworkOptions> networksOptions,
        IOptions<IngestorOptions> ingestorOptions,
        IOptions<BlockProviderOptions> blockProviderOptions,
        BlockKvStore blockStore,
        ChainStateStore stateStore,
        IIngestorChainModule chainModule)
    {
        _logger = logger;
        _chainOptions = networksOptions.Value.NetworkOptions;
        _ingestorOptions = ingestorOptions.Value;
        _blockProviderOptions = blockProviderOptions.Value;
        _blockStore = blockStore;
        _stateStore = stateStore;
        _chainModule = chainModule;
    }

    public async Task StoreBlockAsync(
        FetchedBlock block,
        bool isReorg,
        CancellationToken ct)
    {
        var blockNumber = block.Ref.Number;

        _chainModule.ApplyReorgMetadata(block, isReorg);

        await CleanupOldBlocksAsync(blockNumber, ct);

        await StoreBlockDataAsync(block, ct);
        await _stateStore.PutBlockHashAsync(_chainOptions.Id, blockNumber, block.Ref.Hash, ct);
        await _stateStore.UpdateHeadAsync(_chainOptions.Id, blockNumber, ct);

        _logger.LogDebug(
            "Stored block {BlockNumber} (hash: {Hash}, reorg: {IsReorg})",
            blockNumber,
            block.Ref.Hash[..10],
            isReorg);
    }

    public async Task ExecuteWithRetryAsync(
        Func<Task> operation,
        string operationName,
        CancellationToken ct)
    {
        var retryAttempts = _ingestorOptions.RetryAttempts;
        var retryDelay = TimeSpan.FromSeconds(_ingestorOptions.RetryDelaySeconds);

        for (var attempt = 1; attempt <= retryAttempts; attempt++)
        {
            try
            {
                await operation();
                return;
            }
            catch (Exception ex) when (attempt < retryAttempts)
            {
                var delay = retryDelay * Math.Pow(2, attempt - 1);
                _logger.LogWarning(
                    ex,
                    "Attempt {Attempt}/{MaxAttempts} failed for {Operation} on {Chain}. Retrying in {Delay}s",
                    attempt,
                    retryAttempts,
                    operationName,
                    _chainOptions.Id,
                    delay.TotalSeconds);

                await Task.Delay(delay, ct);
            }
        }
    }

    /// <summary>
    /// Persists every opaque dataset under its canonical id: the module
    /// declares which ids exist, the core only knows they are strings.
    /// </summary>
    private async Task StoreBlockDataAsync(FetchedBlock block, CancellationToken ct)
    {
        var chain = _chainOptions.Id;

        foreach (var (dataTypeId, payload) in block.Datasets)
        {
            await _blockStore.PutBlockAsync(chain, dataTypeId, block.Ref.Number, payload, ct);
        }
    }

    private async Task CleanupOldBlocksAsync(BigInteger newHead, CancellationToken ct)
    {
        if (_blockProviderOptions.MaxBlocksCount is not { } maxBlocks)
        {
            return;
        }

        var chainId = _chainOptions.Id;
        var tail = await _stateStore.GetTailAsync(chainId, ct);

        if (tail is null)
        {
            tail = newHead - maxBlocks + 1;
            if (tail < 0)
            {
                tail = 0;
            }

            await _stateStore.UpdateTailAsync(chainId, tail.Value, ct);
            _logger.LogInformation(
                "Initialized tail for chain {ChainId} to {Tail}",
                chainId,
                tail);
            return;
        }

        var currentTail = tail.Value;
        while (newHead - currentTail >= maxBlocks)
        {
            await _blockStore.DeleteBlockAsync(chainId, currentTail, _chainModule.DataIds, ct);
            await _stateStore.DeleteBlockHashAsync(chainId, currentTail, ct);
            currentTail++;
        }

        await _stateStore.UpdateTailAsync(chainId, currentTail, ct);
    }
}
