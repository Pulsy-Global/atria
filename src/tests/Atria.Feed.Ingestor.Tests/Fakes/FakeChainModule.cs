using Atria.Feed.Ingestor.Attributes;
using Atria.Feed.Ingestor.Interfaces;
using Atria.Feed.Ingestor.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Numerics;

namespace Atria.Feed.Ingestor.Tests.Fakes;

[IngestorModule(FamilyKey)]
public sealed class FakeChainModuleDescriptor : IIngestorModuleDescriptor
{
    public const string FamilyKey = "FakeChain";

    public void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<FakeChainMarker>();
        services.AddSingleton<IChainBlockSource, FakeChainBlockSource>();
        services.AddSingleton<IIngestorChainModule, FakeChainModule>();
    }
}

public sealed class FakeChainMarker
{
}

public sealed class FakeChainBlockSource : IChainBlockSource
{
    public Task<BigInteger> GetChainHeadAsync(CancellationToken ct)
        => Task.FromResult(new BigInteger(10));

    public Task<FetchedBlock> FetchBlockAsync(BigInteger blockNumber, BlockFetchMode mode, CancellationToken ct)
    {
        IReadOnlyDictionary<string, object> datasets =
            new Dictionary<string, object>(StringComparer.Ordinal)
            {
                [FakeChainModule.BlocksId] = new List<string> { $"block-{blockNumber}" },
                [FakeChainModule.AccountsId] = new List<string> { $"account-{blockNumber}" },
            };

        return Task.FromResult(new FetchedBlock(
            new BlockRef(blockNumber, $"hash-{blockNumber}", $"hash-{blockNumber - 1}"),
            datasets));
    }
}

public sealed class FakeChainModule : IIngestorChainModule
{
    public const string BlocksId = "blocks";
    public const string AccountsId = "accounts";

    public string Family => FakeChainModuleDescriptor.FamilyKey;

    public IReadOnlyCollection<string> DataIds { get; } = [BlocksId, AccountsId];

    public void ApplyReorgMetadata(FetchedBlock block, bool isReorg)
    {
        // Fake chain has no payload metadata to stamp.
    }
}

public sealed class UnattributedModuleDescriptor : IIngestorModuleDescriptor
{
    public void Register(IServiceCollection services, IConfiguration configuration)
    {
        throw new NotSupportedException("Should never be registered: discovery must ignore it.");
    }
}

[IngestorModule("attribute-only")]
public sealed class AttributeOnlyModule
{
}
