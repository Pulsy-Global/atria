using Atria.Common.Messaging.ServiceBus;
using Atria.Feed.Ingestor.Extensions;
using Atria.Feed.Ingestor.Interfaces;
using Atria.Feed.Ingestor.Networks.Evm.Clients;
using Atria.Feed.Ingestor.Networks.Evm.Clients.Factory;
using Atria.Feed.Ingestor.Networks.Evm.Interfaces;
using Atria.Feed.Ingestor.Services;
using Atria.Feed.Ingestor.Services.RealtimePublisher;
using Atria.Pipeline.Stores;
using FluentAssertions;
using MapsterMapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Reflection;

namespace Atria.Feed.Ingestor.Tests.Extensions;

/// <summary>
/// DI-graph integrity: everything AddNetworkModule composes must actually
/// resolve at runtime. Missing registrations otherwise only surface when the
/// host starts, not at compile time or in descriptor-level assertions.
/// </summary>
public class CompositionGraphTests
{
    // Supplied by the rest of Program.cs (AddMessaging, AddBlockProvider,
    // AddMapsterService) — out of scope for the module composition.
    private static readonly HashSet<Type> PlatformBoundaries =
    [
        typeof(IServiceBus),
        typeof(ChainStateStore),
        typeof(BlockKvStore),
        typeof(IMapper),
    ];

    // Provided by the generic host in every process.
    private static readonly Type[] AlwaysSatisfiedOpenGenerics =
    [
        typeof(ILogger<>),
    ];

    [Fact]
    public void AddNetworkModule_EvmGraph_EveryConstructorDependencyIsRegistered()
    {
        var services = new ServiceCollection();

        var configuration = BuildConfig("evm-group", "EVM", "ethereum-mainnet");
        services.ConfigureIngestorOptions(configuration);
        services.AddNetworkModule(configuration);

        var roots = new[]
        {
            typeof(RealtimePublisher),
            typeof(ServiceStateManager),
            typeof(BlockProcessor),
            typeof(DataRequestService),
            typeof(IChainBlockSource),
            typeof(IIngestorChainModule),
            typeof(IHeadSignalSource),
            typeof(IEvmWebSocketClient),
            typeof(IClientFactory<EvmClient>),
            typeof(EvmClientFactory),
        };

        var visited = new HashSet<Type>();

        foreach (var root in roots)
        {
            Validate(root, services, root.Name, visited);
        }
    }

    private static void Validate(Type serviceType, IServiceCollection services, string path, HashSet<Type> visited)
    {
        if (!visited.Add(serviceType)
            || PlatformBoundaries.Contains(serviceType)
            || (serviceType.IsConstructedGenericType
                && AlwaysSatisfiedOpenGenerics.Contains(serviceType.GetGenericTypeDefinition())))
        {
            return;
        }

        var descriptor = FindDescriptor(serviceType, services);

        descriptor.Should()
            .NotBeNull($"because {path} requires {serviceType.Name}, which is not registered");

        // Factory/instance registrations wire their dependencies manually
        // inside the module; and open-generic machinery (OptionsManager<T>...)
        // is the framework's own graph.
        if (descriptor!.ImplementationType is { IsGenericTypeDefinition: false } implementation)
        {
            foreach (var parameter in GetPrimaryConstructor(implementation).GetParameters())
            {
                Validate(
                    parameter.ParameterType,
                    services,
                    $"{path} -> {implementation.Name}.{parameter.Name}",
                    visited);
            }
        }
    }

    private static ServiceDescriptor? FindDescriptor(Type serviceType, IServiceCollection services)
        => services.LastOrDefault(sd => sd.ServiceType == serviceType)
            ?? services.LastOrDefault(sd => sd.ImplementationType == serviceType)
            ?? (serviceType.IsConstructedGenericType
                ? services.LastOrDefault(sd => sd.ServiceType == serviceType.GetGenericTypeDefinition())
                : null);

    // MS DI picks the greediest public constructor; approximate it.
    private static ConstructorInfo GetPrimaryConstructor(Type implementation)
        => implementation.GetConstructors().MaxBy(ctor => ctor.GetParameters().Length)
            ?? throw new InvalidOperationException($"{implementation.Name} has no public constructor");

    private static IConfiguration BuildConfig(string groupName, string family, string networkId)
        => new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Ingestor:NetworkId"] = networkId,
                [$"Networks:{groupName}:NetworkFamily"] = family,
                [$"Networks:{groupName}:Environments:0:Id"] = networkId,
                [$"Networks:{groupName}:Environments:0:NodeRpcUrl"] = "http://localhost:8545",
                [$"Networks:{groupName}:Environments:0:NodeWsUrl"] = "ws://localhost:8546",
            })
            .Build();
}
