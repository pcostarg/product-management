using Microsoft.EntityFrameworkCore;
using ProductManagement.Domain.Entities.Categories;
using ProductManagement.Domain.Entities.Products;

namespace ProductManagement.Infrastructure.Persistence;

public interface IApplicationDbContext
{
    DbSet<Product> Products { get; }

    DbSet<Category> Categories { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
