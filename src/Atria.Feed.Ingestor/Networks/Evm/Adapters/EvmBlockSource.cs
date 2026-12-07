using Atria.Feed.Ingestor.Interfaces;
using Atria.Feed.Ingestor.Models;
using Atria.Feed.Ingestor.Networks.Evm.Clients;
using Atria.Feed.Ingestor.Networks.Evm.Clients.Handlers;
using Atria.Feed.Ingestor.Networks.Evm.Clients.Http;
using Atria.Feed.Ingestor.Networks.Evm.Models;
using System.Numerics;

namespace Atria.Feed.Ingestor.Networks.Evm.Adapters;

/// <summary>
/// Maps the EVM dataset triple (transactions / logs / optional traces) onto
/// the generic <see cref="FetchedBlock"/> representation consumed by the
/// ingestion core. Reorg-scan fetches activate <see cref="ReorgContext"/> so
/// the configured provider headers bypass caches for historical blocks.
/// </summary>
public sealed class EvmBlockSource : IChainBlockSource
{
    private readonly EvmClient _client;

    public EvmBlockSource(EvmClient client)
    {
        _client = client;
    }

    public Task<BigInteger> GetChainHeadAsync(CancellationToken ct)
        => _client.GetLatestBlockNumberAsync(ct);

    public async Task<FetchedBlock> FetchBlockAsync(BigInteger blockNumber, BlockFetchMode mode, CancellationToken ct)
    {
        var data = mode == BlockFetchMode.ReorgScan
            ? await FetchWithReorgHeadersAsync(blockNumber, ct)
            : await _client.GetByBlockNumberAsync(blockNumber, ct);

        return ToFetchedBlock(blockNumber, data);
    }

    private static FetchedBlock ToFetchedBlock(BigInteger blockNumber, BlockData data)
    {
        var datasets = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            [EvmDataTypes.Transactions] = data.Block,
            [EvmDataTypes.Logs] = data.Logs,
        };

        if (data.Traces != null)
        {
            datasets[EvmDataTypes.Traces] = data.Traces;
        }

        var reference = new BlockRef(blockNumber, data.Block.Block.Hash, data.Block.Block.ParentHash);

        return new FetchedBlock(reference, datasets);
    }

    private async Task<BlockData> FetchWithReorgHeadersAsync(BigInteger blockNumber, CancellationToken ct)
    {
        using var scope = ReorgContext.Activate();
        return await _client.GetByBlockNumberAsync(blockNumber, ct);
    }
}
