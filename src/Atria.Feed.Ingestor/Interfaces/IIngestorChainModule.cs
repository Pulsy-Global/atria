using Atria.Feed.Ingestor.Models;

namespace Atria.Feed.Ingestor.Interfaces;

public interface IIngestorChainModule
{
    string Family { get; }

    IReadOnlyCollection<string> DataIds { get; }

    void ApplyReorgMetadata(FetchedBlock block, bool isReorg);
}
