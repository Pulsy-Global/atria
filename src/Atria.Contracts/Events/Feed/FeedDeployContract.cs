using Atria.Contracts.Events.Feed.Enums;

namespace Atria.Contracts.Events.Feed;

// TODO(platform): remove FeedDataType together with the bridge in Blockchain.DataTypes.
public record FeedDeployRequest(
    string Id,
    string DeployId,
    string ChainId,
    string? FilterCode,
    string? FunctionCode,
    List<string>? OutputIds,
    FeedDataType? FeedDataType,
    FeedType Type,
    FilterLangKind FilterLangKind = FilterLangKind.JavaScript,
    FunctionLangKind FunctionLangKind = FunctionLangKind.JavaScript,
    int BlockDelay = 0,
    ulong? StartBlock = null,
    ErrorHandlingStrategy ErrorHandling = ErrorHandlingStrategy.StopOnError,
    string? EkvNamespace = null,
    string? ResourceNamespace = null,
    string? DatasetId = null);

public sealed record FeedPauseRequest(
    string Id,
    FeedPauseSource Source = FeedPauseSource.User,
    string? Reason = null,
    string? DeployId = null);

public sealed record FeedDeleteRequest(string Id);

public sealed record FeedPausedEvent(
    string FeedId,
    FeedPauseSource Source,
    string? Reason = null,
    string? DeployId = null);

public sealed record FeedDeployedEvent(string FeedId, string DeployId);
