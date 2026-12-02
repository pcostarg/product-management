using System.Reflection;
using NetArchTest.Rules;
using ProductManagement.Api.Abstractions;
using ProductManagement.Domain.Primitives;
using ProductManagement.Infrastructure.Persistence;
using Xunit;
using ArchTestResult = NetArchTest.Rules.TestResult;

namespace ProductManagement.ArchitectureTests;

public sealed class LayerDependencyTests
{
    private const string EfCoreNamespace = "Microsoft.EntityFrameworkCore";
    private const string AspNetCoreHttpNamespace = "Microsoft.AspNetCore.Http";

    private static readonly Assembly DomainAssembly = typeof(Entity<>).Assembly;
    private static readonly Assembly InfrastructureAssembly = typeof(AppDbContext).Assembly;
    private static readonly Assembly ApiAssembly = typeof(Program).Assembly;

    private static readonly string InfrastructureNamespace = InfrastructureAssembly.GetName().Name!;
    private static readonly string ApiNamespace = ApiAssembly.GetName().Name!;

    [Fact]
    public void Domain_ShouldNotDependOnInfrastructureOrApi()
    {
        ArchTestResult result = Types.InAssembly(DomainAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(InfrastructureNamespace, ApiNamespace)
            .GetResult();

        Assert.True(result.IsSuccessful);
    }

    [Fact]
    public void Domain_ShouldNotDependOnEntityFrameworkCore()
    {
        ArchTestResult result = Types.InAssembly(DomainAssembly)
            .ShouldNot()
            .HaveDependencyOn(EfCoreNamespace)
            .GetResult();

        Assert.True(result.IsSuccessful);
    }

    [Fact]
    public void Infrastructure_ShouldNotDependOnApi()
    {
        ArchTestResult result = Types.InAssembly(InfrastructureAssembly)
            .ShouldNot()
            .HaveDependencyOn(ApiNamespace)
            .GetResult();

        Assert.True(result.IsSuccessful);
    }

    [Fact]
    public void Handlers_ShouldNotDependOnAspNetCoreHttp()
    {
        ArchTestResult result = Types.InAssembly(ApiAssembly)
            .That()
            .ImplementInterface(typeof(ICommandHandler<>))
            .Or()
            .ImplementInterface(typeof(ICommandHandler<,>))
            .Or()
            .ImplementInterface(typeof(IQueryHandler<,>))
            .ShouldNot()
            .HaveDependencyOn(AspNetCoreHttpNamespace)
            .GetResult();

        Assert.True(result.IsSuccessful);
    }

    [Fact]
    public void DomainEntities_ShouldBeSealed()
    {
        ArchTestResult result = Types.InAssembly(DomainAssembly)
            .That()
            .Inherit(typeof(Entity<>))
            .And()
            .AreNotAbstract()
            .Should()
            .BeSealed()
            .GetResult();

        Assert.True(result.IsSuccessful);
    }

    [Fact]
    public void ApiEndpoints_ShouldBeSealed()
    {
        ArchTestResult result = Types.InAssembly(ApiAssembly)
            .That()
            .ImplementInterface(typeof(IEndpoint))
            .And()
            .AreNotAbstract()
            .Should()
            .BeSealed()
            .GetResult();

        Assert.True(result.IsSuccessful);
    }
}
