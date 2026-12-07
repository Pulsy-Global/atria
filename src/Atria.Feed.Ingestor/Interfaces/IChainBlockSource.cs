using Atria.Feed.Ingestor.Models;
using System.Numerics;

namespace Atria.Feed.Ingestor.Interfaces;

/// <summary>
/// Per-chain block fetcher implemented by each network module. The generic
/// ingestion core depends only on this contract, never on concrete chain
/// clients.
/// </summary>
public interface IChainBlockSource
{
    Task<BigInteger> GetChainHeadAsync(CancellationToken ct);

    Task<FetchedBlock> FetchBlockAsync(BigInteger blockNumber, BlockFetchMode mode, CancellationToken ct);
}
