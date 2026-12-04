using ProductManagement.Domain.Primitives;

namespace ProductManagement.Domain.Entities.Products;

public static class ProductErrors
{
    public static Error NotFound(int id) =>
        Error.NotFound("Products.NotFound", $"Product with ID '{id}' was not found.");

    public static readonly Error NameRequired =
        Error.Validation("Products.NameRequired", "Product name is required.");

    public static readonly Error NameTooLong =
        Error.Validation(
            "Products.NameTooLong",
            $"Product name must not exceed {Product.MaxNameLength} characters.");

    public static readonly Error DescriptionTooLong =
        Error.Validation(
            "Products.DescriptionTooLong",
            $"Product description must not exceed {Product.MaxDescriptionLength} characters.");

    public static readonly Error SkuTooLong =
        Error.Validation(
            "Products.SkuTooLong",
            $"Product SKU must not exceed {Product.MaxSkuLength} characters.");

    public static Error DuplicateSku(string sku) =>
        Error.Conflict("Products.DuplicateSku", $"A product with SKU '{sku}' already exists.");

    public static readonly Error NegativePrice =
        Error.Validation("Products.NegativePrice", "Product price must be greater than or equal to zero.");

    public static readonly Error NegativeStock =
        Error.Validation("Products.NegativeStock", "Stock quantity must be greater than or equal to zero.");

    public static readonly Error InvalidStockQuantity =
        Error.Validation("Products.InvalidStockQuantity", "Stock adjustment quantity must be greater than zero.");

    public static Error InsufficientStock(int id, int available, int requested) =>
        Error.Conflict(
            "Products.InsufficientStock",
            $"Product '{id}' has only {available} unit(s) in stock, cannot decrement by {requested}.");

    public static readonly Error StockOverflow =
        Error.Validation("Products.StockOverflow", "Resulting stock quantity exceeds the maximum supported value.");

    public static readonly Error InvalidStockRange =
        Error.Validation("Products.InvalidStockRange", "Minimum stock must be non-negative and less than or equal to maximum stock.");

    public static readonly Error InvalidRowVersion =
        Error.Validation(
            "Products.InvalidRowVersion",
            "RowVersion must be a valid 8-byte Base64-encoded concurrency token.");

    public static Error ConcurrencyConflict(int id) =>
        Error.Conflict(
            "Products.ConcurrencyConflict",
            $"Product '{id}' was modified by another request. Please refresh and try again.");

    public static Error CategoryNotFound(int categoryId) =>
        Error.NotFound("Products.CategoryNotFound", $"Category with ID '{categoryId}' was not found.");

    public static readonly Error IdRangeExhausted =
        Error.Conflict("Products.IdRangeExhausted", "No available 6-digit product identifiers remain.");
}
