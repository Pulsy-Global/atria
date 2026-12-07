namespace Atria.Feed.Ingestor.Networks.Evm.Interfaces;

public interface IEvmRetryService
{
    Task<T> ExecuteAsync<T>(Func<Task<T>> operation, string operationName);
}
