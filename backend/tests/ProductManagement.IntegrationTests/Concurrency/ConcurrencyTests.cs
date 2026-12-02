using System.Net;
using System.Net.Http.Json;
using ProductManagement.Api.Features.Products;
using ProductManagement.Api.Features.Products.Contracts;
using ProductManagement.Api.Features.Products.CreateProduct;
using ProductManagement.Domain.Entities.Products;
using ProductManagement.IntegrationTests.Infrastructure;
using Xunit;

namespace ProductManagement.IntegrationTests.Concurrency;

[Collection(IntegrationTestCollection.Name)]
public sealed class ConcurrencyTests(IntegrationTestWebAppFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task CreateProduct_UnderConcurrentLoad_ShouldGenerateUniqueSixDigitIds()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        const int parallelRequests = 50;
        string batchId = Guid.NewGuid().ToString("N")[..8];

        Task<HttpResponseMessage>[] tasks = Enumerable.Range(0, parallelRequests)
            .Select(index => _client.PostAsJsonAsync(
                ProductRoutes.BaseRoute,
                new CreateProductRequest(
                    $"Concurrent Product {batchId}-{index}",
                    null,
                    $"CONC-{batchId}-{index}",
                    99.99m,
                    10),
                ct))
            .ToArray();

        HttpResponseMessage[] responses = await Task.WhenAll(tasks);

        List<int> generatedIds = [];
        foreach (HttpResponseMessage response in responses)
        {
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            ProductResponse? product = await response.Content.ReadFromJsonAsync<ProductResponse>(ct);
            Assert.NotNull(product);
            Assert.InRange(product.Id, Product.MinId, Product.MaxId);
            generatedIds.Add(product.Id);
        }

        Assert.Equal(parallelRequests, generatedIds.Distinct().Count());
    }

    [Fact]
    public async Task DecrementStock_UnderConcurrentLoad_ShouldNeverGoNegativeOrLoseUpdates()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        const int initialStock = 10;
        const int parallelDecrements = 20;

        HttpResponseMessage createResponse = await _client.PostAsJsonAsync(
            ProductRoutes.BaseRoute,
            new CreateProductRequest(
                $"Race Stock {Guid.NewGuid().ToString("N")[..8]}",
                null,
                null,
                25m,
                initialStock),
            ct);

        ProductResponse created = (await createResponse.Content.ReadFromJsonAsync<ProductResponse>(ct))!;

        Task<HttpResponseMessage>[] tasks = Enumerable.Range(0, parallelDecrements)
            .Select(_ => _client.PostAsync(
                $"{ProductRoutes.BaseRoute}/{created.Id}/decrement-stock/1",
                null,
                ct))
            .ToArray();

        HttpResponseMessage[] responses = await Task.WhenAll(tasks);

        int succeeded = responses.Count(r => r.StatusCode == HttpStatusCode.OK);
        int conflicted = responses.Count(r => r.StatusCode == HttpStatusCode.Conflict);

        Assert.Equal(initialStock, succeeded);
        Assert.Equal(parallelDecrements - initialStock, conflicted);

        ProductResponse finalState =
            (await _client.GetFromJsonAsync<ProductResponse>($"{ProductRoutes.BaseRoute}/{created.Id}", ct))!;
        Assert.Equal(0, finalState.StockQuantity);
    }

    [Fact]
    public async Task AddStock_UnderConcurrentLoad_ShouldNotLoseUpdates()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        const int parallelAdditions = 20;
        const int incrementPerRequest = 3;

        HttpResponseMessage createResponse = await _client.PostAsJsonAsync(
            ProductRoutes.BaseRoute,
            new CreateProductRequest(
                $"Add Stock {Guid.NewGuid().ToString("N")[..8]}",
                null,
                null,
                15m,
                0),
            ct);

        ProductResponse created = (await createResponse.Content.ReadFromJsonAsync<ProductResponse>(ct))!;

        Task<HttpResponseMessage>[] tasks = Enumerable.Range(0, parallelAdditions)
            .Select(_ => _client.PostAsync(
                $"{ProductRoutes.BaseRoute}/{created.Id}/add-to-stock/{incrementPerRequest}",
                null,
                ct))
            .ToArray();

        HttpResponseMessage[] responses = await Task.WhenAll(tasks);

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));

        ProductResponse finalState =
            (await _client.GetFromJsonAsync<ProductResponse>($"{ProductRoutes.BaseRoute}/{created.Id}", ct))!;
        Assert.Equal(parallelAdditions * incrementPerRequest, finalState.StockQuantity);
    }
}
