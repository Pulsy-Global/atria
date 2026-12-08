using Atria.Common.Messaging.ServiceBus;
using Atria.Common.Models.Options;
using Atria.Contracts.Events.Feed;
using Atria.Contracts.Events.Feed.Enums;
using Atria.Contracts.Subjects.Blockchain;
using Atria.Contracts.Subjects.Feed;
using Atria.Feed.Ingestor.Config.Options;
using Atria.Feed.Ingestor.Interfaces;
using Atria.Feed.Ingestor.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Numerics;

namespace Atria.Feed.Ingestor.Services;

public class DataRequestService : BackgroundService
{
    private readonly ILogger<DataRequestService> _logger;
    private readonly IChainBlockSource _blockSource;
    private readonly NetworkOptions _chainOptions;
    private readonly IReadOnlyList<string> _familyDataTypes;
    private readonly IServiceBus _serviceBus;

    public DataRequestService(
        ILogger<DataRequestService> logger,
        IChainBlockSource blockSource,
        IOptions<IngestorNetworkOptions> networksOptions,
        IServiceBus serviceBus)
    {
        _logger = logger;
        _blockSource = blockSource;
        _chainOptions = networksOptions.Value.NetworkOptions;
        _familyDataTypes = networksOptions.Value.FamilyOptions.DataTypes;
        _serviceBus = serviceBus;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var testRequestSubject = FeedSubjects.System.TestData(_chainOptions.Id);
        await TestRequestSubscriptionAsync(testRequestSubject, ct);
    }

    private async Task TestRequestSubscriptionAsync(string subject, CancellationToken ct)
    {
        await foreach (var msg in _serviceBus.SubscribeWithMetadataAsync<FeedDataRequest>(
            subject,
            queueGroup: "test-data-workers",
            ct: ct))
        {
            if (msg.Data is null || string.IsNullOrEmpty(msg.Data.BlockNumber))
            {
                continue;
            }

            if (string.IsNullOrEmpty(msg.ReplyTo))
            {
                _logger.LogWarning("Received test request without ReplyTo, skipping");
                continue;
            }

            try
            {
                await HandleTestRequest(msg.ReplyTo, msg.Data, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to handle test request for {DataType} on block {Block}", msg.Data.DatasetId ?? msg.Data.DataType.ToString(), msg.Data.BlockNumber);
            }
        }
    }

    /// <summary>
    /// Resolves the requested dataset id (canonical string first, legacy
    /// <see cref="FeedDataType"/> as the transition fallback) and looks it up
    /// in the fetched block. The active family's vocabulary from
    /// network-families.json decides: ids it does not declare answer
    /// "unsupported".
    /// TODO(platform): the enum fallback disappears with FeedDataType.
    /// </summary>
    private bool TryResolveDataset(FeedDataRequest request, FetchedBlock block, out object? data)
    {
        data = null;

        string dataTypeId;

        try
        {
            dataTypeId = Blockchain.DataTypes.Resolve(request.DatasetId, request.DataType);
        }
        catch (ArgumentException)
        {
            return false;
        }

        if (!_familyDataTypes.Contains(dataTypeId, StringComparer.OrdinalIgnoreCase))
        {
            return false;
        }

        return block.Datasets.TryGetValue(dataTypeId, out data);
    }

    private async Task HandleTestRequest(string replyTo, FeedDataRequest request, CancellationToken ct)
    {
        var chain = _chainOptions.Id;
        var requested = request.DatasetId ?? request.DataType.ToString();

        try
        {
            var targetBlock = BigInteger.Parse(request.BlockNumber);

            // Live mode matches the previous plain GetByBlockNumberAsync path:
            // test requests never needed reorg/cache-busting headers.
            var block = await _blockSource.FetchBlockAsync(targetBlock, BlockFetchMode.Live, ct);

            if (TryResolveDataset(request, block, out var data))
            {
                await SendResponseAsync(replyTo, data, null, ct);
            }
            else
            {
                var errorMessage = $"Unsupported dataset: {requested}";
                _logger.LogWarning(errorMessage);
                await SendResponseAsync(replyTo, null, errorMessage, ct);
            }
        }
        catch (Exception ex)
        {
            var errorMessage = $"Failed to handle test request for {requested} on block {request.BlockNumber} for {chain}: {ex.Message}";
            _logger.LogError(ex, errorMessage);
            await SendResponseAsync(replyTo, null, errorMessage, ct);
        }
    }

    private async Task SendResponseAsync(string replyTo, object? data, string? error = null, CancellationToken ct = default)
    {
        var response = new FeedDataResponse(error == null, data, error);
        await _serviceBus.PublishAsync(replyTo, response, ct);
    }
}
