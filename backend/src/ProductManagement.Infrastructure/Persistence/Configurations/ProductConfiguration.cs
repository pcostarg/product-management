using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProductManagement.Domain.Entities.Products;

namespace ProductManagement.Infrastructure.Persistence.Configurations;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    private const string TableName = "Products";
    private const string CkIdSixDigits = "CK_Products_Id_SixDigits";
    private const string CkPriceNonNegative = "CK_Products_Price_NonNegative";
    private const string CkStockQuantityNonNegative = "CK_Products_StockQuantity_NonNegative";

    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable(TableName, tableBuilder =>
        {
            tableBuilder.HasCheckConstraint(
                CkIdSixDigits,
                $"[{nameof(Product.Id)}] >= {Product.MinId} AND [{nameof(Product.Id)}] <= {Product.MaxId}");

            tableBuilder.HasCheckConstraint(
                CkPriceNonNegative,
                $"[{nameof(Product.Price)}] >= 0");

            tableBuilder.HasCheckConstraint(
                CkStockQuantityNonNegative,
                $"[{nameof(Product.StockQuantity)}] >= 0");
        });

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id)
            .ValueGeneratedOnAdd()
            .HasDefaultValueSql($"NEXT VALUE FOR {AppDbContext.DefaultSchema}.{AppDbContext.ProductIdSequenceName}");

        builder.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(Product.MaxNameLength);

        builder.HasIndex(p => p.Name);

        builder.Property(p => p.Description)
            .HasMaxLength(Product.MaxDescriptionLength);

        builder.Property(p => p.Sku)
            .HasMaxLength(Product.MaxSkuLength);

        builder.HasIndex(p => p.Sku)
            .IsUnique()
            .HasFilter($"[{nameof(Product.Sku)}] IS NOT NULL");

        builder.Property(p => p.Price)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(p => p.StockQuantity)
            .IsRequired();

        builder.HasIndex(p => p.StockQuantity);

        builder.Property(p => p.RowVersion)
            .IsRowVersion();

        builder.HasOne(p => p.Category)
            .WithMany()
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Property(p => p.CreatedAtUtc)
            .IsRequired();
    }
}
