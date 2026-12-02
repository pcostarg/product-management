using Microsoft.AspNetCore.Mvc;
using ProductManagement.Api.Abstractions;
using ProductManagement.Api.Extensions;
using ProductManagement.Domain.Primitives;

namespace ProductManagement.Api.Features.Products.DeleteProduct;

internal sealed class DeleteProductEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete(ProductRoutes.ByIdRoute, async (
                int id,
                ICommandHandler<DeleteProductCommand> handler,
                CancellationToken cancellationToken) =>
            {
                Result result = await handler.HandleAsync(new DeleteProductCommand(id), cancellationToken);

                return result.IsSuccess
                    ? Results.NoContent()
                    : result.ToProblemDetails();
            })
            .WithTags(ProductRoutes.Tag)
            .Produces(StatusCodes.Status204NoContent)
            .Produces<ProblemDetails>(StatusCodes.Status404NotFound);
    }
}
