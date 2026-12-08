using Atria.Common.Models.Options;

namespace Atria.Common.Extensions;

public static class NetworksConfigExtensions
{
    public static NetworkOptions GetNetworkOptionsById(
        this NetworksConfig networksConfiguration,
        string networkId)
        => networksConfiguration.GetNetworkGroupByEnvironmentId(networkId)
            .Environments.First(env => env.Id == networkId);

    /// <summary>
    /// Finds the family declaration matching <paramref name="familyKey"/>
    /// (case-insensitive, so config casing never breaks resolution). Returns
    /// null when the family — or the whole vocabulary — is not declared: a
    /// host that never adopted families has no network-families.json, so its
    /// bound config may be empty or absent entirely.
    /// </summary>
    public static NetworkFamilyOptions? GetFamily(
        this NetworkFamiliesConfig? familiesConfiguration,
        string familyKey)
    {
        var entry = familiesConfiguration?.NetworkFamilies
            .FirstOrDefault(kv => string.Equals(kv.Key, familyKey, StringComparison.OrdinalIgnoreCase));

        return entry?.Value;
    }

    public static NetworkGroupOptions GetNetworkGroupByEnvironmentId(
        this NetworksConfig networksConfiguration,
        string networkId)
    {
        foreach (var group in networksConfiguration.Networks.Values)
        {
            var option = group.Environments.FirstOrDefault(env => env.Id == networkId);

            if (option != null)
            {
                return group;
            }
        }

        throw new ArgumentException($"Network {networkId} not found");
    }
}
