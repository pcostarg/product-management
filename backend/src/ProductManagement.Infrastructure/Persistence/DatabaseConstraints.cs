namespace ProductManagement.Infrastructure.Persistence;

public static class DatabaseConstraints
{
    public const string ProductIdSequenceName = "ProductIdSequence";
    public const string ProductSkuIndexName = "IX_Products_Sku";
    public const string ProductCategoryForeignKeyName = "FK_Products_Categories_CategoryId";
}
