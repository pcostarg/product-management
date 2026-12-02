using FluentValidation.Results;
using ProductManagement.Api.Abstractions;
using ProductManagement.Api.Features.Products.GetProducts;
using Xunit;

namespace ProductManagement.UnitTests.Api.Products;

public sealed class GetProductsValidatorTests
{
    private readonly GetProductsValidator _validator = new();

    [Fact]
    public void Validate_WithDefaults_ShouldSucceed()
    {
        GetProductsQuery query = new();

        ValidationResult result = _validator.Validate(query);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_WithNonPositivePage_ShouldFail(int page)
    {
        GetProductsQuery query = new(Page: page);

        ValidationResult result = _validator.Validate(query);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(GetProductsQuery.Page));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(PaginationDefaults.MaxPageSize + 1)]
    public void Validate_WithOutOfRangePageSize_ShouldFail(int pageSize)
    {
        GetProductsQuery query = new(PageSize: pageSize);

        ValidationResult result = _validator.Validate(query);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(GetProductsQuery.PageSize));
    }
}
