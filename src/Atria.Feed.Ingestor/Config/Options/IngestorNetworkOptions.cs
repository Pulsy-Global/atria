using Atria.Common.NetworkFamilies.Models;
using Atria.Common.Networks;

namespace Atria.Feed.Ingestor.Config.Options;

public class IngestorNetworkOptions
{
    public NetworkOptions NetworkOptions { get; set; }

    public string NetworkFamily { get; set; }

    public IReadOnlyList<NetworkDataset> Datasets { get; set; } = [];
}
