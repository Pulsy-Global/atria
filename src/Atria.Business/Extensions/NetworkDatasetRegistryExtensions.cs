using Atria.Common.Datasets;
using Atria.Core.Data.Entities.Enums;

namespace Atria.Business.Extensions;

public static class NetworkDatasetRegistryExtensions
{
    public static NetworkDataset ResolveDataset(this INetworkDatasetRegistry registry, AtriaDataType dataType)
        => registry.ResolveById((int)dataType)
            ?? throw new InvalidOperationException(
                $"Dataset '{dataType}' ({(int)dataType}) is not declared by any network family in network-families.json.");
}
