using Atria.Common.NetworkFamilies.Options;

namespace Atria.Common.Networks;

public static class NetworksConfigExtensions
{
    public static NetworkOptions GetNetworkOptionsById(
        this NetworksConfig networksConfiguration,
        string networkId)
        => networksConfiguration.GetNetworkGroupByEnvironmentId(networkId)
            .Environments.First(env => env.Id == networkId);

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
