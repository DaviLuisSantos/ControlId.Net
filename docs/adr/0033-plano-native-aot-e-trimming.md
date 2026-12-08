# 0033. Plano de Native AOT e trimming

Status: Proposta

## Contexto

A [0015](0015-native-aot.md) avaliou Native AOT e decidiu não declarar compatibilidade. Desde então, o escopo precisa ser descrito com mais precisão antes de qualquer promessa. `ControlIdJson.Options` ignora nulos, compara nomes de propriedades sem diferenciar maiúsculas, permite ler números de strings e usa `UnsafeRelaxedJsonEscaping`; `MonitorOptions` copia essas opções e acrescenta `EmptyStringNumberConverter`. Esses comportamentos fazem parte do protocolo com o equipamento.

Há serialização pelo tipo de runtime em `ControlIdJson.Serialize(object)`, `ControlIdTransport.JsonContent`, `CreateDefaults.ForCreate` (`SerializeToNode`) e `AccessClient.cs` perto de `TryGetId` (serialização de objeto em `JsonDocument`). Corpos de requisição montados como tipos anônimos aparecem em `AccessClient.cs`, `AccessClient.Provisioning.cs`, `AccessProvisioningClient.cs`, `AccessClient.Sync.cs`, `AccessClient.Wifi.cs`, `AccessClient.Diagnostics.cs`, `AccessClient.SecBoxDevice.cs`, `AccessClient.ScreenMedia.cs`, `AccessClient.Osdp.cs`, `AccessClient.Hardware.cs`, `AccessClient.Enrollment.cs`, `AccessClient.CustomSchema.cs`, `RepClient.cs`, `PushCommand.cs` e `AccessClientCallbackSecurityExtensions.cs`; a implementação deve confirmar e fechar o inventário de todos os argumentos de envio. Source generation não gera metadados para tipos anônimos. Esses corpos terão de usar tipos nomeados ou `JsonObject`, preservando exatamente a forma JSON atual.

A API publicada aceita `object` e tipos genéricos escolhidos pelo consumidor. Entre os pontos identificados estão `IControlIdClient` e implementações (`AccessClient`, `RepClient`): `SendAsync<T>`, `SendRawAsync`, `DownloadAsync`; em acesso, `RedirectRequestAsync`, `SetConfigurationAsync`, `ModifyObjectsAsync`, `DestroyObjectsAsync`, `GetObjectsAsync<T>`, `EnumerateObjectsAsync<T>`, `LoadObjectsAsync<T>`, `CreateObjectAsync<T>`, `CreateObjectsAsync<T>`, `CreateOrModifyObjectsAsync<T>` e `UpdateObjectAsync<T>`. `PushDevice` expõe operações de objetos genéricas. A implementação concreta de provisionamento (`AccessClient.Provisioning.cs`) e as interfaces parciais também entram no inventário. `where` e `values` aceitam objetos arbitrários. O caminho pode executar código de serialização/desserialização dos tipos fornecidos pelo consumidor.

Há reflexão adicional em `ConfigurationSectionMapper` (`GetProperties`, `GetCustomAttribute`, getters/setters), inclusive para seções derivadas pelo consumidor; em `ControlIdObjects` (atributo e propriedade-chave); e em `EnumValues` (`Enum.ToObject`, `Enum.IsDefined`, `Enum.Parse`), que deve ser avaliado para trimming/AOT em cada alvo. A contagem de avisos da 0015 está desatualizada: `EmptyStringNumberConverter` hoje implementa conversores concretos por tipo, embora os registre por `JsonConverterFactory`. A contagem deve ser refeita na sonda, incluindo os conversores aplicados por atributo (`IntBooleanConverter`, `LenientStringConverter`, `ZeroAsNullConverter` e o conversor de `RepCompany`).

O escopo atravessa pacotes. `ControlId.Net.AspNetCore` usa rotas `RequestDelegate` e desserializa `ExitButtonEvent` com opções locais em `ControlIdOnlineEndpoints`; outras chamadas JSON devem ser inventariadas. `ControlId.Net.DependencyInjection` chama `services.Configure<T>(name, IConfiguration)`, que usa binder reflexivo; avaliar source generator de binding e versões mínimas. `ControlId.Net.Push.EntityFrameworkCore` serializa arrays de endpoints sem contexto e o próprio EF Core tem limites de AOT que não podem ser prometidos sem medição. `ControlId.Net.Testing/Cassette.cs` serializa e desserializa por reflexão.

Os pacotes mantêm `net8.0` e `netstandard2.0`. Trimming e Native AOT são garantias distintas. A política de dependências mínimas da [0030](0030-versoes-minimas-das-dependencias.md) para `netstandard2.0` permanece obrigatória; APIs/geradores indisponíveis nesse alvo não podem elevar silenciosamente suas versões mínimas.

## Decisão

