using Atria.Feed.Ingestor.Networks.Evm.Contracts.BlockWithLogs;
using Atria.Feed.Ingestor.Networks.Evm.Contracts.BlockWithTransactions;
using Atria.Feed.Ingestor.Networks.Evm.Contracts.DebugTrace;
using Atria.Feed.Ingestor.Networks.Evm.Models;
using System.Numerics;

namespace Atria.Feed.Ingestor.Networks.Evm.Interfaces;

public interface IEvmHttpClient
{
    Task<BlockData> FetchBlockAllDataAsync(BigInteger blockNumber, CancellationToken ct);
    Task<BigInteger> GetLatestBlockNumberAsync(CancellationToken ct);
    Task<BlockWithTransactions> GetBlockWithTransactionsAsync(BigInteger blockNumber, CancellationToken ct);
    Task<BlockWithLogs> GetBlockWithLogsAsync(BigInteger blockNumber, CancellationToken ct);
    Task<DebugTraces> GetDebugTracesAsync(BigInteger blockNumber, CancellationToken ct);
}
