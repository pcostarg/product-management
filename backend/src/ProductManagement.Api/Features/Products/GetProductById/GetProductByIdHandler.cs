using Microsoft.EntityFrameworkCore;
using ProductManagement.Api.Abstractions;
using ProductManagement.Api.Features.Products.Contracts;
using ProductManagement.Domain.Entities.Products;
using ProductManagement.Domain.Primitives;
using ProductManagement.Infrastructure.Persistence;

namespace ProductManagement.Api.Features.Products.GetProductById;

public sealed record GetProductByIdQuery(int Id);

internal sealed class GetProductByIdHandler(IApplicationDbContext dbContext)
    : IQueryHandler<GetProductByIdQuery, ProductResponse>
{
    public async Task<Result<ProductResponse>> HandleAsync(
        GetProductByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        ProductResponse? product = await dbContext.Products
            .AsNoTracking()
            .Where(p => p.Id == query.Id)
            .ToProductResponseOrDefaultAsync(cancellationToken);

        return product is not null
            ? product
            : ProductErrors.NotFound(query.Id);
    }
}
