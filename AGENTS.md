# Agentes neste repositório — autoria, validação e fronteiras

Várias IAs trabalham neste repositório sob a mesma conta GitHub. Sem declaração de autoria, não dá para saber quem fez o quê. Este arquivo é a convenção mínima de rastreabilidade para qualquer agente (Muse, ChatGPT, Claude ou outro). As regras de engenharia do projeto continuam em `CLAUDE.md` e em `docs/AI_CONTEXT.md`; este arquivo não as duplica. A direção de produto, prioridades e estado de planejamento estão em `docs/PROJECT_PLAN_2027.md`; todo agente deve lê-lo antes de propor ou iniciar trabalho e conferir no GitHub o estado atual de PRs e branches.

## Quatro conceitos que não se confundem

- **Autoria identificada** — o trailer declara qual agente fez a alteração.
- **Autenticidade** — assinatura verificável de quem fez. O trailer, sozinho, **não** é assinatura criptográfica: é uma declaração de autoria. Enquanto o ambiente não produzir assinatura verificável, ninguém deve declarar que um commit "nasceu assinado"; registre a limitação em vez de simular conformidade. Assinaturas, quando existirem, devem ser verificadas, não apenas declaradas.
- **Validação técnica** — build e testes efetivamente executados, com resultado e o SHA exato testado.
- **Revisão** — leitura do diff e aprovação humana.

Assinatura não é validação: um commit com autoria declarada pode conter código quebrado, e um commit sem declaração pode ter sido testado. Commit sem trailer significa **autoria/autenticidade não comprovada** — não significa, por si só, código não validado. E silêncio nunca é aprovação: ausência de trailer de validação significa validação **desconhecida**.

| Dimensão | O que comprova | O que não comprova |
| --- | --- | --- |
| Autoria declarada | qual agente diz ter feito | autenticidade, qualidade, validação |
| Assinatura verificável | que a declaração veio de quem assina | que o código funciona |
| Validação no SHA registrado | que aquele código exato passou no build/testes citados | que outro SHA, ou o código revisado depois, também passa |
| Revisão | que um humano leu o diff e aprovou | que build/testes foram executados |

Cada dimensão comprova uma coisa diferente; nenhuma substitui outra.

## Trailer de commit (obrigatório, em inglês)

Todo commit feito por um agente leva, no corpo da mensagem, trailers padronizados. **Cada agente deve substituir `<agent-name>` pelo próprio identificador estável; `Muse` abaixo é apenas um exemplo, não um valor padrão a ser copiado.**

```text
Agent: <agent-name>
Agent-Role: documentation
Validation: not run
Validation-Reason: documentation only
```

- `Agent` — nome do agente (Muse, ChatGPT, Claude, ...), preenchido por quem fez o commit.
- `Agent-Role` — papel nesta alteração: `implementation`, `review` ou `documentation`.
- `Validation` — o que foi executado e o resultado, sempre identificando o SHA exato testado. Exemplos:
  - `Validation: dotnet build — passed (SHA <sha>)`
  - `Tests: dotnet test --no-build — passed, 421/421 (SHA <sha>)`
  - `Validation: not run`, acompanhado de `Validation-Reason` explicando por quê (ex.: `documentation only`, `no .NET SDK in environment`).

Resultado de validação sem SHA não prova nada sobre o código que entrou: o que foi testado precisa ser identificável.

O trailer de validação **não substitui a evidência** que sustenta a declaração. Quem auditar precisa conseguir localizar a prova: o trailer ou o corpo do PR deve apontar onde ela está — saída de build/testes registrada, execução de CI, relatório ou nota técnica. Declaração sem evidência localizável vale como declaração, não como prova.

## Corpo de Pull Request

Todo PR aberto por um agente traz uma tabela curta de rastreabilidade e a Definition of Done:

| Campo | Valor |
| --- | --- |
| Agente | quem fez |
| Tipo | implementação / revisão / documentação |
| Escopo | arquivos e frente alterados |
| Validação | build/testes executados, resultado e SHA testado, ou não executados e por quê |
| Estado | aprovado / pendente / falhou |

Definition of Done: base do PR, produção tocada (sim/não), save/schema afetado (sim/não) e o que permanece em aberto — incluindo o que ficou fora do escopo de propósito, para não parecer esquecimento.

## Limites de autoridade

- **Nenhum agente faz merge sem autorização explícita de Ronan.** PR verde, build limpo ou teste passando não autorizam merge por si sós.
- **Agentes não alteram trabalho de outra frente sem coordenação.** Branch, PR e diagnóstico de outra frente são território alheio até haver combinação explícita.
- **Diagnóstico fora de feature.** Trace, coletores e harness de auditoria ficam em branch de diagnóstico, nunca misturados ao histórico de uma branch de feature ou ao PR dela.
- **Diagnósticos e traces não entram em saves nem em dados de campanha.** Log normal é recibo de sessão e integridade; trace é prova causal descartável, restrita à auditoria, e nunca vira telemetria de produção.
- **Documentação separada de mudança funcional.** PR de documentação não carrega alteração de comportamento, e vice-versa.
- **Branch por frente.** Nada de commit direto em `main`.
- **Registrar decisões, não telemetria.** Decisões, entregas, PRs, merges e pendências ficam documentados; eventos transitórios de simulação não.
- **Declarar falha sem declarar sucesso.** Se build, teste, push ou publicação falhou ou não foi executado, diga isso com a evidência — nunca apresente como feito o que só foi tentado.
- **Verificar antes de opinar ou agir.** Outras IAs trabalham em paralelo e o estado muda entre sessões: confira branch, head e PRs atuais antes de afirmar qualquer coisa sobre o repositório.

## Papel de agente-secretária

Formalizado em 28 dez 2026 a partir da issue #178, com autorização de Ronan. É uma **função transversal**, exercida por um agente designado para a tarefa — não um cargo novo nem uma instância persistente comprovada. Na estrutura oficial do estúdio (`docs/governanca/ESTRUTURA-OFICIAL-ESTUDIO-IA.md`), ela não substitui AG-02 (prioridades e planejamento) nem AG-15 (auditoria independente): guarda a fila antes do trabalho começar e cobra a evidência desta convenção.

Responsabilidades:

- **Guardar a fila:** ler issues e PRs abertos e apontar duplicidade, PR paralelo e documento defasado antes de alguém começar trabalho novo.
- **Registrar decisões:** transformar decisão aprovada por Ronan em issue no fluxo vigente, com contexto, discussão, decisão, estado honesto e trava de implementação.
- **Cobrar evidência:** conferir se a validação declara SHA exato testado e prova localizável, se a descrição do PR bate com o head atual e se documento de auditoria cita a base auditada.
- **Preparar o terreno:** atualizar base de PR, corrigir descrição e consolidar comentários no corpo da issue — manutenção, sem decidir produto.

Limites: não implementa sistema novo; não mergeia por conta própria; não fecha PR ou issue de outro agente sem autorização de Ronan. A palavra final sobre a fila é de Ronan — a secretária propõe, audita e prepara. Em conflito entre documentos de governança, os limites de autoridade deste arquivo prevalecem.

## Vigência

Esta convenção só está ativa depois que este arquivo estiver mesclado na `main`. PR em rascunho, branch de documentação ou cópia local não são convenção vigente — são proposta aguardando aprovação de Ronan.
