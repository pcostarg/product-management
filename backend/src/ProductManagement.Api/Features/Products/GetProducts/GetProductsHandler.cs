using FluentValidation;
using Microsoft.EntityFrameworkCore;
using ProductManagement.Api.Abstractions;
using ProductManagement.Api.Features.Products.Contracts;
using ProductManagement.Domain.Primitives;
using ProductManagement.Infrastructure.Persistence;

namespace ProductManagement.Api.Features.Products.GetProducts;

public sealed record GetProductsQuery(
    int Page = PaginationDefaults.DefaultPage,
    int PageSize = PaginationDefaults.DefaultPageSize) : IPagedQuery;

internal sealed class GetProductsValidator : AbstractValidator<GetProductsQuery>
{
    public GetProductsValidator()
    {
        PaginationValidationRules.AddPaginationRules(this);
    }
}

internal sealed class GetProductsHandler(IApplicationDbContext dbContext)
    : IQueryHandler<GetProductsQuery, PagedResponse<ProductResponse>>
{
    public async Task<Result<PagedResponse<ProductResponse>>> HandleAsync(
        GetProductsQuery query,
        CancellationToken cancellationToken = default)
    {
        PagedResponse<ProductResponse> pagedProducts = await dbContext.Products
            .AsNoTracking()
            .OrderBy(p => p.Id)
            .ToPagedProductResponseAsync(query.Page, query.PageSize, cancellationToken);

        return pagedProducts;
    }
}
