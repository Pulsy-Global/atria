using Atria.Feed.Ingestor.Networks.Evm.Contracts.BlockWithLogs.Models;
using Atria.Feed.Ingestor.Networks.Evm.Contracts.Common;
using System.Text.Json.Serialization;

namespace Atria.Feed.Ingestor.Networks.Evm.Contracts.BlockWithLogs;

public sealed record BlockWithLogs(
    [property: JsonPropertyName("metadata")]
    Metadata Metadata,
    [property: JsonPropertyName("logs")]
    List<EvmLogData> Logs);
