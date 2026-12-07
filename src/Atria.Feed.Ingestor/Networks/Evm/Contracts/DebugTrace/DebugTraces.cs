using Atria.Feed.Ingestor.Networks.Evm.Contracts.Common;
using Atria.Feed.Ingestor.Networks.Evm.Contracts.DebugTrace.Models;
using System.Text.Json.Serialization;

namespace Atria.Feed.Ingestor.Networks.Evm.Contracts.DebugTrace;

public sealed record DebugTraces(
 [property: JsonPropertyName("metadata")]
 Metadata Metadata,
 [property: JsonPropertyName("traces")]
 List<DebugTraceData> Traces);
