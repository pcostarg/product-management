using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using ProductManagement.Api.Abstractions;
using ProductManagement.Api.Extensions;
using ProductManagement.Api.Features.Products.Contracts;
using ProductManagement.Domain.Primitives;

namespace ProductManagement.Api.Features.Products.AddStock;

internal sealed class AddStockEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(ProductRoutes.AddStockRoute, async (
                int id,
                int quantity,
                IValidator<AddStockCommand> validator,
                ICommandHandler<AddStockCommand, ProductResponse> handler,
                CancellationToken cancellationToken) =>
            {
                AddStockCommand command = new(id, quantity);

                ValidationResult validationResult = await validator.ValidateAsync(command, cancellationToken);
                if (!validationResult.IsValid)
                {
                    return validationResult.ToValidationProblem();
                }

                Result<ProductResponse> result = await handler.HandleAsync(command, cancellationToken);

                return result.IsSuccess
                    ? Results.Ok(result.Value)
                    : result.ToProblemDetails();
            })
            .WithTags(ProductRoutes.Tag)
            .Produces<ProductResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound);
    }
}
