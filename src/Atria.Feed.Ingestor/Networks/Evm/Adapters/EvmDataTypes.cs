namespace Atria.Feed.Ingestor.Networks.Evm.Adapters;

/// <summary>
/// Dataset identifiers published by the EVM module. Owned by the module:
/// the EVM dataset triple (transactions / logs / traces) is an EVM concept,
/// other network families declare their own dataset ids.
/// Values are canonical lowercase and are used as KV key prefixes and
/// NATS subject segments (<c>js.blockchain.&lt;chain&gt;.&lt;dataType&gt;</c>).
/// </summary>
public static class EvmDataTypes
{
    public const string Transactions = "transactions";
    public const string Logs = "logs";
    public const string Traces = "traces";
}
