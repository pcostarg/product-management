using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using ProductManagement.Api.Abstractions;
using ProductManagement.Api.Extensions;
using ProductManagement.Api.Features.Products.Contracts;
using ProductManagement.Domain.Primitives;

namespace ProductManagement.Api.Features.Products.GetByStockLevel;

internal sealed class GetByStockLevelEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(ProductRoutes.StockLevelRoute, async (
                [FromQuery] int? min,
                [FromQuery] int? max,
                [FromQuery] int? page,
                [FromQuery] int? pageSize,
                IValidator<GetByStockLevelQuery> validator,
                IQueryHandler<GetByStockLevelQuery, PagedResponse<ProductResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                GetByStockLevelQuery query = new(
                    min,
                    max,
                    page ?? PaginationDefaults.DefaultPage,
                    pageSize ?? PaginationDefaults.DefaultPageSize);

                ValidationResult validationResult = await validator.ValidateAsync(query, cancellationToken);
                if (!validationResult.IsValid)
                {
                    return validationResult.ToValidationProblem();
                }

                Result<PagedResponse<ProductResponse>> result =
                    await handler.HandleAsync(query, cancellationToken);

                return result.IsSuccess
                    ? Results.Ok(result.Value)
                    : result.ToProblemDetails();
            })
            .WithTags(ProductRoutes.Tag)
            .Produces<PagedResponse<ProductResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();
    }
}
