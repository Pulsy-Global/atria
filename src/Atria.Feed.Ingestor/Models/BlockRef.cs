using System.Numerics;

namespace Atria.Feed.Ingestor.Models;

/// <summary>
/// Protocol-agnostic block identity used by the ingestion core for head
/// tracking and reorg detection. Every network module maps its native block
/// header onto these three fields.
/// </summary>
/// <param name="Number">Canonical block height (slot/height/round of the chain).</param>
/// <param name="Hash">Identifier of this block, compared against the stored head hash.</param>
/// <param name="ParentHash">Identifier of the previous block, used for parent-hash reorg checks.</param>
public sealed record BlockRef(
    BigInteger Number,
    string Hash,
    string ParentHash);
