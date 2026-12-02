using FluentValidation.Results;
using ProductManagement.Api.Features.Products.AddStock;
using ProductManagement.Api.Features.Products.DecrementStock;
using Xunit;

namespace ProductManagement.UnitTests.Api.Products;

public sealed class StockAdjustmentValidatorTests
{
    private readonly AddStockValidator _addValidator = new();
    private readonly DecrementStockValidator _decrementValidator = new();

    [Fact]
    public void AddStockValidator_WithPositiveValues_ShouldSucceed()
    {
        ValidationResult result = _addValidator.Validate(new AddStockCommand(100_000, 5));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(0, 5)]
    [InlineData(-1, 5)]
    [InlineData(100_000, 0)]
    [InlineData(100_000, -3)]
    public void AddStockValidator_WithNonPositiveValues_ShouldFail(int id, int quantity)
    {
        ValidationResult result = _addValidator.Validate(new AddStockCommand(id, quantity));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void DecrementStockValidator_WithPositiveValues_ShouldSucceed()
    {
        ValidationResult result = _decrementValidator.Validate(new DecrementStockCommand(100_000, 3));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(0, 5)]
    [InlineData(-1, 5)]
    [InlineData(100_000, 0)]
    [InlineData(100_000, -3)]
    public void DecrementStockValidator_WithNonPositiveValues_ShouldFail(int id, int quantity)
    {
        ValidationResult result = _decrementValidator.Validate(new DecrementStockCommand(id, quantity));

        Assert.False(result.IsValid);
    }
}
