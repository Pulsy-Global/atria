using System.Text.Json.Serialization;

namespace Atria.Feed.Ingestor.Networks.Evm.Contracts.DebugTrace.Models;

public class ErrorData
{
    [JsonPropertyName("code")]
    public long Code { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; }
}
