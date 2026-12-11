using Atria.Common.Extensions;
using Atria.Common.Helpers.Json;
using Atria.Common.NetworkFamilies.Models;
using Atria.Common.NetworkFamilies.Options;
using Atria.Common.NetworkFamilies.Validation;
using Atria.Common.Networks;
using Atria.Feed.Ingestor.Config.Options;
using Atria.Feed.Ingestor.Helpers;
using Atria.Feed.Ingestor.Observability;
using Atria.Feed.Ingestor.Services;
using Atria.Feed.Ingestor.Services.RealtimePublisher;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;
using System.Diagnostics.CodeAnalysis;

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
            options.Datasets = ResolveDatasets(familiesConfig, networkGroup.NetworkFamily);
        });
    }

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
        services.AddHostedService<ChainHeadRequestHandler>();
    }

    private static string ResolveNetworkFamily(IConfiguration configuration)
    {
        var networkId = configuration.GetSection("Ingestor")["NetworkId"];
        var networksConfig = configuration.Get<NetworksConfig>();

        if (!IsValidNetwork(networkId, networksConfig, out var error))
        {
            throw new InvalidOperationException(error);
        }

        return networksConfig.GetNetworkGroupByEnvironmentId(networkId).NetworkFamily;
    }

    private static IReadOnlyList<NetworkDataset> ResolveDatasets(NetworkFamiliesConfig? familiesConfig, string familyKey)
    {
        if (!IsValidFamily(familiesConfig, familyKey, out var family, out var error))
        {
            throw new InvalidOperationException(error);
        }

        var datasets = new List<NetworkDataset>();

        foreach (var declaration in family.DataTypes)
        {
            var dataset = NetworkDatasetValidation.Validate(familyKey, declaration.Key, declaration.Value);

            NetworkDatasetValidation.EnsureDistinct(datasets, dataset);
            datasets.Add(dataset);
        }

        datasets.Sort(static (left, right) => left.Id.CompareTo(right.Id));

        return datasets;
    }

    private static bool IsValidNetwork(
        [NotNullWhen(true)] string? networkId,
        [NotNullWhen(true)] NetworksConfig? networksConfig,
        [NotNullWhen(false)] out string? error)
    {
        if (string.IsNullOrEmpty(networkId))
        {
            error = "Ingestor:NetworkId is not configured.";
            return false;
        }

        if (networksConfig == null)
        {
            error = "Networks configuration is missing.";
            return false;
        }

        error = null;
        return true;
    }

    private static bool IsValidFamily(
        NetworkFamiliesConfig? familiesConfig,
        string familyKey,
        [NotNullWhen(true)] out NetworkFamilyOptions? family,
        [NotNullWhen(false)] out string? error)
    {
        family = familiesConfig?.GetFamily(familyKey);

        if (familiesConfig == null)
        {
            error = "Network families configuration is missing.";
            return false;
        }

        if (family == null)
        {
            error = $"Network family '{familyKey}' is not declared in network-families.json.";
            return false;
        }

        if (family.Disabled)
        {
            error = $"Network family '{familyKey}' is disabled.";
            return false;
        }

        if (family.DataTypes is null || family.DataTypes.Count == 0)
        {
            error = $"Network family '{familyKey}' declares no data types.";
            return false;
        }

        error = null;
        return true;
    }
}
