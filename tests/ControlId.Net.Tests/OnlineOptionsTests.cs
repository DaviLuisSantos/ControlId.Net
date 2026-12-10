#if NET8_0_OR_GREATER
using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using ControlId.Access;
using ControlId.Access.Online;
using ControlId.AspNetCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace ControlId.Tests;

/// <summary>
/// Opções do modo online: <c>RawBody</c>, <c>OnFailedAsync</c> nas falhas tratadas pela rota, form sem Content-Type, rotas extras,
/// cabeçalhos sem cache, status da foto ausente e corpo do GET de <c>device_is_alive</c>. Cada padrão preserva o comportamento anterior.
/// </summary>
[Collection("OnlineFallbackMetrics")] // o contador de fallback é global ao processo
public sealed class OnlineOptionsTests : IAsyncDisposable
{
    private const string CardForm = "device_id=1&card_value=123";

    private readonly Recorder _recorder = new();
    private WebApplication? _app;

    private async Task<HttpClient> StartAsync(
        Func<OnlineIdentificationEvent, CancellationToken, Task<OnlineAuthorization>>? authorize = null,
        Action<ControlIdOnlineOptions>? configure = null,
        bool withSink = false,
        string prefix = "/api")
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton(_recorder);
        builder.Services.AddControlIdOnline(authorize ?? ((e, _) =>
        {
            _recorder.Events.Enqueue(e);
            return Task.FromResult(OnlineAuthorization.Grant(6, "Neal Caffrey"));
        }));
        if (withSink)
        {
            builder.Services.AddControlIdRawCallbackSink<RecordingSink>();
        }

        if (configure is not null)
        {
            builder.Services.Configure(configure);
        }

