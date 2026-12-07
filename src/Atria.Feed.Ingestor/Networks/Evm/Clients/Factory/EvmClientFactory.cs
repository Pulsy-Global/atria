using Atria.Feed.Ingestor.Config.Options;
using Atria.Feed.Ingestor.Networks.Evm.Clients.Http;
using Atria.Feed.Ingestor.Networks.Evm.Interfaces;
using Atria.Feed.Ingestor.Observability;
using MapsterMapper;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Atria.Feed.Ingestor.Networks.Evm.Clients.Factory;

public class EvmClientFactory : IClientFactory<EvmClient>
{
    public const string HttpClientName = "EvmRpcClient";

    private readonly IOptions<IngestorNetworkOptions> _networkOptions;
    private readonly IMapper _mapper;
    private readonly ILogger<EvmClient> _logger;
    private readonly ILogger<EvmHttpClient> _httpLogger;
    private readonly ILogger<EvmRetryHandler> _retryLogger;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IngestorMetricsRecorder _metrics;

    public EvmClientFactory(
        IOptions<IngestorNetworkOptions> networkOptions,
        IMapper mapper,
        ILogger<EvmClient> logger,
        ILogger<EvmHttpClient> httpLogger,
        ILogger<EvmRetryHandler> retryLogger,
        IHttpClientFactory httpClientFactory,
        IngestorMetricsRecorder metrics)
    {
        _networkOptions = networkOptions;
        _mapper = mapper;
        _logger = logger;
        _httpLogger = httpLogger;
        _retryLogger = retryLogger;
        _httpClientFactory = httpClientFactory;
        _metrics = metrics;
    }

    public EvmClient CreateClient()
    {
        var chainOptions = _networkOptions.Value.NetworkOptions;
        var httpClient = _httpClientFactory.CreateClient(HttpClientName);

        var httpService = new EvmHttpClient(chainOptions, _mapper, _httpLogger, httpClient);
        var retryService = new EvmRetryHandler(_retryLogger, _metrics);

        return new EvmClient(
            _logger,
            httpService,
            retryService,
            _metrics);
    }
}
