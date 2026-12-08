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
using System.Numerics;

namespace Atria.Core.Business.Managers;

public class ConfigManager : BaseManager, IConfigManager
{
    private readonly NetworksConfig _networksConfig;
    private readonly NetworkFamiliesConfig _familiesConfig;
    private readonly IRequestClient _requestClient;

    public ConfigManager(
        ILogger<ConfigManager> logger,
        IMapper mapper,
        IOptions<NetworksConfig> networksConfig,
        IOptions<NetworkFamiliesConfig> familiesConfig,
        IRequestClient requestClient)
        : base(logger, mapper)
    {
        _networksConfig = networksConfig.Value;
        _familiesConfig = familiesConfig.Value;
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
        var networkConfig = FindNetworkById(networkId);

        if (networkConfig == null)
        {
            throw new ItemNotFoundException($"Network with ID '{networkId}' not found");
        }

        var subject = Blockchain.Subjects.ChainHeadRequest(networkId);
        var request = new ChainHeadRequest(networkId);

        var response = await _requestClient.SendAsync<ChainHeadRequest, ChainHeadResponse>(
            subject,
            request);

        if (response is null || !response.Success || !response.BlockNumber.HasValue)
        {
            throw new ItemNotFoundException(
                $"Latest block for network '{networkId}' not found. Ensure ingestor is running.");
        }

        return new LatestBlockDto
        {
            NetworkId = networkId,
            BlockNumber = new BigInteger(response.BlockNumber.Value),
        };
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

    /// <summary>
    /// The UI dataset vocabulary comes from network-families.json: ids the
    /// family declares, mapped onto their AtriaDataType members. An id with
    /// no registered member is a vocabulary drift — warned and skipped, the
    /// feed can never offer what the ingestor would not serve. "traces"
    /// stays gated by DebugRequestsEnabled, as debug RPC is provider-bound.
    /// </summary>
    private AtriaDataType[] GetAvailableDatasets(string networkFamily, bool debugRequestsEnabled)
    {
        var family = _familiesConfig.GetFamily(networkFamily);

        if (family is null || family.Disabled || family.DataTypes is not { Count: > 0 })
        {
            Logger.LogWarning(
                "Network family {Family} is not declared, disabled or declares no datasets in network-families.json; no datasets offered",
                networkFamily);

            return [];
        }

        var datasets = new List<AtriaDataType>();

        foreach (var datasetId in family.DataTypes)
        {
            if (!AtriaDataTypeExtensions.TryFromDatasetId(datasetId, out var dataType))
            {
                Logger.LogWarning(
                    "Family {Family} declares dataset id {DatasetId} with no AtriaDataType member; skipped",
                    networkFamily,
                    datasetId);

                continue;
            }

            if (!debugRequestsEnabled
                && string.Equals(datasetId, Blockchain.DataTypes.Traces, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            datasets.Add(dataType);
        }

        return datasets.ToArray();
    }
}
