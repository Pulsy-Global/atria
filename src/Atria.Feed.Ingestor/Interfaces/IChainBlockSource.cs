using Atria.Feed.Ingestor.Models;
using System.Numerics;

namespace Atria.Feed.Ingestor.Interfaces;

public interface IChainBlockSource
{
    Task<BigInteger> GetChainHeadAsync(CancellationToken ct);

    Task<FetchedBlock> FetchBlockAsync(BigInteger blockNumber, BlockFetchMode mode, CancellationToken ct);
}
