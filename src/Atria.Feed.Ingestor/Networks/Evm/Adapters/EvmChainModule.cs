using Atria.Feed.Ingestor.Config.Options;
using Atria.Feed.Ingestor.Interfaces;
using Atria.Feed.Ingestor.Models;
using Atria.Feed.Ingestor.Networks.Evm.Configuration;
using Atria.Feed.Ingestor.Networks.Evm.DataTypeModels.BlockWithLogs;
using Atria.Feed.Ingestor.Networks.Evm.DataTypeModels.BlockWithTraces;
using Atria.Feed.Ingestor.Networks.Evm.DataTypeModels.BlockWithTransactions;
using Microsoft.Extensions.Options;

namespace Atria.Feed.Ingestor.Networks.Evm.Adapters;

public sealed class EvmChainModule : IIngestorChainModule
{
    private readonly IReadOnlyCollection<string> _dataIds;

    public EvmChainModule(IOptions<IngestorNetworkOptions> networksOptions)
    {
        _dataIds = [.. networksOptions.Value.Datasets.Select(dataset => dataset.Name)];
    }

    public string Family => EvmModuleDescriptor.FamilyKey;

    public IReadOnlyCollection<string> DataIds => _dataIds;

    public void ApplyReorgMetadata(FetchedBlock block, bool isReorg)
    {
        foreach (var dataset in block.Datasets.Values)
        {
            var metadata = dataset switch
            {
                BlockWithTransactions transactions => transactions.Metadata,
                BlockWithLogs logs => logs.Metadata,
                DebugTraces traces => traces.Metadata,
                _ => null,
            };

            if (metadata != null)
            {
                metadata.IsReorg = isReorg;
            }
        }
    }
}
