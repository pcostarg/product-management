using System.Net;
using System.Net.Http.Json;
using ProductManagement.Api.Abstractions;
using ProductManagement.Api.Features.Products;
using ProductManagement.Api.Features.Products.Contracts;
using ProductManagement.Api.Features.Products.CreateProduct;
using ProductManagement.Domain.Entities.Products;
using Reqnroll;
using Xunit;

namespace ProductManagement.IntegrationTests.Bdd.Steps;

[Binding]
public sealed class ProductManagementSteps(HttpClient client)
{
    private readonly string _scenarioSuffix = Guid.NewGuid().ToString("N")[..6];
    private HttpResponseMessage? _lastResponse;
    private ProductResponse? _currentProduct;
    private PagedResponse<ProductResponse>? _lastPagedResult;

    [Given(@"an existing product named ""(.*)"" with price (.*) and stock (\d+)")]
    public async Task GivenAnExistingProduct(string name, decimal price, int stock)
    {
        await CreateProductAsync(name, price, stock);
        Assert.Equal(HttpStatusCode.Created, _lastResponse!.StatusCode);
        Assert.NotNull(_currentProduct);
    }

    [When(@"I create a product named ""(.*)"" with price (.*) and stock (\d+)")]
    public async Task WhenICreateAProduct(string name, decimal price, int stock)
    {
        await CreateProductAsync(name, price, stock);
    }

    [When(@"I add (\d+) units to the product stock")]
    public async Task WhenIAddUnitsToTheProductStock(int quantity)
    {
        Assert.NotNull(_currentProduct);
        _lastResponse = await client.PostAsync(
            $"{ProductRoutes.BaseRoute}/{_currentProduct.Id}/add-to-stock/{quantity}",
            null);

        if (_lastResponse.IsSuccessStatusCode)
        {
            _currentProduct = await _lastResponse.Content.ReadFromJsonAsync<ProductResponse>();
        }
    }

    [When(@"I decrement (\d+) units from the product stock")]
    public async Task WhenIDecrementUnitsFromTheProductStock(int quantity)
    {
        Assert.NotNull(_currentProduct);
        _lastResponse = await client.PostAsync(
            $"{ProductRoutes.BaseRoute}/{_currentProduct.Id}/decrement-stock/{quantity}",
            null);

        if (_lastResponse.IsSuccessStatusCode)
        {
            _currentProduct = await _lastResponse.Content.ReadFromJsonAsync<ProductResponse>();
        }
    }

    [When(@"I search for products matching ""(.*)""")]
    public async Task WhenISearchForProductsMatching(string partialName)
    {
        _lastResponse = await client.GetAsync(
            $"{ProductRoutes.SearchRoute}?name={Uri.EscapeDataString(partialName)}&page=1&pageSize=100");

        if (_lastResponse.IsSuccessStatusCode)
        {
            _lastPagedResult = await _lastResponse.Content.ReadFromJsonAsync<PagedResponse<ProductResponse>>();
        }
    }

    [When(@"I query products with stock between (\d+) and (\d+)")]
    public async Task WhenIQueryProductsWithStockBetween(int min, int max)
    {
        _lastResponse = await client.GetAsync(
            $"{ProductRoutes.StockLevelRoute}?min={min}&max={max}&page=1&pageSize=100");

        if (_lastResponse.IsSuccessStatusCode)
        {
            _lastPagedResult = await _lastResponse.Content.ReadFromJsonAsync<PagedResponse<ProductResponse>>();
        }
    }

    [Then(@"the response status code should be (\d+)")]
    public void ThenTheResponseStatusCodeShouldBe(int expectedStatusCode)
    {
        Assert.NotNull(_lastResponse);
        Assert.Equal((HttpStatusCode)expectedStatusCode, _lastResponse.StatusCode);
    }

    [Then(@"the created product should have a 6-digit identifier")]
    public void ThenTheCreatedProductShouldHaveASixDigitIdentifier()
    {
        Assert.NotNull(_currentProduct);
        Assert.InRange(_currentProduct.Id, Product.MinId, Product.MaxId);
    }

    [Then(@"the product stock quantity should be (\d+)")]
    public void ThenTheProductStockQuantityShouldBe(int expectedStock)
    {
        Assert.NotNull(_currentProduct);
        Assert.Equal(expectedStock, _currentProduct.StockQuantity);
    }

    [Then(@"querying the product should still report stock quantity (\d+)")]
    public async Task ThenQueryingTheProductShouldStillReportStockQuantity(int expectedStock)
    {
        Assert.NotNull(_currentProduct);
        ProductResponse? latest = await client.GetFromJsonAsync<ProductResponse>(
            $"{ProductRoutes.BaseRoute}/{_currentProduct.Id}");

        Assert.NotNull(latest);
        Assert.Equal(expectedStock, latest.StockQuantity);
    }

    [Then(@"the search results should include the created product with stock (\d+)")]
    public void ThenTheSearchResultsShouldIncludeTheCreatedProductWithStock(int expectedStock)
    {
        Assert.NotNull(_currentProduct);
        Assert.NotNull(_lastPagedResult);
        Assert.Contains(
            _lastPagedResult.Items,
            item => item.Id == _currentProduct.Id && item.StockQuantity == expectedStock);
    }

    private async Task CreateProductAsync(string name, decimal price, int stock)
    {
        CreateProductRequest request = new(
            $"{name} {_scenarioSuffix}",
            null,
            null,
            price,
            stock);

        _lastResponse = await client.PostAsJsonAsync(ProductRoutes.BaseRoute, request);

        if (_lastResponse.IsSuccessStatusCode)
        {
            _currentProduct = await _lastResponse.Content.ReadFromJsonAsync<ProductResponse>();
        }
    }
}
