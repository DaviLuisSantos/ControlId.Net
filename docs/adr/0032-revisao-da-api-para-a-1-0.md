# 0032. Revisão da API pública para a 1.0

Status: Aceita (2026-12-04). Complementa a 0029.

## Contexto

O critério 7 da [ADR 0029](0029-compatibilidade-e-criterios-para-a-1-0.md) (issue #69) pede revisar a API pública
antes de congelá-la. Depois da 1.0, qualquer troca de tipo ou de assinatura só entra numa versão maior. A revisão olhou a
API como alguém que adota o pacote: o que confunde, o que falha em silêncio e o que muda de forma entre áreas parecidas.
Os `[Obsolete]` herdados já tinham saído na 0.12.

## Decisão

**Muda na 0.12, porque depois da 1.0 seria quebra:**

- **Timeout do Push.** `PushServer.SendAsync` e `SendBatchAsync` lançavam `System.TimeoutException` ao vencer o
  `CommandTimeout`. Era a única falha do pacote fora de `ControlIdException`, e o próprio exemplo de servidor precisava
  capturar os dois tipos. Passa a ser `ControlIdOutcomeUnknownException` com `TimedOut = true`. Não é
  `ControlIdTimeoutException` porque, na ADR 0026, esse tipo quer dizer "leitura sem resposta, seguro repetir". Um
  comando do Push pode ter sido buscado pelo equipamento antes do prazo, então o desfecho é desconhecido.
- **`bool` no lugar de tipo.** `ExportAfdAsync`, `ExportAfdFileAsync` e `AfdExportOptions` recebiam
  `bool portaria671`. Passam a receber `AfdLayout`, o enum que o parser de AFD já usa para o mesmo conceito.
  `SetNetworkInterlockAsync(bool, bool, bool)` vira `SetNetworkInterlockAsync(NetworkInterlockSettings)`, como já era o
  caso de `SetVpnAsync(VpnSettings)`: três `bool` em sequência só se leem com o nome de cada argumento.

**Passa a avisar no log, sem mudar o contrato:**

- **Login de fábrica (log 1014).** `Login` e `Password` continuam com o padrão `admin`/`admin`, que é o do equipamento e
  serve para o primeiro contato. Mas uma configuração esquecida no `appsettings.json` conectava em silêncio com a senha
  de fábrica. O cliente agora avisa uma vez por equipamento no processo, porque com `IHttpClientFactory` ele é recriado a
  cada uso.
- **Porta sem tipo conhecido (log 1015).** Quando o `doors_state` responde com um erro que não diz se a porta é relé ou
  SecBox, `OpenDoorAsync` segue com a ação `door`, que não abre nada num equipamento com SecBox. O comportamento fica,
  porque falhar quebraria os equipamentos de relé que não têm o comando, mas agora o caso aparece no log.

**Fica como está, de propósito:**

- **Tempo bruto nos modelos de objeto.** `AccessUser.BeginTime` e os demais campos de objeto são o valor do equipamento
  (segundos Unix ou segundos do dia, conforme a tabela), enquanto as APIs de alto nível (`DesiredUser`, `Local*` dos
  eventos) usam `DateTime`. Os modelos de objeto espelham a tabela, para o CRUD genérico continuar fiel ao equipamento.
- **`int` para porta, GPIO e slot; `long` para ids de objeto.** Porta e GPIO são índices pequenos. Ids de objeto podem
  passar de `int`, como o id da SecBox, 65793, e os ids de 64 bits do `doors_state`.
- **`DataLossConfirmation` lança `ArgumentException`.** Esquecer a confirmação é erro de programação, não falha do
  equipamento, e não deve ser capturado com as falhas de rede.
- **Padrões diferentes para recusar rosto já cadastrado.** `SetUserImageAsync` e `SetUserImagesAsync` não recusam por
  padrão, enquanto `EnrollFaceTemplatesAsync` recusa. A foto é o caminho comum de cadastro e de recadastro. O template
  vem de outro equipamento, e duplicá-lo é quase sempre engano.
- **Várias formas de gravar usuário.** `CreateUserAsync`, o CRUD genérico, o upsert e `SyncUserAsync` atendem casos
  diferentes (um comando, qualquer tabela, lote idempotente, estado desejado). O guia indica qual usar. Remover qualquer
  um quebraria quem já usa e não simplificaria os outros.
- **`UserSyncOptions.RemoveMissing` com `DataLossConfirmation`.** O `bool` escolhe a remoção e a confirmação a autoriza,
  como em todas as operações destrutivas (ADR 0004).

## Consequências

- Quem captura `TimeoutException` no Push troca por `ControlIdOutcomeUnknownException`, ou por `ControlIdException`.
  Agora todas as exceções do pacote derivam de `ControlIdException`.
- Quem chama `ExportAfdAsync(..., portaria671: false)` ou `SetNetworkInterlockAsync(true, false, false)` recebe um erro de
  compilação, com a migração no [guia da 0.12](../migrando-para-0.12.md).
- O que esta revisão manteve está registrado aqui, para não ser reaberto sem fato novo. A superfície revisada vira a base
  da API na publicação da beta (critério 8, issue #70).
