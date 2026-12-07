using Atria.Common.Extensions;
using Atria.Common.Helpers.Json;
using Atria.Common.Models.Options;
using Atria.Feed.Ingestor.ChainClients;
using Atria.Feed.Ingestor.ChainClients.Interfaces;
using Atria.Feed.Ingestor.Config.Options;
using Atria.Feed.Ingestor.Helpers;
using Atria.Feed.Ingestor.Observability;
using Atria.Feed.Ingestor.Services;
using Atria.Feed.Ingestor.Services.RealtimePublisher;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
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

            if (ingestorOptions == null || networksConfig == null)
            {
                throw new ArgumentNullException(nameof(ingestorOptions));
            }

            var networkGroup = networksConfig.GetNetworkGroupByEnvironmentId(ingestorOptions.NetworkId);

            options.NetworkOptions = networkGroup.Environments.First(env => env.Id == ingestorOptions.NetworkId);
            options.NetworkFamily = networkGroup.NetworkFamily;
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

        // Core pipeline is mandatory for every module — guaranteed here so a
        // module's Register only has to declare its own chain-specific services.
        AddChainIngestionCore(services);
    }

    public static void AddNodeClient(this IServiceCollection services)
    {
        services.AddTransient<ReorgHeaderHandler>();
        services.AddSingleton<IngestorMetricsRecorder>();

        services.AddHttpClient(EvmClientFactory.HttpClientName)
            .AddHttpMessageHandler<ReorgHeaderHandler>();

        services.AddSingleton<IClientFactory<EvmClient>, EvmClientFactory>();
        services.AddSingleton<EvmRetryService>();

        JsonConvert.DefaultSettings = () => new JsonSerializerSettings
        {
            MaxDepth = AtriaJsonSerializerOptions.MaxDepth,
        };
    }

    public static void AddRealtimePublisher(this IServiceCollection services)
    {
        services.AddSingleton<IEvmWebSocketClient>(sp =>
        {
            var networkOptions = sp.GetRequiredService<IOptions<IngestorNetworkOptions>>();
            var logger = sp.GetRequiredService<ILogger<EvmWebSocketClient>>();
            var metrics = sp.GetRequiredService<IngestorMetricsRecorder>();

            return new EvmWebSocketClient(logger, networkOptions.Value.NetworkOptions, metrics);
        });

        services.AddSingleton<BlockProcessor>();
        services.AddSingleton<ServiceStateManager>();

        services.AddHostedService<RealtimePublisher>();
    }

    /// <summary>
    /// Protocol-agnostic ingestion pipeline shared by every network module:
    /// head polling, reorg handling, KV storing and test-data request handling.
    /// </summary>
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
}
