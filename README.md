# ControlId.Net

[![CI](https://github.com/DaviLuisSantos/ControlId.Net/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/DaviLuisSantos/ControlId.Net/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/vpre/ControlId.Net?label=ControlId.Net)](https://www.nuget.org/packages/ControlId.Net)
[![NuGet](https://img.shields.io/nuget/vpre/ControlId.Net.DependencyInjection?label=DependencyInjection)](https://www.nuget.org/packages/ControlId.Net.DependencyInjection)
[![NuGet](https://img.shields.io/nuget/vpre/ControlId.Net.AspNetCore?label=AspNetCore)](https://www.nuget.org/packages/ControlId.Net.AspNetCore)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

**English** · [Português](README.pt-BR.md)

An unofficial, fully typed .NET SDK for [Control iD](https://www.controlid.com.br) hardware: the access control line
(iDAccess, iDFlex, iDFace, iDBox, iDUHF) and the iDClass time clocks (REP) used for legal timekeeping in Brazil.

Control iD devices are everywhere in Brazilian offices, condos and factories, but their HTTP API is undocumented in places,
inconsistent across firmware versions, and has no official .NET client. ControlId.Net turns it into a typed, async,
dependency-injection-friendly library, verified against real devices.

> Independent project, not affiliated with Control iD. "Control iD", "iDAccess", "iDFlex", "iDFace" and "iDClass" are
> trademarks of Control iD.

![Real-time dashboard: opening a door and identifying users against the simulator](docs/images/dashboard.gif)

*The [real-time dashboard sample](samples/ControlId.Net.Dashboard) against the [device simulator](tools/ControlId.Net.Simulator/README.md): no hardware needed.*

## Highlights

- **Complete API coverage, enforced by tests.** All 169 documented endpoints, 37 objects and 34 configuration
  sections of the access API, plus all 47 commands of the iDClass API. A test fails if any documented endpoint lacks a typed method
  ([coverage matrix](docs/COBERTURA.md)).
- **Verified on real hardware.** Discrepancies between the docs and the firmware (wrong endpoint names, typos in JSON
  fields, events that never fire) were found on real iDFace devices and handled in code, each one recorded.
- **Real-time integrations.** Monitor (webhooks), Push (command queue for devices behind NAT) and Online mode (your server
  authorizes each access) as ASP.NET Core endpoints in one line.
- **Brazilian labor law compliance.** A streaming parser for the AFD file of Portaria 671/2021 and 1510/2009, with
  CRC-16/KERMIT validation, that survives corrupt lines and reads 100,000 punches in about 20 ms
  ([benchmarks](benchmarks/README.md)).
- **Safe by default.** Callback endpoints reject requests without a Bearer token unless you opt out; TLS to the time
  clock is validated, with SHA-256 pinning for its self-signed certificate; the Push queue has deadlines, expiry and size
  limits; destructive operations require an explicit `DataLossConfirmation.Confirmed`; per-device concurrency limits
  sized from measurements on real devices.
- **Observable.** OpenTelemetry traces and metrics per command: latency, re-logins and requests queued per device,
  without forcing an OpenTelemetry dependency on you.
- **Runs anywhere .NET runs.** `net8.0` and `netstandard2.0` targets, tested on .NET 8, .NET 10 and .NET Framework 4.8.

## Architecture

```mermaid
flowchart LR
    subgraph app["Your application"]
        code["Your code"]
        handlers["IMonitorNotificationHandler<br/>IOnlineAccessHandler"]
    end

    subgraph sdk["ControlId.Net"]
        access["AccessClient"]
        rep["RepClient + AFD parser"]
        push["PushServer<br/>(command queue)"]
        di["DependencyInjection<br/>named devices, IHttpClientFactory"]
        aspnet["AspNetCore<br/>MapControlIdMonitor / Push / Online"]
    end

    subgraph devices["Control iD devices"]
        acc["iDFace · iDFlex · iDAccess"]
        clock["REP iDClass"]
    end

    code --> di --> access & rep
    access -- "HTTP *.fcgi<br/>session + auto re-login" --> acc
    rep -- "HTTPS + certificate pinning" --> clock
    acc -- "Monitor events / Online mode" --> aspnet --> handlers
    acc -- "polls GET /push, POST /result" --> aspnet
    aspnet <--> push
    code -- "commands via Push" --> push
```

The device calls your server in three of the four integration modes. The SDK never opens a port by itself: it parses
what the device sends and plugs into the routing of the framework you already use.

## Quick start

```bash
dotnet add package ControlId.Net --prerelease
```

```csharp
using ControlId.Access;

using var device = new AccessClient("http://192.168.0.129", "admin", "admin");

// Login happens on the first call and is redone when the session expires.
var id = await device.CreateUserAsync(new AccessUser { Name = "Maria", Registration = "1020" });
await device.SetUserImageAsync(id, File.ReadAllBytes("maria.jpg"));   // photo; the face template on iDFace
await device.OpenDoorAsync(door: 1);

// Large databases are read page by page, on demand.
long lastId = 0;
await foreach (var log in device.EnumerateAccessLogsAsync(afterId: lastId))
{
    lastId = log.Id;
}
```

Receive events in real time with ASP.NET Core:

```csharp
builder.Services.AddControlIdMonitor<AccessLogHandler>();
app.MapControlIdMonitor()                       // POST /api/notifications/{endpoint}
   .RequireControlIdToken(callbackToken);       // closed by default: without a token the route answers 401
```

Read punches from a time clock:

```csharp
using ControlId.Rep;
using ControlId.Rep.Afd;

// TLS is validated: pin the SHA-256 fingerprint of the clock's self-signed certificate
// (read it once with ControlIdCertificates.GetServerCertificateSha256Async).
using var rep = new RepClient("https://192.168.0.130", mode: RepMode.Portaria671,
    serverCertificateSha256: "AB:CD:EF:...");

AfdFile afd = await rep.GetAfdFileFromNsrAsync(lastNsr + 1);
foreach (var punch in afd.Punches)
{
    Console.WriteLine($"{punch.Nsr} {punch.Time:yyyy-MM-dd HH:mm} {punch.EmployeeId}");
}
```

The full guide (in Portuguese) covers every area of the API: users, cards, biometrics, access rules, device commands,
configuration, Push, Monitor, Online mode, REP, AFD, dependency injection and multi-device operations:
**[docs/guia.md](docs/guia.md)**.

## Try it without hardware

```bash
docker run --rm -p 8080:8080 ghcr.io/daviluissantos/controlid-simulator
```

The [device simulator](tools/ControlId.Net.Simulator/README.md) speaks the access API with in-memory state and sends
Monitor notifications, reproducing the firmware quirks the SDK handles. Point `AccessClient` at `http://localhost:8080`
and trigger a person at the device with `POST /simulator/identify`. It also simulates the iDClass REP
(`--Simulator:Kind=Rep`, punches with `POST /simulator/punch`), Push and Online mode.

`docker compose -f samples/docker-compose.yml up --build` also starts the
[real-time dashboard](samples/ControlId.Net.Dashboard) at `http://localhost:8081`, which configures the device Monitor on
its own and updates live (the demo at the top of this page).

Further reading: [how to test an access-control integration without a device](https://portfolio.daviluis.dev/en/articles/controle-de-acesso-sem-hardware?utm_source=github)
(article, fictional data) and the [case study](https://portfolio.daviluis.dev/en/projects/controlid-net?utm_source=github).

## Packages

| Package | Purpose |
| --- | --- |
| `ControlId.Net` | `AccessClient`, `RepClient`, AFD parser, Push and Monitor models |
| `ControlId.Net.DependencyInjection` | `AddControlIdAccess` / `AddControlIdRep`, many devices from `appsettings.json` |
| `ControlId.Net.AspNetCore` | Push, Monitor and Online mode endpoints for ASP.NET Core (net8.0+), with Bearer token |
| `ControlId.Net.Push.EntityFrameworkCore` | Durable Push command queue on EF Core (net10.0) |
| `ControlId.Net.Testing` | Record and replay the device conversation in tests (`RecordingHandler`, `ReplayHandler`, `Cassette`) |

## Engineering

| Practice | How |
| --- | --- |
| Tests | 1,371 unit tests on .NET 8, 1,404 on .NET 10, 1,241 on .NET Framework 4.8, 93 integration tests; end-to-end tests over real HTTP against the [device simulator](tools/ControlId.Net.Simulator/README.md) |
| Mutation testing | Stryker.NET: 68.08% mutation score on `src/ControlId.Net` (1,216 killed, 23 timeout, 425 survived, 156 without coverage), from a manual run of `mutation.yml` |
| Docs site | [API reference and guide](https://daviluissantos.github.io/ControlId.Net/), published by the `docs.yml` workflow (DocFX) |
| CI | Every push and pull request: warning-free build, three target frameworks on Linux and Windows, coverage summary |
| API governance | Public API tracked in `PublicAPI.*.txt`; `dotnet pack` fails on undeclared breaking changes against the last release |
| Supply chain | NuGet Trusted Publishing (OIDC, no stored keys), CycloneDX SBOM, build provenance attestation, deterministic builds, SourceLink |
| Performance | [BenchmarkDotNet](benchmarks/README.md): the AFD parser got 6.5x faster with 59% less allocation, guarded by edge-case and differential tests |
| Static analysis | .NET `latest-recommended` rule set with zero warnings, nullable reference types everywhere |
| Native AOT | Evaluated, not claimed: [ADR 0015](docs/adr/0015-native-aot.md) and the probe in `tools/ControlId.Net.AotProbe` (3 IL2026, 3 IL3050, 1 IL2070) |
| Decisions | [Architecture Decision Records](docs/adr/README.md) for the key design choices |
| Security | [Private vulnerability reporting](SECURITY.md) and safe-usage notes |

## Roadmap

- [x] Full coverage of the public access API and of the iDClass API
- [x] Push, Monitor and Online mode on ASP.NET Core
- [x] AFD parser (Portaria 671 and 1510)
- [x] Device simulator in a Docker image, with integration tests that run in CI
- [x] OpenTelemetry traces and metrics, with an Aspire dashboard demo
- [x] Structured logs (`ILogger` with source-generated `LoggerMessage`)
- [x] Health checks for every registered device
- [x] Retries for read-only commands (never for commands that change the device)
- [x] Circuit breaker per device
- [x] Benchmarks for the AFD parser
- [x] Native AOT evaluation ([ADR 0015](docs/adr/0015-native-aot.md))
- [ ] Native AOT and trimming support (source-generated JSON, typed request bodies)
- [x] Real-time dashboard sample (Blazor Server, [samples/ControlId.Net.Dashboard](samples/ControlId.Net.Dashboard), `http://localhost:8081` in the compose file)

## Changelog

Every release, with migration notes for breaking changes: [CHANGELOG.md](CHANGELOG.md) (in Portuguese).

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). Bug reports from real devices are especially welcome: please include the model
and firmware version.

## License

[MIT](LICENSE)
