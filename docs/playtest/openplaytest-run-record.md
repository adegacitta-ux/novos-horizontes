# Registro de execução — OpenPlaytest (etapa 1a)

## Objetivo

Registrar a verificação técnica do OpenPlaytest no projeto Novos Horizontes, mantendo evidências reproduzíveis e separadas dos dados das sessões humanas de UX.

**Estado inicial deste registro:** execução ainda não realizada. Nenhum resultado de compatibilidade ou aprovação da etapa 1a é declarado neste documento.

## Proteção do projeto

- Branch de trabalho: `playtest-pilot`.
- Não instalar dependências nem fazer alterações diretamente na branch principal.
- Registrar todos os arquivos adicionados ou modificados pelo `openplaytest init` e por etapas posteriores.
- Não alterar os três artefatos operacionais de playtest nem o roteiro do facilitador.
- Manter resultados automatizados separados das métricas humanas 3.2, 3.4 e 3.5 e da avaliação humana da vontade de continuar jogando.

## Verificação obrigatória antes da instalação

Preencher antes de executar comandos que instalem ou modifiquem componentes:

| Verificação | Resultado / evidência |
|---|---|
| Versão exata do Godot usada pelo projeto | PENDENTE |
| Branch atual | PENDENTE |
| Working tree limpa | PENDENTE |
| Branch atualizada em relação a `main` | PENDENTE |
| Projeto abre na versão instalada do Godot | PENDENTE |
| Projeto executa na versão instalada do Godot | PENDENTE |
| Versão do Python | PENDENTE |

Não presumir que a configuração do exemplo Godot 4.3 do OpenPlaytest seja diretamente aplicável ao projeto.

## Fluxo previsto

Confirmar a sintaxe e as opções com a ajuda/ documentação da versão instalada antes de executar. O fluxo documentado é:

```bash
pip install openplaytest
openplaytest doctor
openplaytest init --engine godot4 --dir <caminho-do-projeto> --with-ci
openplaytest validate openplaytest.toml
openplaytest run openplaytest.toml
```

Notas de configuração conhecidas:
- TOML requer Python 3.11 ou superior; Python 3.10 requer configuração JSON.
- O adaptador L2 requer uma Debug build.
- Requer `OPENPLAYTEST_ADAPTER_ENABLED=1` e `OPENPLAYTEST_ADAPTER_TOKEN` não vazio.
- O adaptador escuta em `127.0.0.1`.
- Confirmar no projeto a configuração do Autoload, o comando do runner e os identificadores `openplaytest_id` dos controles relevantes antes de executar os testes.

## Identificação da execução

| Campo | Valor |
|---|---|
| Data/hora da execução | PENDENTE |
| Repositório | `adegacitta-ux/novos-horizontes` |
| Branch | `playtest-pilot` |
| Commit SHA | PENDENTE |
| Identificação/hash da build | PENDENTE |
| Versão exata do Godot | PENDENTE |
| Versão do OpenPlaytest | PENDENTE |
| Versão do Python | PENDENTE |
| Sistema operacional / runner | PENDENTE |
| Comando executado | PENDENTE |

## Resultado

| Evidência | Resultado |
|---|---|
| `openplaytest doctor` | PENDENTE |
| `openplaytest validate` | PENDENTE |
| RunStatus | PENDENTE — PASS / FAIL / INCONCLUSIVE / ABORTED |
| Caminho/link do relatório HTML | PENDENTE |
| Relatório JSON/Markdown, se gerado | PENDENTE |
| Problemas P0 pendentes | PENDENTE |
| Problemas P1 pendentes | PENDENTE |
| Problemas P2 observados | PENDENTE |

### Arquivos adicionados ou modificados

Registrar cada arquivo criado, alterado ou removido pelas ferramentas, incluindo configuração, Autoload, cenas e scripts.

| Caminho | Ação (adicionado/alterado/removido) | Motivo | Revisado? |
|---|---|---|---|
| PENDENTE | PENDENTE | PENDENTE | PENDENTE |

### Falhas, limitações e observações

PENDENTE — preencher com evidências objetivas, passos de reprodução e referências ao relatório/log. Distinguir falha do runner, incompatibilidade do adaptador, comportamento específico de headless e defeito real do jogo.

## Critério de decisão da etapa 1a

- **APROVADA:** RunStatus `PASS` e relatório sem problemas P0/P1 pendentes.
- **REPROVADA:** RunStatus `FAIL` ou `ABORTED`.
- **INCONCLUSIVA:** RunStatus `INCONCLUSIVE`; investigar e executar novamente. Não equivale a aprovação.
- Um `PASS` com problemas P0/P1 não resolvidos também **não aprova** a etapa.

**Decisão atual:** NÃO AVALIADA — a execução no projeto Novos Horizontes ainda não foi realizada.

**Responsável pela avaliação / data:** PENDENTE.

## Regra de avanço

A etapa 1b (playtester) só poderá começar depois da aprovação documentada da etapa 1a. Se a etapa 1a falhar ou permanecer inconclusiva, investigar e resolver os problemas antes de avançar.

A aprovação das etapas automatizadas 1a e 1b **não libera as dez sessões formais**. A autorização para as dez sessões depende da avaliação das duas sessões piloto com participantes humanos.

Os resultados automatizados são evidências de verificação técnica e de executabilidade dos instrumentos. Não devem ser usados para calcular as métricas humanas 3.2, 3.4 ou 3.5, nem para inferir a vontade humana de continuar jogando.
