using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Atria.Feed.Ingestor.Interfaces;

/// <summary>
/// Composition entry point of a network module. Implementations are discovered
/// during <see cref="Atria.Feed.Ingestor.Extensions.ServiceExtensions.AddNetworkModule"/>,
/// which also registers the shared ingestion pipeline afterwards — a module's
/// Register only declares its own chain-specific services and adapters.
/// Adding a chain family means adding a module folder with its own descriptor,
/// not editing shared code.
/// </summary>
public interface IIngestorModuleDescriptor
{
    /// <summary>Gets network family key (case-insensitive) this module serves.</summary>
    string Family { get; }

    /// <summary>
    /// Registers the module's clients and adapters
    /// (<see cref="IChainBlockSource"/>, <see cref="IHeadSignalSource"/>,
    /// <see cref="IIngestorChainModule"/>) into the Ingestor service collection.
    /// </summary>
    void Register(IServiceCollection services, IConfiguration configuration);
}
