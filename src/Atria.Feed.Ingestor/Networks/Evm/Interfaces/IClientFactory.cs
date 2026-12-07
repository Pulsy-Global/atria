namespace Atria.Feed.Ingestor.Networks.Evm.Interfaces;

public interface IClientFactory<T>
    where T : class
{
    T CreateClient();
}
