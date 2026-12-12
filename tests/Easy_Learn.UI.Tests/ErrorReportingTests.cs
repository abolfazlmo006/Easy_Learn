using System.Net;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.ErrorReporting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace Easy_Learn.UI.Tests;

public sealed class ErrorReportingTests
{
    private sealed class RecordingHandler : HttpMessageHandler
    {
        private readonly TaskCompletionSource<(Uri Uri, string Body)> _request =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _count;

        public Task<(Uri Uri, string Body)> Request => _request.Task;

        public int Count => Volatile.Read(ref _count);

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _count);
            var body = request.Content is null
                ? string.Empty
                : await request.Content.ReadAsStringAsync(cancellationToken);

            _request.TrySetResult((request.RequestUri!, body));
            return new HttpResponseMessage(HttpStatusCode.OK);
        }
    }

    private sealed class CollectingSink : ILogEventSink
    {
        private readonly List<LogEvent> _events = new();

        public IReadOnlyList<LogEvent> Events
        {
            get
            {
                lock (_events) return _events.ToList();
            }
        }

        public void Emit(LogEvent logEvent)
        {
            lock (_events) _events.Add(logEvent);
        }
    }

    private static void FillQueue(UiErrorReportQueue queue)
    {
        for (var i = 0; i < UiErrorReportQueue.Capacity; i++)
        {
            Assert.True(queue.TryEnqueue(new ErrorReport($"https://ui.local/{i}", "filler", "-")));
        }
    }

    private sealed class RecordingHttpClientFactory : IHttpClientFactory
    {
        private readonly HttpClient _client;

        public RecordingHttpClientFactory(HttpClient client) => _client = client;

        public List<string> RequestedNames { get; } = new();

        public HttpClient CreateClient(string name)
        {
            RequestedNames.Add(name);
            return _client;
        }
    }

    [Fact]
    public void Reporter_EnqueuesInsteadOfPostingInline()
    {
        var queue = new UiErrorReportQueue();
        var context = new DefaultHttpContext();
        context.Request.Scheme = "https";
        context.Request.Host = new HostString("ui.local");
        context.Request.Path = "/Course/Details";
        var accessor = new HttpContextAccessor { HttpContext = context };
        var reporter = new UiErrorReporter(accessor, queue);

        reporter.Report(new InvalidOperationException("boom"), "delete comment", "CommentId=42");

        Assert.True(queue.Reader.TryRead(out var report));
        Assert.Equal("https://ui.local/Course/Details", report.Url);
        Assert.Equal("[delete comment] InvalidOperationException: boom | CommentId=42", report.Message);
        Assert.Equal("-", report.StackTrace);
    }

    [Fact]
    public void Queue_RejectsEnqueue_WhenFull()
    {
        var queue = new UiErrorReportQueue();

        FillQueue(queue);

        Assert.False(queue.TryEnqueue(new ErrorReport("https://ui.local/overflow", "dropped", "-")));
    }

    [Fact]
    public void Reporter_LogsWarning_WhenQueueIsFull()
    {
        var queue = new UiErrorReportQueue();
        FillQueue(queue);

        var sink = new CollectingSink();
        var previousLogger = Log.Logger;
        Log.Logger = new LoggerConfiguration().MinimumLevel.Debug().WriteTo.Sink(sink).CreateLogger();
        try
        {
            var reporter = new UiErrorReporter(
                new HttpContextAccessor { HttpContext = new DefaultHttpContext() },
                queue);

            reporter.Report(new InvalidOperationException("boom"), "full queue");
        }
        finally
        {
            Log.Logger = previousLogger;
        }

        Assert.Contains(
            sink.Events,
            e => e.MessageTemplate.Text.Contains("queue is full", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Worker_PostsQueuedReport_ThroughNamedClient()
    {
        var handler = new RecordingHandler();
        var client = new HttpClient(handler) { BaseAddress = new Uri("https://localhost:7297") };
        var factory = new RecordingHttpClientFactory(client);
        var queue = new UiErrorReportQueue();
        var worker = new UiErrorReportWorker(queue, factory, NullLogger<UiErrorReportWorker>.Instance);

        await worker.StartAsync(CancellationToken.None);
        Assert.True(queue.TryEnqueue(new ErrorReport("https://ui.local/Home", "boom", "stack")));

        var (uri, body) = await handler.Request.WaitAsync(TimeSpan.FromSeconds(10));
        await worker.StopAsync(CancellationToken.None);

        Assert.Equal(UiErrorReportWorker.ClientName, Assert.Single(factory.RequestedNames));
        Assert.Equal("/api/Audit/ReportUiError", uri.AbsolutePath);
        Assert.Contains("boom", body);
        Assert.Contains("https://ui.local/Home", body);
    }

    [Fact]
    public async Task Worker_DrainsQueuedReports_OnShutdown()
    {
        var handler = new RecordingHandler();
        var client = new HttpClient(handler) { BaseAddress = new Uri("https://localhost:7297") };
        var queue = new UiErrorReportQueue();
        queue.TryEnqueue(new ErrorReport("https://ui.local/1", "first", "-"));
        queue.TryEnqueue(new ErrorReport("https://ui.local/2", "second", "-"));
        var worker = new UiErrorReportWorker(
            queue,
            new RecordingHttpClientFactory(client),
            NullLogger<UiErrorReportWorker>.Instance);

        await worker.StartAsync(CancellationToken.None);
        await worker.StopAsync(CancellationToken.None);

        // StopAsync waits for the drain loop, but the channel's Completion task
        // can be observed slightly later under parallel test load, so wait for it
        // with a bound instead of asserting an instantaneous state.
        await queue.Reader.Completion.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.False(queue.TryEnqueue(new ErrorReport("https://ui.local/3", "late", "-")));
        Assert.Equal(2, handler.Count);
    }
}
