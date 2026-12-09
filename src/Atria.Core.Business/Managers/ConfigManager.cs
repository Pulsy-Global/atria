using Atria.Common.Datasets;
using Atria.Common.Exceptions;
using Atria.Common.Extensions;
using Atria.Common.Messaging.RequestReply;
using Atria.Common.Models.Options;
using Atria.Contracts.Events.Blockchain;
using Atria.Contracts.Subjects.Blockchain;
using Atria.Core.Business.Managers.Interfaces;
using Atria.Core.Business.Models.Dto.Network;
using Atria.Core.Data.Entities.Enums;
using MapsterMapper;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;

namespace Atria.Core.Business.Managers;

public class ConfigManager : BaseManager, IConfigManager
{
    private readonly NetworksConfig _networksConfig;
    private readonly INetworkDatasetRegistry _datasets;
    private readonly IRequestClient _requestClient;

    public ConfigManager(
        ILogger<ConfigManager> logger,
        IMapper mapper,
        IOptions<NetworksConfig> networksConfig,
        INetworkDatasetRegistry datasets,
        IRequestClient requestClient)
        : base(logger, mapper)
    {
        _networksConfig = networksConfig.Value;
        _datasets = datasets;
        _requestClient = requestClient;
    }

    public NetworksDto GetNetworks()
    {
        var networks = _networksConfig.Networks.Values
            .Where(n => !n.Disabled)
            .Select(n =>
            {
                var enabledEnvironments = n.Environments.Where(e => !e.Disabled).ToList();
                var networkDto = Mapper.Map<NetworkDto>(n);

                networkDto.Environments = enabledEnvironments
                    .Select(env =>
                    {
                        var envDto = Mapper.Map<EnvironmentDto>(env);
                        envDto.AvailableDatasets = GetAvailableDatasets(n.NetworkFamily, env.DebugRequestsEnabled);
                        return envDto;
                    })
                    .ToArray();

                return networkDto;
            })
            .ToArray();

        return new NetworksDto { Networks = networks };
    }

    public async Task<LatestBlockDto> GetLatestBlockAsync(string networkId)
    {
        if (!IsValidNetwork(networkId, out var error))
        {
            throw new ItemNotFoundException(error);
        }

        var subject = Blockchain.Subjects.ChainHeadRequest(networkId);
        var request = new ChainHeadRequest(networkId);

        var response = await _requestClient.SendAsync<ChainHeadRequest, ChainHeadResponse>(
            subject,
            request);

        if (!IsValidHead(response, networkId, out var blockNumber, out error))
        {
            throw new ItemNotFoundException(error);
        }

        return new LatestBlockDto
        {
            NetworkId = networkId,
            BlockNumber = new BigInteger(blockNumber),
        };
    }

    private static bool IsValidHead(
        ChainHeadResponse? response,
        string networkId,
        out ulong blockNumber,
        [NotNullWhen(false)] out string? error)
    {
        if (response is null || !response.Success || !response.BlockNumber.HasValue)
        {
            blockNumber = 0;
            error = $"Latest block for network '{networkId}' not found. Ensure ingestor is running.";
            return false;
        }

        blockNumber = response.BlockNumber.Value;
        error = null;
        return true;
    }

    private static bool IsValidMember(NetworkDataset dataset, out AtriaDataType dataType)
        => Enum.TryParse(dataset.Key, ignoreCase: true, out dataType)
            && (int)dataType == dataset.Id;

    // The traces dataset needs debug RPC, which a provider may not offer, so it
    // stays out of the vocabulary of a network without it.
    private static bool IsValidOffer(NetworkDataset dataset, bool debugRequestsEnabled)
        => debugRequestsEnabled
            || !string.Equals(dataset.Name, Blockchain.DataTypes.Traces, StringComparison.OrdinalIgnoreCase);

    private bool IsValidNetwork(string networkId, [NotNullWhen(false)] out string? error)
    {
        if (FindNetworkById(networkId) is null)
        {
            error = $"Network with ID '{networkId}' not found";
            return false;
        }

        error = null;
        return true;
    }

    private NetworkOptions? FindNetworkById(string networkId)
    {
        foreach (var group in _networksConfig.Networks.Values)
        {
            if (group.Disabled)
            {
                continue;
            }

            var network = group.Environments
                .FirstOrDefault(e => e.Id == networkId && !e.Disabled);

            if (network != null)
            {
                return network;
            }
        }

        return null;
    }

    // TODO(platform): the member check disappears when datasets are strings end to end.
    private AtriaDataType[] GetAvailableDatasets(string networkFamily, bool debugRequestsEnabled)
    {
        var declared = _datasets.GetFamilyDatasets(networkFamily);

        if (declared.Count == 0)
        {
            Logger.LogWarning(
                "Network family {Family} is not declared, disabled or declares no datasets in network-families.json; no datasets offered",
                networkFamily);

            return [];
        }

        var available = new List<AtriaDataType>();

        foreach (var dataset in declared)
        {
            if (!IsValidMember(dataset, out var dataType))
            {
                Logger.LogWarning(
                    "Family {Family} declares dataset {Dataset} with stored id {Id}, which has no matching AtriaDataType member; skipped",
                    networkFamily,
                    dataset.Key,
                    dataset.Id);

                continue;
            }

            if (!IsValidOffer(dataset, debugRequestsEnabled))
            {
                continue;
            }

            available.Add(dataType);
        }

        return available.ToArray();
    }
}
