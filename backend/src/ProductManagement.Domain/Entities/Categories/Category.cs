using ProductManagement.Domain.Primitives;

namespace ProductManagement.Domain.Entities.Categories;

public sealed class Category : Entity<int>
{
    public const int MaxNameLength = 100;
    public const int MaxDescriptionLength = 500;

    private Category()
    {
    }

    private Category(string name, string? description)
    {
        Name = name;
        Description = description;
    }

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public static Result<Category> Create(string name, string? description = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return CategoryErrors.NameRequired;
        }

        string trimmedName = name.Trim();
        if (trimmedName.Length > MaxNameLength)
        {
            return CategoryErrors.NameTooLong;
        }

        string? normalizedDescription = string.IsNullOrWhiteSpace(description)
            ? null
            : description.Trim();

        if (normalizedDescription is { Length: > MaxDescriptionLength })
        {
            return CategoryErrors.DescriptionTooLong;
        }

        return new Category(trimmedName, normalizedDescription);
    }
}
