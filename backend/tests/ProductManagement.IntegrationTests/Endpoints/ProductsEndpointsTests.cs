using System.Net;
using System.Net.Http.Json;
using ProductManagement.Api.Abstractions;
using ProductManagement.Api.Features.Categories.GetCategories;
using ProductManagement.Api.Features.Products;
using ProductManagement.Api.Features.Products.Contracts;
using ProductManagement.Api.Features.Products.CreateProduct;
using ProductManagement.Api.Features.Products.UpdateProduct;
using ProductManagement.Domain.Entities.Products;
using ProductManagement.IntegrationTests.Infrastructure;
using Xunit;

namespace ProductManagement.IntegrationTests.Endpoints;

[Collection(IntegrationTestCollection.Name)]
public sealed class ProductsEndpointsTests(IntegrationTestWebAppFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task HealthEndpoint_ShouldReturnOk()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;

        HttpResponseMessage response = await _client.GetAsync("/health", ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetCategories_ShouldReturnSeededCategories()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;

        HttpResponseMessage response = await _client.GetAsync("/api/categories", ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        IReadOnlyList<CategoryResponse>? categories =
            await response.Content.ReadFromJsonAsync<IReadOnlyList<CategoryResponse>>(ct);

        Assert.NotNull(categories);
        Assert.True(categories.Count >= 4);
    }

    [Fact]
    public async Task GetProducts_ShouldReturnPagedProductsWithSixDigitIdsAndStock()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;

        HttpResponseMessage response = await _client.GetAsync($"{ProductRoutes.BaseRoute}?page=1&pageSize=10", ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        PagedResponse<ProductResponse>? page =
            await response.Content.ReadFromJsonAsync<PagedResponse<ProductResponse>>(ct);

        Assert.NotNull(page);
        Assert.Equal(1, page.Page);
        Assert.Equal(10, page.PageSize);
        Assert.True(page.TotalCount >= 10);
        Assert.Equal(10, page.Items.Count);
        Assert.All(page.Items, item =>
        {
            Assert.InRange(item.Id, Product.MinId, Product.MaxId);
            Assert.True(item.StockQuantity >= 0);
        });
    }

    [Fact]
    public async Task CrudLifecycle_ShouldCreateReadUpdateAndDeleteProduct()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        string uniqueSuffix = Guid.NewGuid().ToString("N")[..8];
        CreateProductRequest createRequest = new(
            $"Optical Bench {uniqueSuffix}",
            "Vibration-isolated optical table",
            $"SKU-{uniqueSuffix}",
            1499.50m,
            12);

        HttpResponseMessage createResponse =
            await _client.PostAsJsonAsync(ProductRoutes.BaseRoute, createRequest, ct);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.NotNull(createResponse.Headers.Location);

        ProductResponse? created = await createResponse.Content.ReadFromJsonAsync<ProductResponse>(ct);
        Assert.NotNull(created);
        Assert.InRange(created.Id, Product.MinId, Product.MaxId);
        Assert.Equal(createRequest.Name, created.Name);
        Assert.Equal(12, created.StockQuantity);

        HttpResponseMessage getResponse =
            await _client.GetAsync($"{ProductRoutes.BaseRoute}/{created.Id}", ct);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        UpdateProductRequest updateRequest = new(
            $"Optical Bench Pro {uniqueSuffix}",
            "Updated description",
            $"SKU-{uniqueSuffix}",
            1699.00m,
            20,
            null,
            created.RowVersion);

        HttpResponseMessage updateResponse =
            await _client.PutAsJsonAsync($"{ProductRoutes.BaseRoute}/{created.Id}", updateRequest, ct);
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        ProductResponse? updated = await updateResponse.Content.ReadFromJsonAsync<ProductResponse>(ct);
        Assert.NotNull(updated);
        Assert.Equal(updateRequest.Name, updated.Name);
        Assert.Equal(1699.00m, updated.Price);
        Assert.Equal(20, updated.StockQuantity);
        Assert.NotEqual(created.RowVersion, updated.RowVersion);

        // Stale RowVersion must trigger 409 Conflict
        HttpResponseMessage staleUpdateResponse =
            await _client.PutAsJsonAsync($"{ProductRoutes.BaseRoute}/{created.Id}", updateRequest, ct);
        Assert.Equal(HttpStatusCode.Conflict, staleUpdateResponse.StatusCode);

        HttpResponseMessage deleteResponse =
            await _client.DeleteAsync($"{ProductRoutes.BaseRoute}/{created.Id}", ct);
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        HttpResponseMessage getAfterDeleteResponse =
            await _client.GetAsync($"{ProductRoutes.BaseRoute}/{created.Id}", ct);
        Assert.Equal(HttpStatusCode.NotFound, getAfterDeleteResponse.StatusCode);

        HttpResponseMessage secondDeleteResponse =
            await _client.DeleteAsync($"{ProductRoutes.BaseRoute}/{created.Id}", ct);
        Assert.Equal(HttpStatusCode.NotFound, secondDeleteResponse.StatusCode);
    }

    [Fact]
    public async Task CreateProduct_WithInvalidInputOrDuplicateSku_ShouldReturnExpectedErrors()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CreateProductRequest invalidRequest = new(string.Empty, null, null, -10m, -1);
        HttpResponseMessage invalidResponse =
            await _client.PostAsJsonAsync(ProductRoutes.BaseRoute, invalidRequest, ct);

        Assert.Equal(HttpStatusCode.BadRequest, invalidResponse.StatusCode);

        string uniqueSku = $"DUP-{Guid.NewGuid().ToString("N")[..8]}";
        CreateProductRequest firstRequest = new("Product One", null, uniqueSku, 25m, 5);
        HttpResponseMessage firstResponse =
            await _client.PostAsJsonAsync(ProductRoutes.BaseRoute, firstRequest, ct);
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);

        CreateProductRequest duplicateRequest = new("Product Two", null, uniqueSku, 30m, 3);
        HttpResponseMessage duplicateResponse =
            await _client.PostAsJsonAsync(ProductRoutes.BaseRoute, duplicateRequest, ct);
        Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);
    }

    [Fact]
    public async Task StockEndpoints_ShouldAddDecrementAndHandleEdgeCases()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        CreateProductRequest createRequest = new(
            $"Stock Item {Guid.NewGuid().ToString("N")[..8]}",
            null,
            null,
            50m,
            5);

        HttpResponseMessage createResponse =
            await _client.PostAsJsonAsync(ProductRoutes.BaseRoute, createRequest, ct);
        ProductResponse created = (await createResponse.Content.ReadFromJsonAsync<ProductResponse>(ct))!;

        HttpResponseMessage addResponse =
            await _client.PostAsync($"{ProductRoutes.BaseRoute}/{created.Id}/add-to-stock/10", null, ct);
        Assert.Equal(HttpStatusCode.OK, addResponse.StatusCode);
        ProductResponse afterAdd = (await addResponse.Content.ReadFromJsonAsync<ProductResponse>(ct))!;
        Assert.Equal(15, afterAdd.StockQuantity);

        HttpResponseMessage decrementResponse =
            await _client.PostAsync($"{ProductRoutes.BaseRoute}/{created.Id}/decrement-stock/4", null, ct);
        Assert.Equal(HttpStatusCode.OK, decrementResponse.StatusCode);
        ProductResponse afterDecrement = (await decrementResponse.Content.ReadFromJsonAsync<ProductResponse>(ct))!;
        Assert.Equal(11, afterDecrement.StockQuantity);

        HttpResponseMessage insufficientResponse =
            await _client.PostAsync($"{ProductRoutes.BaseRoute}/{created.Id}/decrement-stock/50", null, ct);
        Assert.Equal(HttpStatusCode.Conflict, insufficientResponse.StatusCode);

        HttpResponseMessage invalidQtyResponse =
            await _client.PostAsync($"{ProductRoutes.BaseRoute}/{created.Id}/add-to-stock/0", null, ct);
        Assert.Equal(HttpStatusCode.BadRequest, invalidQtyResponse.StatusCode);

        HttpResponseMessage missingProductResponse =
            await _client.PostAsync($"{ProductRoutes.BaseRoute}/999999/decrement-stock/1", null, ct);
        Assert.Equal(HttpStatusCode.NotFound, missingProductResponse.StatusCode);
    }

    [Fact]
    public async Task SearchAndStockLevelEndpoints_ShouldFilterAndValidateCorrectly()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        string token = $"Spectro-{Guid.NewGuid().ToString("N")[..6]}";
        await _client.PostAsJsonAsync(
            ProductRoutes.BaseRoute,
            new CreateProductRequest($"{token} Alpha", null, null, 200m, 7),
            ct);
        await _client.PostAsJsonAsync(
            ProductRoutes.BaseRoute,
            new CreateProductRequest($"{token} Beta", null, null, 300m, 25),
            ct);

        HttpResponseMessage searchResponse =
            await _client.GetAsync($"{ProductRoutes.SearchRoute}?name={Uri.EscapeDataString(token)}", ct);
        Assert.Equal(HttpStatusCode.OK, searchResponse.StatusCode);

        PagedResponse<ProductResponse> searchResults =
            (await searchResponse.Content.ReadFromJsonAsync<PagedResponse<ProductResponse>>(ct))!;
        Assert.Equal(2, searchResults.TotalCount);
        Assert.All(searchResults.Items, item => Assert.True(item.StockQuantity >= 0));

        HttpResponseMessage emptySearchResponse =
            await _client.GetAsync($"{ProductRoutes.SearchRoute}?name=", ct);
        Assert.Equal(HttpStatusCode.BadRequest, emptySearchResponse.StatusCode);

        HttpResponseMessage stockLevelResponse =
            await _client.GetAsync($"{ProductRoutes.StockLevelRoute}?min=5&max=10&page=1&pageSize=20", ct);
        Assert.Equal(HttpStatusCode.OK, stockLevelResponse.StatusCode);

        PagedResponse<ProductResponse> stockResults =
            (await stockLevelResponse.Content.ReadFromJsonAsync<PagedResponse<ProductResponse>>(ct))!;
        Assert.True(stockResults.TotalCount >= 1);
        Assert.All(stockResults.Items, item => Assert.InRange(item.StockQuantity, 5, 10));

        HttpResponseMessage invalidRangeResponse =
            await _client.GetAsync($"{ProductRoutes.StockLevelRoute}?min=20&max=10", ct);
        Assert.Equal(HttpStatusCode.BadRequest, invalidRangeResponse.StatusCode);
    }
}
