using System.Text.Json.Serialization;

namespace Atria.Feed.Ingestor.Networks.Evm.Contracts.BlockWithTransactions.Models;

public record AccessListData
{
    [JsonPropertyName("address")]
    public string Address { get; set; }

    [JsonPropertyName("storageKeys")]
    public string[] StorageKeys { get; set; }
}
