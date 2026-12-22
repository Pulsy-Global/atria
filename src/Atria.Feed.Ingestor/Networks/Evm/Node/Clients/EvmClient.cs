using Atria.Feed.Ingestor.Networks.Evm.Node.Clients.Interfaces;
using Atria.Feed.Ingestor.Networks.Evm.Node.Handlers.Interfaces;
using Atria.Feed.Ingestor.Networks.Evm.Node.Models;
using Atria.Feed.Ingestor.Observability;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.Numerics;

namespace Atria.Feed.Ingestor.Networks.Evm.Node.Clients;

public class EvmClient
{
    private readonly IEvmHttpClient _httpClient;
    private readonly IEvmRetryHandler _retryHandler;
    private readonly ILogger<EvmClient> _logger;
    private readonly IngestorMetricsRecorder _metrics;

    public EvmClient(
        ILogger<EvmClient> logger,
        IEvmHttpClient httpClient,
        IEvmRetryHandler retryHandler,
        IngestorMetricsRecorder metrics)
    {
        _httpClient = httpClient;
        _retryHandler = retryHandler;
        _logger = logger;
        _metrics = metrics;
    }

    public async Task<BlockData> GetByBlockNumberAsync(BigInteger blockNumber, CancellationToken ct = default)
    {
        _logger.LogDebug("Getting block data for {BlockNumber}", blockNumber);

        return await ExecuteFetchAsync(
            () => _retryHandler.ExecuteAsync(
                () => _httpClient.FetchBlockAllDataAsync(blockNumber, ct),
                IngestorMetricsRecorder.BlockDataOperation),
            IngestorMetricsRecorder.BlockDataOperation);
    }

    public async Task<BigInteger> GetLatestBlockNumberAsync(CancellationToken ct = default)
    {
        return await ExecuteFetchAsync(
            () => _retryHandler.ExecuteAsync(
                () => _httpClient.GetLatestBlockNumberAsync(ct),
                IngestorMetricsRecorder.ChainHeadOperation),
            IngestorMetricsRecorder.ChainHeadOperation);
    }

    private async Task<T> ExecuteFetchAsync<T>(Func<Task<T>> fetch, string operation)
    {
        var startedAt = Stopwatch.GetTimestamp();
        var succeeded = false;
        _metrics.FetchStarted();

        try
        {
            var result = await fetch();
            succeeded = true;

            return result;
        }
        finally
        {
            _metrics.FetchCompleted(operation, succeeded, Stopwatch.GetElapsedTime(startedAt));
        }
    }
}
