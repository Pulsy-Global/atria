using System.Text.Json.Serialization;

namespace Atria.Feed.Ingestor.Networks.Evm.DataTypeModels.BlockWithTraces;

public class DebugTraceData
{
    [JsonPropertyName("txHash")]
    public string TxHash { get; set; }

    [JsonPropertyName("result")]
    public ResultData Result { get; set; }
}
