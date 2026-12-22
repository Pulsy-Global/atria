using System.Text.Json.Serialization;

namespace Atria.Feed.Ingestor.Networks.Evm.DataTypeModels.BlockWithTraces;

public sealed record DebugTraces(
 [property: JsonPropertyName("metadata")]
 Metadata Metadata,
 [property: JsonPropertyName("traces")]
 List<DebugTraceData> Traces);
