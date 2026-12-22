using System.Text.Json.Serialization;

namespace Atria.Feed.Ingestor.Networks.Evm.DataTypeModels.BlockWithTraces;

public class ErrorResponse
{
    [JsonPropertyName("code")]
    public long Code { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; }
}
