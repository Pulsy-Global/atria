using System.Numerics;

namespace Atria.Feed.Ingestor.Models;

public sealed record BlockRef(
    BigInteger Number,
    string Hash,
    string ParentHash);
