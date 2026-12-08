using Atria.Common.Models.Options;

namespace Atria.Feed.Ingestor.Config.Options;

public class IngestorNetworkOptions
{
    public NetworkOptions NetworkOptions { get; set; }

    public string NetworkFamily { get; set; }

    public NetworkFamilyOptions FamilyOptions { get; set; }
}
