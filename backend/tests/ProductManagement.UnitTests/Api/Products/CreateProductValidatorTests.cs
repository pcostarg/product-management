using FluentValidation.Results;
using ProductManagement.Api.Features.Products.CreateProduct;
using ProductManagement.Domain.Entities.Products;
using Xunit;

namespace ProductManagement.UnitTests.Api.Products;

public sealed class CreateProductValidatorTests
{
    private readonly CreateProductValidator _validator = new();

    [Fact]
    public void Validate_WithMinimalValidRequest_ShouldSucceed()
    {
        CreateProductRequest request = new("Wireless Mouse", null, null, 49.99m, 10);

        ValidationResult result = _validator.Validate(request);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_WithFullValidRequest_ShouldSucceed()
    {
        CreateProductRequest request = new(
            "4K Monitor",
            "27-inch IPS panel",
            "MON-4K-01",
            399.99m,
            5,
            1);

        ValidationResult result = _validator.Validate(request);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WithEmptyName_ShouldFail(string name)
    {
        CreateProductRequest request = new(name, null, null, 10m, 1);

        ValidationResult result = _validator.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateProductRequest.Name));
    }

    [Fact]
    public void Validate_WithMaxLengthViolations_ShouldFail()
    {
        CreateProductRequest request = new(
            new string('N', Product.MaxNameLength + 1),
            new string('D', Product.MaxDescriptionLength + 1),
            new string('S', Product.MaxSkuLength + 1),
            10m,
            1);

        ValidationResult result = _validator.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateProductRequest.Name));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateProductRequest.Description));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateProductRequest.Sku));
    }

    [Fact]
    public void Validate_WithNegativePrice_ShouldFail()
    {
        CreateProductRequest request = new("Valid Product", null, null, -1m, 5);

        ValidationResult result = _validator.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateProductRequest.Price));
    }

    [Fact]
    public void Validate_WithNegativeStockQuantity_ShouldFail()
    {
        CreateProductRequest request = new("Valid Product", null, null, 10m, -1);

        ValidationResult result = _validator.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateProductRequest.StockQuantity));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Validate_WithNonPositiveCategoryId_ShouldFail(int categoryId)
    {
        CreateProductRequest request = new("Valid Product", null, null, 10m, 5, categoryId);

        ValidationResult result = _validator.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateProductRequest.CategoryId));
    }
}
