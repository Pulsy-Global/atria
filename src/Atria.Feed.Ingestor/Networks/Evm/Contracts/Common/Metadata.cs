using System.Text.Json.Serialization;

namespace Atria.Feed.Ingestor.Networks.Evm.Contracts.Common;

public class Metadata
{
    [JsonPropertyName("networkId")]
    public string NetworkId { get; set; }

    [JsonPropertyName("blockNumber")]
    public string BlockNumber { get; set; }

    [JsonPropertyName("isReorg")]
    public bool IsReorg { get; set; } = false;
}
