using System.Text.Json.Serialization;

namespace Atria.Feed.Ingestor.Networks.Evm.DataTypeModels.BlockWithTransactions;

public sealed record BlockWithTransactions(
    [property: JsonPropertyName("metadata")]
    Metadata Metadata,
    [property: JsonPropertyName("block")]
    BlockWithTransactionData Block);
