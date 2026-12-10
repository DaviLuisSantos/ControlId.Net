#if NET8_0_OR_GREATER
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using ControlId.Access.Monitoring;
using ControlId.AspNetCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace ControlId.Tests;

/// <summary>
/// <c>ParseFormWithoutContentType</c>, <c>InvalidPayloadStatus</c> e <c>MapSingularAlias</c> do Monitor; os padrões mantêm
/// o comportamento anterior.
/// </summary>
public sealed class MonitorCompatibilityOptionsTests : IAsyncDisposable
{
    private const string Form = "device_id=10&time=1575475894";

    private readonly List<MonitorNotification> _notifications = new();
    private readonly List<Exception> _failures = new();
    private WebApplication? _app;

    private async Task<HttpClient> StartAsync(Action<ControlIdMonitorOptions>? configure, bool withSink = false)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer(o => o.PreserveExecutionContext = true);
        builder.Services.AddSingleton(_failures);
        if (withSink)
        {
            builder.Services.AddControlIdRawCallbackSink<FailureSink>();
        }

        builder.Services.AddControlIdMonitor((notification, _) =>
        {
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

    private static ByteArrayContent NoContentType(string body) => new(Encoding.UTF8.GetBytes(body));

    private static StringContent Json(string body) => new(body, Encoding.UTF8, "application/json");

    // --- ParseFormWithoutContentType ---

    [Fact]
    public async Task Form_without_content_type_is_read_with_AcceptForm_and_the_option()
    {
        var http = await StartAsync(o => { o.AcceptForm = true; o.ParseFormWithoutContentType = true; });

        var response = await http.PostAsync("/api/notifications/door", NoContentType(Form));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(10, Assert.Single(_notifications).DeviceId);
    }

    [Fact]
    public async Task Form_without_content_type_is_a_400_by_default()
    {
        var http = await StartAsync(o => o.AcceptForm = true);

        var response = await http.PostAsync("/api/notifications/door", NoContentType(Form));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(_notifications);
    }

    [Fact]
    public async Task ParseFormWithoutContentType_has_no_effect_without_AcceptForm()
    {
        var http = await StartAsync(o => o.ParseFormWithoutContentType = true);

        var response = await http.PostAsync("/api/notifications/door", NoContentType(Form));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Json_without_content_type_is_never_taken_for_a_form()
    {
        var http = await StartAsync(o => { o.AcceptForm = true; o.ParseFormWithoutContentType = true; });

        var response = await http.PostAsync("/api/notifications/door", NoContentType("""{"device_id":10,"note":"a=b"}"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(10, Assert.Single(_notifications).DeviceId);
    }

    // --- InvalidPayloadStatus ---

    [Fact]
    public async Task Invalid_payload_is_a_400_without_notifying_the_sink_by_default()
    {
        var http = await StartAsync(null, withSink: true);

        var response = await http.PostAsync("/api/notifications/door", Json("{ não é json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(_failures);
    }

    [Fact]
    public async Task Invalid_payload_answers_the_configured_status_and_notifies_the_sink()
    {
        var http = await StartAsync(o => o.InvalidPayloadStatus = 200, withSink: true);

        var response = await http.PostAsync("/api/notifications/door", Json("{ não é json"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(_notifications);
        Assert.IsAssignableFrom<ControlIdException>(Assert.Single(_failures));
    }

    [Fact]
    public async Task Invalid_payload_status_works_without_a_sink()
    {
        var http = await StartAsync(o => o.InvalidPayloadStatus = 202);

        var response = await http.PostAsync("/api/notifications/door", Json("{ não é json"));

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
    }

    [Theory]
    [InlineData(199)]
    [InlineData(600)]
    public void InvalidPayloadStatus_rejects_values_outside_200_to_599(int status)
    {
        var options = new ControlIdMonitorOptions();

        Assert.Throws<ArgumentOutOfRangeException>(() => options.InvalidPayloadStatus = status);
        Assert.Null(options.InvalidPayloadStatus);
    }

    // --- MapSingularAlias ---

    [Fact]
    public async Task Singular_alias_is_mapped_by_default()
    {
        var http = await StartAsync(null);

        var response = await http.PostAsync("/api/notification/device_is_alive", Json("""{"device_id":10}"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Single(_notifications);
    }

    [Fact]
    public async Task Singular_alias_is_a_404_without_MapSingularAlias()
    {
        var http = await StartAsync(o => o.MapSingularAlias = false);

        var singular = await http.PostAsync("/api/notification/device_is_alive", Json("""{"device_id":10}"""));
        var plural = await http.PostAsync("/api/notifications/device_is_alive", Json("""{"device_id":10}"""));

        Assert.Equal(HttpStatusCode.NotFound, singular.StatusCode);
        Assert.Equal(HttpStatusCode.OK, plural.StatusCode);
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
