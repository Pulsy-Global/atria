using Atria.Feed.Ingestor.Networks.Evm.Contracts.BlockWithLogs;
using Atria.Feed.Ingestor.Networks.Evm.Contracts.BlockWithTransactions;
using Atria.Feed.Ingestor.Networks.Evm.Contracts.DebugTrace;

namespace Atria.Feed.Ingestor.Networks.Evm.Models;

public class BlockData
{
    public BlockWithTransactions Block { get; init; }

    public BlockWithLogs Logs { get; init; }

    public DebugTraces? Traces { get; init; }
}
