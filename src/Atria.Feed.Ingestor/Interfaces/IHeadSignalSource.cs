using System.Threading.Channels;

namespace Atria.Feed.Ingestor.Interfaces;

public interface IHeadSignalSource
{
    Task ListenAsync(ChannelWriter<bool> signal, TimeSpan inactivityTimeout, CancellationToken ct);
}
