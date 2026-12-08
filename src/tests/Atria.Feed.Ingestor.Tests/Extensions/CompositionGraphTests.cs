using Atria.Common.Messaging.ServiceBus;
using Atria.Feed.Ingestor.Extensions;
using Atria.Feed.Ingestor.Interfaces;
using Atria.Feed.Ingestor.Networks.Evm.Clients;
using Atria.Feed.Ingestor.Networks.Evm.Clients.Factory;
using Atria.Feed.Ingestor.Networks.Evm.Interfaces;
using Atria.Feed.Ingestor.Services;
using Atria.Feed.Ingestor.Services.RealtimePublisher;
using Atria.Feed.Ingestor.Tests.Fakes;
using Atria.Pipeline.Stores;
using FluentAssertions;
using MapsterMapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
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

    [Fact]
    public void AddNetworkModule_EvmGraph_HeadSignalForwardTargetsCompatibleType()
    {
        // The module registers IHeadSignalSource as a factory forward to
        // IEvmWebSocketClient. Factories resolve lazily, so the container
        // never proves the target implements the contract — an
        // InvalidCastException would only surface at host start. Assert it.
        typeof(IHeadSignalSource)
            .IsAssignableFrom(typeof(IEvmWebSocketClient))
            .Should()
            .BeTrue("because the head-signal registration forwards to IEvmWebSocketClient");
    }

    /// <summary>
    /// The core promise: a chain family lives only under Networks/&lt;Family&gt;
    /// and reaches the pipeline through the generic contracts. FakeChain is a
    /// family the shared code has never heard of, yet the whole graph of the
    /// migrated hosted services composes and resolves against it.
    /// DataRequestService is intentionally NOT a root here: it still builds an
    /// EvmClient via IClientFactory&lt;EvmClient&gt; (pending its own
    /// conversion to IChainBlockSource).
    /// </summary>
    [Fact]
    public void AddNetworkModule_FakeGraph_EveryConstructorDependencyIsRegistered()
    {
        var services = new ServiceCollection();

        var configuration = BuildConfig("fake-group", "FakeChain", "fake-mainnet");
        services.ConfigureIngestorOptions(configuration);
        services.AddNetworkModule(configuration);

        var roots = new[]
        {
            typeof(RealtimePublisher),
            typeof(ServiceStateManager),
            typeof(BlockProcessor),
            typeof(IChainBlockSource),
            typeof(IIngestorChainModule),
        };

        var visited = new HashSet<Type>();

        foreach (var root in roots)
        {
            Validate(root, services, root.Name, visited);
        }
    }

    [Fact]
    public void FakeGraph_ResolvesHostedServicesWithoutEvmRegistrations()
    {
        var services = new ServiceCollection();

        var configuration = BuildConfig("fake-group", "FakeChain", "fake-mainnet");
        services.ConfigureIngestorOptions(configuration);
        services.AddNetworkModule(configuration);

        // Platform boundaries the rest of Program.cs provides.
        services.AddSingleton(_ => (IServiceBus)null!);
        services.AddSingleton(_ => (ChainStateStore)null!);
        services.AddSingleton(_ => (BlockKvStore)null!);
        services.AddLogging();

        services.Should().NotContain(
            sd => sd.ServiceType.Namespace != null
                && sd.ServiceType.Namespace.StartsWith("Atria.Feed.Ingestor.Networks.Evm", StringComparison.Ordinal),
            "because a non-EVM family must not drag any EVM registration into the graph");
        services.Should().NotContain(
            sd => sd.ImplementationType != null
                && sd.ImplementationType.Namespace != null
                && sd.ImplementationType.Namespace.StartsWith("Atria.Feed.Ingestor.Networks.Evm", StringComparison.Ordinal));

        // DataRequestService is registered as IHostedService and is still
        // EVM-typed (IClientFactory<EvmClient>), so the full hosted set is
        // deliberately NOT enumerated here — it throws until the service's own
        // conversion. RealtimePublisher is likewise AddHostedService-only, so
        // it is covered by the dependency-graph test above; its resolvable
        // collaborators are checked directly:
        var provider = services.BuildServiceProvider();

        provider.GetServices<IHeadSignalSource>().Should().BeEmpty(
            "because the fake family registers no push signals; the publisher"
            + " must therefore compose polling-only via IEnumerable<IHeadSignalSource>");
        provider.GetRequiredService<IChainBlockSource>().Should().BeOfType<FakeChainBlockSource>();
        provider.GetRequiredService<IIngestorChainModule>().Family.Should().Be(FakeChainModuleDescriptor.FamilyKey);
        provider.GetRequiredService<BlockProcessor>().Should().NotBeNull();
        provider.GetRequiredService<ServiceStateManager>().Should().NotBeNull();
    }

    /// <summary>
    /// TODO(DataRequestService): it is the last core consumer of family types
    /// (IClientFactory&lt;EvmClient&gt;) and is excluded below — drop the
    /// exclusion together with its conversion to IChainBlockSource.
    /// </summary>
    [Fact]
    public void CorePipelineTypes_HaveNoConstructorDependencyOnAnyNetworkFamily()
    {
        var coreNamespaces = new[]
        {
            "Atria.Feed.Ingestor.Services",
            "Atria.Feed.Ingestor.Observability",
            "Atria.Feed.Ingestor.Helpers",
        };

        var offenders = typeof(BlockProcessor).Assembly
            .GetTypes()
            .Where(t => t.Namespace != null
                && coreNamespaces.Any(ns => t.Namespace.StartsWith(ns, StringComparison.Ordinal))
                && !t.IsAbstract
                && t != typeof(DataRequestService))
            .SelectMany(t => t.GetConstructors(BindingFlags.Public | BindingFlags.Instance))
            .SelectMany(ctor => ctor.GetParameters()
                .Select(p => new { Owner = ctor.DeclaringType, Type = p.ParameterType }))
            .SelectMany(x => Unwrap(x.Type).Select(inner => new { Owner = x.Owner, Type = inner }))
            .Where(x => x.Type.Namespace != null
                && x.Type.Namespace.StartsWith("Atria.Feed.Ingestor.Networks.", StringComparison.Ordinal))
            .ToList();

        offenders.Should().BeEmpty(
            "because a family-typed constructor dependency forces core edits when " +
            $"a new family is added; found: {string.Join(", ", offenders.Select(o => $"{o.Owner?.Name}.{o.Type.Name}"))}");
    }

    private static IEnumerable<Type> Unwrap(Type type)
    {
        yield return type;

        if (type.IsConstructedGenericType)
        {
            foreach (var argument in type.GetGenericArguments())
            {
                foreach (var inner in Unwrap(argument))
                {
                    yield return inner;
                }
            }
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

        // MS DI resolves IEnumerable<T> from every registration of T; the core
        // uses it for optional head signals, so an empty set is legal here.
        if (serviceType.IsConstructedGenericType
            && serviceType.GetGenericTypeDefinition() == typeof(IEnumerable<>))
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
