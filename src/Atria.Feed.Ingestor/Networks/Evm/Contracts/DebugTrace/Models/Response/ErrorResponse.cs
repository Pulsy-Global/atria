using System.Text.Json.Serialization;

namespace Atria.Feed.Ingestor.Networks.Evm.Contracts.DebugTrace.Models.Response;

public class ErrorResponse
{
    [JsonPropertyName("code")]
    public long Code { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; }
}
