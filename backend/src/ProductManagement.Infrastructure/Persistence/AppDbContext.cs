using Microsoft.EntityFrameworkCore;
using ProductManagement.Domain.Entities.Categories;
using ProductManagement.Domain.Entities.Products;

namespace ProductManagement.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : DbContext(options), IApplicationDbContext
{
    public const string DefaultSchema = "dbo";
    public const string ProductIdSequenceName = DatabaseConstraints.ProductIdSequenceName;
    public const string ConnectionStringName = "DefaultConnection";

    public DbSet<Product> Products => Set<Product>();

    public DbSet<Category> Categories => Set<Category>();

    public void SetOriginalRowVersion(Product product, byte[] rowVersion)
    {
        Entry(product).Property(p => p.RowVersion).OriginalValue = rowVersion;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasSequence<int>(ProductIdSequenceName, DefaultSchema)
            .StartsAt(Product.MinId)
            .IncrementsBy(1)
            .HasMin(Product.MinId)
            .HasMax(Product.MaxId)
            .IsCyclic(false);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        base.OnModelCreating(modelBuilder);
    }
}
