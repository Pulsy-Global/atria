using Atria.Feed.Ingestor.Interfaces;
using Atria.Feed.Ingestor.Models;

namespace Atria.Feed.Ingestor.Networks.Evm.Interfaces;

/// <summary>
/// EVM WebSocket client: newHeads subscription implementing the generic
/// head-signal contract of the ingestion core.
/// </summary>
public interface IEvmWebSocketClient : IHeadSignalSource
{
}
