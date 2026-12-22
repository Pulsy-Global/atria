using System.Text.Json.Serialization;

namespace Atria.Feed.Ingestor.Networks.Evm.DataTypeModels.BlockWithTraces;

public class ResultElementResponse
{
    [JsonPropertyName("txHash")]
    public string TxHash { get; set; }

    [JsonPropertyName("result")]
    public ResultResponse Result { get; set; }
}
