namespace Atria.Common.Models.Options;

/// <summary>
/// Network family vocabulary (config/atria/network-families.json). The
/// dictionary is never null even when the file is absent from the host's
/// Settings/ — a service that has not adopted families reads an empty
/// vocabulary instead of failing.
/// </summary>
public class NetworkFamiliesConfig
{
    public Dictionary<string, NetworkFamilyOptions> NetworkFamilies { get; set; } = [];
}
