using ProductManagement.Domain.Entities.Categories;
using ProductManagement.Domain.Primitives;

namespace ProductManagement.Domain.Entities.Products;

public sealed class Product : Entity<int>
{
    public const int MinId = 100_000;
    public const int MaxId = 999_999;
    public const int MaxNameLength = 200;
    public const int MaxDescriptionLength = 1000;
    public const int MaxSkuLength = 50;

    private Product()
    {
    }

    private Product(
        string name,
        string? description,
        string? sku,
        decimal price,
        int stockQuantity,
        int? categoryId)
    {
        Name = name;
        Description = description;
        Sku = sku;
        Price = price;
        StockQuantity = stockQuantity;
        CategoryId = categoryId;
    }

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public string? Sku { get; private set; }

    public decimal Price { get; private set; }

    public int StockQuantity { get; private set; }

    public int? CategoryId { get; private set; }

    public Category? Category { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    public static Result<Product> Create(
        string name,
        string? description,
        string? sku,
        decimal price,
        int stockQuantity,
        int? categoryId = null)
    {
        Result<(string Name, string? Description, string? Sku)> validation =
            ValidateAndNormalize(name, description, sku, price, stockQuantity);

        if (validation.IsFailure)
        {
            return validation.Error;
        }

        return new Product(
            validation.Value.Name,
            validation.Value.Description,
            validation.Value.Sku,
            price,
            stockQuantity,
            categoryId);
    }

    public Result Update(
        string name,
        string? description,
        string? sku,
        decimal price,
        int stockQuantity,
        int? categoryId = null)
    {
        Result<(string Name, string? Description, string? Sku)> validation =
            ValidateAndNormalize(name, description, sku, price, stockQuantity);

        if (validation.IsFailure)
        {
            return validation.Error;
        }

        Name = validation.Value.Name;
        Description = validation.Value.Description;
        Sku = validation.Value.Sku;
        Price = price;
        StockQuantity = stockQuantity;
        CategoryId = categoryId;

        return Result.Success();
    }

    public Result AddStock(int quantity)
    {
        if (quantity <= 0)
        {
            return ProductErrors.InvalidStockQuantity;
        }

        if (StockQuantity > int.MaxValue - quantity)
        {
            return ProductErrors.StockOverflow;
        }

        StockQuantity += quantity;
        return Result.Success();
    }

    public Result DecrementStock(int quantity)
    {
        if (quantity <= 0)
        {
            return ProductErrors.InvalidStockQuantity;
        }

        if (quantity > StockQuantity)
        {
            return ProductErrors.InsufficientStock(Id, StockQuantity, quantity);
        }

        StockQuantity -= quantity;
        return Result.Success();
    }

    private static Result<(string Name, string? Description, string? Sku)> ValidateAndNormalize(
        string name,
        string? description,
        string? sku,
        decimal price,
        int stockQuantity)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return ProductErrors.NameRequired;
        }

        string trimmedName = name.Trim();
        if (trimmedName.Length > MaxNameLength)
        {
            return ProductErrors.NameTooLong;
        }

        string? normalizedDescription = NormalizeOptional(description);
        if (normalizedDescription is { Length: > MaxDescriptionLength })
        {
            return ProductErrors.DescriptionTooLong;
        }

        string? normalizedSku = NormalizeOptional(sku);
        if (normalizedSku is { Length: > MaxSkuLength })
        {
            return ProductErrors.SkuTooLong;
        }

        if (price < 0m)
        {
            return ProductErrors.NegativePrice;
        }

        if (stockQuantity < 0)
        {
            return ProductErrors.NegativeStock;
        }

        return (trimmedName, normalizedDescription, normalizedSku);
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
