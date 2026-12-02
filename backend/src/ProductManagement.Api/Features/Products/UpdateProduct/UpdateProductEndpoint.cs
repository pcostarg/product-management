using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using ProductManagement.Api.Abstractions;
using ProductManagement.Api.Extensions;
using ProductManagement.Api.Features.Products.Contracts;
using ProductManagement.Domain.Primitives;

namespace ProductManagement.Api.Features.Products.UpdateProduct;

public sealed record UpdateProductRequest(
    string Name,
    string? Description,
    string? Sku,
    decimal Price,
    int StockQuantity,
    int? CategoryId = null,
    string? RowVersion = null) : IProductMutationRequest;

internal sealed class UpdateProductEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(ProductRoutes.ByIdRoute, async (
                int id,
                UpdateProductRequest request,
                IValidator<UpdateProductRequest> validator,
                ICommandHandler<UpdateProductCommand, ProductResponse> handler,
                CancellationToken cancellationToken) =>
            {
                ValidationResult validationResult = await validator.ValidateAsync(request, cancellationToken);
                if (!validationResult.IsValid)
                {
                    return validationResult.ToValidationProblem();
                }

                UpdateProductCommand command = new(
                    id,
                    request.Name,
                    request.Description,
                    request.Sku,
                    request.Price,
                    request.StockQuantity,
                    request.CategoryId,
                    request.RowVersion);

                Result<ProductResponse> result = await handler.HandleAsync(command, cancellationToken);

                return result.IsSuccess
                    ? Results.Ok(result.Value)
                    : result.ToProblemDetails();
            })
            .WithTags(ProductRoutes.Tag)
            .Produces<ProductResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound)
            .Produces<ProblemDetails>(StatusCodes.Status409Conflict);
    }
}
