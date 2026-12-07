using Atria.Feed.Ingestor.Models;

namespace Atria.Feed.Ingestor.Interfaces;

/// <summary>
/// Self-description and data-shaping hooks of a network module. The module —
/// not the shared contracts — decides which datasets its chains publish and
/// how payload metadata reflects reorgs.
/// </summary>
public interface IIngestorChainModule
{
    /// <summary>Gets network family key matched against "NetworkFamily" in networks-config.json.</summary>
    string Family { get; }

    /// <summary>Gets canonical dataset ids this module publishes, e.g. "transactions", "logs".</summary>
    IReadOnlyCollection<string> DataIds { get; }

    /// <summary>
    /// Called before a block is persisted: gives the module a chance to stamp
    /// chain-specific metadata (e.g. the "isReorg" flag inside EVM dataset
    /// payloads) on opaque datasets.
    /// </summary>
    void ApplyReorgMetadata(FetchedBlock block, bool isReorg);
}
