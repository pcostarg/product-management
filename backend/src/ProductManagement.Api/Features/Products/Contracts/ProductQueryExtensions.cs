using Microsoft.EntityFrameworkCore;
using ProductManagement.Api.Abstractions;
using ProductManagement.Domain.Entities.Products;

namespace ProductManagement.Api.Features.Products.Contracts;

internal static class ProductQueryExtensions
{
    public static async Task<PagedResponse<ProductResponse>> ToPagedProductResponseAsync(
        this IQueryable<Product> query,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        int totalCount = await query.CountAsync(cancellationToken);

        if (totalCount == 0)
        {
            return new PagedResponse<ProductResponse>([], page, pageSize, 0);
        }

        IReadOnlyList<ProductResponse> items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToProductResponseListAsync(cancellationToken);

        return new PagedResponse<ProductResponse>(items, page, pageSize, totalCount);
    }

    private static async Task<IReadOnlyList<ProductResponse>> ToProductResponseListAsync(
        this IQueryable<Product> query,
        CancellationToken cancellationToken)
    {
        List<ProductRow> rows = await ProjectRows(query).ToListAsync(cancellationToken);

        return rows.Select(MapToResponse).ToList();
    }

    public static async Task<ProductResponse?> ToProductResponseOrDefaultAsync(
        this IQueryable<Product> query,
        CancellationToken cancellationToken)
    {
        ProductRow? row = await ProjectRows(query).FirstOrDefaultAsync(cancellationToken);

        return row is null ? null : MapToResponse(row);
    }

    private static IQueryable<ProductRow> ProjectRows(IQueryable<Product> query) =>
        query.Select(p => new ProductRow(
            p.Id,
            p.Name,
            p.Description,
            p.Sku,
            p.Price,
            p.StockQuantity,
            p.CategoryId,
            p.Category != null ? p.Category.Name : null,
            p.RowVersion,
            p.CreatedAtUtc,
            p.UpdatedAtUtc));

    private static ProductResponse MapToResponse(ProductRow row) =>
        new(
            row.Id,
            row.Name,
            row.Description,
            row.Sku,
            row.Price,
            row.StockQuantity,
            row.CategoryId,
            row.CategoryName,
            Convert.ToBase64String(row.RowVersion),
            row.CreatedAtUtc,
            row.UpdatedAtUtc);

    private sealed record ProductRow(
        int Id,
        string Name,
        string? Description,
        string? Sku,
        decimal Price,
        int StockQuantity,
        int? CategoryId,
        string? CategoryName,
        byte[] RowVersion,
        DateTimeOffset CreatedAtUtc,
        DateTimeOffset? UpdatedAtUtc);
}
