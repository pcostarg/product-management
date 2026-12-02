using ProductManagement.Domain.Primitives;

namespace ProductManagement.Domain.Entities.Categories;

public static class CategoryErrors
{
    public static Error NotFound(int id) =>
        Error.NotFound("Categories.NotFound", $"Category with ID '{id}' was not found.");

    public static readonly Error NameRequired =
        Error.Validation("Categories.NameRequired", "Category name is required.");

    public static readonly Error NameTooLong =
        Error.Validation(
            "Categories.NameTooLong",
            $"Category name must not exceed {Category.MaxNameLength} characters.");

    public static readonly Error DescriptionTooLong =
        Error.Validation(
            "Categories.DescriptionTooLong",
            $"Category description must not exceed {Category.MaxDescriptionLength} characters.");
}
