using ProductManagement.Domain.Primitives;
using Xunit;

namespace ProductManagement.UnitTests.Domain;

public sealed class ResultTests
{
    [Fact]
    public void Success_ShouldCreateSuccessfulResultWithNoError()
    {
        Result result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal(Error.None, result.Error);
    }

    [Fact]
    public void Failure_ShouldCreateFailedResultWithError()
    {
        Error error = Error.Validation("Test.Invalid", "Invalid input.");

        Result result = Result.Failure(error);

        Assert.False(result.IsSuccess);
        Assert.True(result.IsFailure);
        Assert.Equal(error, result.Error);
    }

    [Fact]
    public void GenericSuccess_ShouldExposeValue()
    {
        Result<int> result = Result.Success(42);

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void GenericFailure_AccessingValue_ShouldThrowInvalidOperationException()
    {
        Error error = Error.NotFound("Test.NotFound", "Missing.");
        Result<string> result = Result.Failure<string>(error);

        Assert.True(result.IsFailure);
        Assert.Throws<InvalidOperationException>(() => _ = result.Value);
    }

    [Fact]
    public void Create_WithNullValue_ShouldReturnNullValueFailure()
    {
        Result<string> result = Result.Create<string>(null);

        Assert.True(result.IsFailure);
        Assert.Equal(Error.NullValue, result.Error);
    }

    [Fact]
    public void Create_WithNonNullValue_ShouldReturnSuccess()
    {
        Result<string> result = Result.Create("hello");

        Assert.True(result.IsSuccess);
        Assert.Equal("hello", result.Value);
    }

    [Fact]
    public void Constructor_WithInvalidErrorState_ShouldThrowArgumentException()
    {
        Error error = Error.Failure("Test.Fail", "Boom");

        Assert.Throws<ArgumentException>(() => new InvalidResultProbe(true, error));
        Assert.Throws<ArgumentException>(() => new InvalidResultProbe(false, Error.None));
    }

    [Fact]
    public void ImplicitConversions_ShouldConvertValuesAndErrors()
    {
        Error error = Error.Conflict("Test.Conflict", "Conflict.");

        Result nonGenericFailure = error;
        Result<int> genericFailure = error;
        Result<string> genericSuccess = "value";
        Result<string> genericNull = (string?)null;

        Assert.True(nonGenericFailure.IsFailure);
        Assert.Equal(error, nonGenericFailure.Error);
        Assert.True(genericFailure.IsFailure);
        Assert.Equal(error, genericFailure.Error);
        Assert.True(genericSuccess.IsSuccess);
        Assert.Equal("value", genericSuccess.Value);
        Assert.True(genericNull.IsFailure);
        Assert.Equal(Error.NullValue, genericNull.Error);
    }

    private sealed class InvalidResultProbe(bool isSuccess, Error error)
        : Result(isSuccess, error);
}
