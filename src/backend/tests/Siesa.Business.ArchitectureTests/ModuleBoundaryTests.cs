using System.Text.RegularExpressions;
using NetArchTest.Rules;

namespace Siesa.Business.ArchitectureTests;

/// <summary>
/// Modules of the monolith (folders in Application/Modules) talk to each other only through their
/// <c>Contracts</c> namespace (design.md §2.2). Anything else inside another module is off limits.
/// </summary>
public sealed class ModuleBoundaryTests
{
    private const string ModulesRoot = "Siesa.Business.Application.Modules.";

    private static readonly Type[] ApplicationTypes = typeof(Application.DependencyInjection).Assembly.GetTypes();

    private static readonly string[] Modules = ApplicationTypes
        .Select(type => type.Namespace)
        .OfType<string>()
        .Where(name => name.StartsWith(ModulesRoot, StringComparison.Ordinal))
        .Select(name => name[ModulesRoot.Length..].Split('.')[0])
        .Distinct()
        .ToArray();

    public static TheoryData<string> ModuleNames() => new(Modules);

    [Fact]
    public void TheApplicationHasSeveralModules()
        => Assert.Contains("Catalog", Modules);

    [Theory]
    [MemberData(nameof(ModuleNames))]
    public void Module_UsesOtherModulesOnlyThroughTheirContracts(string module)
    {
        // Every namespace of the other modules except their Contracts, with a trailing dot so that
        // "Inventory.Services." never matches "Inventory.Contracts".
        var forbidden = ApplicationTypes
            .Select(type => type.Namespace)
            .OfType<string>()
            .Where(name => name.StartsWith(ModulesRoot, StringComparison.Ordinal))
            .Where(name => name != ModulesRoot + module && !name.StartsWith($"{ModulesRoot}{module}.", StringComparison.Ordinal))
            .Where(name => !name.EndsWith(".Contracts", StringComparison.Ordinal))
            .Distinct()
            .Select(name => name + ".")
            .ToArray();

        var result = Types.InAssembly(typeof(Application.DependencyInjection).Assembly)
            .That().ResideInNamespaceMatching($@"^{Regex.Escape(ModulesRoot + module)}(\.|$)")
            .ShouldNot().HaveDependencyOnAny(forbidden)
            .GetResult();

        Assert.True(result.IsSuccessful, "Violating types: " + string.Join(", ", result.FailingTypeNames ?? []));
    }
}
