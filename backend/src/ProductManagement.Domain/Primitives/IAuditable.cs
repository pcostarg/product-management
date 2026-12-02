namespace ProductManagement.Domain.Primitives;

public interface IAuditable
{
    DateTimeOffset CreatedAtUtc { get; }

    DateTimeOffset? UpdatedAtUtc { get; }

    void SetCreated(DateTimeOffset utcNow);

    void SetUpdated(DateTimeOffset utcNow);
}
