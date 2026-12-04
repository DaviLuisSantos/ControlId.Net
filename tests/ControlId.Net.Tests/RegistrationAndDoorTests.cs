using System.Net;
using System.Text.Json;
using ControlId.Access;

namespace ControlId.Tests;

/// <summary>
/// Dois comportamentos vistos num iDFace 6.9.12 real: criar usuário sem <c>registration</c> é recusado pelo banco do
/// equipamento, e a ação <c>door</c> é aceita mas não abre nada (quem abre é <c>sec_box</c>).
/// </summary>
public class RegistrationAndDoorTests
{
    private static readonly ControlIdDeviceOptions Options = new()
    {
        BaseAddress = new Uri("http://10.0.0.5"),
        Login = "admin",
        Password = "admin",
    };

    private static FakeDeviceHandler LoggedDevice() => new FakeDeviceHandler().OnJson("login.fcgi", """{"session":"s"}""");

    private static JsonElement FirstValue(FakeDeviceHandler device, string endpoint)
    {
        using var doc = JsonDocument.Parse(device.RequestsTo(endpoint).Single().Body);
        return doc.RootElement.GetProperty("values")[0].Clone();
    }

    [Fact]
    public async Task Creating_a_user_without_registration_sends_an_empty_one()
    {
        var device = LoggedDevice().OnJson("create_objects.fcgi", """{"ids":[7]}""");
        using var client = new AccessClient(Options, device.CreateClient());

        await client.CreateUserAsync(new AccessUser { Id = 7, Name = "Ana" });

        var user = FirstValue(device, "create_objects.fcgi");
        Assert.Equal(string.Empty, user.GetProperty("registration").GetString());
        Assert.Equal("Ana", user.GetProperty("name").GetString());
    }

    [Fact]
    public async Task Creating_a_user_keeps_the_registration_that_was_given()
    {
        var device = LoggedDevice().OnJson("create_objects.fcgi", """{"ids":[7]}""");
        using var client = new AccessClient(Options, device.CreateClient());

        await client.CreateUserAsync(new AccessUser { Id = 7, Name = "Ana", Registration = "A7" });

        Assert.Equal("A7", FirstValue(device, "create_objects.fcgi").GetProperty("registration").GetString());
    }

    [Fact]
    public async Task Creating_users_from_anonymous_objects_also_gets_the_default()
    {
        var device = LoggedDevice().OnJson("create_objects.fcgi", """{"ids":[1,2]}""");
        using var client = new AccessClient(Options, device.CreateClient());

        await client.CreateObjectsAsync("users", new object[] { new { id = 1, name = "a" }, new { id = 2, name = "b", registration = "R2" } });

        using var doc = JsonDocument.Parse(device.RequestsTo("create_objects.fcgi").Single().Body);
        var values = doc.RootElement.GetProperty("values");
        Assert.Equal(string.Empty, values[0].GetProperty("registration").GetString());
        Assert.Equal("R2", values[1].GetProperty("registration").GetString());
    }

    [Fact]
    public void The_Push_create_command_gets_the_same_default()
    {
        var command = ControlId.Access.Push.PushCommand.CreateObjects("users", new[] { new { id = 1, name = "a" } });

        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(command.Body));
        Assert.Equal(string.Empty, doc.RootElement.GetProperty("values")[0].GetProperty("registration").GetString());
    }

    [Fact]
    public async Task Other_objects_are_sent_as_they_are()
    {
        var device = LoggedDevice().OnJson("create_objects.fcgi", """{"ids":[1]}""");
        using var client = new AccessClient(Options, device.CreateClient());

        await client.CreateObjectsAsync("cards", new[] { new AccessCard { UserId = 1, Value = 99 } });

        Assert.False(FirstValue(device, "create_objects.fcgi").TryGetProperty("registration", out _));
    }

    [Fact]
    public async Task Modifying_a_user_never_sends_a_registration_that_was_not_given()
    {
        var device = LoggedDevice().OnJson("modify_objects.fcgi", """{"changes":1}""");
        using var client = new AccessClient(Options, device.CreateClient());

        await client.ModifyObjectsAsync("users", new { name = "Novo" }, new { users = new { id = 7 } });

        Assert.DoesNotContain("registration", device.RequestsTo("modify_objects.fcgi").Single().Body);
    }

    [Fact]
    public async Task OpenDoor_uses_the_door_action_on_relay_devices()
    {
        var device = LoggedDevice()
            .OnJson("doors_state.fcgi", """{"doors":[{"id":1,"open":false}]}""")
            .OnJson("execute_actions.fcgi", "");
        using var client = new AccessClient(Options, device.CreateClient());

        await client.OpenDoorAsync(1);

        Assert.Equal("""{"actions":[{"action":"door","parameters":"door=1"}]}""", device.RequestsTo("execute_actions.fcgi").Single().Body);
    }

    [Fact]
    public async Task OpenDoor_uses_the_sec_box_action_on_SecBox_devices_and_asks_only_once()
    {
        var device = LoggedDevice()
            .OnJson("doors_state.fcgi", """{"sec_boxes":[{"id":122641794705383434,"open":false},{"id":65793,"open":false}]}""")
            .OnJson("execute_actions.fcgi", "")
            .OnJson("execute_actions.fcgi", "");
        using var client = new AccessClient(Options, device.CreateClient());

        await client.OpenDoorAsync();
        await client.OpenDoorAsync(1);

        Assert.Single(device.RequestsTo("doors_state.fcgi"));
        var bodies = device.RequestsTo("execute_actions.fcgi").Select(r => r.Body).ToList();
        Assert.Equal(2, bodies.Count);
        Assert.All(bodies, b => Assert.Equal("""{"actions":[{"action":"sec_box","parameters":"id=65793, reason=3"}]}""", b));
    }

    [Fact]
    public async Task OpenDoor_recognizes_a_SecBox_device_without_relay_by_the_error_it_answers()
    {
        var device = LoggedDevice()
            .On("doors_state.fcgi", HttpStatusCode.BadRequest, """{"error":"Sec Box count message parameter is invalid","code":1}""")
            .OnJson("execute_actions.fcgi", "");
        using var client = new AccessClient(Options, device.CreateClient());

        await client.OpenDoorAsync();

        Assert.Contains("sec_box", device.RequestsTo("execute_actions.fcgi").Single().Body);
    }

    [Fact]
    public async Task OpenDoor_on_a_SecBox_device_refuses_other_door_numbers_without_sending_anything()
    {
        var device = LoggedDevice().OnJson("doors_state.fcgi", """{"sec_boxes":[{"id":65793,"open":false}]}""");
        using var client = new AccessClient(Options, device.CreateClient());

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.OpenDoorAsync(2));

        Assert.Empty(device.RequestsTo("execute_actions.fcgi"));
    }

    [Fact]
    public async Task OpenDoor_keeps_the_door_action_when_the_device_does_not_say_what_it_is()
    {
        var device = LoggedDevice()
            .On("doors_state.fcgi", HttpStatusCode.BadRequest, """{"error":"alguma outra falha","code":1}""")
            .OnJson("execute_actions.fcgi", "");
        using var client = new AccessClient(Options, device.CreateClient());

        await client.OpenDoorAsync(3);

        Assert.Equal("""{"actions":[{"action":"door","parameters":"door=3"}]}""", device.RequestsTo("execute_actions.fcgi").Single().Body);
    }
}
