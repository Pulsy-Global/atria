using Atria.Feed.Ingestor.Interfaces;
using Atria.Feed.Ingestor.Models;
using Atria.Feed.Ingestor.Networks.Evm.Composition;
using Atria.Feed.Ingestor.Networks.Evm.Contracts.BlockWithLogs;
using Atria.Feed.Ingestor.Networks.Evm.Contracts.BlockWithTransactions;
using Atria.Feed.Ingestor.Networks.Evm.Contracts.DebugTrace;

namespace Atria.Feed.Ingestor.Networks.Evm.Adapters;

/// <summary>
/// EVM module description: its dataset vocabulary and the "isReorg" stamping
/// that lives inside EVM payload metadata (visible to user feeds).
/// </summary>
public sealed class EvmChainModule : IIngestorChainModule
{
    private static readonly IReadOnlyCollection<string> ModuleDataIds =
        [
            EvmDataTypes.Transactions,
            EvmDataTypes.Logs,
            EvmDataTypes.Traces
        ];

    public string Family => EvmModuleDescriptor.FamilyKey;

    public IReadOnlyCollection<string> DataIds => ModuleDataIds;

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
