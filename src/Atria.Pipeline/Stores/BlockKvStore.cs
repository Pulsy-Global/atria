using Atria.Common.Messaging.Core;
using Atria.Pipeline.Models;
using Atria.Pipeline.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NATS.Client.KeyValueStore;
using System.Numerics;

namespace Atria.Pipeline.Stores;

public sealed class BlockKvStore
{
    private readonly NatsConnectionManager _connectionManager;
    private readonly BlockProviderOptions _options;
    private readonly MessagingKVConfig _defaultBlocksConfig;
    private readonly ILogger<BlockKvStore> _logger;

    public BlockKvStore(
        NatsConnectionManager connectionManager,
        IOptions<BlockProviderOptions> options,
        ILogger<BlockKvStore> logger)
    {
        _connectionManager = connectionManager;
        _options = options.Value;
        _logger = logger;

        _defaultBlocksConfig = new MessagingKVConfig
        {
            MaxAgeMinutes = _options.DefaultBlocksMaxAgeMinutes,
            MaxSizeMb = _options.DefaultBlocksMaxSizeMb,
            History = 1,
            Replicas = 1,
            Compression = _options.DefaultBlocksCompression,
        };
    }

    public async Task PutBlockAsync<T>(
        string chainId,
        string dataType,
        BigInteger blockNumber,
        T data,
        CancellationToken ct)
    {
        var store = await GetStoreAsync(chainId, ct);
        var key = FormatKey(dataType, blockNumber);
        var json = BlockDataJsonSerializer.SerializeToUtf8Bytes(data);

        await store.PutAsync(key, json, cancellationToken: ct);

        _logger.LogTrace(
            "Stored block {BlockNumber} ({DataType}) for chain {ChainId}",
            blockNumber,
            dataType,
            chainId);
    }

    public async Task<T?> GetBlockAsync<T>(
        string chainId,
        string dataType,
        BigInteger blockNumber,
        CancellationToken ct)
        where T : class
    {
        var block = await GetStoredBlockAsync<T>(chainId, dataType, blockNumber, ct);

        return block?.Data;
    }

    public async Task<StoredBlock<T>?> GetStoredBlockAsync<T>(
        string chainId,
        string dataType,
        BigInteger blockNumber,
        CancellationToken ct)
        where T : class
    {
        try
        {
            var store = await GetStoreAsync(chainId, ct);
            var key = FormatKey(dataType, blockNumber);

            var entry = await store.GetEntryAsync<byte[]>(key, cancellationToken: ct);

            if (entry.Value is null or { Length: 0 })
            {
                return null;
            }

            var data = BlockDataJsonSerializer.Deserialize<T>(entry.Value);

            return data == null ? null : new StoredBlock<T>(data, entry.Value.Length);
        }
        catch (NatsKVKeyNotFoundException)
        {
            return null;
        }
        catch (NatsKVKeyDeletedException)
        {
            return null;
        }
    }

    /// <summary>
    /// Deletes every dataset key of a block. Dataset ids are supplied by the
    /// producing network module: the store has no vocabulary of its own and
    /// missing keys (e.g. optional traces) are ignored.
    /// </summary>
    public async Task DeleteBlockAsync(
        string chainId,
        BigInteger blockNumber,
        IReadOnlyCollection<string> dataTypeIds,
        CancellationToken ct)
    {
        var store = await GetStoreAsync(chainId, ct);

        foreach (var dataType in dataTypeIds)
        {
            var key = FormatKey(dataType, blockNumber);
            try
            {
                await store.DeleteAsync(key, cancellationToken: ct);
            }
            catch (NatsKVKeyNotFoundException)
            {
                // Block may not have traces — ignore
            }
        }

        _logger.LogTrace(
            "Deleted block {BlockNumber} for chain {ChainId}",
            blockNumber,
            chainId);
    }

    private static string FormatKey(string dataType, BigInteger blockNumber)
        => $"{dataType}.{blockNumber}";

    private ValueTask<INatsKVStore> GetStoreAsync(string chainId, CancellationToken ct)
    {
        var bucketName = $"{_options.BlocksBucketPrefix}-{chainId}";
        return _connectionManager.GetKVStoreAsync(bucketName, _defaultBlocksConfig, ct);
    }
}
