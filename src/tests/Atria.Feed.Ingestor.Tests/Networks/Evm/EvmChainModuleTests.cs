using Atria.Common.Datasets;
using Atria.Contracts.Events.Feed.Enums;
using Atria.Feed.Ingestor.Config.Options;
using Atria.Feed.Ingestor.Interfaces;
using Atria.Feed.Ingestor.Models;
using Atria.Feed.Ingestor.Networks.Evm.Adapters;
using Atria.Feed.Ingestor.Networks.Evm.Composition;
using Atria.Feed.Ingestor.Networks.Evm.Contracts.BlockWithLogs;
using Atria.Feed.Ingestor.Networks.Evm.Contracts.BlockWithTransactions;
using Atria.Feed.Ingestor.Networks.Evm.Contracts.Common;
using Atria.Feed.Ingestor.Networks.Evm.Contracts.DebugTrace;
using FluentAssertions;
using Microsoft.Extensions.Options;
using System.Numerics;

namespace Atria.Feed.Ingestor.Tests.Networks.Evm;

public class EvmChainModuleTests
{
    [Fact]
    public void DataIds_EvmTriple()
    {
        var module = new EvmChainModule(EvmFamilyOptions());

        module.DataIds.Should().BeEquivalentTo([EvmDataTypes.Transactions, EvmDataTypes.Logs, EvmDataTypes.Traces]);
    }

    [Fact]
    public void ApplyReorgMetadata_StampsEveryEvmDataset()
    {
        var module = new EvmChainModule(EvmFamilyOptions());
        var transactions = new BlockWithTransactions(new Metadata { IsReorg = false }, null!);
        var logs = new BlockWithLogs(new Metadata { IsReorg = false }, null!);
        var traces = new DebugTraces(new Metadata { IsReorg = false }, null!);

        var block = new FetchedBlock(
            new BlockRef(BigInteger.One, "0xhash", "0xparent"),
            new Dictionary<string, object>(StringComparer.Ordinal)
            {
                [EvmDataTypes.Transactions] = transactions,
                [EvmDataTypes.Logs] = logs,
                [EvmDataTypes.Traces] = traces,
            });

        module.ApplyReorgMetadata(block, isReorg: true);

        transactions.Metadata.IsReorg.Should().BeTrue();
        logs.Metadata.IsReorg.Should().BeTrue();
        traces.Metadata.IsReorg.Should().BeTrue();
    }

    [Fact]
    public void ApplyReorgMetadata_IgnoresUnknownDatasetPayloads()
    {
        var module = new EvmChainModule(EvmFamilyOptions());

        var block = new FetchedBlock(
            new BlockRef(BigInteger.One, "0xhash", "0xparent"),
            new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["something-else"] = new { value = 1 },
            });

        var act = () => module.ApplyReorgMetadata(block, isReorg: true);

        act.Should().NotThrow();
    }

    [Fact]
    public void Family_MatchesDescriptorKey()
    {
        new EvmChainModule(EvmFamilyOptions()).Family.Should().Be(EvmModuleDescriptor.FamilyKey);
    }

    private static IOptions<IngestorNetworkOptions> EvmFamilyOptions()
        => Options.Create(
            new IngestorNetworkOptions
            {
                Datasets =
                [
                    Dataset(EvmDataTypes.Transactions, 100, "BlockWithTransactions", FeedDataType.Transactions),
                    Dataset(EvmDataTypes.Logs, 200, "BlockWithLogs", FeedDataType.Logs),
                    Dataset(EvmDataTypes.Traces, 300, "BlockWithTraces", FeedDataType.Traces),
                ],
            });

    private static NetworkDataset Dataset(
        string name,
        int id,
        string key,
        FeedDataType legacyFeedType,
        bool requiresDebug = false)
        => new("EVM", key, id, name, key, requiresDebug, legacyFeedType);
}
