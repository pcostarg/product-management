using FluentValidation;

namespace ProductManagement.Api.Abstractions;

internal static class PaginationValidationRules
{
    public static void AddPaginationRules<TQuery>(AbstractValidator<TQuery> validator)
        where TQuery : IPagedQuery
    {
        validator.RuleFor(q => q.Page)
            .GreaterThanOrEqualTo(PaginationDefaults.DefaultPage)
            .WithMessage($"Page must be greater than or equal to {PaginationDefaults.DefaultPage}.");

        validator.RuleFor(q => q.PageSize)
            .InclusiveBetween(1, PaginationDefaults.MaxPageSize)
            .WithMessage($"PageSize must be between 1 and {PaginationDefaults.MaxPageSize}.");
    }
}
