using Atria.Common.Exceptions;
using Atria.Common.NetworkFamilies.Models;
using Atria.Common.NetworkFamilies.Options;
using Atria.Common.NetworkFamilies.Validation;
using Microsoft.Extensions.Options;

namespace Atria.Common.NetworkFamilies.Registry;

public sealed class NetworkDatasetRegistry : INetworkDatasetRegistry
{
    private readonly Dictionary<string, NetworkDataset[]> _byFamily = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, NetworkDataset> _byKey = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<int, NetworkDataset> _byId = [];
    private readonly HashSet<string> _disabledFamilies = new(StringComparer.OrdinalIgnoreCase);

    public NetworkDatasetRegistry(IOptions<NetworkFamiliesConfig> familiesConfig)
    {
        ArgumentNullException.ThrowIfNull(familiesConfig);

        var declared = new List<NetworkDataset>();

        foreach (var family in familiesConfig.Value.NetworkFamilies ?? [])
        {
            if (family.Value.Disabled)
            {
                _disabledFamilies.Add(family.Key);
            }

            var datasets = new List<NetworkDataset>();

            foreach (var declaration in family.Value.DataTypes ?? [])
            {
                var dataset = NetworkDatasetValidation.Validate(family.Key, declaration.Key, declaration.Value);

                NetworkDatasetValidation.EnsureDistinct(declared, dataset);

                declared.Add(dataset);
                datasets.Add(dataset);
            }

            if (datasets.Count > 0)
            {
                datasets.Sort(static (left, right) => left.Id.CompareTo(right.Id));
                _byFamily.Add(family.Key, datasets.ToArray());
            }
        }

        Datasets = declared;

        foreach (var dataset in declared)
        {
            _byKey.Add(dataset.Key, dataset);
            _byId.Add(dataset.Id, dataset);
        }
    }

    public IReadOnlyList<NetworkDataset> Datasets { get; }

    public IReadOnlyList<NetworkDataset> GetFamilyDatasets(string familyKey)
        => _disabledFamilies.Contains(familyKey) || !_byFamily.TryGetValue(familyKey, out var datasets)
            ? []
            : datasets;

    public NetworkDataset? ResolveByKey(string key)
        => _byKey.TryGetValue(key, out var dataset) ? dataset : null;

    public NetworkDataset? ResolveById(int id)
        => _byId.TryGetValue(id, out var dataset) ? dataset : null;

    public NetworkDataset? ResolveByName(string familyKey, string name)
        => _byFamily.TryGetValue(familyKey, out var datasets)
            ? Array.Find(datasets, d => string.Equals(d.Name, name, StringComparison.OrdinalIgnoreCase))
            : null;

    public NetworkDataset RequireByKey(string key)
        => ResolveByKey(key) ?? throw new InvalidOperationException(UndeclaredKey(key));

    public NetworkDataset RequireById(int id)
        => ResolveById(id) ?? throw new InvalidOperationException(
            $"Dataset id {id} is not declared by any network family in network-families.json.");

    public string KeyOf(int id)
        => ResolveById(id)?.Key ?? id.ToString();

    public int IdOf(string? key)
        => (key is { Length: > 0 } ? ResolveByKey(key) : null)?.Id
            ?? throw new ValidationException(UndeclaredKey(key));

    private static string UndeclaredKey(string? key)
        => $"Dataset '{key}' is not declared by any network family in network-families.json.";
}
