using System.Net;
using ControlId.Access;

namespace ControlId.Tests;

/// <summary>
/// <c>ThrowOnErrorInSuccessBody</c> e <c>ThrowOnMissingObjectKey</c>: cada padrão mantém o comportamento anterior
/// (2xx com <c>error</c> e chave ausente não lançam) e cada opção ligada lança.
/// </summary>
public class TransportCompatibilityOptionsTests
{
    private const string ErrorBody = """{"error":"Invalid parameter"}""";

    private static ControlIdDeviceOptions Options(Action<ControlIdDeviceOptions>? configure = null)
    {
        var options = new ControlIdDeviceOptions { BaseAddress = new Uri("http://10.0.0.5"), Login = "admin", Password = "secret" };
        configure?.Invoke(options);
        return options;
    }

    private static FakeDeviceHandler Device(string endpoint, string body)
    {
        var device = new FakeDeviceHandler().OnJson("login.fcgi", """{"session":"s"}""");
        return device.OnJson(endpoint, body);
    }

    // --- ThrowOnErrorInSuccessBody ---

    [Fact]
    public void ThrowOnErrorInSuccessBody_defaults_to_false() => Assert.False(Options().ThrowOnErrorInSuccessBody);

    [Fact]
    public async Task Error_in_a_success_body_is_ignored_by_default()
    {
        var device = Device("destroy_objects.fcgi", ErrorBody);
        using var client = new AccessClient(Options(), device.CreateClient());

        var removed = await client.DestroyObjectsAsync("users", new { });

        Assert.Equal(0, removed);
    }

    [Fact]
    public async Task Error_in_a_success_body_throws_with_the_option()
    {
        var device = Device("destroy_objects.fcgi", ErrorBody);
        using var client = new AccessClient(Options(o => o.ThrowOnErrorInSuccessBody = true), device.CreateClient());

        var ex = await Assert.ThrowsAsync<ControlIdDeviceErrorException>(() => client.DestroyObjectsAsync("users", new { }));

        Assert.Equal("Invalid parameter", ex.DeviceMessage);
        Assert.Equal(HttpStatusCode.OK, ex.StatusCode);
        Assert.Equal(ErrorBody, ex.ResponseBody);
    }

    [Fact]
    public async Task A_success_body_without_error_does_not_throw_with_the_option()
    {
        var device = Device("destroy_objects.fcgi", """{"changes":1}""");
        using var client = new AccessClient(Options(o => o.ThrowOnErrorInSuccessBody = true), device.CreateClient());

        Assert.Equal(1, await client.DestroyObjectsAsync("users", new { }));
    }

    [Fact]
    public async Task A_session_error_still_relogs_before_the_option_applies()
    {
        var device = new FakeDeviceHandler()
            .OnJson("login.fcgi", """{"session":"old"}""")
            .OnJson("login.fcgi", """{"session":"new"}""")
            .OnJson("destroy_objects.fcgi", """{"error":"Invalid session"}""")
            .OnJson("destroy_objects.fcgi", """{"changes":2}""");
        using var client = new AccessClient(Options(o => o.ThrowOnErrorInSuccessBody = true), device.CreateClient());

        Assert.Equal(2, await client.DestroyObjectsAsync("users", new { }));
        Assert.Equal(2, device.RequestsTo("login.fcgi").Count());
    }

    [Fact]
    public async Task A_session_error_that_persists_after_the_relogin_throws_with_the_option()
    {
        var device = new FakeDeviceHandler()
            .OnJson("login.fcgi", """{"session":"old"}""")
            .OnJson("login.fcgi", """{"session":"new"}""")
            .OnJson("destroy_objects.fcgi", """{"error":"Invalid session"}""")
            .OnJson("destroy_objects.fcgi", """{"error":"Invalid session"}""");
        using var client = new AccessClient(Options(o => o.ThrowOnErrorInSuccessBody = true), device.CreateClient());

        await Assert.ThrowsAsync<ControlIdDeviceErrorException>(() => client.DestroyObjectsAsync("users", new { }));
    }

    // --- ThrowOnMissingObjectKey ---

    [Fact]
    public void ThrowOnMissingObjectKey_defaults_to_false() => Assert.False(Options().ThrowOnMissingObjectKey);

    [Fact]
    public async Task Missing_object_key_is_an_empty_list_by_default()
    {
        var device = Device("load_objects.fcgi", """{"x":[]}""");
        using var client = new AccessClient(Options(), device.CreateClient());

        Assert.Empty(await client.GetUsersAsync());
    }

    [Fact]
    public async Task Missing_object_key_throws_with_the_option_and_carries_the_body()
    {
        var device = Device("load_objects.fcgi", """{"x":[]}""");
        using var client = new AccessClient(Options(o => o.ThrowOnMissingObjectKey = true), device.CreateClient());

        var ex = await Assert.ThrowsAsync<ControlIdUnexpectedResponseException>(() => client.GetUsersAsync());

        Assert.Equal("""{"x":[]}""", ex.ResponseBody);
        Assert.Equal(HttpStatusCode.OK, ex.StatusCode);
    }

    [Fact]
    public async Task A_value_that_is_not_a_list_already_throws_regardless_of_the_option()
    {
        var device = Device("load_objects.fcgi", """{"x":"texto"}""");
        using var client = new AccessClient(Options(), device.CreateClient());

        var ex = await Assert.ThrowsAsync<ControlIdException>(() => client.GetUsersAsync());

        Assert.Contains("Resposta inválida", ex.Message);
    }

    [Fact]
    public async Task Legitimate_empty_list_stays_empty_with_the_option()
    {
        var device = Device("load_objects.fcgi", """{"users":[]}""");
        using var client = new AccessClient(Options(o => o.ThrowOnMissingObjectKey = true), device.CreateClient());

        Assert.Empty(await client.GetUsersAsync());
    }

    [Fact]
    public async Task Present_key_is_returned_with_the_option()
    {
        var device = Device("load_objects.fcgi", """{"users":[{"id":7,"name":"Walter White"}]}""");
        using var client = new AccessClient(Options(o => o.ThrowOnMissingObjectKey = true), device.CreateClient());

        Assert.Equal(7, Assert.Single(await client.GetUsersAsync()).Id);
    }
}
