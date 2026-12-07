using Atria.Feed.Ingestor.Attributes;
using Atria.Feed.Ingestor.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Atria.Feed.Ingestor.Networks.Evm.Composition;

/// <summary>
/// Composition entry for the EVM family (ethereum, base, polygon, bsc,
/// optimism, avalanche, arbitrum, ...).
/// </summary>
[IngestorModule(FamilyKey)]
public sealed class EvmModuleDescriptor : IIngestorModuleDescriptor
{
    public const string FamilyKey = "EVM";

    public void Register(IServiceCollection services, IConfiguration configuration)
        => services.AddEvmModule();
}
