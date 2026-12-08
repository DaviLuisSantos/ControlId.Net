# Decisões de arquitetura

Cada arquivo registra uma decisão: o contexto, o que foi decidido e as consequências. Uma decisão não é apagada quando
muda; ela ganha o status "Substituída" (ou "Complementada", quando a nova só acrescenta) e aponta para a nova.

| # | Decisão | Status |
| --- | --- | --- |
| [0001](0001-escopo-equipamentos-control-id.md) | O pacote cobre o que o equipamento Control iD suporta | Aceita |
| [0002](0002-actions-so-na-publicacao.md) | GitHub Actions só ao lançar versão | Substituída pela 0009 |
| [0003](0003-sem-strong-naming.md) | Sem strong naming | Aceita |
| [0004](0004-confirmacao-para-operacoes-destrutivas.md) | Confirmação explícita para apagar dados sem volta | Aceita |
| [0005](0005-certificado-fixado-opcional.md) | Certificado fixado como opção, sem mudar o padrão | Aceita; complementada pela 0022 |
| [0006](0006-governanca-da-api-publica.md) | Validação de pacote e registro da API pública | Aceita |
| [0007](0007-configuracao-tolerante-a-parametros-ausentes.md) | Leitura de configuração tolerante a parâmetros que o modelo não tem | Aceita |
| [0008](0008-exclusao-em-lotes.md) | Exclusão em lotes, encerrando no lote incompleto | Aceita |
| [0009](0009-ci-em-push-e-pull-request.md) | CI a cada push e pull request | Aceita |
| [0010](0010-dependencias-no-lts-suportado.md) | Dependências de runtime no LTS mais antigo ainda suportado | Aceita |
| [0011](0011-simulador-de-equipamento.md) | Simulador de equipamento e testes de integração | Aceita |
| [0012](0012-telemetria-sem-dependencia-do-opentelemetry.md) | Telemetria pelas APIs do .NET, sem depender do OpenTelemetry | Aceita |
| [0013](0013-novas-tentativas-so-em-leituras.md) | Novas tentativas só em comandos de leitura, desligadas por padrão | Aceita |
| [0014](0014-manter-alvo-net8.md) | Manter o alvo net8.0 depois do fim do suporte ao .NET 8 | Aceita |
| [0015](0015-native-aot.md) | Avaliar Native AOT sem declarar compatibilidade | Aceita; complementada pela 0033 |
| [0016](0016-logs-por-options.md) | Logs pelo ILoggerFactory, escolhido nas options ou no container | Aceita |
| [0017](0017-circuit-breaker-proprio.md) | Circuit breaker próprio por equipamento | Aceita |
| [0018](0018-health-check-por-equipamento.md) | Health check por equipamento, com último contato | Aceita |
| [0019](0019-token-bearer-nos-callbacks.md) | Token Bearer nas rotas de callback | Aceita; complementada pela 0021 |
| [0020](0020-fila-de-push-duravel.md) | Fila de Push durável (`IPushCommandStore`) | Aceita; complementada pela 0023 |
| [0021](0021-callbacks-fechados-por-padrao.md) | Callbacks fechados por padrão | Aceita |
| [0022](0022-tls-do-rep-validado.md) | TLS do REP validado por padrão | Aceita |
| [0023](0023-limites-da-fila-de-push.md) | Limites da fila de Push: prazos, validade, tamanho e claim atômico | Aceita |
| [0024](0024-cliente-de-provisionamento-separado.md) | Cliente de provisionamento separado para chaves HID e código OEM | Aceita |
| [0025](0025-uma-requisicao-por-vez.md) | Uma requisição por vez por equipamento (`MaxConcurrentRequests` = 1) | Aceita |
| [0026](0026-excecoes-por-desfecho.md) | Exceções por desfecho da chamada | Aceita |
| [0027](0027-capacidades-por-firmware.md) | Capacidades por firmware e degradação | Aceita |
| [0028](0028-hora-local-dos-eventos.md) | Hora local dos eventos | Aceita |
| [0029](0029-compatibilidade-e-criterios-para-a-1-0.md) | Compatibilidade e critérios para a 1.0 | Aceita |
| [0030](0030-versoes-minimas-das-dependencias.md) | Versões mínimas das dependências no netstandard2.0 | Aceita; complementa a 0010 |
| [0031](0031-sem-camada-result.md) | Sem camada `Result<T>`/`CommandOutcome`; manter as exceções por desfecho | Aceita; complementa a 0026 |
| [0032](0032-revisao-da-api-para-a-1-0.md) | Revisão da API pública para a 1.0: o que muda e o que fica | Aceita; complementa a 0029 |
| [0033](0033-plano-native-aot-e-trimming.md) | Plano de Native AOT e trimming | Proposta |
