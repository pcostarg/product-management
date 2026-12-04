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
            .Must(RowVersionParser.IsValid)
            .When(r => !string.IsNullOrWhiteSpace(r.RowVersion))
            .WithMessage("RowVersion must be a valid 8-byte Base64-encoded concurrency token.");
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
            if (!RowVersionParser.TryParse(command.RowVersion, out byte[] rowVersion))
            {
                return Error.Validation(
                    "Products.InvalidRowVersion",
                    "RowVersion must be a valid 8-byte Base64-encoded concurrency token.");
            }

            dbContext.SetOriginalRowVersion(product, rowVersion);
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
        catch (DbUpdateException ex)
            when (product.Sku is not null
                  && ex.IsUniqueConstraintViolation(DatabaseConstraints.ProductSkuIndexName))
        {
            return ProductErrors.DuplicateSku(product.Sku);
        }
        catch (DbUpdateException ex)
            when (product.CategoryId.HasValue
                  && ex.IsForeignKeyViolation(DatabaseConstraints.ProductCategoryForeignKeyName))
        {
            return ProductErrors.CategoryNotFound(product.CategoryId.Value);
        }

        return ProductResponse.FromEntity(product, categoryName);
    }
}

internal static class RowVersionParser
{
    private const int ByteLength = 8;
    private const int Base64Length = 12;

    public static bool IsValid(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        Span<byte> buffer = stackalloc byte[ByteLength];
        return TryDecode(value, buffer);
    }

    public static bool TryParse(string value, out byte[] bytes)
    {
        bytes = new byte[ByteLength];
        if (TryDecode(value, bytes))
        {
            return true;
        }

        bytes = [];
        return false;
    }

    private static bool TryDecode(string value, Span<byte> destination) =>
        value.Length == Base64Length
        && Convert.TryFromBase64String(value, destination, out int bytesWritten)
        && bytesWritten == ByteLength;
}
