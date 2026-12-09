namespace Atria.Common.Datasets;

public interface INetworkDatasetRegistry
{
    IReadOnlyList<NetworkDataset> Datasets { get; }

    IReadOnlyList<NetworkDataset> GetFamilyDatasets(string familyKey);

    NetworkDataset? ResolveByKey(string key);

    NetworkDataset? ResolveById(int id);

    NetworkDataset? ResolveByName(string name);

    NetworkDataset RequireById(int id);
}
