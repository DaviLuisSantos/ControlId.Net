using ControlId.Access;

namespace ControlId.Net.IntegrationTests;

/// <summary>
/// O iDFace 6.9.12 recusa criar usuário sem <c>registration</c> ("NOT NULL constraint failed"); o simulador agora faz o
/// mesmo, e a biblioteca precisa criar pessoas que só têm id e nome.
/// </summary>
public sealed class UserRegistrationEndToEndTests
{
    private static ControlIdDeviceOptions Options(RunningSimulator sim) => new()
    {
        BaseAddress = sim.BaseAddress,
        Login = "admin",
        Password = "admin",
        Timeout = TimeSpan.FromSeconds(10),
    };

    [Fact]
    public async Task The_simulator_refuses_a_user_created_without_registration_like_the_device()
    {
        await using var sim = await RunningSimulator.StartAsync();
        using var device = new AccessClient(Options(sim));

        var error = await Assert.ThrowsAsync<ControlIdDeviceErrorException>(
            () => device.SendAsync<System.Text.Json.JsonElement>(
                "create_objects.fcgi", new { @object = "users", values = new[] { new { id = 50, name = "Sem matrícula" } } }));

        Assert.Contains("users.registration", error.Message);
    }

    [Fact]
    public async Task CreateUserAsync_creates_a_user_that_has_only_an_id_and_a_name()
    {
        await using var sim = await RunningSimulator.StartAsync();
        using var device = new AccessClient(Options(sim));

        await device.CreateUserAsync(new AccessUser { Id = 50, Name = "Sem matrícula" });

        Assert.Equal(string.Empty, (await device.GetUsersAsync()).Single(u => u.Id == 50).Registration);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SyncUsersAsync_and_the_upsert_create_people_without_registration(bool nativeUpsert)
    {
        await using var sim = await RunningSimulator.StartAsync(o => { if (!nativeUpsert) { o.DisabledCommands.Add("create_or_modify_objects"); } });
        using var device = new AccessClient(Options(sim));

        var results = await device.SyncUsersAsync(new[] { new DesiredUser { Id = 60, Name = "A" }, new DesiredUser { Id = 61, Name = "B" } });
        var upsert = await device.CreateOrModifyObjectsAsync("users", new[] { new { id = 62, name = "C" } });

        Assert.All(results, r => Assert.Equal(UserSyncStatus.Created, r.Status));
        Assert.Equal(1, upsert);
        Assert.Equal(new long[] { 60, 61, 62 }, (await device.GetUsersAsync()).Where(u => u.Id >= 60).Select(u => u.Id ?? 0).OrderBy(i => i));
    }
}
