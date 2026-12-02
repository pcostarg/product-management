using FluentValidation;
using ProductManagement.Domain.Entities.Products;

namespace ProductManagement.Api.Features.Products.Contracts;

internal interface IProductMutationRequest
{
    string Name { get; }

    string? Description { get; }

    string? Sku { get; }

    decimal Price { get; }

    int StockQuantity { get; }

    int? CategoryId { get; }
}

internal static class ProductValidationRules
{
    public static void AddCommonRules<TRequest>(AbstractValidator<TRequest> validator)
        where TRequest : IProductMutationRequest
    {
        validator.RuleFor(r => r.Name)
            .NotEmpty().WithMessage("Product name is required.")
            .MaximumLength(Product.MaxNameLength)
            .WithMessage($"Product name must not exceed {Product.MaxNameLength} characters.");

        validator.RuleFor(r => r.Description)
            .MaximumLength(Product.MaxDescriptionLength)
            .When(r => !string.IsNullOrWhiteSpace(r.Description))
            .WithMessage($"Product description must not exceed {Product.MaxDescriptionLength} characters.");

        validator.RuleFor(r => r.Sku)
            .MaximumLength(Product.MaxSkuLength)
            .When(r => !string.IsNullOrWhiteSpace(r.Sku))
            .WithMessage($"Product SKU must not exceed {Product.MaxSkuLength} characters.");

        validator.RuleFor(r => r.Price)
            .GreaterThanOrEqualTo(0m)
            .WithMessage("Product price must be greater than or equal to zero.");

        validator.RuleFor(r => r.StockQuantity)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Stock quantity must be greater than or equal to zero.");

        validator.RuleFor(r => r.CategoryId)
            .GreaterThan(0)
            .When(r => r.CategoryId.HasValue)
            .WithMessage("CategoryId must be a positive integer.");
    }
}
