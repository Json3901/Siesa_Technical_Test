using System.Reflection;
using NetArchTest.Rules;

namespace Siesa.Business.ArchitectureTests;

/// <summary>
/// Enforces the Clean Architecture dependency rule (design.md §2.1):
/// Api → Application, Infrastructure · Infrastructure → Application, Domain · Application → Domain · Domain → nothing.
/// </summary>
public sealed class LayerDependencyTests
{
    private const string Domain = "Siesa.Business.Domain";
    private const string Application = "Siesa.Business.Application";
    private const string Infrastructure = "Siesa.Business.Infrastructure";
    private const string Api = "Siesa.Business.Api";

    private static readonly Assembly DomainAssembly = typeof(Domain.Common.Entity).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(Application.DependencyInjection).Assembly;
    private static readonly Assembly InfrastructureAssembly = typeof(Infrastructure.DependencyInjection).Assembly;

    [Fact]
    public void Domain_DependsOnNoOtherLayer_NorOnFrameworks()
        => AssertNoDependency(DomainAssembly, Application, Infrastructure, Api, "Microsoft.EntityFrameworkCore", "FluentValidation");

    [Fact]
    public void Application_DoesNotDependOnInfrastructureApiOrEfCore()
        => AssertNoDependency(ApplicationAssembly, Infrastructure, Api, "Microsoft.EntityFrameworkCore", "Npgsql", "Microsoft.AspNetCore");

    [Fact]
    public void Infrastructure_DoesNotDependOnApi()
        => AssertNoDependency(InfrastructureAssembly, Api, "Microsoft.AspNetCore.Http");

    [Fact]
    public void Infrastructure_ContainsNoRequestHandlers()
    {
        var result = Types.InAssembly(InfrastructureAssembly)
            .Should().NotImplementInterface(typeof(Application.Abstractions.Messaging.IRequestHandler<,>))
            .GetResult();

        Assert.True(result.IsSuccessful, Describe(result));
    }

    private static void AssertNoDependency(Assembly assembly, params string[] forbidden)
    {
        var result = Types.InAssembly(assembly).ShouldNot().HaveDependencyOnAny(forbidden).GetResult();

        Assert.True(result.IsSuccessful, Describe(result));
    }

    private static string Describe(TestResult result)
        => "Violating types: " + string.Join(", ", result.FailingTypeNames ?? []);
}
