using Atria.Contracts.Events.Feed.Enums;
using Atria.Contracts.Subjects.Blockchain;
using FluentAssertions;

namespace Atria.Feed.Ingestor.Tests.Contracts;

/// <summary>
/// The transition bridge of the dataset migration: canonical string id wins,
/// legacy enum only serves producers/messages that predate it. The enum path
/// must keep mapping exactly onto the KV dataset keys.
/// </summary>
public class DataTypesBridgeTests
{
    [Theory]
    [InlineData(FeedDataType.Transactions, "transactions")]
    [InlineData(FeedDataType.Logs, "logs")]
    [InlineData(FeedDataType.Traces, "traces")]
    public void Resolve_LegacyEnum_MapsOntoCanonicalIds(FeedDataType dataType, string expected)
    {
        Blockchain.DataTypes.Resolve(null, dataType).Should().Be(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Resolve_BlankStringId_FallsBackToEnum(string? datasetId)
    {
        Blockchain.DataTypes.Resolve(datasetId, FeedDataType.Logs).Should().Be("logs");
    }

    [Fact]
    public void Resolve_StringId_WinsOverEnum_AndIsNotLimitedToEvmVocabulary()
    {
        var resolved = Blockchain.DataTypes.Resolve("blocks", FeedDataType.Transactions);

        resolved.Should().Be("blocks");
    }

    [Fact]
    public void Resolve_UnmappableEnumWithoutStringId_Throws()
    {
        var act = () => Blockchain.DataTypes.Resolve(null, (FeedDataType)99);

        act.Should().Throw<ArgumentException>();
    }
}
