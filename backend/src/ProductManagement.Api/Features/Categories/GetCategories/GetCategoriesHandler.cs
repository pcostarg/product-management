using Microsoft.EntityFrameworkCore;
using ProductManagement.Api.Abstractions;
using ProductManagement.Domain.Primitives;
using ProductManagement.Infrastructure.Persistence;

namespace ProductManagement.Api.Features.Categories.GetCategories;

public sealed record CategoryResponse(
    int Id,
    string Name,
    string? Description);

public sealed record GetCategoriesQuery;

internal sealed class GetCategoriesHandler(IApplicationDbContext dbContext)
    : IQueryHandler<GetCategoriesQuery, IReadOnlyList<CategoryResponse>>
{
    public async Task<Result<IReadOnlyList<CategoryResponse>>> HandleAsync(
        GetCategoriesQuery query,
        CancellationToken cancellationToken = default)
    {
        List<CategoryResponse> categories = await dbContext.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryResponse(c.Id, c.Name, c.Description))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<CategoryResponse>>(categories);
    }
}
