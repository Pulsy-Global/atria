using System.Text.Json.Serialization;

namespace Atria.Feed.Ingestor.Networks.Evm.DataTypeModels.BlockWithLogs;

public sealed record BlockWithLogs(
    [property: JsonPropertyName("metadata")]
    Metadata Metadata,
    [property: JsonPropertyName("logs")]
    List<EvmLogData> Logs);
