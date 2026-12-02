using Microsoft.EntityFrameworkCore;
using ProductManagement.Api.Abstractions;
using ProductManagement.Domain.Entities.Products;
using ProductManagement.Domain.Primitives;
using ProductManagement.Infrastructure.Persistence;

namespace ProductManagement.Api.Features.Products.DeleteProduct;

public sealed record DeleteProductCommand(int Id);

internal sealed class DeleteProductHandler(IApplicationDbContext dbContext)
    : ICommandHandler<DeleteProductCommand>
{
    public async Task<Result> HandleAsync(
        DeleteProductCommand command,
        CancellationToken cancellationToken = default)
    {
        Product? product = await dbContext.Products
            .FirstOrDefaultAsync(p => p.Id == command.Id, cancellationToken);

        if (product is null)
        {
            return ProductErrors.NotFound(command.Id);
        }

        dbContext.Products.Remove(product);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
