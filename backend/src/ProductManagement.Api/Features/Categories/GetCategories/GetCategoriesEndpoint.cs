using ProductManagement.Api.Abstractions;
using ProductManagement.Api.Extensions;
using ProductManagement.Domain.Primitives;

namespace ProductManagement.Api.Features.Categories.GetCategories;

internal sealed class GetCategoriesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(CategoryRoutes.BaseRoute, async (
                IQueryHandler<GetCategoriesQuery, IReadOnlyList<CategoryResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                Result<IReadOnlyList<CategoryResponse>> result =
                    await handler.HandleAsync(new GetCategoriesQuery(), cancellationToken);

                return result.IsSuccess
                    ? Results.Ok(result.Value)
                    : result.ToProblemDetails();
            })
            .WithTags(CategoryRoutes.Tag)
            .Produces<IReadOnlyList<CategoryResponse>>(StatusCodes.Status200OK);
    }
}
