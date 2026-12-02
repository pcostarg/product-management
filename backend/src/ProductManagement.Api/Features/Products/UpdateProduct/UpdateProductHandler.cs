using FluentValidation;
using Microsoft.EntityFrameworkCore;
using ProductManagement.Api.Abstractions;
using ProductManagement.Api.Features.Products.Contracts;
using ProductManagement.Domain.Entities.Products;
using ProductManagement.Domain.Primitives;
using ProductManagement.Infrastructure.Persistence;

namespace ProductManagement.Api.Features.Products.UpdateProduct;

public sealed record UpdateProductCommand(
    int Id,
    string Name,
    string? Description,
    string? Sku,
    decimal Price,
    int StockQuantity,
    int? CategoryId,
    string? RowVersion);

internal sealed class UpdateProductValidator : AbstractValidator<UpdateProductRequest>
{
    public UpdateProductValidator()
    {
        ProductValidationRules.AddCommonRules(this);

        RuleFor(r => r.RowVersion)
            .Must(BeValidBase64)
            .When(r => !string.IsNullOrWhiteSpace(r.RowVersion))
            .WithMessage("RowVersion must be a valid Base64-encoded concurrency token.");
    }

    private static bool BeValidBase64(string? rowVersion)
    {
        if (string.IsNullOrWhiteSpace(rowVersion))
        {
            return true;
        }

        Span<byte> buffer = stackalloc byte[rowVersion.Length];
        return Convert.TryFromBase64String(rowVersion, buffer, out _);
    }
}

internal sealed class UpdateProductHandler(IApplicationDbContext dbContext)
    : ICommandHandler<UpdateProductCommand, ProductResponse>
{
    public async Task<Result<ProductResponse>> HandleAsync(
        UpdateProductCommand command,
        CancellationToken cancellationToken = default)
    {
        Product? product = await dbContext.Products
            .FirstOrDefaultAsync(p => p.Id == command.Id, cancellationToken);

        if (product is null)
        {
            return ProductErrors.NotFound(command.Id);
        }

        if (!string.IsNullOrWhiteSpace(command.RowVersion))
        {
            byte[] rowVersion = new byte[command.RowVersion.Length];
            if (!Convert.TryFromBase64String(command.RowVersion, rowVersion, out int bytesWritten))
            {
                return Error.Validation(
                    "Products.InvalidRowVersion",
                    "RowVersion must be a valid Base64-encoded concurrency token.");
            }

            dbContext.SetOriginalRowVersion(product, rowVersion[..bytesWritten]);
        }

        string? categoryName = null;
        if (command.CategoryId.HasValue)
        {
            categoryName = await dbContext.Categories
                .AsNoTracking()
                .Where(c => c.Id == command.CategoryId.Value)
                .Select(c => c.Name)
                .FirstOrDefaultAsync(cancellationToken);

            if (categoryName is null)
            {
                return ProductErrors.CategoryNotFound(command.CategoryId.Value);
            }
        }

        Result updateResult = product.Update(
            command.Name,
            command.Description,
            command.Sku,
            command.Price,
            command.StockQuantity,
            command.CategoryId);

        if (updateResult.IsFailure)
        {
            return updateResult.Error;
        }

        if (product.Sku is not null)
        {
            bool skuInUse = await dbContext.Products
                .AsNoTracking()
                .AnyAsync(p => p.Sku == product.Sku && p.Id != product.Id, cancellationToken);

            if (skuInUse)
            {
                return ProductErrors.DuplicateSku(product.Sku);
            }
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ProductErrors.ConcurrencyConflict(command.Id);
        }

        return ProductResponse.FromEntity(product, categoryName);
    }
}
