using Atria.Feed.Ingestor.Networks.Evm.DataTypeModels.BlockWithLogs;
using Atria.Feed.Ingestor.Networks.Evm.DataTypeModels.BlockWithTraces;
using Atria.Feed.Ingestor.Networks.Evm.DataTypeModels.BlockWithTransactions;
using Atria.Feed.Ingestor.Networks.Evm.Node.Models;
using System.Numerics;

namespace Atria.Feed.Ingestor.Networks.Evm.Node.Clients.Interfaces;

public interface IEvmHttpClient
{
    Task<BlockData> FetchBlockAllDataAsync(BigInteger blockNumber, CancellationToken ct);
    Task<BigInteger> GetLatestBlockNumberAsync(CancellationToken ct);
    Task<BlockWithTransactions> GetBlockWithTransactionsAsync(BigInteger blockNumber, CancellationToken ct);
    Task<BlockWithLogs> GetBlockWithLogsAsync(BigInteger blockNumber, CancellationToken ct);
    Task<DebugTraces> GetDebugTracesAsync(BigInteger blockNumber, CancellationToken ct);
}
