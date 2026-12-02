using ProductManagement.Domain.Primitives;

namespace ProductManagement.Api.Abstractions;

public interface IQueryHandler<in TQuery, TResponse>
{
    Task<Result<TResponse>> HandleAsync(TQuery query, CancellationToken cancellationToken = default);
}
