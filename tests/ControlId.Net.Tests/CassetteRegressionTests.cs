using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using ControlId.Access;
using ControlId.Access.Configuration;
using ControlId.Testing;

namespace ControlId.Tests;

/// <summary>
/// Reproduz, sem equipamento, cada cassete de <c>Cassettes/</c>. O cassete sintético cobre login e
/// <c>system_information</c> e serve de exemplo do formato; os <c>idface-6912-*</c> foram gravados num iDFace real
/// (firmware 6.9.12), só com dados fictícios. Todo arquivo novo precisa de um cenário abaixo, senão o
/// teste falha antes de tentar reproduzi-lo.
/// </summary>
public class CassetteRegressionTests
{
    private const string SyntheticCassette = "sintetico-login-system-information.json";

    private static readonly ControlIdDeviceOptions Options = new()
    {
        BaseAddress = new Uri("http://10.0.0.5"),
        Login = "admin",
        Password = "secret",
    };

    // Cada cassete tem um cenário: as chamadas que devem consumir as trocas gravadas, na ordem em que foram gravadas.
    private static readonly IReadOnlyDictionary<string, Func<AccessClient, ReplayHandler, Task>> Scenarios =
        new Dictionary<string, Func<AccessClient, ReplayHandler, Task>>(StringComparer.Ordinal)
        {
            [SyntheticCassette] = ReplayLoginAndSystemInformationAsync,
            ["idface-6912-objetos-acesso.json"] = ReplayAccessObjectsAsync,
            ["idface-6912-cartao.json"] = ReplayCardAsync,
            ["idface-6912-upsert.json"] = ReplayUpsertFallbackAsync,
            ["idface-6912-configuracao.json"] = ReplayConfigurationAsync,
        };

    private static string CassetteDirectory => Path.Combine(AppContext.BaseDirectory, "Cassettes");

    public static IEnumerable<object[]> CassetteFiles()
    {
        if (!Directory.Exists(CassetteDirectory))
        {
            return Array.Empty<object[]>();
        }

        return Directory.GetFiles(CassetteDirectory, "*.json")
            .Select(Path.GetFileName)
            .Where(name => name is not null)
            .Select(name => new object[] { name! })
            .OrderBy(row => (string)row[0], StringComparer.Ordinal)
            .ToArray();
    }

    [Fact]
    public void Every_cassette_has_a_scenario()
    {
        Assert.True(Directory.Exists(CassetteDirectory), "A pasta de cassetes não foi copiada para a saída: " + CassetteDirectory);

        var files = Directory.GetFiles(CassetteDirectory, "*.json")
            .Select(Path.GetFileName)
            .Where(name => name is not null)
            .Select(name => name!)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
        var scenarios = Scenarios.Keys.OrderBy(name => name, StringComparer.Ordinal).ToArray();

        Assert.Equal(scenarios, files, StringComparer.Ordinal);
    }

    [Theory]
    [MemberData(nameof(CassetteFiles))]
    public async Task Replays_cassette_without_the_device(string fileName)
    {
        Assert.True(
            Scenarios.TryGetValue(fileName, out var scenario),
            $"O cassete '{fileName}' não tem cenário em {nameof(CassetteRegressionTests)}; registre-o em {nameof(Scenarios)}.");

        var cassette = Cassette.Load(Path.Combine(CassetteDirectory, fileName));
        var replay = new ReplayHandler(cassette);
        var run = scenario!;

        using var http = new HttpClient(replay);
        using var client = new AccessClient(Options, http);

        await run(client, replay);

        Assert.Equal(0, replay.Remaining);
    }

    private static async Task ReplayLoginAndSystemInformationAsync(AccessClient client, ReplayHandler replay)
    {
        var information = await client.GetSystemInformationAsync();

        Assert.Equal("SINTETICO-0001", information.Serial);
        Assert.Equal("0.0.0-sintetico", information.Version);
        Assert.False(information.Online);
        Assert.Equal(1, information.Uptime?.Days ?? -1);
        Assert.Equal("192.0.2.10", information.Network?.Ip);
    }

