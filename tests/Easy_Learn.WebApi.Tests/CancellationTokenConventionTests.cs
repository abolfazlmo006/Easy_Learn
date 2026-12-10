using System.Reflection;
using Easy_Learn.Application.Contracts.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// Deterministic convention guard: cancellation must stay end-to-end. Any new
/// public async controller action or Application contract method without a
/// <see cref="CancellationToken"/> parameter fails this test in CI.
/// </summary>
public class CancellationTokenConventionTests
{
    [Fact]
    public void EveryPublicAsyncControllerAction_AcceptsCancellationToken()
    {
        var offenders = typeof(Easy_learn.WebApi.Controllers.CourseController).Assembly
            .GetTypes()
            .Where(t => t.IsSubclassOf(typeof(ControllerBase)) && !t.IsAbstract)
            .SelectMany(t => t
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(m => typeof(Task).IsAssignableFrom(m.ReturnType))
                .Where(m => m.GetCustomAttribute<NonActionAttribute>() is null)
                .Where(m => m.GetParameters().All(p => p.ParameterType != typeof(CancellationToken)))
                .Select(m => $"{t.Name}.{m.Name}"));

        offenders.Should().BeEmpty(
            "every public async controller action must accept a CancellationToken");
    }

    [Fact]
    public void EveryAsyncApplicationContractMethod_AcceptsCancellationToken()
    {
        var offenders = typeof(ICourseService).Assembly
            .GetTypes()
            .Where(t => t.IsInterface &&
                        t.Namespace?.StartsWith("Easy_Learn.Application.Contracts", StringComparison.Ordinal) == true)
            .SelectMany(t => t
                .GetMethods()
                .Where(m => !m.IsSpecialName)
                .Where(m => typeof(Task).IsAssignableFrom(m.ReturnType))
                .Where(m => m.GetParameters().All(p => p.ParameterType != typeof(CancellationToken)))
                .Select(m => $"{t.Name}.{m.Name}"));

        offenders.Should().BeEmpty(
            "every async Application contract method must accept a CancellationToken");
    }
}
