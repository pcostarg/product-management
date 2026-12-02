using ProductManagement.Domain.Primitives;
using Xunit;

namespace ProductManagement.UnitTests.Domain;

public sealed class EntityTests
{
    [Fact]
    public void Equals_WithSameTypeAndSameNonDefaultId_ShouldBeEqual()
    {
        SampleEntity first = new(100_001);
        SampleEntity second = new(100_001);

        Assert.Equal(first, second);
        Assert.True(first == second);
        Assert.False(first != second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void Equals_WithDifferentIds_ShouldNotBeEqual()
    {
        SampleEntity first = new(100_001);
        SampleEntity second = new(100_002);

        Assert.NotEqual(first, second);
        Assert.False(first == second);
        Assert.True(first != second);
    }

    [Fact]
    public void Equals_WithTransientEntities_ShouldOnlyEqualSameReference()
    {
        SampleEntity first = new(0);
        SampleEntity second = new(0);

        Assert.True(first.Equals(first));
        Assert.False(first.Equals(second));
        Assert.False(first == second);
    }

    [Fact]
    public void Equals_WithDifferentEntityTypesAndSameId_ShouldNotBeEqual()
    {
        SampleEntity first = new(100_001);
        OtherEntity second = new(100_001);

        Assert.False(first.Equals(second));
        Assert.False(first == second);
    }

    [Fact]
    public void AuditTimestamps_ShouldUpdateCreatedAndUpdatedDates()
    {
        SampleEntity entity = new(100_001);
        DateTimeOffset created = new(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);
        DateTimeOffset updated = created.AddMinutes(15);

        entity.SetCreated(created);
        entity.SetUpdated(updated);

        Assert.Equal(created, entity.CreatedAtUtc);
        Assert.Equal(updated, entity.UpdatedAtUtc);
    }

    private sealed class SampleEntity : Entity<int>
    {
        public SampleEntity(int id)
        {
            Id = id;
        }
    }

    private sealed class OtherEntity : Entity<int>
    {
        public OtherEntity(int id)
        {
            Id = id;
        }
    }
}
