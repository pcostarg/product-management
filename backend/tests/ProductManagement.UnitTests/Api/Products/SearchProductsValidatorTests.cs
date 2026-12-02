using FluentValidation.Results;
using ProductManagement.Api.Features.Products.SearchProducts;
using ProductManagement.Domain.Entities.Products;
using Xunit;

namespace ProductManagement.UnitTests.Api.Products;

public sealed class SearchProductsValidatorTests
{
    private readonly SearchProductsValidator _validator = new();

    [Fact]
    public void Validate_WithValidQuery_ShouldSucceed()
    {
        ValidationResult result = _validator.Validate(new SearchProductsQuery("Monitor"));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WithEmptyName_ShouldFail(string name)
    {
        ValidationResult result = _validator.Validate(new SearchProductsQuery(name));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(SearchProductsQuery.Name));
    }

    [Fact]
    public void Validate_WithNameExceedingMaxLength_ShouldFail()
    {
        string longQuery = new('Q', Product.MaxNameLength + 1);

        ValidationResult result = _validator.Validate(new SearchProductsQuery(longQuery));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(SearchProductsQuery.Name));
    }

    [Fact]
    public void Validate_WithInvalidPage_ShouldFail()
    {
        ValidationResult result = _validator.Validate(new SearchProductsQuery("Monitor", Page: 0));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(SearchProductsQuery.Page));
    }
}
