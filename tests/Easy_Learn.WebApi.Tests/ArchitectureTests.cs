using System.Reflection;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// Enforces the solution's layering rules with plain reflection. NetArchTest is not
/// available in this environment, and <see cref="Assembly.GetReferencedAssemblies"/>
/// reports exactly the assemblies a project compiled against, so the rules stay
/// deterministic and dependency-free. Type namespaces are scanned as a second signal
/// because project references are transitive.
/// </summary>
public sealed class ArchitectureTests
{
    private const string Domain = "Easy_Learn.Domain";
    private const string Application = "Easy_Learn.Application";
    private const string Infrastructure = "Easy_Learn.Infrastructure";
    private const string WebApi = "Easy_learn.WebApi";
    private const string Ui = "Easy_Learn.UI";
    private const string PersianTranslation = "PersianTranslation";

    private static readonly string[] SolutionAssemblies =
        [Domain, Application, Infrastructure, WebApi, Ui, PersianTranslation];

    /// <summary>Root namespace owned by each solution assembly.</summary>
    private static readonly Dictionary<string, string> RootNamespaces = new(StringComparer.OrdinalIgnoreCase)
    {
        [Domain] = Domain,
        [Application] = Application,
        [Infrastructure] = Infrastructure,
        [WebApi] = WebApi,
        [Ui] = Ui,
        [PersianTranslation] = PersianTranslation,
    };

    /// <summary>Solution assemblies each layer is allowed to reference or host types from.</summary>
    private static readonly Dictionary<string, string[]> AllowedSolutionReferences = new(StringComparer.OrdinalIgnoreCase)
    {
        [Domain] = [],
        [Application] = [Domain],
        [Infrastructure] = [Application, Domain],
        [WebApi] = [Application, Infrastructure, Domain, PersianTranslation],
        [Ui] = [],
        [PersianTranslation] = [],
    };

    [Fact]
    public void Domain_ShouldNotReferenceAnyOtherSolutionAssembly()
    {
        AssertSolutionReferences(Domain, []);
    }

    [Fact]
    public void Application_ShouldNotReferenceAnotherSolutionAssemblyBesidesDomain()
    {
        AssertSolutionReferences(Application, [Domain]);
    }

    [Fact]
    public void Application_ShouldNotReferenceEfCoreOrMvc()
    {
        var references = ReferenceNames(Application).ToArray();

        Assert.DoesNotContain(references, name => name.Equals("Microsoft.EntityFrameworkCore", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(references, name => name.StartsWith("Microsoft.AspNetCore.Mvc", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Infrastructure_ShouldOnlyReferenceApplicationAndDomain()
    {
        AssertSolutionReferences(Infrastructure, [Application, Domain]);
    }

    [Fact]
    public void Ui_ShouldNotReferenceBackendProjects()
    {
        var references = SolutionReferences(Ui);

        Assert.DoesNotContain(Domain, references);
        Assert.DoesNotContain(Application, references);
        Assert.DoesNotContain(Infrastructure, references);
        Assert.DoesNotContain(WebApi, references);
    }

    [Fact]
    public void WebApi_ShouldReferenceApplicationAndInfrastructure()
    {
        var references = SolutionReferences(WebApi);

        Assert.Contains(Application, references);
        Assert.Contains(Infrastructure, references);
    }

    [Fact]
    public void Types_ShouldStayInTheirOwnOrAnAllowedLayerNamespace()
    {
        var violations = new List<string>();

        foreach (var assemblyName in SolutionAssemblies)
        {
            var assembly = Load(assemblyName);
            var allowed = AllowedSolutionReferences[assemblyName];

            foreach (var type in assembly.GetTypes())
            {
                var owner = LayerOf(type.Namespace);
                if (owner is null ||
                    owner.Equals(assemblyName, StringComparison.OrdinalIgnoreCase) ||
                    allowed.Contains(owner, StringComparer.OrdinalIgnoreCase))
                {
                    continue;
                }

                violations.Add($"{assemblyName} defines {type.FullName} in {owner}'s namespace");
            }
        }

        Assert.True(
            violations.Count == 0,
            $"Types found outside their layer:{Environment.NewLine}{string.Join(Environment.NewLine, violations)}");
    }

    private static Assembly Load(string assemblyName) =>
        Assembly.Load(new AssemblyName(assemblyName));

    private static IEnumerable<string> ReferenceNames(string assemblyName) =>
        Load(assemblyName)
            .GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .OfType<string>();

    private static string[] SolutionReferences(string assemblyName)
    {
        var solutionNames = SolutionAssemblies.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return ReferenceNames(assemblyName).Where(solutionNames.Contains).ToArray();
    }

    private static void AssertSolutionReferences(string assemblyName, string[] allowed)
    {
        var unexpected = SolutionReferences(assemblyName)
            .Where(reference => !allowed.Contains(reference, StringComparer.OrdinalIgnoreCase))
            .ToArray();

        Assert.True(
            unexpected.Length == 0,
            $"{assemblyName} must not reference {string.Join(", ", unexpected)}; allowed solution references: " +
            $"{(allowed.Length == 0 ? "none" : string.Join(", ", allowed))}.");
    }

    private static string? LayerOf(string? ns)
    {
        if (ns is null)
        {
            return null;
        }

        foreach (var (assemblyName, rootNamespace) in RootNamespaces)
        {
            if (ns.Equals(rootNamespace, StringComparison.Ordinal) ||
                ns.StartsWith(rootNamespace + ".", StringComparison.Ordinal))
            {
                return assemblyName;
            }
        }

        return null;
    }
}