Planejar a remoção das dependências reflexivas internas e definir explicitamente os limites para tipos do consumidor antes de declarar qualquer compatibilidade. O comportamento atual e as assinaturas já publicadas continuam acessíveis: não remover nem tornar inutilizáveis as sobrecargas existentes, respeitando a governança e compatibilidade das ADRs [0006](0006-governanca-da-api-publica.md), [0029](0029-compatibilidade-e-criterios-para-a-1-0.md) e [0032](0032-revisao-da-api-para-a-1-0.md). Acrescentar caminhos com `JsonTypeInfo<T>`/`JsonSerializerContext` ou opções com `TypeInfoResolver` para os tipos do consumidor. O desenho deve permitir que o consumidor forneça metadados gerados e continuar oferecendo o caminho atual; este último será anotado com `RequiresUnreferencedCode` e/ou `RequiresDynamicCode` onde a análise confirmar risco, inclusive nas interfaces e implementações públicas correspondentes. Não presumir que código de consumidor chamado por callback, serializador ou binder esteja coberto pelos metadados internos.

A sequência é obrigatória: `IsAotCompatible` nunca será ligado e suporte nunca será anunciado antes de a sonda publicar com zero avisos e todos os fluxos exercitados funcionarem no binário nativo. As garantias de trimming e de AOT serão avaliadas e anunciadas separadamente, por pacote e alvo.

A preservação do protocolo será verificada com testes de contrato que comparam JSON canônico/bytes dos corpos enviados antes e depois e fixtures de respostas para desserialização: alteração em campo, nome, valor, omissão de nulo, escaping ou conversão deve fazer o teste falhar. A CI dedicada descrita na fase 4 falhará se `IsAotCompatible` for habilitado ou suporte for anunciado antes dos critérios de zero avisos e execução nativa registrados como aprovados; a etapa bloqueante também falhará para qualquer aviso de AOT/trimming.

## Fases

### 1. Inventário, contratos JSON e opções de metadados

**Arquivos envolvidos:** `src/ControlId.Net/Internal/ControlIdJson.cs`, `ControlIdTransport.cs`, `CreateDefaults.cs`, `AccessClient.cs`, `RepClient.cs`, `AccessClient*.cs`, `AccessProvisioningClient.cs`, `PushCommand.cs`, `IControlIdClient.cs`, `IAccessClient*.cs`, `PushDevice.cs`, modelos em `Access/` e `Rep/`, e testes JSON/protocolo correspondentes.

**Trabalho e dependências:** inventariar cada chamada de serialização e cada tipo de runtime; criar `JsonSerializerContext` para modelos internos de acesso, REP, monitor e configuração; preservar separadamente `Options` e `MonitorOptions` (incluindo converter de string vazia); rotear serialização e desserialização tipadas por metadados. Substituir tipos anônimos por DTOs nomeados ou `JsonObject`, sem alterar JSON. Definir overloads/opções para consumidores passarem `JsonTypeInfo<T>` ou resolvedor. Manter assinatura e semântica atuais acessíveis, anotando os caminhos reflexivos legados com `RequiresUnreferencedCode`/`RequiresDynamicCode` após confirmar o call graph e as capacidades por TFM. Cobrir todas as entradas listadas no Contexto em interfaces, classes concretas, `PushDevice` e demais facades encontradas. A geração interna não pode ser apresentada como metadados para tipos arbitrários do usuário.

**Aceite verificável:** teste de contrato compara corpos enviados e fixtures lidos e falha diante de qualquer diferença de JSON; tipos internos funcionam por contexto sem reflexão; exemplo de tipo externo funciona quando o consumidor fornece metadados; API antiga segue acessível e seu aviso explica o requisito. Avaliar conversores por atributo sob source generation.

**Riscos:** corpos anônimos podem ter nomes/valores inferidos que DTOs alteram; a desserialização genérica pode chamar código do consumidor; opções mutáveis/ordem de precedência de resolvedores podem mudar comportamento; metadados completos aumentam tamanho.

### 2. Reflexão, conversores e limites de pacote

**Arquivos envolvidos:** `Access/Configuration/ConfigurationSection.cs`, `Access/ControlIdObjectAttribute.cs`, `Internal/EnumValues.cs`, `Internal/EmptyStringNumberConverter.cs`, conversores citados acima; `ControlId.Net.AspNetCore/ControlIdOnlineEndpoints.cs`; `ControlId.Net.DependencyInjection/ControlIdDeviceServiceCollectionExtensions.cs`; `ControlId.Net.Push.EntityFrameworkCore/EntityFrameworkPushCommandStore.cs` e `ModelBuilderExtensions.cs`; `ControlId.Net.Testing/Cassette.cs`; projetos e testes de cada pacote.

**Trabalho e dependências:** substituir mapeamento reflexivo de configuração por metadados/geração para modelos internos e definir suporte às seções de consumidor (metadados explícitos ou aviso/documentação); substituir ou registrar explicitamente metadados de `ControlIdObjects`, mantendo modelos do consumidor; medir `EnumValues` em todos os TFMs. Reavaliar avisos do `JsonConverterFactory` numérico (conversores concretos existentes) e registrar conversores de atributo. Para AspNetCore, avaliar `ExitButtonEvent` e demais desserializações, mantendo o modelo de rotas `RequestDelegate` sem prometer AOT automaticamente. Para DI, medir alternativas de binding gerado. Para EF Core, incluir somente o código próprio que possa ser validado; compatibilidade AOT do EF Core fica fora da promessa deste projeto até avaliação própria. Testing/Cassette fica fora da garantia de runtime de produção, salvo decisão explícita posterior.

