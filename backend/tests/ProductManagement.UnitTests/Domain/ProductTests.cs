using ProductManagement.Domain.Entities.Products;
using ProductManagement.Domain.Primitives;
using Xunit;

namespace ProductManagement.UnitTests.Domain;

public sealed class ProductTests
{
    [Fact]
    public void Create_WithValidInputs_ShouldSucceedAndTrimFields()
    {
        Result<Product> result = Product.Create(
            "  Digital Microscope  ",
            "  High-resolution optical unit  ",
            "  DM-100  ",
            1299.99m,
            15,
            1);

        Assert.True(result.IsSuccess);
        Product product = result.Value;
        Assert.Equal("Digital Microscope", product.Name);
        Assert.Equal("High-resolution optical unit", product.Description);
        Assert.Equal("DM-100", product.Sku);
        Assert.Equal(1299.99m, product.Price);
        Assert.Equal(15, product.StockQuantity);
        Assert.Equal(1, product.CategoryId);
    }

    [Fact]
    public void Create_WithWhitespaceOptionalFields_ShouldNormalizeToNull()
    {
        Result<Product> result = Product.Create("Calibration Kit", "   ", "   ", 49.50m, 0);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Value.Description);
        Assert.Null(result.Value.Sku);
        Assert.Null(result.Value.CategoryId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyName_ShouldFail(string name)
    {
        Result<Product> result = Product.Create(name, null, null, 10m, 5);

        Assert.True(result.IsFailure);
        Assert.Equal(ProductErrors.NameRequired, result.Error);
    }

    [Fact]
    public void Create_WithNameTooLong_ShouldFail()
    {
        string longName = new('X', Product.MaxNameLength + 1);

        Result<Product> result = Product.Create(longName, null, null, 10m, 5);

        Assert.True(result.IsFailure);
        Assert.Equal(ProductErrors.NameTooLong, result.Error);
    }

    [Fact]
    public void Create_WithDescriptionTooLong_ShouldFail()
    {
        string longDescription = new('D', Product.MaxDescriptionLength + 1);

        Result<Product> result = Product.Create("Valid Name", longDescription, null, 10m, 5);

        Assert.True(result.IsFailure);
        Assert.Equal(ProductErrors.DescriptionTooLong, result.Error);
    }

    [Fact]
    public void Create_WithSkuTooLong_ShouldFail()
    {
        string longSku = new('S', Product.MaxSkuLength + 1);

        Result<Product> result = Product.Create("Valid Name", null, longSku, 10m, 5);

        Assert.True(result.IsFailure);
        Assert.Equal(ProductErrors.SkuTooLong, result.Error);
    }

    [Fact]
    public void Create_WithNegativePrice_ShouldFail()
    {
        Result<Product> result = Product.Create("Valid Name", null, null, -0.01m, 5);

        Assert.True(result.IsFailure);
        Assert.Equal(ProductErrors.NegativePrice, result.Error);
    }

    [Fact]
    public void Create_WithNegativeStock_ShouldFail()
    {
        Result<Product> result = Product.Create("Valid Name", null, null, 10m, -1);

        Assert.True(result.IsFailure);
        Assert.Equal(ProductErrors.NegativeStock, result.Error);
    }

    [Fact]
    public void Update_WithValidInputs_ShouldUpdateProperties()
    {
        Product product = Product.Create("Old Name", "Old desc", "SKU-1", 10m, 5, 1).Value;

        Result result = product.Update("  New Name ", null, " SKU-2 ", 25m, 12, 2);

        Assert.True(result.IsSuccess);
        Assert.Equal("New Name", product.Name);
        Assert.Null(product.Description);
        Assert.Equal("SKU-2", product.Sku);
        Assert.Equal(25m, product.Price);
        Assert.Equal(12, product.StockQuantity);
        Assert.Equal(2, product.CategoryId);
    }

    [Fact]
    public void Update_WithInvalidInputs_ShouldFailWithoutMutatingProduct()
    {
        Product product = Product.Create("Original", "Desc", "SKU-1", 10m, 5, 1).Value;

        Result result = product.Update("Original", null, null, -5m, 5, 1);

        Assert.True(result.IsFailure);
        Assert.Equal(ProductErrors.NegativePrice, result.Error);
        Assert.Equal("Desc", product.Description);
        Assert.Equal(10m, product.Price);
    }

    [Fact]
    public void AddStock_WithPositiveQuantity_ShouldIncreaseStock()
    {
        Product product = Product.Create("Lens", null, null, 100m, 10).Value;

        Result result = product.AddStock(5);

        Assert.True(result.IsSuccess);
        Assert.Equal(15, product.StockQuantity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void AddStock_WithNonPositiveQuantity_ShouldFail(int quantity)
    {
        Product product = Product.Create("Lens", null, null, 100m, 10).Value;

        Result result = product.AddStock(quantity);

        Assert.True(result.IsFailure);
        Assert.Equal(ProductErrors.InvalidStockQuantity, result.Error);
        Assert.Equal(10, product.StockQuantity);
    }

    [Fact]
    public void AddStock_WhenOverflowOccurs_ShouldReturnStockOverflowError()
    {
        Product product = Product.Create("Lens", null, null, 100m, int.MaxValue - 2).Value;

        Result result = product.AddStock(5);

        Assert.True(result.IsFailure);
        Assert.Equal(ProductErrors.StockOverflow, result.Error);
    }

    [Theory]
    [InlineData(4, 6)]
    [InlineData(10, 0)]
    public void DecrementStock_WithValidQuantity_ShouldDecreaseStock(int decrementBy, int expectedRemaining)
    {
        Product product = Product.Create("Lens", null, null, 100m, 10).Value;

        Result result = product.DecrementStock(decrementBy);

        Assert.True(result.IsSuccess);
        Assert.Equal(expectedRemaining, product.StockQuantity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void DecrementStock_WithNonPositiveQuantity_ShouldFail(int quantity)
    {
        Product product = Product.Create("Lens", null, null, 100m, 10).Value;

        Result result = product.DecrementStock(quantity);

        Assert.True(result.IsFailure);
        Assert.Equal(ProductErrors.InvalidStockQuantity, result.Error);
        Assert.Equal(10, product.StockQuantity);
    }

    [Fact]
    public void DecrementStock_WhenInsufficientStock_ShouldFailWithConflictError()
    {
        Product product = Product.Create("Lens", null, null, 100m, 3).Value;

        Result result = product.DecrementStock(4);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        Assert.Equal("Products.InsufficientStock", result.Error.Code);
        Assert.Equal(3, product.StockQuantity);
    }
}
