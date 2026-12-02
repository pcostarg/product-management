using Microsoft.EntityFrameworkCore;
using ProductManagement.Domain.Entities.Categories;
using ProductManagement.Domain.Entities.Products;

namespace ProductManagement.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : DbContext(options), IApplicationDbContext
{
    public const string DefaultSchema = "dbo";
    public const string ProductIdSequenceName = "ProductIdSequence";
    public const string ConnectionStringName = "DefaultConnection";

    public DbSet<Product> Products => Set<Product>();

    public DbSet<Category> Categories => Set<Category>();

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
