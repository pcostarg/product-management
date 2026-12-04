using FluentValidation;
using Microsoft.EntityFrameworkCore;
using ProductManagement.Api.Abstractions;
using ProductManagement.Api.Features.Products.Contracts;
using ProductManagement.Domain.Entities.Products;
using ProductManagement.Domain.Primitives;
using ProductManagement.Infrastructure.Persistence;

namespace ProductManagement.Api.Features.Products.AddStock;

public sealed record AddStockCommand(int Id, int Quantity);

internal sealed class AddStockValidator : AbstractValidator<AddStockCommand>
{
    public AddStockValidator()
    {
        RuleFor(c => c.Id)
            .GreaterThan(0)
            .WithMessage("Product ID must be a positive integer.");

        RuleFor(c => c.Quantity)
            .GreaterThan(0)
            .WithMessage("Stock adjustment quantity must be greater than zero.");
    }
}

internal sealed class AddStockHandler(
    IApplicationDbContext dbContext,
    TimeProvider timeProvider)
    : ICommandHandler<AddStockCommand, ProductResponse>
{
    public async Task<Result<ProductResponse>> HandleAsync(
        AddStockCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.Quantity <= 0)
        {
            return ProductErrors.InvalidStockQuantity;
        }

        DateTimeOffset utcNow = timeProvider.GetUtcNow();

        // Deliberate trade-off vs. loading the domain entity + SaveChangesAsync:
        // An atomic conditional SQL update prevents lost updates and RowVersion retry storms
        // under concurrent stock adjustments; UpdatedAtUtc is set explicitly because
        // ExecuteUpdateAsync bypasses SaveChangesInterceptor.
        int affectedRows = await dbContext.Products
            .Where(p => p.Id == command.Id && p.StockQuantity <= int.MaxValue - command.Quantity)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(p => p.StockQuantity, p => p.StockQuantity + command.Quantity)
                .SetProperty(p => p.UpdatedAtUtc, utcNow),
                cancellationToken);

        if (affectedRows == 0)
        {
            bool exists = await dbContext.Products
                .AsNoTracking()
                .AnyAsync(p => p.Id == command.Id, cancellationToken);

            return exists
                ? ProductErrors.StockOverflow
                : ProductErrors.NotFound(command.Id);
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