    private static async Task ReplayAccessObjectsAsync(AccessClient client, ReplayHandler replay)
    {
        const long id = 9_000_700;

        await client.CreateGroupAsync(new AccessGroup { Id = id, Name = "Cassete grupo" });
        await client.CreateTimeZoneAsync(new AccessTimeZone { Id = id, Name = "Cassete horario" });
        var span = AccessTimeSpan.Weekdays(id, TimeSpan.FromHours(8), TimeSpan.FromHours(18));
        span.Id = id;
        await client.CreateTimeSpanAsync(span);
        await client.CreateAccessRuleAsync(new AccessRule { Id = id, Name = "Cassete regra", Type = AccessRuleType.Allow, Priority = 0 });
        await client.LinkAsync(AccessLink.GroupAccessRule(id, id));
        await client.LinkAsync(AccessLink.AccessRuleTimeZone(id, id));

        Assert.Single(await client.GetObjectsAsync<AccessGroup>(Where.Equal("groups", "id", id)));
        Assert.Single(await client.GetObjectsAsync<AccessTimeZone>(Where.Equal("time_zones", "id", id)));
        Assert.Single(await client.GetTimeSpansAsync(id));
        Assert.Single(await client.GetObjectsAsync<AccessRule>(Where.Equal("access_rules", "id", id)));

        Assert.True(await client.UnlinkAsync(AccessLink.AccessRuleTimeZone(id, id)));
        Assert.True(await client.UnlinkAsync(AccessLink.GroupAccessRule(id, id)));
        Assert.True(await client.DeleteAccessRuleAsync(id));
        Assert.True(await client.DeleteTimeSpanAsync(id));
        Assert.True(await client.DeleteTimeZoneAsync(id));
        Assert.True(await client.DeleteGroupAsync(id));
    }

    private static async Task ReplayCardAsync(AccessClient client, ReplayHandler replay)
    {
        const long id = 9_000_701;
        var number = CardNumber.FromFacility(250, 60701);

        await client.CreateUserAsync(new AccessUser { Id = id, Name = "Cassete cartao", Registration = "K701" });
        var cardId = await client.CreateCardAsync(new AccessCard { Id = id, UserId = id, Value = number });
        var card = Assert.Single(await client.GetCardsAsync(id));

        Assert.Equal(number, card.Value);
        Assert.True(await client.DeleteCardAsync(cardId));
        Assert.True(await client.DeleteUserAsync(id));
    }

    private static async Task ReplayUpsertFallbackAsync(AccessClient client, ReplayHandler replay)
    {
        const long first = 9_000_702, second = 9_000_703;

        await client.CreateObjectsAsync("users", new[] { new { id = first, name = "Cassete A", registration = "K702" } });

        // O 6.9.12 recusa create_or_modify_objects; a segunda chamada já vai direto ao fallback.
        Assert.Equal(2, await client.CreateOrModifyObjectsAsync("users", new object[] { new { id = first, name = "Cassete A alterado" }, new { id = second, name = "Cassete B" } }));
        Assert.Equal(1, await client.CreateOrModifyObjectsAsync("users", new[] { new { id = second, name = "Cassete B alterado" } }));

        var ids = new[] { first, second };
        var rows = await client.LoadObjectsAsync<JsonElement>(new LoadObjectsRequest("users") { Where = Where.In("users", "id", ids), Fields = new[] { "id", "name", "registration" } });
        Assert.Equal(2, rows.Count);
        Assert.Equal(2, await client.DestroyObjectsAsync("users", Where.In("users", "id", ids)));
    }

    private static async Task ReplayConfigurationAsync(AccessClient client, ReplayHandler replay)
    {
        var fields = new[] { "audio_message_authorized", "audio_message_not_authorized", "audio_message_not_identified", "audio_message_use_mask", "audio_message_volume_gain" };

        var before = await client.GetConfigurationAsync("buzzer", fields);
        await client.SetConfigurationAsync(new Dictionary<string, object> { ["buzzer"] = before });
        var after = await client.GetConfigurationAsync("buzzer", fields);
        Assert.Equal("3", after["audio_message_volume_gain"]);

        var led = await client.GetConfigurationSectionAsync<LedWhiteSettings>();
        var raw = await client.GetConfigurationAsync("led_white", new[] { "brightness" });
        Assert.Equal("100", raw["brightness"]);
        await client.SetConfigurationSectionAsync(led);
        var again = await client.GetConfigurationSectionAsync<LedWhiteSettings>();
        Assert.Equal(JsonSerializer.Serialize(led), JsonSerializer.Serialize(again));
    }
}
