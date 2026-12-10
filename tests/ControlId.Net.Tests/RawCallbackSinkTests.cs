#if NET8_0_OR_GREATER
using System.Collections.Concurrent;
using System.Net;
using System.Text;
using ControlId.Access;
using ControlId.Access.Monitoring;
using ControlId.Access.Online;
using ControlId.AspNetCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace ControlId.Tests;

/// <summary>
/// Gancho do corpo bruto (<see cref="IControlIdRawCallbackSink"/>): chega antes de 401, 413 e do <c>Parse</c>, com os
/// bytes exatos (sem máscara), é aguardado sem prazo e, sem sink registrado, nada muda.
/// </summary>
[Collection("OnlineFallbackMetrics")] // o contador de fallback é global ao processo
public sealed class RawCallbackSinkTests : IAsyncDisposable
{
    private const string DoorBody = """{"door":{"id":1,"open":true},"device_id":10,"time":1575475894}""";

    private readonly SinkRecorder _sink = new();
    private readonly List<MonitorNotification> _notifications = new();
    private WebApplication? _app;

    private async Task<HttpClient> StartAsync(
        Action<WebApplication> map, Action<IServiceCollection>? services = null, bool withSink = true)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer(o => o.PreserveExecutionContext = true);
        builder.Services.AddSingleton(_sink);
        if (withSink)
        {
            builder.Services.AddControlIdRawCallbackSink<RecordingSink>();
        }

        builder.Services.AddSingleton<IOnlineAccessHandler>(new OnlineGrant(_sink));
        builder.Services.AddControlIdPush();
        builder.Services.AddControlIdMonitor((notification, _) =>
        {
            _sink.Events.Enqueue("handler");
            lock (_notifications)
            {
                _notifications.Add(notification);
            }

            return Task.CompletedTask;
        });
        services?.Invoke(builder.Services);

