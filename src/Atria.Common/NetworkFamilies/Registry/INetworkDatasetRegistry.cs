using Atria.Common.NetworkFamilies.Models;

namespace Atria.Common.NetworkFamilies.Registry;

public interface INetworkDatasetRegistry
{
    IReadOnlyList<NetworkDataset> Datasets { get; }

    IReadOnlyList<NetworkDataset> GetFamilyDatasets(string familyKey);

    NetworkDataset? ResolveByKey(string key);

    NetworkDataset RequireByKey(string key);

    NetworkDataset? ResolveById(int id);

    NetworkDataset? ResolveByName(string familyKey, string name);

    NetworkDataset RequireById(int id);

    string KeyOf(int id);

    int IdOf(string? key);
}
