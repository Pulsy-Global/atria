using Atria.Contracts.Events.Feed.Enums;

namespace Atria.Contracts.Subjects.Blockchain;

public static class Blockchain
{
    public static class DataTypes
    {
        public const string Transactions = "transactions";
        public const string Logs = "logs";
        public const string Traces = "traces";

        public static string FromFeedDataType(FeedDataType dataType) => dataType switch
        {
            FeedDataType.Transactions => Transactions,
            FeedDataType.Logs => Logs,
            FeedDataType.Traces => Traces,
            _ => throw new ArgumentException($"Unknown data type: {dataType}")
        };

        /// <summary>
        /// Bridge for the feed-dataset transition: requests may carry the
        /// canonical string id (new producers) or only the legacy
        /// <see cref="FeedDataType"/> enum (old producers and replayed
        /// messages). Returns the string vocabulary either way.
        /// TODO(platform): remove together with FeedDataType once every
        /// producer sends DatasetId (contract phase of the migration).
        /// </summary>
        public static string Resolve(string? datasetId, FeedDataType legacyType)
            => string.IsNullOrWhiteSpace(datasetId) ? FromFeedDataType(legacyType) : datasetId;
    }

    public static class Subjects
    {
        public const string BlockchainInternalPrefix = "blockchain";

        public const string ReorgDetectedAll = "blockchain.*.reorg";

        public static string ChainHeadRequest(string chainId) => $"{BlockchainInternalPrefix}.{chainId}.head.req";
        public static string ReorgDetected(string chainId) => $"{BlockchainInternalPrefix}.{chainId}.reorg";
    }
}
