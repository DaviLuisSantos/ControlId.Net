#if NET8_0_OR_GREATER
using System.Net;
using System.Text;
using ControlId.Access.Monitoring;
using ControlId.AspNetCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace ControlId.Tests;

/// <summary><see cref="ControlIdMonitorOptions"/>: <c>AcceptForm</c> e <c>AlwaysOk</c>, e os padrões como antes.</summary>
public sealed class MonitorOptionsTests : IAsyncDisposable
{
    private const string Form = "device_id=10&time=1575475894";

    private readonly List<MonitorNotification> _notifications = new();
    private readonly List<Exception> _failures = new();
    private WebApplication? _app;

    private async Task<HttpClient> StartAsync(Action<ControlIdMonitorOptions>? configure, bool throwing = false)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer(o => o.PreserveExecutionContext = true);
        builder.Services.AddSingleton(_failures);
        builder.Services.AddControlIdRawCallbackSink<FailureSink>();
        builder.Services.AddControlIdMonitor((notification, _) =>
        {
            if (throwing)
            {
                throw new InvalidOperationException("falha do handler");
            }

            lock (_notifications)
            {
                _notifications.Add(notification);
            }

            return Task.CompletedTask;
        });
        if (configure is not null)
        {
            builder.Services.Configure(configure);
        }

        _app = builder.Build();
        _app.MapControlIdMonitor().AllowAnonymousControlIdCallbacks();
        await _app.StartAsync();
        return _app.GetTestClient();
    }

    private static StringContent FormBody(string body) =>
        new(body, Encoding.UTF8, "application/x-www-form-urlencoded");

    [Fact]
    public async Task Form_is_accepted_with_AcceptForm()
    {
        var http = await StartAsync(o => o.AcceptForm = true);

        var response = await http.PostAsync("/api/notifications/door", FormBody(Form));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var notification = Assert.Single(_notifications);
        Assert.Equal(10, notification.DeviceId);
    }

    [Fact]
    public async Task Form_is_rejected_by_default()
    {
        var http = await StartAsync(null);

        var response = await http.PostAsync("/api/notifications/door", FormBody(Form));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(_notifications);
    }

    [Fact]
    public async Task Throwing_handler_with_AlwaysOk_returns_200_empty_and_calls_OnFailed()
    {
        var http = await StartAsync(o => o.AlwaysOk = true, throwing: true);

        var response = await http.PostAsync(
            "/api/notifications/door", new StringContent("""{"device_id":10}""", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(string.Empty, await response.Content.ReadAsStringAsync());
        var failure = Assert.Single(_failures);
        Assert.Equal("falha do handler", failure.Message);
    }

    [Fact]
    public async Task Throwing_handler_by_default_still_returns_500()
    {
        var http = await StartAsync(null, throwing: true);

        var response = await http.PostAsync(
            "/api/notifications/door", new StringContent("""{"device_id":10}""", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Empty(_failures);
    }

    public async ValueTask DisposeAsync()
    {
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }
    }

    private sealed class FailureSink : IControlIdRawCallbackSink
    {
        private readonly List<Exception> _failures;

        public FailureSink(List<Exception> failures) => _failures = failures;

        public Task OnReceivedAsync(ControlIdRawRequest request, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task OnFailedAsync(ControlIdRawRequest request, Exception exception, CancellationToken cancellationToken)
        {
            lock (_failures)
            {
                _failures.Add(exception);
            }

            return Task.CompletedTask;
        }
    }
}
#endif
