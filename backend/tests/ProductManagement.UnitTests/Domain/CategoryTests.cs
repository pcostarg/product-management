using ProductManagement.Domain.Entities.Categories;
using ProductManagement.Domain.Primitives;
using Xunit;

namespace ProductManagement.UnitTests.Domain;

public sealed class CategoryTests
{
    [Fact]
    public void Create_WithValidData_ShouldSucceedAndTrimFields()
    {
        Result<Category> result = Category.Create("  Optics  ", "  Precision lenses  ");

        Assert.True(result.IsSuccess);
        Assert.Equal("Optics", result.Value.Name);
        Assert.Equal("Precision lenses", result.Value.Description);
    }

    [Fact]
    public void Create_WithWhitespaceDescription_ShouldNormalizeDescriptionToNull()
    {
        Result<Category> result = Category.Create("Instruments", "   ");

        Assert.True(result.IsSuccess);
        Assert.Null(result.Value.Description);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyName_ShouldReturnNameRequiredError(string name)
    {
        Result<Category> result = Category.Create(name);

        Assert.True(result.IsFailure);
        Assert.Equal(CategoryErrors.NameRequired, result.Error);
    }

    [Fact]
    public void Create_WithNameExceedingMaxLength_ShouldReturnNameTooLongError()
    {
        string longName = new('A', Category.MaxNameLength + 1);

        Result<Category> result = Category.Create(longName);

        Assert.True(result.IsFailure);
        Assert.Equal(CategoryErrors.NameTooLong, result.Error);
    }

    [Fact]
    public void Create_WithDescriptionExceedingMaxLength_ShouldReturnDescriptionTooLongError()
    {
        string longDescription = new('D', Category.MaxDescriptionLength + 1);

        Result<Category> result = Category.Create("Optics", longDescription);

        Assert.True(result.IsFailure);
        Assert.Equal(CategoryErrors.DescriptionTooLong, result.Error);
    }
}
