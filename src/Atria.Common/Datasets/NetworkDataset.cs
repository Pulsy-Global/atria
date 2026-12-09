using Atria.Contracts.Events.Feed.Enums;

namespace Atria.Common.Datasets;

public sealed record NetworkDataset(
    string FamilyKey,
    string Key,
    int Id,
    string Name,
    string Label,
    bool RequiresDebug,
    FeedDataType? LegacyFeedType);
