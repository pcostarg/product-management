namespace ProductManagement.Api.Features.Products;

internal static class ProductRoutes
{
    public const string BaseRoute = "/api/products";
    public const string ByIdRoute = BaseRoute + "/{id:int}";
    public const string AddStockRoute = ByIdRoute + "/add-to-stock/{quantity:int}";
    public const string DecrementStockRoute = ByIdRoute + "/decrement-stock/{quantity:int}";
    public const string SearchRoute = BaseRoute + "/search";
    public const string StockLevelRoute = BaseRoute + "/stock-level";
    public const string Tag = "Products";
    public const string GetByIdName = "GetProductById";
}
