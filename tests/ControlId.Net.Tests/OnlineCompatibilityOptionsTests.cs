#if NET8_0_OR_GREATER
using System.Net;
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
/// <c>TreatInvalidUserImageRequestAsNotFound</c>, <c>EnabledRoutes</c>, <c>IdentificationResponseCharset</c> e os
/// identificadores em texto (<c>UserIdText</c>, <c>PortalIdText</c>) do modo online; os padrões mantêm o comportamento anterior.
/// </summary>
[Collection("OnlineFallbackMetrics")] // o contador de fallback é global ao processo
public sealed class OnlineCompatibilityOptionsTests : IAsyncDisposable
{
    private WebApplication? _app;

    private async Task<HttpClient> StartAsync(
        Action<ControlIdOnlineOptions>? configure = null,
        Func<OnlineIdentificationEvent, OnlineAuthorization>? authorize = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddControlIdOnline((e, _) => Task.FromResult(authorize?.Invoke(e) ?? OnlineAuthorization.Grant(6, "Neal Caffrey")));
        if (configure is not null)
        {
            builder.Services.Configure(configure);
        }

        _app = builder.Build();
        _app.MapControlIdOnline("/api").AllowAnonymousControlIdCallbacks();
        await _app.StartAsync();
        return _app.GetTestClient();
    }

    private static FormUrlEncodedContent Card() =>
        new(new[] { new KeyValuePair<string, string>("device_id", "1"), new KeyValuePair<string, string>("card_value", "123") });

    // --- TreatInvalidUserImageRequestAsNotFound ---

    [Fact]
    public async Task Invalid_user_image_request_is_a_400_by_default()
    {
        var http = await StartAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await http.GetAsync("/api/user_get_image.fcgi")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await http.GetAsync("/api/user_get_image.fcgi?user_id=abc")).StatusCode);
    }

    [Fact]
    public async Task Invalid_user_image_request_uses_the_not_found_status_with_the_option()
    {
        var http = await StartAsync(o => { o.TreatInvalidUserImageRequestAsNotFound = true; o.UserImageNotFoundStatus = 204; });

        Assert.Equal(HttpStatusCode.NoContent, (await http.GetAsync("/api/user_get_image.fcgi")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await http.GetAsync("/api/user_get_image.fcgi?user_id=abc")).StatusCode);
    }

    // --- EnabledRoutes ---

    [Fact]
    public async Task All_routes_are_mapped_by_default()
    {
        var http = await StartAsync();

        Assert.Equal(HttpStatusCode.OK, (await http.PostAsync("/api/new_card.fcgi", Card())).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/session_is_valid.fcgi")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await http.PostAsync("/api/new_rex_log.fcgi", new StringContent("{}"))).StatusCode);
    }

    [Fact]
    public async Task Routes_outside_EnabledRoutes_answer_404()
    {
        var http = await StartAsync(o => o.EnabledRoutes = new[] { "new_user_identified", "device_is_alive.fcgi", "USER_GET_IMAGE" });

        Assert.Equal(HttpStatusCode.OK, (await http.PostAsync("/api/new_user_identified.fcgi", Card())).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/device_is_alive.fcgi")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await http.GetAsync("/api/user_get_image.fcgi")).StatusCode); // mapeada (sem user_id)
        Assert.Equal(HttpStatusCode.NotFound, (await http.PostAsync("/api/new_card.fcgi", Card())).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync("/api/session_is_valid.fcgi")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await http.PostAsync("/api/new_rex_log.fcgi", new StringContent("{}"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await http.PostAsync("/api/card_create.fcgi", new StringContent("{}"))).StatusCode);
    }

    [Fact]
    public async Task Empty_EnabledRoutes_maps_nothing_but_the_additional_routes()
    {
        var http = await StartAsync(o =>
        {
            o.EnabledRoutes = Array.Empty<string>();
            o.AdditionalIdentificationRoutes.Add("notification/catra_event");
        });

        Assert.Equal(HttpStatusCode.NotFound, (await http.PostAsync("/api/new_card.fcgi", Card())).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await http.PostAsync("/api/notification/catra_event", Card())).StatusCode);
    }

    [Fact]
    public async Task Unknown_name_in_EnabledRoutes_fails_when_mapping()
    {
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => StartAsync(o => o.EnabledRoutes = new[] { "new_cardd" }));

        Assert.Contains("new_cardd", ex.Message);
    }

    // --- IdentificationResponseCharset ---

    [Fact]
    public async Task Identification_content_type_has_no_charset_by_default()
    {
        var http = await StartAsync();

        var response = await http.PostAsync("/api/new_card.fcgi", Card());

        Assert.Equal("application/json", response.Content.Headers.ContentType?.ToString());
    }

    [Fact]
    public async Task Identification_content_type_carries_the_charset_with_the_option()
    {
        var http = await StartAsync(o => o.IdentificationResponseCharset = true);

        var response = await http.PostAsync("/api/new_card.fcgi", Card());

        Assert.Equal("application/json; charset=utf-8", response.Content.Headers.ContentType?.ToString());
    }

    // --- UserIdText e PortalIdText ---

    [Fact]
    public void Response_json_is_unchanged_without_the_text_ids()
    {
        var authorization = OnlineAuthorization.Grant(6, "Neal Caffrey", DeviceAction.OpenDoor());
        authorization.UserImage = true;
        authorization.PortalId = 3;

        Assert.Equal(
            """{"result":{"event":7,"user_id":6,"user_name":"Neal Caffrey","user_image":true,"portal_id":3,"actions":[{"action":"door","parameters":"door=1"}]}}""",
            authorization.ToResponseJson());
    }

    [Fact]
    public void Non_numeric_user_id_and_empty_portal_id_are_written_as_strings()
    {
        var authorization = OnlineAuthorization.Deny(message: "NAO CADASTRADO");
        authorization.UserIdText = "A-17";
        authorization.PortalIdText = string.Empty;
        authorization.UserName = "";

        Assert.Equal(
            """{"result":{"event":6,"user_id":"A-17","user_name":"","portal_id":"","message":"NAO CADASTRADO"}}""",
            authorization.ToResponseJson());
    }

    [Fact]
    public void Numeric_text_ids_are_written_as_numbers_and_keep_the_key_order()
    {
        var authorization = OnlineAuthorization.Grant(null, "Neal", DeviceAction.OpenDoor());
        authorization.UserIdText = "42";
        authorization.PortalIdText = "1";
        authorization.UserImage = true;
        authorization.UserImageHash = "h";
        authorization.Message = "ok";

        Assert.Equal(
            """{"result":{"event":7,"user_id":42,"user_name":"Neal","user_image":true,"user_image_hash":"h","portal_id":1,"actions":[{"action":"door","parameters":"door=1"}],"message":"ok"}}""",
            authorization.ToResponseJson());
    }

    [Fact]
    public async Task Text_ids_reach_the_device_through_the_route()
    {
        var http = await StartAsync(authorize: _ =>
        {
            var authorization = OnlineAuthorization.Deny(message: "NAO CADASTRADO");
            authorization.UserIdText = "0";
            authorization.PortalIdText = "";
            return authorization;
        });

        var response = await http.PostAsync("/api/new_card.fcgi", Card());

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var result = json.RootElement.GetProperty("result");
        Assert.Equal(0, result.GetProperty("user_id").GetInt64());
        Assert.Equal(JsonValueKind.String, result.GetProperty("portal_id").ValueKind);
        Assert.Equal(string.Empty, result.GetProperty("portal_id").GetString());
    }

    public async ValueTask DisposeAsync()
    {
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }
    }
}
#endif
