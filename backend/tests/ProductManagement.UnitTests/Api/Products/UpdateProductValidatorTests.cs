using FluentValidation.Results;
using ProductManagement.Api.Features.Products.UpdateProduct;
using Xunit;

namespace ProductManagement.UnitTests.Api.Products;

public sealed class UpdateProductValidatorTests
{
    private readonly UpdateProductValidator _validator = new();

    [Fact]
    public void Validate_WithValidRequestAndNoRowVersion_ShouldSucceed()
    {
        UpdateProductRequest request = new("Updated Product", null, null, 19.99m, 20);

        ValidationResult result = _validator.Validate(request);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_WithValidBase64RowVersion_ShouldSucceed()
    {
        string rowVersion = Convert.ToBase64String([0, 0, 0, 0, 0, 0, 7, 209]);
        UpdateProductRequest request = new("Updated Product", "Desc", "SKU-1", 19.99m, 20, 1, rowVersion);

        ValidationResult result = _validator.Validate(request);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_WithInvalidBase64RowVersion_ShouldFail()
    {
        UpdateProductRequest request = new("Updated Product", null, null, 19.99m, 20, null, "not-valid-base64!!!");

        ValidationResult result = _validator.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateProductRequest.RowVersion));
    }

    [Fact]
    public void Validate_WithWrongLengthBase64RowVersion_ShouldFail()
    {
        string fourByteBase64 = Convert.ToBase64String([1, 2, 3, 4]);
        UpdateProductRequest request = new("Updated Product", null, null, 19.99m, 20, null, fourByteBase64);

        ValidationResult result = _validator.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateProductRequest.RowVersion));
    }

    [Fact]
    public void Validate_WithOversizedRowVersion_ShouldFailSafely()
    {
        string oversized = new('A', 20_000);
        UpdateProductRequest request = new("Updated Product", null, null, 19.99m, 20, null, oversized);

        ValidationResult result = _validator.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateProductRequest.RowVersion));
    }

    [Fact]
    public void Validate_WithEmptyNameAndNegativeValues_ShouldFail()
    {
        UpdateProductRequest request = new(string.Empty, null, null, -5m, -2);

        ValidationResult result = _validator.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateProductRequest.Name));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateProductRequest.Price));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateProductRequest.StockQuantity));
    }
}
