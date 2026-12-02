using ProductManagement.Domain.Entities.Products;

namespace ProductManagement.Api.Features.Products.Contracts;

public sealed record ProductResponse(
    int Id,
    string Name,
    string? Description,
    string? Sku,
    decimal Price,
    int StockQuantity,
    int? CategoryId,
    string? CategoryName,
    string RowVersion,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc)
{
    public static ProductResponse FromEntity(Product product, string? categoryName = null) =>
        new(
            product.Id,
            product.Name,
            product.Description,
            product.Sku,
            product.Price,
            product.StockQuantity,
            product.CategoryId,
            categoryName ?? product.Category?.Name,
            Convert.ToBase64String(product.RowVersion),
            product.CreatedAtUtc,
            product.UpdatedAtUtc);
}
