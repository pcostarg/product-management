namespace ProductManagement.Api.Features.Products;

internal static class ProductRoutes
{
    public const string BaseRoute = "/api/products";
    public const string ByIdRoute = BaseRoute + "/{id:int}";
    public const string Tag = "Products";
    public const string GetByIdName = "GetProductById";
}
