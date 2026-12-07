using System.Text.Json.Serialization;

namespace Atria.Feed.Ingestor.Networks.Evm.Contracts.DebugTrace.Models.Response;

public class ResultElementResponse
{
    [JsonPropertyName("txHash")]
    public string TxHash { get; set; }

    [JsonPropertyName("result")]
    public ResultResponse Result { get; set; }
}
