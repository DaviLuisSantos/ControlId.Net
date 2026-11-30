# Migrando para a 0.12

A `0.12` remove as APIs que estavam `[Obsolete]`, como prevê a [política de compatibilidade](adr/0029-compatibilidade-e-criterios-para-a-1-0.md).
Quem compila sem avisos CS0618 na `0.11.0-alpha.1` não precisa mudar nada no código. Binários compilados contra a versão
anterior que usem um membro removido precisam ser recompilados.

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
