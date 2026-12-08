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
        _serviceBus = serviceBus;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var testRequestSubject = FeedSubjects.System.TestData(_chainOptions.Id);
        await TestRequestSubscriptionAsync(testRequestSubject, ct);
    }

    /// <summary>
    /// Maps the wire <see cref="FeedDataType"/> onto the canonical dataset id
    /// and looks it up in the fetched block. Dataset keys are produced by the
    /// active network module, so ids it does not publish answer "unsupported".
    /// TODO(platform): the enum vocabulary lives in Atria.Contracts and is
    /// shared with Business/Runtime; the request contract switches to string
    /// dataset ids when the platform does.
    /// </summary>
    private static bool TryResolveDataset(FeedDataType dataType, FetchedBlock block, out object? data)
    {
        data = null;

        string dataTypeId;

        try
        {
            dataTypeId = Blockchain.DataTypes.FromFeedDataType(dataType);
        }
        catch (ArgumentException)
        {
            return false;
        }

        return block.Datasets.TryGetValue(dataTypeId, out data);
    }

    private async Task TestRequestSubscriptionAsync(string subject, CancellationToken ct)
    {
        await foreach (var msg in _serviceBus.SubscribeWithMetadataAsync<FeedDataRequest>(
            subject,
            queueGroup: "test-data-workers",
            ct: ct))
        {
            if (msg.Data?.DataType == null || string.IsNullOrEmpty(msg.Data.BlockNumber))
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
                await HandleTestRequest(msg.ReplyTo, msg.Data.DataType, msg.Data.BlockNumber, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to handle test request for {DataType} on block {Block}", msg.Data.DataType, msg.Data.BlockNumber);
            }
        }
    }

    private async Task HandleTestRequest(string replyTo, FeedDataType dataType, string blockNumber, CancellationToken ct)
    {
        var chain = _chainOptions.Id;

        try
        {
            var targetBlock = BigInteger.Parse(blockNumber);

            var block = await _blockSource.FetchBlockAsync(targetBlock, BlockFetchMode.Live, ct);

            if (TryResolveDataset(dataType, block, out var data))
            {
                await SendResponseAsync(replyTo, data, null, ct);
            }
            else
            {
                var errorMessage = $"Unsupported FeedDataType: {dataType}";
                _logger.LogWarning(errorMessage);
                await SendResponseAsync(replyTo, null, errorMessage, ct);
            }
        }
        catch (Exception ex)
        {
            var errorMessage = $"Failed to handle test request for {dataType} on block {blockNumber} for {chain}: {ex.Message}";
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