        _app = builder.Build();
        map(_app);
        await _app.StartAsync();
        return _app.GetTestClient();
    }

    private static StringContent Json(string json) => new(json, Encoding.UTF8, "application/json");

    private static HttpRequestMessage Request(string path, HttpContent content, string? bearer = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = content };
        if (bearer is not null)
        {
            request.Headers.TryAddWithoutValidation("Authorization", "Bearer " + bearer);
        }

        return request;
    }

    [Fact]
    public async Task Sink_receives_the_exact_bytes_unmasked_with_path_query_content_type()
    {
        var http = await StartAsync(app => app.MapControlIdMonitor().AllowAnonymousControlIdCallbacks());
        const string body = """{"device_id":10,"session":"abc123","login":"admin","password":"segredo","time":1575475894}""";

        var response = await http.PostAsync("/api/notifications/door?x=1", Json(body));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var received = Assert.Single(_sink.Received);
        Assert.Equal(Encoding.UTF8.GetBytes(body), received.Body);
        Assert.DoesNotContain("***", Encoding.UTF8.GetString(received.Body));
        Assert.Equal("/api/notifications/door", received.Path);
        Assert.Equal("?x=1", received.Query);
        Assert.StartsWith("application/json", received.ContentType);
        Assert.Single(_notifications); // o corpo continua legível pelo pipeline
    }

    [Fact]
    public async Task Sink_receives_non_text_bytes_untouched()
    {
        var http = await StartAsync(app => app.MapControlIdPush().AllowAnonymousControlIdCallbacks());
        var bytes = new byte[] { 0xEF, 0xBB, 0xBF, 0x00, 0xFF, 0x7B, 0x7D, 0x0D, 0x0A };

        await http.PostAsync("/result?deviceId=1&uuid=" + Guid.NewGuid(), new ByteArrayContent(bytes));

        Assert.Equal(bytes, Assert.Single(_sink.Received).Body);
    }

    [Fact]
    public async Task Sink_runs_before_401_for_monitor_online_and_push()
    {
        var http = await StartAsync(app =>
        {
            app.MapControlIdMonitor().RequireControlIdToken("s3cret");
            app.MapControlIdOnline("/api").RequireControlIdToken("s3cret");
            app.MapControlIdPush().RequireControlIdToken("s3cret");
        });

        var monitor = await http.PostAsync("/api/notifications/door", Json(DoorBody));
        var online = await http.PostAsync("/api/new_card.fcgi?device_id=1", Json("{\"card\":1}"));
        var push = await http.PostAsync("/result?deviceId=1", Json("{\"a\":1}"));

        Assert.Equal(HttpStatusCode.Unauthorized, monitor.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, online.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, push.StatusCode);
        Assert.Equal(
            new[] { "/api/notifications/door", "/api/new_card.fcgi", "/result" },
            _sink.Received.Select(r => r.Path).ToArray());
        Assert.Equal(Encoding.UTF8.GetBytes(DoorBody), _sink.Received.First().Body);
        Assert.Empty(_notifications);
    }

    [Fact]
    public async Task Sink_runs_before_413_and_keeps_the_413()
    {
        const int limit = 64;
        var http = await StartAsync(
            app => app.MapControlIdMonitor().AllowAnonymousControlIdCallbacks(),
            services => services.Configure<ControlIdCallbackOptions>(o => o.MaxRequestBodySize = limit));
        var big = DoorBody + new string(' ', 4096);

        var response = await http.PostAsync("/api/notifications/door", Json(big));

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        var received = Assert.Single(_sink.Received);

        // Nunca se lê um corpo sem limite: o gancho recebe o prefixo, até limite + 1 byte.
        Assert.Equal(limit + 1, received.Body.Length);
        Assert.Equal(Encoding.UTF8.GetBytes(big).Take(limit + 1), received.Body);
        Assert.Empty(_notifications);

        // No limite exato o corpo inteiro chega ao gancho e a requisição passa.
        var exact = DoorBody + new string(' ', limit - DoorBody.Length);
        var ok = await http.PostAsync("/api/notifications/door", new StringContent(exact));
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal(Encoding.UTF8.GetBytes(exact), _sink.Received.Last().Body);
    }

    [Fact]
    public async Task Sink_runs_before_an_invalid_body_is_parsed()
    {
        var http = await StartAsync(app => app.MapControlIdMonitor().AllowAnonymousControlIdCallbacks());
        var garbage = Encoding.UTF8.GetBytes("isto { não é JSON");

        var response = await http.PostAsync("/api/notifications/door", new ByteArrayContent(garbage));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(garbage, Assert.Single(_sink.Received).Body);
    }

    [Fact]
    public async Task Sink_is_awaited_and_runs_before_the_response()
    {
        var http = await StartAsync(app => app.MapControlIdMonitor().AllowAnonymousControlIdCallbacks());
        _sink.Delay = TimeSpan.FromMilliseconds(400);

        var started = DateTime.UtcNow;
        var response = await http.PostAsync("/api/notifications/door", Json(DoorBody));
        var elapsed = DateTime.UtcNow - started;

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(elapsed >= TimeSpan.FromMilliseconds(350), $"a resposta não esperou o gancho ({elapsed}).");
        Assert.Equal(new[] { "received:start", "received:end", "handler" }, _sink.Events.ToArray());
    }

    [Fact]
    public async Task Sink_failure_is_logged_and_does_not_change_the_response()
    {
        var http = await StartAsync(app => app.MapControlIdMonitor().AllowAnonymousControlIdCallbacks());
        _sink.ThrowOnReceived = true;

        var response = await http.PostAsync("/api/notifications/door", Json(DoorBody));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Single(_notifications);
    }

    [Fact]
    public async Task Sink_is_told_when_the_pipeline_throws_and_the_exception_still_propagates()
    {
        var http = await StartAsync(
            app => app.MapControlIdPush().AllowAnonymousControlIdCallbacks(),
            services => services.Configure<ControlIdCallbackOptions>(o => o.IsKnownDevice = _ => throw new InvalidOperationException("boom")));

        // O TestServer entrega a exceção não tratada a quem chama.
        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(() => http.PostAsync("/result?deviceId=1", Json("{}")));

        Assert.Contains("boom", thrown.Message);
        Assert.Single(_sink.Received);
        var (request, exception) = Assert.Single(_sink.Failures);
        Assert.Equal("/result", request.Path);
        Assert.Contains("boom", exception.Message);
    }

    [Fact]
    public async Task Without_a_sink_nothing_changes()
    {
        var http = await StartAsync(
            app =>
            {
                app.MapControlIdMonitor().AllowAnonymousControlIdCallbacks();
                app.MapControlIdOnline("/api").RequireControlIdToken("s3cret");
            },
            withSink: false);

        var ok = await http.PostAsync("/api/notifications/door", Json(DoorBody));
        var closed = await http.PostAsync("/api/new_card.fcgi", Json("{}"));
        var garbage = await http.PostAsync("/api/notifications/door", new StringContent("{ nada"));

        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, closed.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, garbage.StatusCode);
        Assert.Empty(_sink.Received);
        Assert.Single(_notifications);
    }

    public async ValueTask DisposeAsync()
    {
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }
    }

    private sealed class SinkRecorder
    {
        private readonly ConcurrentQueue<ControlIdRawRequest> _received = new();
        private readonly ConcurrentQueue<(ControlIdRawRequest, Exception)> _failures = new();

        public IReadOnlyCollection<ControlIdRawRequest> Received => _received.ToArray();

        public IReadOnlyCollection<(ControlIdRawRequest Request, Exception Exception)> Failures => _failures.ToArray();

        public ConcurrentQueue<string> Events { get; } = new();

        public TimeSpan Delay { get; set; }

        public bool ThrowOnReceived { get; set; }

        public void AddReceived(ControlIdRawRequest request) => _received.Enqueue(request);

        public void AddFailure(ControlIdRawRequest request, Exception exception) => _failures.Enqueue((request, exception));
    }

    private sealed class RecordingSink : IControlIdRawCallbackSink
    {
        private readonly SinkRecorder _recorder;

        public RecordingSink(SinkRecorder recorder) => _recorder = recorder;

        public async Task OnReceivedAsync(ControlIdRawRequest request, CancellationToken cancellationToken)
        {
            _recorder.AddReceived(request);
            _recorder.Events.Enqueue("received:start");
            if (_recorder.Delay > TimeSpan.Zero)
            {
                await Task.Delay(_recorder.Delay, cancellationToken);
            }

            _recorder.Events.Enqueue("received:end");
            if (_recorder.ThrowOnReceived)
            {
                throw new InvalidOperationException("falha de propósito");
            }
        }

        public Task OnFailedAsync(ControlIdRawRequest request, Exception exception, CancellationToken cancellationToken)
        {
            _recorder.AddFailure(request, exception);
            return Task.CompletedTask;
        }
    }

    private sealed class OnlineGrant : IOnlineAccessHandler
    {
        public OnlineGrant(SinkRecorder recorder)
        {
        }

        public Task<OnlineAuthorization> AuthorizeAsync(OnlineIdentificationEvent identification, CancellationToken cancellationToken) =>
            Task.FromResult(OnlineAuthorization.Grant(6, "Neal Caffrey", DeviceAction.OpenDoor(1)));
    }
}
#endif
