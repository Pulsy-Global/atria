namespace Atria.Feed.Ingestor.Models;

public sealed class FetchedBlock
{
    public FetchedBlock(BlockRef reference, IReadOnlyDictionary<string, object> datasets)
    {
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(datasets);

        Ref = reference;
        Datasets = datasets;
    }

    public BlockRef Ref { get; }

    public IReadOnlyDictionary<string, object> Datasets { get; }
}
