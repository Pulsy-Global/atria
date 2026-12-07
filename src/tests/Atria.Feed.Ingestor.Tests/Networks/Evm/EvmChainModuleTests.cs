using Atria.Feed.Ingestor.Interfaces;
using Atria.Feed.Ingestor.Models;
using Atria.Feed.Ingestor.Networks.Evm.Adapters;
using Atria.Feed.Ingestor.Networks.Evm.Composition;
using Atria.Feed.Ingestor.Networks.Evm.Contracts.BlockWithLogs;
using Atria.Feed.Ingestor.Networks.Evm.Contracts.BlockWithTransactions;
using Atria.Feed.Ingestor.Networks.Evm.Contracts.Common;
using Atria.Feed.Ingestor.Networks.Evm.Contracts.DebugTrace;
using FluentAssertions;
using System.Numerics;

namespace Atria.Feed.Ingestor.Tests.Networks.Evm;

public class EvmChainModuleTests
{
    [Fact]
    public void DataIds_EvmTriple()
    {
        var module = new EvmChainModule();

        module.DataIds.Should().BeEquivalentTo([EvmDataTypes.Transactions, EvmDataTypes.Logs, EvmDataTypes.Traces]);
    }

    [Fact]
    public void ApplyReorgMetadata_StampsEveryEvmDataset()
    {
        var module = new EvmChainModule();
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
        var module = new EvmChainModule();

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
        new EvmChainModule().Family.Should().Be(EvmModuleDescriptor.FamilyKey);
    }
}
