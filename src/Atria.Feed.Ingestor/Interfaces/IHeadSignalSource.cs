using System.Threading.Channels;

namespace Atria.Feed.Ingestor.Interfaces;

/// <summary>
/// Optional push channel that notifies the core about new blocks (e.g. an EVM
/// WebSocket newHeads subscription). A module without such a mechanism simply
/// does not register this service, and the core falls back to polling.
/// </summary>
public interface IHeadSignalSource
{
    Task ListenAsync(ChannelWriter<bool> signal, TimeSpan inactivityTimeout, CancellationToken ct);
}
