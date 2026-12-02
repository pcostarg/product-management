using FluentValidation;
using Microsoft.EntityFrameworkCore;
using ProductManagement.Api.Abstractions;
using ProductManagement.Api.Features.Products.Contracts;
using ProductManagement.Domain.Entities.Products;
using ProductManagement.Domain.Primitives;
using ProductManagement.Infrastructure.Persistence;

namespace ProductManagement.Api.Features.Products.SearchProducts;

public sealed record SearchProductsQuery(
    string Name,
    int Page = PaginationDefaults.DefaultPage,
    int PageSize = PaginationDefaults.DefaultPageSize) : IPagedQuery;

internal sealed class SearchProductsValidator : AbstractValidator<SearchProductsQuery>
{
    public SearchProductsValidator()
    {
        RuleFor(q => q.Name)
            .NotEmpty().WithMessage("Search query 'name' is required.")
            .MaximumLength(Product.MaxNameLength)
            .WithMessage($"Search query 'name' must not exceed {Product.MaxNameLength} characters.");

        PaginationValidationRules.AddPaginationRules(this);
    }
}

internal sealed class SearchProductsHandler(IApplicationDbContext dbContext)
    : IQueryHandler<SearchProductsQuery, PagedResponse<ProductResponse>>
{
    public async Task<Result<PagedResponse<ProductResponse>>> HandleAsync(
        SearchProductsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query.Name))
        {
            return ProductErrors.NameRequired;
        }

        string trimmedName = query.Name.Trim();

        PagedResponse<ProductResponse> pagedProducts = await dbContext.Products
            .AsNoTracking()
            .Where(p => p.Name.Contains(trimmedName))
            .OrderBy(p => p.Id)
            .ToPagedProductResponseAsync(query.Page, query.PageSize, cancellationToken);

        return pagedProducts;
    }
}
