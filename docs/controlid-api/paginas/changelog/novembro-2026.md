<!-- fonte: https://www.controlid.com.br/docs/access-api-pt/changelog/novembro-2026/ -->

# Atualizações — novembro de 2026

Esta página lista tudo o que foi adicionado ou corrigido nesta documentação na versão de novembro de
2026. O conteúdo novo é sinalizado ao longo da documentação com um selo
NEW! na página, seção ou parâmetro afetado.

## Novos parâmetros de configuração

Todos em [Parâmetros de Configuração](../configuracoes/parametros-configuracao.md).

### `general`

| Parâmetro | Disponibilidade | Descrição |
| --- | --- | --- |
| **daylight_savings_time_start_time** | Apenas iDFace Max **[V7](../particularidade-dos-produtos/versoes-de-firmware.md)** | Hora de início do horário de verão, no formato "hhmm" |
| **daylight_savings_time_end_time** | Apenas iDFace Max **[V7](../particularidade-dos-produtos/versoes-de-firmware.md)** | Hora de fim do horário de verão, no formato "hhmm" |
| **oem_approved_fw** | Todas as versões | Versão de firmware aprovada pelo OEM. Somente leitura: para alterar, use `set_oem_approved_fw` |

## Disponibilidade ampliada

| Recurso | Nova disponibilidade | Página |
| --- | --- | --- |
| `POST /get_oem_downgrade_approved_versions.fcgi` e `POST /set_oem_approved_fw.fcgi` | Todas as versões | [Firmware aprovado pelo OEM](../sistema/obter-informacoes-do-sistema.md#firmware-aprovado-pelo-oem) |
| `GET /get_oem_code.fcgi` e `POST /set_oem_code.fcgi` | Todas as versões | [Obter informações do sistema](../sistema/obter-informacoes-do-sistema.md) |

## Novos termos do glossário

| Termo | Página |
| --- | --- |
| Código OEM | [Glossário](../glossario/glossario.md) |

## Novos parâmetros de endpoints

| Endpoint | Parâmetro | Disponibilidade | Descrição |
| --- | --- | --- | --- |
| `POST /reset_to_factory_default.fcgi` | **keep_osdp_info** | Apenas iDFace Max **[V7](../particularidade-dos-produtos/versoes-de-firmware.md)** | Mantém os parâmetros de comunicação com a controladora (OSDP) após o reset. Ver [Redefinir as configurações](../sistema/redefinir-as-configuracoes.md) |

## Novos campos de objetos

Todos em [Lista de Objetos](../objetos/lista-de-objetos.md).

| Objeto | Campo | Disponibilidade | Descrição |
| --- | --- | --- | --- |
| *sec_boxs* | **give_up_enabled** | Todas as versões | Habilita a detecção de desistência de entrada na SecBox |
| *access_events* | **uuid** | Todas as versões | Identificador único universal (UUID) do evento |

## Novos campos de notificação do monitor

Todos em [Introdução ao Monitor](../monitor/introducao-ao-monitor.md).

| Notificação | Campo | Disponibilidade | Descrição |
| --- | --- | --- | --- |
| `POST /api/notifications/secbox` | **event** | Todas as versões | Objeto com **type**, **name**, **time** e **uuid** do evento de abertura, fechamento ou desistência |
| `POST /api/notifications/secbox` | **give_up** | Todas as versões | Enviado com valor **true** no lugar de **open** quando o usuário tem o acesso liberado mas desiste de passar |

## Correções

| Onde | Correção |
| --- | --- |
| `general` **daylight_savings_time_start** / **daylight_savings_time_end** | São *string* no formato "ddmmaaaa", e não *int* em Unix timestamp. Uma data inválida retorna o erro "Invalid parameter value". |
| `identifier` **log_type** | Não é restrito ao iDFlex nem ao Modo Ponto: habilita os tipos personalizados em qualquer modo de operação e bloqueia a identificação até que um tipo seja selecionado. |
| *access_logs* **log_type_id** | Não é restrito ao iDFlex Attendance: registra o tipo selecionado sempre que **log_type** está habilitado; caso contrário, vale -1. |

## Definições esclarecidas

| Onde | Esclarecimento |
| --- | --- |
| [Código OEM](../sistema/obter-informacoes-do-sistema.md#codigo-oem) | O que é o código OEM, como obter a licença (por número de série), onde configurar pela tela e pela interface web, e que o código é preservado na atualização de firmware e no reset de fábrica. Erros de `set_oem_code` documentados. |
| [Firmware aprovado pelo OEM](../sistema/obter-informacoes-do-sistema.md#firmware-aprovado-pelo-oem) | Consultar a lista de downgrade não exige código nem licença; o downgrade exige restaurar as configurações de fábrica; remover o código OEM também remove a versão aprovada; a versão aprovada pode ser lida por `get_configuration`. |
| `identifier` **two_person_auth_enabled** (inglês) | Restaurada a indicação de disponibilidade apenas no iDFace Max HID. |
| Toda a documentação | O conteúdo novo deixa de ser destacado em amarelo e passa a ser sinalizado apenas com o selo NEW!. |
