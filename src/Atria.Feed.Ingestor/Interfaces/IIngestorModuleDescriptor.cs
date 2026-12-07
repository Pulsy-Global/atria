using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Atria.Feed.Ingestor.Interfaces;

public interface IIngestorModuleDescriptor
{
    void Register(IServiceCollection services, IConfiguration configuration);
}
