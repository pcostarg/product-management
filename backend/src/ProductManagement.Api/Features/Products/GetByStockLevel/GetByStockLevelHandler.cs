using FluentValidation;
using Microsoft.EntityFrameworkCore;
using ProductManagement.Api.Abstractions;
using ProductManagement.Api.Features.Products.Contracts;
using ProductManagement.Domain.Entities.Products;
using ProductManagement.Domain.Primitives;
using ProductManagement.Infrastructure.Persistence;

namespace ProductManagement.Api.Features.Products.GetByStockLevel;

public sealed record GetByStockLevelQuery(
    int? Min,
    int? Max,
    int Page = PaginationDefaults.DefaultPage,
    int PageSize = PaginationDefaults.DefaultPageSize) : IPagedQuery;

internal sealed class GetByStockLevelValidator : AbstractValidator<GetByStockLevelQuery>
{
    public GetByStockLevelValidator()
    {
        RuleFor(q => q.Min)
            .NotNull().WithMessage("Query parameter 'min' is required.")
            .GreaterThanOrEqualTo(0).WithMessage("Minimum stock must be greater than or equal to zero.");

        RuleFor(q => q.Max)
            .NotNull().WithMessage("Query parameter 'max' is required.")
            .GreaterThanOrEqualTo(0).WithMessage("Maximum stock must be greater than or equal to zero.");

        RuleFor(q => q)
            .Must(q => !q.Min.HasValue || !q.Max.HasValue || q.Min.Value <= q.Max.Value)
            .WithName(nameof(GetByStockLevelQuery.Min))
            .WithMessage("Minimum stock must be less than or equal to maximum stock.");

        PaginationValidationRules.AddPaginationRules(this);
    }
}

internal sealed class GetByStockLevelHandler(IApplicationDbContext dbContext)
    : IQueryHandler<GetByStockLevelQuery, PagedResponse<ProductResponse>>
{
    public async Task<Result<PagedResponse<ProductResponse>>> HandleAsync(
        GetByStockLevelQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!query.Min.HasValue || !query.Max.HasValue ||
            query.Min.Value < 0 || query.Min.Value > query.Max.Value)
        {
            return ProductErrors.InvalidStockRange;
        }

        int min = query.Min.Value;
        int max = query.Max.Value;

        PagedResponse<ProductResponse> pagedProducts = await dbContext.Products
            .AsNoTracking()
            .Where(p => p.StockQuantity >= min && p.StockQuantity <= max)
            .OrderBy(p => p.StockQuantity)
            .ThenBy(p => p.Id)
            .ToPagedProductResponseAsync(query.Page, query.PageSize, cancellationToken);

        return pagedProducts;
    }
}
