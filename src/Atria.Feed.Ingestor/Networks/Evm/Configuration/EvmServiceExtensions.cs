using Atria.Feed.Ingestor.Config.Options;
using Atria.Feed.Ingestor.Interfaces;
using Atria.Feed.Ingestor.Networks.Evm.Adapters;
using Atria.Feed.Ingestor.Networks.Evm.Node.Clients;
using Atria.Feed.Ingestor.Networks.Evm.Node.Clients.ClientFactory;
using Atria.Feed.Ingestor.Networks.Evm.Node.Clients.Interfaces;
using Atria.Feed.Ingestor.Networks.Evm.Node.Handlers;
using Atria.Feed.Ingestor.Observability;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Atria.Feed.Ingestor.Networks.Evm.Configuration;

public static class EvmServiceExtensions
{
    public static void AddEvmModule(this IServiceCollection services)
    {
        services.AddNodeClients();
        services.AddWebSocketClients();
        services.AddChainAdapters();
    }

    private static void AddNodeClients(this IServiceCollection services)
    {
        services.AddTransient<ReorgHeaderHandler>();

        services.AddHttpClient(EvmClientFactory.HttpClientName)
            .AddHttpMessageHandler<ReorgHeaderHandler>();

        services.AddSingleton<EvmClientFactory>();
        services.AddSingleton(sp => sp.GetRequiredService<EvmClientFactory>().CreateClient());
        services.AddSingleton<EvmRetryHandler>();
    }

    private static void AddWebSocketClients(this IServiceCollection services)
    {
        services.AddSingleton<IEvmWebSocketClient>(sp =>
        {
            var networkOptions = sp.GetRequiredService<IOptions<IngestorNetworkOptions>>();
            var logger = sp.GetRequiredService<ILogger<EvmWebSocketClient>>();
            var metrics = sp.GetRequiredService<IngestorMetricsRecorder>();

            return new EvmWebSocketClient(logger, networkOptions.Value.NetworkOptions, metrics);
        });

        services.AddSingleton<IHeadSignalSource>(sp => sp.GetRequiredService<IEvmWebSocketClient>());
    }

    private static void AddChainAdapters(this IServiceCollection services)
    {
        services.AddSingleton<IChainBlockSource>(sp =>
            new EvmBlockSource(sp.GetRequiredService<EvmClient>()));
        services.AddSingleton<IIngestorChainModule, EvmChainModule>();
    }
}
