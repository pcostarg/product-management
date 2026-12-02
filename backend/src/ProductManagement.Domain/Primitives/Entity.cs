namespace ProductManagement.Domain.Primitives;

public abstract class Entity<TId> : IAuditable, IEquatable<Entity<TId>>
    where TId : notnull
{
    public TId Id { get; protected init; } = default!;

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset? UpdatedAtUtc { get; private set; }

    public void SetCreated(DateTimeOffset utcNow)
    {
        CreatedAtUtc = utcNow;
    }

    public void SetUpdated(DateTimeOffset utcNow)
    {
        UpdatedAtUtc = utcNow;
    }

    public bool Equals(Entity<TId>? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        if (GetType() != other.GetType())
        {
            return false;
        }

        if (IsTransient() || other.IsTransient())
        {
            return false;
        }

        return EqualityComparer<TId>.Default.Equals(Id, other.Id);
    }

    public override bool Equals(object? obj)
    {
        return obj is Entity<TId> other && Equals(other);
    }

    public override int GetHashCode()
    {
        return IsTransient()
            ? base.GetHashCode()
            : HashCode.Combine(GetType(), Id);
    }

    public static bool operator ==(Entity<TId>? left, Entity<TId>? right)
    {
        return Equals(left, right);
    }

    public static bool operator !=(Entity<TId>? left, Entity<TId>? right)
    {
        return !Equals(left, right);
    }

    private bool IsTransient()
    {
        return EqualityComparer<TId>.Default.Equals(Id, default);
    }
}
