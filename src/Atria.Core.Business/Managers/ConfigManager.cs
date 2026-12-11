using Atria.Common.Exceptions;
using Atria.Common.Extensions;
using Atria.Common.Messaging.RequestReply;
using Atria.Common.NetworkFamilies.Models;
using Atria.Common.NetworkFamilies.Registry;
using Atria.Common.Networks;
using Atria.Contracts.Events.Blockchain;
using Atria.Contracts.Subjects.Blockchain;
using Atria.Core.Business.Managers.Interfaces;
using Atria.Core.Business.Models.Dto.Network;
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

    public void ValidateDatasetForNetwork(string networkId, string? key)
    {
        if (!TryFindEnvironment(networkId, out var group, out var environment))
        {
            throw new ValidationException($"Network with ID '{networkId}' not found");
        }

        var available = GetAvailableDatasets(group.NetworkFamily, environment.DebugRequestsEnabled);

        if (string.IsNullOrWhiteSpace(key)
            || !available.Contains(key, StringComparer.OrdinalIgnoreCase))
        {
            throw new ValidationException(
                $"Dataset '{key}' is not available for network '{networkId}'. " +
                $"Available: {string.Join(", ", available)}.");
        }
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

    private static bool IsValidOffer(NetworkDataset dataset, bool debugRequestsEnabled)
        => debugRequestsEnabled || !dataset.RequiresDebug;

    private bool IsValidNetwork(string networkId, [NotNullWhen(false)] out string? error)
    {
        if (!TryFindEnvironment(networkId, out _, out _))
        {
            error = $"Network with ID '{networkId}' not found";
            return false;
        }

        error = null;
        return true;
    }

    private bool TryFindEnvironment(
        string networkId,
        [NotNullWhen(true)] out NetworkGroupOptions? group,
        [NotNullWhen(true)] out NetworkOptions? environment)
    {
        foreach (var candidate in _networksConfig.Networks.Values)
        {
            if (candidate.Disabled)
            {
                continue;
            }

            var network = candidate.Environments
                .FirstOrDefault(e => e.Id == networkId && !e.Disabled);

            if (network != null)
            {
                group = candidate;
                environment = network;
                return true;
            }
        }

        group = null;
        environment = null;
        return false;
    }

    private string[] GetAvailableDatasets(string networkFamily, bool debugRequestsEnabled)
    {
        var declared = _datasets.GetFamilyDatasets(networkFamily);

        if (declared.Count == 0)
        {
            Logger.LogWarning(
                "Network family {Family} is not declared, disabled or declares no datasets in network-families.json; no datasets offered",
                networkFamily);

            return [];
        }

        return declared
            .Where(dataset => IsValidOffer(dataset, debugRequestsEnabled))
            .Select(static dataset => dataset.Key)
            .ToArray();
    }
}
