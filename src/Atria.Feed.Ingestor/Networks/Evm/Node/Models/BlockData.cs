using Atria.Feed.Ingestor.Networks.Evm.DataTypeModels.BlockWithLogs;
using Atria.Feed.Ingestor.Networks.Evm.DataTypeModels.BlockWithTraces;
using Atria.Feed.Ingestor.Networks.Evm.DataTypeModels.BlockWithTransactions;

namespace Atria.Feed.Ingestor.Networks.Evm.Node.Models;

public class BlockData
{
    public BlockWithTransactions Block { get; init; }

    public BlockWithLogs Logs { get; init; }

    public DebugTraces? Traces { get; init; }
}
