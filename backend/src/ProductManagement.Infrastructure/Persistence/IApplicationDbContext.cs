using Microsoft.EntityFrameworkCore;
using ProductManagement.Domain.Entities.Categories;
using ProductManagement.Domain.Entities.Products;

namespace ProductManagement.Infrastructure.Persistence;

public interface IApplicationDbContext
{
    DbSet<Product> Products { get; }

    DbSet<Category> Categories { get; }

    void SetOriginalRowVersion(Product product, byte[] rowVersion);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
