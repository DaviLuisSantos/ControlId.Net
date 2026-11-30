# Migrando para a 0.12

A `0.12` remove as APIs que estavam `[Obsolete]`, como prevê a [política de compatibilidade](adr/0029-compatibilidade-e-criterios-para-a-1-0.md),
e ajusta duas partes da API antes da 1.0: `SyncUserAsync` e as coleções das respostas (seções 4 e 5). Recompile o que foi
compilado contra a versão anterior.

## 1. Operações destrutivas: passe `DataLossConfirmation.Confirmed`

| Removido | Use |
| --- | --- |
| `DeleteAllUserImagesAsync()` | `DeleteAllUserImagesAsync(DataLossConfirmation.Confirmed)` |
| `DeleteAllFaceTemplatesAsync()` | `DeleteAllFaceTemplatesAsync(DataLossConfirmation.Confirmed)` |
| `DeleteAllAdministratorsAsync()` | `DeleteAllAdministratorsAsync(DataLossConfirmation.Confirmed)` |
| `ResetToFactoryDefaultAsync(keepNetworkSettings)` | `ResetToFactoryDefaultAsync(DataLossConfirmation.Confirmed, keepNetworkSettings)` |

Quem implementa `IAccessClient` (mocks, decoradores) apaga também essas quatro sobrecargas.

## 2. Hora dos eventos: use `Local*`

| Removido | Use | Modelo |
| --- | --- | --- |
| `TimestampUtc` | `LocalTimestamp` | `AccessDeviceEvent` |
| `TimeUtc` | `LocalTime` | `AlarmLog` |
| `TimestampUtc` | `LocalTimestamp` | `ChangeLog` |
| `TimeUtc` | `LocalTime` | `ExitButtonLog` |
| `TimeUtc` | `LocalTime` | `OnlineIdentificationEvent` |

Não é só trocar o nome: as propriedades novas devolvem `DateTime` com `Kind = Unspecified`, a hora de parede do
equipamento. Para obter um instante absoluto, aplique o fuso dele, como no exemplo do
[guia da 0.11](migrando-para-0.11.md).

## 3. `SecBoxsSettings`: use `SecBoxSettings`

`out_mode` e `wiegand_format_size` ficam na seção `sec_box`. Troque `new SecBoxsSettings { ... }` por
`new SecBoxSettings { OutMode = ..., WiegandFormatSize = ... }`.

## 4. `SyncUserAsync`: uma assinatura só

As duas sobrecargas viraram `SyncUserAsync(desired, options = null, cancellationToken = default)`. Quem passava o token
como segundo argumento posicional recebe um erro de compilação e deve nomeá-lo:

```csharp
// Antes
await device.SyncUserAsync(desejado, cancellationToken);

// Depois
await device.SyncUserAsync(desejado, cancellationToken: cancellationToken);
```

Quem implementa `IAccessClient` fica com um método só. Em mocks, ajuste a configuração para os três parâmetros.

## 5. Coleções das respostas são somente leitura

Os modelos que o equipamento devolve passaram a expor `IReadOnlyList<T>` e `IReadOnlyDictionary<TKey, TValue>`:

| Propriedade | Tipo novo |
| --- | --- |
| `DoorsState.Doors`, `DoorsState.SecBoxes` | `IReadOnlyList<DoorState>` |
| `IoState.Gpios`, `IoState.Relays`, `IoState.SecBoxes` | `IReadOnlyList<...>` |
| `ObjectMetadata.Fields` | `IReadOnlyDictionary<string, ObjectFieldMetadata>` |
| `ObjectMetadata.Joins` | `IReadOnlyDictionary<string, IReadOnlyList<ForeignKey>>` |
| `FaceImageResult.Errors` | `IReadOnlyList<FaceImageError>` |
| `RemoteEnrollResult.Fingerprints` | `IReadOnlyList<CapturedImage>?` |
| `WifiData.AvailableAdapters` | `IReadOnlyList<string>` |
| `DaoNotification.ObjectChanges` | `IReadOnlyList<ObjectChange>` |
| `RepUserPage.Users` | `IReadOnlyList<RepUser>` |
| `RepCsvImportResult.ErrorRows` | `IReadOnlyList<int>` |

Leitura por índice, `Count`, `foreach` e LINQ continuam iguais. Mudam três usos:

- guardar a propriedade numa variável `List<T>` ou `Dictionary<,>`: copie com `ToList()` ou `ToDictionary(...)`;
- chamar `Add`, `Remove`, `ForEach` ou outro método de `List<T>`: trabalhe sobre uma cópia;
- montar o objeto em testes com inicializador de coleção, `new FaceImageResult { Errors = { erro } }`: atribua a lista,
  `new FaceImageResult { Errors = new[] { erro } }`.

As requisições (como `LoadObjectsRequest` e `ReportRequest`) continuam alteráveis.
