using Atria.Feed.Ingestor.Models;

namespace Atria.Feed.Ingestor.Interfaces;

/// <summary>
/// Self-description and data-shaping hooks of a network module. The module —
/// not the shared contracts — decides which datasets its chains publish and
/// how payload metadata reflects reorgs.
/// </summary>
public interface IIngestorChainModule
{
    string Family { get; }

    IReadOnlyCollection<string> DataIds { get; }

    void ApplyReorgMetadata(FetchedBlock block, bool isReorg);
}
