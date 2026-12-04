using Microsoft.EntityFrameworkCore;
using ProductManagement.Infrastructure.Persistence;
using Xunit;

namespace ProductManagement.UnitTests.Infrastructure;

public sealed class DbUpdateExceptionExtensionsTests
{
    [Theory]
    [InlineData(DbUpdateExceptionExtensions.SqlErrorUniqueIndexViolation)]
    [InlineData(DbUpdateExceptionExtensions.SqlErrorUniqueConstraintViolation)]
    public void MatchesUniqueConstraint_WithMatchingSkuIndex_ShouldReturnTrue(int errorNumber)
    {
        string message =
            "Cannot insert duplicate key row in object 'dbo.Products' with unique index 'IX_Products_Sku'.";

        bool matched = DbUpdateExceptionExtensions.MatchesUniqueConstraint(
            errorNumber,
            message,
            DatabaseConstraints.ProductSkuIndexName);

        Assert.True(matched);
    }

    [Fact]
    public void MatchesUniqueConstraint_WithDifferentIndexName_ShouldReturnFalse()
    {
        string message =
            "Cannot insert duplicate key row in object 'dbo.Categories' with unique index 'IX_Categories_Name'.";

        bool matched = DbUpdateExceptionExtensions.MatchesUniqueConstraint(
            DbUpdateExceptionExtensions.SqlErrorUniqueIndexViolation,
            message,
            DatabaseConstraints.ProductSkuIndexName);

        Assert.False(matched);
    }

    [Fact]
    public void MatchesForeignKey_WithCategoryForeignKey_ShouldReturnTrue()
    {
        string message =
            "The INSERT statement conflicted with the FOREIGN KEY constraint \"FK_Products_Categories_CategoryId\".";

        bool matched = DbUpdateExceptionExtensions.MatchesForeignKey(
            DbUpdateExceptionExtensions.SqlErrorConstraintViolation,
            message,
            DatabaseConstraints.ProductCategoryForeignKeyName);

        Assert.True(matched);
    }

    [Fact]
    public void MatchesForeignKey_WithCheckConstraintError547_ShouldReturnFalse()
    {
        string message =
            "The INSERT statement conflicted with the CHECK constraint \"CK_Products_Price_NonNegative\".";

        bool matched = DbUpdateExceptionExtensions.MatchesForeignKey(
            DbUpdateExceptionExtensions.SqlErrorConstraintViolation,
            message,
            DatabaseConstraints.ProductCategoryForeignKeyName);

        Assert.False(matched);
    }

    [Fact]
    public void MatchesSequenceExhausted_WithProductIdSequence_ShouldReturnTrue()
    {
        string message =
            "The sequence object 'ProductIdSequence' has reached its minimum or maximum value.";

        bool matched = DbUpdateExceptionExtensions.MatchesSequenceExhausted(
            DbUpdateExceptionExtensions.SqlErrorSequenceExhausted,
            message,
            DatabaseConstraints.ProductIdSequenceName);

        Assert.True(matched);
    }

    [Fact]
    public void ExtensionMethods_WithNonSqlInnerException_ShouldReturnFalse()
    {
        DbUpdateException exception = new("Update failed.", new InvalidOperationException("Boom"));

        Assert.False(exception.IsUniqueConstraintViolation(DatabaseConstraints.ProductSkuIndexName));
        Assert.False(exception.IsForeignKeyViolation(DatabaseConstraints.ProductCategoryForeignKeyName));
        Assert.False(exception.IsSequenceExhausted(DatabaseConstraints.ProductIdSequenceName));
    }
}