        _app = builder.Build();
        _app.MapControlIdOnline(prefix).AllowAnonymousControlIdCallbacks();
        await _app.StartAsync();
        return _app.GetTestClient();
    }

    private static ByteArrayContent NoContentType(string text) => new(Encoding.UTF8.GetBytes(text));

    private static FormUrlEncodedContent Card() =>
        new(new[] { new KeyValuePair<string, string>("device_id", "1"), new KeyValuePair<string, string>("card_value", "123") });

    // --- RawBody ---

    [Fact]
    public async Task RawBody_carries_the_received_body_as_text()
    {
        var http = await StartAsync();

        var response = await http.PostAsync("/api/new_card.fcgi?x=1", Card());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var card = Assert.IsType<CardEvent>(Assert.Single(_recorder.Events));
        Assert.Equal(CardForm, card.RawBody);
    }

    [Fact]
    public void RawBody_is_empty_when_the_event_does_not_come_from_a_request()
    {
        var values = new[] { new KeyValuePair<string, string>("card_value", "1") };

        Assert.Equal(string.Empty, OnlineEvents.Parse("new_card", values)!.RawBody);
        Assert.Equal(string.Empty, OnlineEvents.Parse("new_card", values, null, null)!.RawBody);
        Assert.Equal("abc", OnlineEvents.Parse("new_card", values, null, "abc")!.RawBody);
        Assert.Null(OnlineEvents.Parse("outra_rota", values, null, "abc"));
    }

    // --- OnFailedAsync nas falhas tratadas ---

    [Fact]
    public async Task Handler_that_throws_reaches_OnFailedAsync_once_and_the_fallback_is_kept()
    {
        var http = await StartAsync((_, _) => throw new InvalidOperationException("banco fora do ar"), withSink: true);

        var response = await http.PostAsync("/api/new_card.fcgi?x=1", Card());

        AssertDefaultFallback(await ResultAsync(response));
        var (request, exception) = Assert.Single(_recorder.Failures);
        Assert.IsType<InvalidOperationException>(exception);
        Assert.Equal("/api/new_card.fcgi", request.Path);
        Assert.Equal(CardForm, Encoding.UTF8.GetString(request.Body));
        Assert.Single(_recorder.Received);
    }

    [Fact]
    public async Task Handler_that_faults_asynchronously_reaches_OnFailedAsync()
    {
        var http = await StartAsync(
            async (_, _) =>
            {
                await Task.Yield();
                throw new TimeoutException("consulta lenta");
            },
            withSink: true);

        var response = await http.PostAsync("/api/new_card.fcgi", Card());

        AssertDefaultFallback(await ResultAsync(response));
        Assert.IsType<TimeoutException>(Assert.Single(_recorder.Failures).Exception);
    }

    [Fact]
    public async Task Unreadable_body_reaches_OnFailedAsync_and_the_fallback_is_kept()
    {
        var http = await StartAsync(withSink: true);
        var content = new ByteArrayContent(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 });
        content.Headers.ContentType = new MediaTypeHeaderValue("multipart/form-data");

        var response = await http.PostAsync("/api/new_card.fcgi?device_id=1", content);

        AssertDefaultFallback(await ResultAsync(response));
        var (request, exception) = Assert.Single(_recorder.Failures);
        Assert.NotNull(exception);
        Assert.Equal(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }, request.Body);
        Assert.Empty(_recorder.Events);
    }

    [Fact]
    public async Task OnFailedAsync_is_not_called_on_success_null_or_timeout()
    {
        var http = await StartAsync(withSink: true);
        Assert.Equal(HttpStatusCode.OK, (await http.PostAsync("/api/new_card.fcgi", Card())).StatusCode);
        await _app!.DisposeAsync();
        _app = null;

        http = await StartAsync((_, _) => Task.FromResult<OnlineAuthorization>(null!), withSink: true);
        AssertDefaultFallback(await ResultAsync(await http.PostAsync("/api/new_card.fcgi", Card())));
        await _app!.DisposeAsync();
        _app = null;

        http = await StartAsync(
            (_, token) => Task.Delay(Timeout.InfiniteTimeSpan, token).ContinueWith(_ => OnlineAuthorization.Deny(), TaskScheduler.Default),
            o => o.DecisionTimeout = TimeSpan.FromMilliseconds(100),
            withSink: true);
        AssertDefaultFallback(await ResultAsync(await http.PostAsync("/api/new_card.fcgi", Card())));

        Assert.Empty(_recorder.Failures);
    }

    [Fact]
    public async Task Sink_that_throws_in_OnFailedAsync_does_not_change_the_response()
    {
        _recorder.ThrowOnFailed = true;
        var http = await StartAsync((_, _) => throw new InvalidOperationException("falha"), withSink: true);

        var response = await http.PostAsync("/api/new_card.fcgi", Card());

        AssertDefaultFallback(await ResultAsync(response));
        Assert.Single(_recorder.Failures);
    }

    [Fact]
    public async Task Handler_that_throws_without_a_sink_keeps_the_fallback()
    {
        var http = await StartAsync((_, _) => throw new InvalidOperationException("falha"));

        AssertDefaultFallback(await ResultAsync(await http.PostAsync("/api/new_card.fcgi", Card())));
    }

    // --- DecisionTimeout infinito: coberto em OnlineFallbackTests.Infinite_deadline_waits_for_the_handler ---

    // --- ParseFormWithoutContentType ---

    [Fact]
    public async Task Form_without_content_type_is_binary_by_default()
    {
        var http = await StartAsync();

        var response = await http.PostAsync("/api/new_card.fcgi", NoContentType(CardForm));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var card = Assert.IsType<CardEvent>(Assert.Single(_recorder.Events));
        Assert.Null(card.DeviceId);
        Assert.Null(card.CardValue);
        Assert.Equal(CardForm, card.RawBody);
    }

    [Fact]
    public async Task Form_without_content_type_is_parsed_when_the_option_is_on()
    {
        var http = await StartAsync(configure: o => o.ParseFormWithoutContentType = true);

        var response = await http.PostAsync("/api/new_card.fcgi", NoContentType(CardForm));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var card = Assert.IsType<CardEvent>(Assert.Single(_recorder.Events));
        Assert.Equal(1, card.DeviceId);
        Assert.Equal(123, card.CardValue);
    }

    [Fact]
    public async Task Option_does_not_touch_binary_bodies_or_bodies_with_a_content_type()
    {
        var http = await StartAsync(configure: o => o.ParseFormWithoutContentType = true);
        var binary = new byte[] { 10, 20, 30, 40 };

        await http.PostAsync("/api/new_biometric_image.fcgi?device_id=1&width=2&height=2", new ByteArrayContent(binary));
        var typed = new ByteArrayContent(Encoding.UTF8.GetBytes("a=b"));
        typed.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        await http.PostAsync("/api/new_biometric_image.fcgi?device_id=1&width=2&height=2", typed);

        Assert.Collection(
            _recorder.Events,
            e => Assert.Equal(binary, Assert.IsType<BiometricEvent>(e).Data),
            e => Assert.Equal("a=b", Encoding.UTF8.GetString(Assert.IsType<BiometricEvent>(e).Data)));
    }

    // --- AdditionalIdentificationRoutes ---

    [Fact]
    public async Task Extra_route_is_not_mapped_by_default()
    {
        var http = await StartAsync(prefix: "/");

        var response = await http.PostAsync("/api/notification/catra_event", Card());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(_recorder.Events);
    }

    [Fact]
    public async Task Extra_route_uses_the_identification_handler()
    {
        var http = await StartAsync(
            configure: o =>
            {
                o.AdditionalIdentificationRoutes.Add("api/notification/catra_event");
                o.AdditionalIdentificationRoutes.Add("/api/notification/catra_event/");
                o.AdditionalIdentificationRoutes.Add(" ");
            },
            prefix: "/");

        var response = await http.PostAsync("/api/notification/catra_event", new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("device_id", "1"),
            new KeyValuePair<string, string>("user_id", "6"),
        }));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((int)AccessEventType.AccessGranted, json.RootElement.GetProperty("result").GetProperty("event").GetInt32());
        var user = Assert.IsType<UserIdentifiedEvent>(Assert.Single(_recorder.Events));
        Assert.Equal(6, user.UserId);
        Assert.Equal("device_id=1&user_id=6", user.RawBody);
    }

    [Fact]
    public async Task Extra_route_reaches_the_raw_sink_like_the_others()
    {
        var http = await StartAsync(
            (_, _) => throw new InvalidOperationException("falha"),
            o => o.AdditionalIdentificationRoutes.Add("api/notification/catra_event"),
            withSink: true,
            prefix: "/");

        var response = await http.PostAsync("/api/notification/catra_event", Card());

        AssertDefaultFallback(await ResultAsync(response));
        Assert.Single(_recorder.Received);
        Assert.Equal("/api/notification/catra_event", Assert.Single(_recorder.Failures).Request.Path);
    }

    // --- NoCacheHeaders ---

    [Fact]
    public async Task Responses_have_no_cache_headers_by_default()
    {
        var http = await StartAsync();

        var identification = await http.PostAsync("/api/new_card.fcgi", Card());
        var alive = await http.GetAsync("/api/device_is_alive.fcgi");

        foreach (var response in new[] { identification, alive })
        {
            Assert.Null(response.Headers.CacheControl);
            Assert.NotEqual(true, response.Headers.ConnectionClose);
        }
    }

    [Fact]
    public async Task No_cache_headers_are_added_to_every_online_response()
    {
        var http = await StartAsync(configure: o => o.NoCacheHeaders = true);

        var identification = await http.PostAsync("/api/new_card.fcgi", Card());
        var alive = await http.GetAsync("/api/device_is_alive.fcgi");
        var image = await http.GetAsync("/api/user_get_image.fcgi?user_id=7");

        foreach (var response in new[] { identification, alive, image })
        {
            Assert.True(response.Headers.CacheControl?.NoStore);
            Assert.True(response.Headers.ConnectionClose);
        }
    }

    // --- UserImageNotFoundStatus ---

    [Fact]
    public async Task Missing_user_image_answers_404_by_default()
    {
        var http = await StartAsync();

        var response = await http.GetAsync("/api/user_get_image.fcgi?user_id=7");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Missing_user_image_answers_the_configured_status()
    {
        var http = await StartAsync(configure: o => o.UserImageNotFoundStatus = 204);

        var response = await http.GetAsync("/api/user_get_image.fcgi?user_id=7");
        var invalid = await http.GetAsync("/api/user_get_image.fcgi");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(199)]
    [InlineData(600)]
    public void User_image_status_must_be_a_real_status(int status)
    {
        var options = new ControlIdOnlineOptions();

        Assert.Equal(404, options.UserImageNotFoundStatus);
        Assert.Throws<ArgumentOutOfRangeException>(() => options.UserImageNotFoundStatus = status);
    }

    // --- DeviceIsAliveGetBody ---

    [Fact]
    public async Task Alive_get_answers_empty_ok_by_default()
    {
        var http = await StartAsync();

        var response = await http.GetAsync("/api/device_is_alive.fcgi");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(string.Empty, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Alive_get_answers_the_configured_text_and_post_stays_empty()
    {
        var http = await StartAsync(configure: o => o.DeviceIsAliveGetBody = "HTTP status code OK");

        var get = await http.GetAsync("/api/device_is_alive.fcgi");
        var post = await http.PostAsync("/api/device_is_alive.fcgi", new StringContent("{}", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        Assert.Equal("HTTP status code OK", await get.Content.ReadAsStringAsync());
        Assert.Equal("text/plain", get.Content.Headers.ContentType?.MediaType);
        Assert.Equal(HttpStatusCode.OK, post.StatusCode);
        Assert.Equal(string.Empty, await post.Content.ReadAsStringAsync());
    }

    // --- Padrões ---

    [Fact]
    public void Defaults_keep_the_previous_behavior()
    {
        var options = new ControlIdOnlineOptions();

        Assert.False(options.ParseFormWithoutContentType);
        Assert.Empty(options.AdditionalIdentificationRoutes);
        Assert.False(options.NoCacheHeaders);
        Assert.Equal(404, options.UserImageNotFoundStatus);
        Assert.Null(options.DeviceIsAliveGetBody);
        Assert.Equal(ControlIdOnlineOptions.DefaultDecisionTimeout, options.DecisionTimeout);
    }

    [Fact]
    public void Decision_timeout_accepts_the_infinite_time_span()
    {
        var options = new ControlIdOnlineOptions { DecisionTimeout = Timeout.InfiniteTimeSpan };

        Assert.Equal(Timeout.InfiniteTimeSpan, options.DecisionTimeout);
        Assert.Throws<ArgumentOutOfRangeException>(() => options.DecisionTimeout = TimeSpan.Zero);
    }

    private static async Task<JsonElement> ResultAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("result").Clone();
    }

    private static void AssertDefaultFallback(JsonElement result)
    {
        Assert.Equal((int)AccessEventType.AccessDenied, result.GetProperty("event").GetInt32());
        Assert.Equal("Sistema indisponível", result.GetProperty("message").GetString());
    }

    public async ValueTask DisposeAsync()
    {
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }
    }

    private sealed class Recorder
    {
        public ConcurrentQueue<OnlineIdentificationEvent> Events { get; } = new();

        public ConcurrentQueue<ControlIdRawRequest> ReceivedQueue { get; } = new();

        public ConcurrentQueue<(ControlIdRawRequest Request, Exception Exception)> FailureQueue { get; } = new();

        public IReadOnlyCollection<ControlIdRawRequest> Received => ReceivedQueue.ToArray();

        public IReadOnlyCollection<(ControlIdRawRequest Request, Exception Exception)> Failures => FailureQueue.ToArray();

        public bool ThrowOnFailed { get; set; }
    }

    private sealed class RecordingSink : IControlIdRawCallbackSink
    {
        private readonly Recorder _recorder;

        public RecordingSink(Recorder recorder) => _recorder = recorder;

        public Task OnReceivedAsync(ControlIdRawRequest request, CancellationToken cancellationToken)
        {
            _recorder.ReceivedQueue.Enqueue(request);
            return Task.CompletedTask;
        }

        public Task OnFailedAsync(ControlIdRawRequest request, Exception exception, CancellationToken cancellationToken)
        {
            _recorder.FailureQueue.Enqueue((request, exception));
            return _recorder.ThrowOnFailed ? throw new InvalidOperationException("sink falhou") : Task.CompletedTask;
        }
    }
}
#endif
