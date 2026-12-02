using FluentValidation;
using Microsoft.EntityFrameworkCore;
using ProductManagement.Api.Abstractions;
using ProductManagement.Api.Features.Products.Contracts;
using ProductManagement.Domain.Entities.Products;
using ProductManagement.Domain.Primitives;
using ProductManagement.Infrastructure.Persistence;

namespace ProductManagement.Api.Features.Products.CreateProduct;

public sealed record CreateProductCommand(
    string Name,
    string? Description,
    string? Sku,
    decimal Price,
    int StockQuantity,
    int? CategoryId);

internal sealed class CreateProductValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductValidator()
    {
        ProductValidationRules.AddCommonRules(this);
    }
}

internal sealed class CreateProductHandler(IApplicationDbContext dbContext)
    : ICommandHandler<CreateProductCommand, ProductResponse>
{
    public async Task<Result<ProductResponse>> HandleAsync(
        CreateProductCommand command,
        CancellationToken cancellationToken = default)
    {
        Result<Product> productResult = Product.Create(
            command.Name,
            command.Description,
            command.Sku,
            command.Price,
            command.StockQuantity,
            command.CategoryId);

        if (productResult.IsFailure)
        {
            return productResult.Error;
        }

        Product product = productResult.Value;

        string? categoryName = null;
        if (product.CategoryId.HasValue)
        {
            categoryName = await dbContext.Categories
                .AsNoTracking()
                .Where(c => c.Id == product.CategoryId.Value)
                .Select(c => c.Name)
                .FirstOrDefaultAsync(cancellationToken);

            if (categoryName is null)
            {
                return ProductErrors.CategoryNotFound(product.CategoryId.Value);
            }
        }

        if (product.Sku is not null)
        {
            bool skuExists = await dbContext.Products
                .AsNoTracking()
                .AnyAsync(p => p.Sku == product.Sku, cancellationToken);

            if (skuExists)
            {
                return ProductErrors.DuplicateSku(product.Sku);
            }
        }

        dbContext.Products.Add(product);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ProductResponse.FromEntity(product, categoryName);
    }
}
