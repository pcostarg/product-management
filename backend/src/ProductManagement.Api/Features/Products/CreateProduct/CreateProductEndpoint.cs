using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using ProductManagement.Api.Abstractions;
using ProductManagement.Api.Extensions;
using ProductManagement.Api.Features.Products.Contracts;
using ProductManagement.Domain.Primitives;

namespace ProductManagement.Api.Features.Products.CreateProduct;

public sealed record CreateProductRequest(
    string Name,
    string? Description,
    string? Sku,
    decimal Price,
    int StockQuantity,
    int? CategoryId = null) : IProductMutationRequest;

internal sealed class CreateProductEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(ProductRoutes.BaseRoute, async (
                CreateProductRequest request,
                IValidator<CreateProductRequest> validator,
                ICommandHandler<CreateProductCommand, ProductResponse> handler,
                CancellationToken cancellationToken) =>
            {
                ValidationResult validationResult = await validator.ValidateAsync(request, cancellationToken);
                if (!validationResult.IsValid)
                {
                    return validationResult.ToValidationProblem();
                }

                CreateProductCommand command = new(
                    request.Name,
                    request.Description,
                    request.Sku,
                    request.Price,
                    request.StockQuantity,
                    request.CategoryId);

                Result<ProductResponse> result = await handler.HandleAsync(command, cancellationToken);

                return result.IsSuccess
                    ? Results.CreatedAtRoute(
                        ProductRoutes.GetByIdName,
                        new { id = result.Value.Id },
                        result.Value)
                    : result.ToProblemDetails();
            })
            .WithTags(ProductRoutes.Tag)
            .Produces<ProductResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict);
    }
}