**Aceite verificável:** testes de round-trip de configurações e metadados de objetos, incluindo seção/modelo externo com o mecanismo suportado; testes de callbacks e conversores; inventário por pacote com avisos medidos separadamente. Teste de contrato da fase 1 continua garantindo JSON invariável.

**Riscos:** atributos de JSON e conversão cultural fazem parte do comportamento; binders e EF dependem de versões e capacidades externas; anotações podem propagar avisos aos consumidores.

### 3. Garantias por TFM e sonda nativa

**Arquivos envolvidos:** `tools/ControlId.Net.AotProbe/ControlId.Net.AotProbe.csproj`, `Program.cs` e fixtures; csproj dos pacotes; modelos/caminhos das fases 1–2.

**Trabalho e dependências:** manter `net8.0` e `netstandard2.0`; configurar `IsTrimmable`/`IsAotCompatible` apenas em alvos compatíveis, e somente após os gates da decisão. Separar avaliação de trimming de publicação AOT. Respeitar as mínimas da 0030 em `netstandard2.0`. Ampliar a sonda para modelos de acesso e REP, Monitor, configurações tipadas, operações genéricas, corpos enviados, callbacks e tipos externos com metadados. Publicar e executar o binário nativo, exercitando fluxos sem depender de rede real (equipamento falso quando adequado).

**Aceite verificável:** publicação da sonda sem avisos IL de trimming/AOT e execução nativa com asserts de resposta e corpos JSON; cobertura de callbacks e operações genéricas; validação dos alvos e dependências mínimas sem alteração incompatível. Os testes de contrato detectam qualquer mudança de JSON enviado/lido.

**Riscos:** a sonda pode não representar o grafo real do consumidor; sucesso de publicação não prova comportamento em runtime; EF Core pode impedir garantias do pacote integrado; SDK/host nativo varia por plataforma.

### 4. CI, bloqueio e declaração

**Arquivos envolvidos:** `.github/workflows/ci.yml`, projeto e código da sonda, csproj dos pacotes e documentação de compatibilidade/versão (somente quando os gates forem aprovados).

**Trabalho e dependências:** primeiro adicionar job dedicado não bloqueante para publicar e executar a sonda e coletar avisos. Corrigir todos os avisos e falhas. Depois tornar o job bloqueante, com avisos como erros, teste de contrato JSON e execução nativa. Só então habilitar propriedades de compatibilidade por TFM/pacote e declarar a garantia correspondente. O teste de CI deve falhar se aparecer aviso, se a publicação não ocorrer, se o binário não executar ou se asserts de fluxo/JSON falharem; revisão do diff de csproj/documentação deve confirmar que `IsAotCompatible`/anúncio não antecedem os gates.

**Aceite verificável:** execução verde da CI bloqueante com zero avisos, binário nativo executado e testes de contrato aprovados; registro explícito do escopo por pacote, TFM e garantia. Até esse resultado, manter `IsAotCompatible` desligado e não anunciar suporte.

**Riscos:** falso sucesso se a etapa apenas publicar sem executar; diferenças entre runners e falta de toolchain nativa; ruído de avisos externos. Fixar imagem/toolchain e distinguir avisos externos só mediante evidência, nunca ignorando avisos sem análise.

## Consequências

- Nenhuma mudança de runtime, API, csproj, CI ou declaração de compatibilidade decorre desta proposta; ela define o trabalho e os gates.
- A API e comportamento atuais continuam acessíveis durante a migração. Novas rotas de metadados permitem tipos de consumidor sem prometer suporte genérico irrestrito.
- O JSON enviado e lido permanece contrato: mudança involuntária falha nos testes de contrato.
- Native AOT e trimming só poderão ser declarados separadamente após evidência para cada pacote e alvo; `netstandard2.0` não recebe propriedades incompatíveis nem elevação silenciosa de dependências.

## Decisões pendentes do mantenedor

1. Fornecer metadados externos por `JsonTypeInfo<T>`, `JsonSerializerContext`, `JsonSerializerOptions.TypeInfoResolver` ou combinação, e definir precedência com opções existentes.
2. Definir o limite formal do suporte a tipos e seções definidos pelo consumidor; manter a rota reflexiva legada com avisos ou exigir metadados em uma futura versão maior.
3. Decidir se AspNetCore e DependencyInjection entram nas garantias iniciais e se Testing recebe suporte próprio.
4. Decidir se o pacote EF Core fica explicitamente fora até o EF Core suportar o cenário medido.
5. Escolher runtimes/arquiteturas dos runners nativos de CI e como validar callbacks e equipamento falso.
6. Definir a matriz de garantias por pacote/TFM e o momento de alterar a API/versionamento, respeitando 0006, 0029, 0030 e 0032.

