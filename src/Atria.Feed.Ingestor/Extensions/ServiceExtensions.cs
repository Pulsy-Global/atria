using Atria.Common.Extensions;
using Atria.Common.Helpers.Json;
using Atria.Common.Models.Options;
using Atria.Feed.Ingestor.Config.Options;
using Atria.Feed.Ingestor.Helpers;
using Atria.Feed.Ingestor.Observability;
using Atria.Feed.Ingestor.Services;
using Atria.Feed.Ingestor.Services.RealtimePublisher;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;

namespace Atria.Feed.Ingestor.Extensions;

public static class ServiceExtensions
{
    public static void ConfigureIngestorOptions(this IServiceCollection services, IConfiguration configuration)
    {
        var ingestorSection = configuration.GetSection("Ingestor");

        services.AddOptions<IngestorOptions>().Bind(ingestorSection);

        services.Configure<IngestorNetworkOptions>(options =>
        {
            var ingestorOptions = ingestorSection.Get<IngestorOptions>();
            var networksConfig = configuration.Get<NetworksConfig>();
            var familiesConfig = configuration.Get<NetworkFamiliesConfig>();

            if (ingestorOptions == null || networksConfig == null)
            {
                throw new ArgumentNullException(nameof(ingestorOptions));
            }

            var networkGroup = networksConfig.GetNetworkGroupByEnvironmentId(ingestorOptions.NetworkId);

            options.NetworkOptions = networkGroup.Environments.First(env => env.Id == ingestorOptions.NetworkId);
            options.NetworkFamily = networkGroup.NetworkFamily;
            options.FamilyOptions = ResolveFamilyOptions(familiesConfig, networkGroup.NetworkFamily);
        });
    }

    /// <summary>
    /// Composes exactly one network module for the configured NetworkId.
    /// Module descriptors are the types marked with <see cref="Attributes.IngestorModuleAttribute"/>,
    /// so a new chain family = a module folder under Networks/ + a config entry;
    /// nothing here changes. After the module registers itself, the shared
    /// ingestion core pipeline is registered here.
    /// </summary>
    public static void AddNetworkModule(this IServiceCollection services, IConfiguration configuration)
    {
        var family = ResolveNetworkFamily(configuration);
        var descriptor = IngestorModuleHelper.ResolveDescriptor(family);

        descriptor.Register(services, configuration);

        AddChainIngestionCore(services);
    }

    private static void AddChainIngestionCore(IServiceCollection services)
    {
        services.AddSingleton<IngestorMetricsRecorder>();

        JsonConvert.DefaultSettings = () => new JsonSerializerSettings
        {
            MaxDepth = AtriaJsonSerializerOptions.MaxDepth,
        };

        services.AddSingleton<BlockProcessor>();
        services.AddSingleton<ServiceStateManager>();

        services.AddHostedService<RealtimePublisher>();
        services.AddHostedService<DataRequestService>();
    }

    private static string ResolveNetworkFamily(IConfiguration configuration)
    {
        var networkId = configuration.GetSection("Ingestor")["NetworkId"];

        if (string.IsNullOrEmpty(networkId))
        {
            throw new InvalidOperationException("Ingestor:NetworkId is not configured.");
        }

        var networksConfig = configuration.Get<NetworksConfig>();

        if (networksConfig == null)
        {
            throw new InvalidOperationException("Networks configuration is missing.");
        }

        return networksConfig.GetNetworkGroupByEnvironmentId(networkId).NetworkFamily;
    }

    /// <summary>
    /// Family behavior comes from network-families.json: an undeclared or
    /// disabled family stops the process at startup, never silently ingests
    /// an empty dataset vocabulary.
    /// </summary>
    private static NetworkFamilyOptions ResolveFamilyOptions(NetworkFamiliesConfig? familiesConfig, string familyKey)
    {
        if (familiesConfig == null)
        {
            throw new InvalidOperationException("Network families configuration is missing.");
        }

        var family = familiesConfig.GetFamily(familyKey);

        if (family == null)
        {
            throw new InvalidOperationException($"Network family '{familyKey}' is not declared in network-families.json.");
        }

        if (family.Disabled)
        {
            throw new InvalidOperationException($"Network family '{familyKey}' is disabled.");
        }

        if (family.DataTypes.Count == 0)
        {
            throw new InvalidOperationException($"Network family '{familyKey}' declares no data types.");
        }

        return family;
    }
}
