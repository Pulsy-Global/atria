using Atria.Feed.Ingestor.Interfaces;
using Atria.Feed.Ingestor.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Atria.Feed.Ingestor.Networks.Evm.Composition;

/// <summary>
/// Composition entry for the EVM family (ethereum, base, polygon, bsc,
/// optimism, avalanche, arbitrum, ...).
/// </summary>
public sealed class EvmModuleDescriptor : IIngestorModuleDescriptor
{
    public const string FamilyKey = "evm";

    public string Family => FamilyKey;

    public void Register(IServiceCollection services, IConfiguration configuration)
        => services.AddEvmModule();
}
