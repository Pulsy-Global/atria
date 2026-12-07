using Atria.Feed.Ingestor.Networks.Evm.Contracts.BlockWithTransactions.Models;
using Atria.Feed.Ingestor.Networks.Evm.Contracts.Common;
using System.Text.Json.Serialization;

namespace Atria.Feed.Ingestor.Networks.Evm.Contracts.BlockWithTransactions;

public sealed record BlockWithTransactions(
    [property: JsonPropertyName("metadata")]
    Metadata Metadata,
    [property: JsonPropertyName("block")]
    BlockWithTransactionData Block);
