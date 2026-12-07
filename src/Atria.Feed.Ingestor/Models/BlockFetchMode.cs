namespace Atria.Feed.Ingestor.Models;

/// <summary>
/// Why a block is being fetched. Modules may use different endpoints or
/// consistency requirements for live ingestion and reorg rewinds
/// (e.g. EVM archive-aware providers).
/// </summary>
public enum BlockFetchMode
{
    /// <summary>Regular forward ingestion.</summary>
    Live,

    /// <summary>Reorg rewind scan for a common ancestor; may bypass caches.</summary>
    ReorgScan,
}
