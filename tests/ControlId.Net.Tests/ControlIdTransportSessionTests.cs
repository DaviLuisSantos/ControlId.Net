using System.Net;
using ControlId.Access;

namespace ControlId.Tests;

/// <summary>Sessão expirada avisada pelo corpo (não só pelo 401) e resposta 2xx que não é JSON.</summary>
public class ControlIdTransportSessionTests
{
    private const string InvalidSession = """{"error":"Invalid session"}""";

    private static readonly ControlIdDeviceOptions Options = new()
    {
        BaseAddress = new Uri("http://10.0.0.5"),
        Login = "admin",
        Password = "secret",
    };

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.BadRequest)]
    public async Task Relogs_once_when_the_body_reports_an_invalid_session(HttpStatusCode status)
    {
        var device = new FakeDeviceHandler()
            .OnJson("login.fcgi", """{"session":"old"}""")
            .OnJson("login.fcgi", """{"session":"new"}""")
            .On("load_objects.fcgi", status, InvalidSession)
            .OnJson("load_objects.fcgi", """{"users":[{"id":7,"name":"Walter White"}]}""");

        using var client = new AccessClient(Options, device.CreateClient());

        var users = await client.GetUsersAsync();

        Assert.Equal(7, Assert.Single(users).Id);
        Assert.Equal(2, device.RequestsTo("login.fcgi").Count());
        Assert.Equal(2, device.RequestsTo("load_objects.fcgi").Count());
        Assert.Equal("?session=old", device.RequestsTo("load_objects.fcgi").First().Uri.Query);
        Assert.Equal("?session=new", device.RequestsTo("load_objects.fcgi").Last().Uri.Query);
        Assert.Equal("new", client.Session);
    }

    [Fact]
    public async Task Session_match_is_case_insensitive_and_looks_only_at_the_error_field()
    {
        var device = new FakeDeviceHandler()
            .OnJson("login.fcgi", """{"session":"old"}""")
            .OnJson("login.fcgi", """{"session":"new"}""")
            .On("load_objects.fcgi", HttpStatusCode.BadRequest, """{"error":"SESSION expired","code":3}""")
            .OnJson("load_objects.fcgi", """{"users":[]}""");

        using var client = new AccessClient(Options, device.CreateClient());

        await client.GetUsersAsync();

        Assert.Equal(2, device.RequestsTo("login.fcgi").Count());
    }

    [Fact]
    public async Task Does_not_loop_when_the_session_error_persists_after_the_relogin()
    {
        var device = new FakeDeviceHandler()
            .OnJson("login.fcgi", """{"session":"s"}""")
            .On("create_objects.fcgi", HttpStatusCode.BadRequest, InvalidSession);

        using var client = new AccessClient(Options, device.CreateClient());

        var ex = await Assert.ThrowsAnyAsync<ControlIdException>(() => client.CreateUserAsync(new AccessUser { Name = "x" }));

        Assert.Equal(HttpStatusCode.BadRequest, ex.StatusCode);
        Assert.Equal(2, device.RequestsTo("login.fcgi").Count());
        Assert.Equal(2, device.RequestsTo("create_objects.fcgi").Count());
    }

    [Fact]
    public async Task An_error_without_session_does_not_relogin()
    {
        var device = new FakeDeviceHandler()
            .OnJson("login.fcgi", """{"session":"s"}""")
            .On("create_objects.fcgi", HttpStatusCode.BadRequest, """{"error":"constraint failed","code":5}""");

        using var client = new AccessClient(Options, device.CreateClient());

        var ex = await Assert.ThrowsAnyAsync<ControlIdException>(() => client.CreateUserAsync(new AccessUser { Name = "x" }));

        Assert.Equal(5, ex.DeviceErrorCode);
        Assert.Single(device.RequestsTo("login.fcgi"));
        Assert.Single(device.RequestsTo("create_objects.fcgi"));
    }

    [Fact]
    public async Task A_2xx_response_with_error_without_session_does_not_relogin()
    {
        var device = new FakeDeviceHandler()
            .OnJson("login.fcgi", """{"session":"s"}""")
            .OnJson("load_objects.fcgi", """{"error":"something else"}""");

        using var client = new AccessClient(Options, device.CreateClient());

        // O corpo não tem o formato de load_objects: o erro é de leitura, não de sessão.
        await Assert.ThrowsAnyAsync<ControlIdException>(() => client.GetUsersAsync());

        Assert.Single(device.RequestsTo("login.fcgi"));
        Assert.Single(device.RequestsTo("load_objects.fcgi"));
    }

    [Fact]
    public async Task Binary_and_empty_bodies_are_not_mistaken_for_session_errors()
    {
        var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x01 };
        var device = new FakeDeviceHandler()
            .OnJson("login.fcgi", """{"session":"s"}""")
            .OnBytes("user_get_image.fcgi", png, "image/png");

        using var client = new AccessClient(Options, device.CreateClient());

        var image = await client.GetUserImageAsync(1);

        Assert.Equal(png, image);
        Assert.Single(device.RequestsTo("login.fcgi"));
        Assert.Single(device.RequestsTo("user_get_image.fcgi"));
    }

    [Fact]
    public async Task A_2xx_html_response_throws_unexpected_response_with_the_body()
    {
        const string html = "<html><body>Portal do condominio</body></html>";
        var device = new FakeDeviceHandler()
            .OnJson("login.fcgi", """{"session":"s"}""")
            .OnJson("load_objects.fcgi", html);

        using var client = new AccessClient(Options, device.CreateClient());

        var ex = await Assert.ThrowsAsync<ControlIdUnexpectedResponseException>(() => client.GetUsersAsync());

        Assert.Equal(html, ex.ResponseBody);
        Assert.Equal(HttpStatusCode.OK, ex.StatusCode);
        Assert.IsAssignableFrom<ControlIdException>(ex);
    }

    [Fact]
    public async Task An_empty_2xx_body_is_still_accepted()
    {
        var device = new FakeDeviceHandler()
            .OnJson("login.fcgi", """{"session":"s"}""")
            .OnJson("load_objects.fcgi", string.Empty);

        using var client = new AccessClient(Options, device.CreateClient());

        Assert.Empty(await client.GetUsersAsync());
    }
}
