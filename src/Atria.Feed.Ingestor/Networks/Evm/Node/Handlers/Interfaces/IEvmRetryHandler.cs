namespace Atria.Feed.Ingestor.Networks.Evm.Node.Handlers.Interfaces;

public interface IEvmRetryHandler
{
    Task<T> ExecuteAsync<T>(Func<Task<T>> operation, string operationName);
}
