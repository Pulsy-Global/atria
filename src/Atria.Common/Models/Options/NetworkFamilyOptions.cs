namespace Atria.Common.Models.Options;

public class NetworkFamilyOptions
{
    public Dictionary<string, NetworkDatasetOptions> DataTypes { get; set; } = [];

    public bool Disabled { get; set; }
}
