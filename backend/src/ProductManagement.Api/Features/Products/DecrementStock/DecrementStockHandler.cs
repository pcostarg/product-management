using FluentValidation;
using Microsoft.EntityFrameworkCore;
using ProductManagement.Api.Abstractions;
using ProductManagement.Api.Features.Products.Contracts;
using ProductManagement.Domain.Entities.Products;
using ProductManagement.Domain.Primitives;
using ProductManagement.Infrastructure.Persistence;

namespace ProductManagement.Api.Features.Products.DecrementStock;

public sealed record DecrementStockCommand(int Id, int Quantity);

internal sealed class DecrementStockValidator : AbstractValidator<DecrementStockCommand>
{
    public DecrementStockValidator()
    {
        RuleFor(c => c.Id)
            .GreaterThan(0)
            .WithMessage("Product ID must be a positive integer.");

        RuleFor(c => c.Quantity)
            .GreaterThan(0)
            .WithMessage("Stock adjustment quantity must be greater than zero.");
    }
}

internal sealed class DecrementStockHandler(
    IApplicationDbContext dbContext,
    TimeProvider timeProvider)
    : ICommandHandler<DecrementStockCommand, ProductResponse>
{
    public async Task<Result<ProductResponse>> HandleAsync(
        DecrementStockCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.Quantity <= 0)
        {
            return ProductErrors.InvalidStockQuantity;
        }

        DateTimeOffset utcNow = timeProvider.GetUtcNow();

        // Deliberate trade-off vs. loading the domain entity + SaveChangesAsync:
        // An atomic conditional SQL update prevents lost updates, negative stock, and RowVersion
        // retry storms under concurrent decrements; UpdatedAtUtc is set explicitly because
        // ExecuteUpdateAsync bypasses SaveChangesInterceptor.
        int affectedRows = await dbContext.Products
            .Where(p => p.Id == command.Id && p.StockQuantity >= command.Quantity)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(p => p.StockQuantity, p => p.StockQuantity - command.Quantity)
                .SetProperty(p => p.UpdatedAtUtc, utcNow),
                cancellationToken);

        if (affectedRows == 0)
        {
            int? currentStock = await dbContext.Products
                .AsNoTracking()
                .Where(p => p.Id == command.Id)
                .Select(p => (int?)p.StockQuantity)
                .FirstOrDefaultAsync(cancellationToken);

            return currentStock is null
                ? ProductErrors.NotFound(command.Id)
                : ProductErrors.InsufficientStock(command.Id, currentStock.Value, command.Quantity);
        }

        ProductResponse? updated = await dbContext.Products
            .AsNoTracking()
            .Where(p => p.Id == command.Id)
            .ToProductResponseOrDefaultAsync(cancellationToken);

        return updated is not null
            ? updated
            : ProductErrors.NotFound(command.Id);
    }
}
