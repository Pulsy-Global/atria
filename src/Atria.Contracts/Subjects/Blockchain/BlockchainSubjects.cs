namespace Atria.Contracts.Subjects.Blockchain;

public static class Blockchain
{
    public static class Subjects
    {
        public const string BlockchainInternalPrefix = "blockchain";

        public const string ReorgDetectedAll = "blockchain.*.reorg";

        public static string ChainHeadRequest(string chainId) => $"{BlockchainInternalPrefix}.{chainId}.head.req";
        public static string ReorgDetected(string chainId) => $"{BlockchainInternalPrefix}.{chainId}.reorg";
    }
}
