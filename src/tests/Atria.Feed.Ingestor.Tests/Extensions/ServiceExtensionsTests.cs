using Atria.Feed.Ingestor.Config.Options;
using Atria.Feed.Ingestor.Extensions;
using Atria.Feed.Ingestor.Interfaces;
using Atria.Feed.Ingestor.Models;
using Atria.Feed.Ingestor.Networks.Evm.Clients;
using Atria.Feed.Ingestor.Services;
using Atria.Feed.Ingestor.Services.RealtimePublisher;
using Atria.Feed.Ingestor.Tests.Fakes;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Atria.Feed.Ingestor.Tests.Extensions;

public class ServiceExtensionsTests
{
    [Fact]
    public void AddNetworkModule_EvmFamily_RegistersEvmAdaptersAndCorePipeline()
    {
        var services = new ServiceCollection();

        services.AddNetworkModule(BuildConfig("evm-group", "EVM", "ethereum-mainnet"));

        services.Should().Contain(sd => sd.ServiceType == typeof(IChainBlockSource));
        services.Should().Contain(sd => sd.ServiceType == typeof(IIngestorChainModule));
        services.Should().Contain(sd => sd.ServiceType == typeof(IHeadSignalSource));
        services.Should().Contain(
            sd => sd.ServiceType == typeof(IHostedService) && sd.ImplementationType == typeof(RealtimePublisher));
        services.Should().Contain(
            sd => sd.ServiceType == typeof(IHostedService) && sd.ImplementationType == typeof(DataRequestService));
    }

    [Fact]
    public void AddNetworkModule_FakeFamily_OnlyNeedsModuleRegistration()
    {
        var services = new ServiceCollection();

        services.AddNetworkModule(BuildConfig("fake-group", "FakeChain", "fake-mainnet"));

        services.Should().Contain(sd => sd.ServiceType == typeof(FakeChainMarker));
        services.Should().Contain(sd => sd.ServiceType == typeof(IChainBlockSource));

        // Core pipeline is guaranteed by the composition, not by the module:
        // the fake descriptor never registers it, yet it is present.
        services.Should().Contain(
            sd => sd.ServiceType == typeof(IHostedService) && sd.ImplementationType == typeof(RealtimePublisher));
        services.Should().Contain(sd => sd.ServiceType == typeof(BlockProcessor));
    }

    [Fact]
    public void AddNetworkModule_FamilyMatching_IsCaseInsensitive()
    {
        foreach (var family in new[] { "evm", "EVM", "EvM" })
        {
            var services = new ServiceCollection();

            var act = () => services.AddNetworkModule(BuildConfig("evm-group", family, "ethereum-mainnet"));

            act.Should().NotThrow($"family '{family}' should resolve the EVM module");
        }
    }

    [Fact]
    public void AddNetworkModule_UnknownFamily_ThrowsNotSupported()
    {
        var services = new ServiceCollection();

        var act = () => services.AddNetworkModule(BuildConfig("terra-group", "Terra", "terra-mainnet"));

        act.Should().Throw<NotSupportedException>().WithMessage("*Terra*");
    }

    [Fact]
    public void AddNetworkModule_DescriptorWithoutAttribute_IsNotDiscovered()
    {
        var services = new ServiceCollection();

        var act = () => services.AddNetworkModule(BuildConfig("plain-group", "Unattributed", "plain-mainnet"));

        act.Should().Throw<NotSupportedException>();
    }

    [Fact]
    public void AddNetworkModule_AttributeWithoutInterface_IsNotDiscovered()
    {
        var services = new ServiceCollection();

        var act = () => services.AddNetworkModule(BuildConfig("bogus-group", "attribute-only", "bogus-mainnet"));

        act.Should().Throw<NotSupportedException>();
    }

    [Fact]
    public void AddNetworkModule_MissingNetworkId_ThrowsInvalidOperation()
    {
        var services = new ServiceCollection();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();

        var act = () => services.AddNetworkModule(config);

        act.Should().Throw<InvalidOperationException>().WithMessage("*NetworkId*");
    }

    [Fact]
    public void ConfigureIngestorOptions_ResolvesNetworkFamily()
    {
        var services = new ServiceCollection();
        var configuration = BuildConfig("evm-group", "EVM", "ethereum-mainnet");

        services.ConfigureIngestorOptions(configuration);

        var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<IngestorNetworkOptions>>().Value;

        options.NetworkFamily.Should().Be("EVM");
        options.NetworkOptions.Id.Should().Be("ethereum-mainnet");
        options.Datasets.Select(dataset => dataset.Name).Should().Equal("transactions", "logs", "traces");
    }

    [Theory]
    [InlineData("ghost-family", "*not declared*")]
    [InlineData("off-family", "*disabled*")]
    [InlineData("empty-family", "*no data types*")]
    public void ConfigureIngestorOptions_UndeclaredOrDisabledFamily_Throws(string family, string message)
    {
        var services = new ServiceCollection();
        var configuration = BuildConfig("evm-group", family, "ethereum-mainnet");

        services.ConfigureIngestorOptions(configuration);
        var provider = services.BuildServiceProvider();

        var act = () => provider.GetRequiredService<IOptions<IngestorNetworkOptions>>().Value;

        act.Should().Throw<InvalidOperationException>().WithMessage(message);
    }

    private static IConfiguration BuildConfig(string groupName, string family, string networkId)
        => new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Ingestor:NetworkId"] = networkId,
                [$"Networks:{groupName}:NetworkFamily"] = family,
                [$"Networks:{groupName}:Environments:0:Id"] = networkId,
                [$"Networks:{groupName}:Environments:0:NodeRpcUrl"] = "http://localhost:8545",
                [$"Networks:{groupName}:Environments:0:NodeWsUrl"] = "ws://localhost:8546",
                ["NetworkFamilies:EVM:DataTypes:BlockWithTransactions:Id"] = "100",
                ["NetworkFamilies:EVM:DataTypes:BlockWithTransactions:Name"] = "transactions",
                ["NetworkFamilies:EVM:DataTypes:BlockWithTransactions:Label"] = "Blocks with Transactions",
                ["NetworkFamilies:EVM:DataTypes:BlockWithTransactions:LegacyFeedTypeId"] = "0",
                ["NetworkFamilies:EVM:DataTypes:BlockWithLogs:Id"] = "200",
                ["NetworkFamilies:EVM:DataTypes:BlockWithLogs:Name"] = "logs",
                ["NetworkFamilies:EVM:DataTypes:BlockWithLogs:Label"] = "Blocks with Logs",
                ["NetworkFamilies:EVM:DataTypes:BlockWithLogs:LegacyFeedTypeId"] = "1",
                ["NetworkFamilies:EVM:DataTypes:BlockWithTraces:Id"] = "300",
                ["NetworkFamilies:EVM:DataTypes:BlockWithTraces:Name"] = "traces",
                ["NetworkFamilies:EVM:DataTypes:BlockWithTraces:Label"] = "Blocks with Traces",
                ["NetworkFamilies:EVM:DataTypes:BlockWithTraces:LegacyFeedTypeId"] = "2",
                ["NetworkFamilies:off-family:DataTypes:BlockWithTransactions:Id"] = "400",
                ["NetworkFamilies:off-family:DataTypes:BlockWithTransactions:Name"] = "legacy-blocks",
                ["NetworkFamilies:off-family:Disabled"] = "true",
                ["NetworkFamilies:empty-family:Disabled"] = "false",
            })
            .Build();
}
