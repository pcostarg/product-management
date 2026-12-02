using ProductManagement.Api.Abstractions;
using Xunit;

namespace ProductManagement.UnitTests.Api.Products;

public sealed class PagedResponseTests
{
    [Fact]
    public void TotalPagesAndFlags_WhenMultiplePagesExist_ShouldComputeCorrectly()
    {
        PagedResponse<int> firstPage = new([1, 2, 3], Page: 1, PageSize: 3, TotalCount: 7);
        PagedResponse<int> middlePage = new([4, 5, 6], Page: 2, PageSize: 3, TotalCount: 7);
        PagedResponse<int> lastPage = new([7], Page: 3, PageSize: 3, TotalCount: 7);

        Assert.Equal(3, firstPage.TotalPages);
        Assert.True(firstPage.HasNextPage);
        Assert.False(firstPage.HasPreviousPage);

        Assert.True(middlePage.HasNextPage);
        Assert.True(middlePage.HasPreviousPage);

        Assert.False(lastPage.HasNextPage);
        Assert.True(lastPage.HasPreviousPage);
    }

    [Fact]
    public void TotalPagesAndFlags_WhenTotalCountIsZero_ShouldReturnZeroAndFalse()
    {
        PagedResponse<int> empty = new([], Page: 1, PageSize: 10, TotalCount: 0);

        Assert.Equal(0, empty.TotalPages);
        Assert.False(empty.HasNextPage);
        Assert.False(empty.HasPreviousPage);
    }
}
