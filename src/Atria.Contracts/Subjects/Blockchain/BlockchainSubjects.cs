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

        // TODO(platform): remove with FeedDataType once every producer sends DatasetId.
        public static string Resolve(string? datasetId, FeedDataType? legacyType)
        {
            if (!string.IsNullOrWhiteSpace(datasetId))
            {
                return datasetId;
            }

            return legacyType.HasValue
                ? FromFeedDataType(legacyType.Value)
                : throw new ArgumentException(
                    "Request carries neither a dataset id nor a legacy data type.");
        }
    }

    public static class Subjects
    {
        public const string BlockchainInternalPrefix = "blockchain";

        public const string ReorgDetectedAll = "blockchain.*.reorg";

        public static string ChainHeadRequest(string chainId) => $"{BlockchainInternalPrefix}.{chainId}.head.req";
        public static string ReorgDetected(string chainId) => $"{BlockchainInternalPrefix}.{chainId}.reorg";
    }
}
