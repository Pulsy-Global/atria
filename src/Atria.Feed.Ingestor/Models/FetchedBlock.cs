namespace Atria.Feed.Ingestor.Models;

/// <summary>
/// A block fetched from a chain, expressed generically: block identity plus a
/// map of dataset id to opaque payload. Dataset ids are declared by the
/// network module (<see cref="Atria.Feed.Ingestor.Interfaces.IIngestorChainModule.DataIds"/>) and flow
/// unchanged into KV keys and NATS subjects, so the ingestion core never
/// needs to know what any particular chain publishes.
/// </summary>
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

    /// <summary>Dataset id to serialized payload; keys are canonical lowercase ids.</summary>
    public IReadOnlyDictionary<string, object> Datasets { get; }
}
