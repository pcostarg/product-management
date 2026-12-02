using FluentValidation.Results;
using ProductManagement.Api.Abstractions;
using ProductManagement.Api.Features.Products.GetByStockLevel;
using Xunit;

namespace ProductManagement.UnitTests.Api.Products;

public sealed class GetByStockLevelValidatorTests
{
    private readonly GetByStockLevelValidator _validator = new();

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0, 50)]
    [InlineData(10, 100)]
    public void Validate_WithValidRange_ShouldSucceed(int min, int max)
    {
        ValidationResult result = _validator.Validate(new GetByStockLevelQuery(min, max));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(null, 10)]
    [InlineData(0, null)]
    [InlineData(-1, 10)]
    [InlineData(10, 5)]
    public void Validate_WithInvalidRange_ShouldFail(int? min, int? max)
    {
        ValidationResult result = _validator.Validate(new GetByStockLevelQuery(min, max));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_WithPageSizeAboveMax_ShouldFail()
    {
        ValidationResult result = _validator.Validate(
            new GetByStockLevelQuery(0, 10, Page: 1, PageSize: PaginationDefaults.MaxPageSize + 1));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(GetByStockLevelQuery.PageSize));
    }
}
