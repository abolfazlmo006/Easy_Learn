using System.Net;
using System.Text.Json;
using Easy_learn.WebApi.Services;
using Easy_Learn.Infrastructure.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// Guards the middleware order in Program.cs: the audit exception middleware is the
/// outermost middleware, so an exception thrown later in the pipeline (here from an
/// endpoint) must come back as a 500 ProblemDetails body - and must still be audited.
/// </summary>
public class ExceptionPipelineTests : IClassFixture<EasyLearnApiFactory>
{
    private readonly EasyLearnApiFactory _factory;

    public ExceptionPipelineTests(EasyLearnApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task ExceptionFromEndpoint_Returns500ProblemDetails_AndIsAudited()
    {
        var audit = new Mock<IAuditService>();
        var auditWritten = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        audit.Setup(a => a.LogErrorAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback(() => auditWritten.TrySetResult(true))
            .Returns(Task.CompletedTask);

        using var factory = _factory.WithWebHostBuilder(builder =>
        {
            // Enables the test-only endpoint in Program.cs.
            builder.UseSetting("Testing:EnableThrowEndpoint", "true");
            builder.ConfigureTestServices(services =>
            {
                // No database in the test host: record audit calls instead.
                services.RemoveAll<IAuditService>();
                services.AddSingleton(audit.Object);
            });
        });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        var response = await client.GetAsync("/__test/throw");

        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var problem = document.RootElement;
        problem.GetProperty("status").GetInt32().Should().Be(500);
        problem.GetProperty("title").GetString().Should().NotBeNullOrWhiteSpace();
        problem.GetProperty("traceId").GetString().Should().NotBeNullOrWhiteSpace();

        // Auditing is queued: the response returns first, the row is written eventually.
        await auditWritten.Task.WaitAsync(TimeSpan.FromSeconds(10));

        audit.Verify(a => a.LogErrorAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
