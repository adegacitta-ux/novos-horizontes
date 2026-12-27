# AUD-002 — Plano de integração das entregas 0.49–0.50

**Projeto:** Novos Horizontes  
**Data:** 27/12/2026  
**Responsável:** AG-01 — Direção Geral  
**Revisão técnica:** AG-11 — Arquitetura de Software  
**Planejamento:** AG-02 — Produção  
**Qualidade:** AG-14 / AG-15  
**Estado:** plano de integração; nenhuma branch ou PR foi alterada por este relatório.

## 1. Estado atual confirmado

| PR | Estado | Base | Observação |
|---|---|---|---|
| #173 — Dicas e controles | Aberto, draft, não mergeable | main | Aguarda playtest/aprovação humana; sobrepõe UI, Main, CI e documentação. |
| #174 — Herança entre gerações | Fechado e merged | main | Já integrado; merge commit `4df217d75dd5d13a9563176a086935a5ba54ca8c`; formato de salvamento 17. |
| #175 — Ritmo e movimento | Aberto, não draft, mergeable | main | Base funcional declarada 0.49; formato 17; validação Windows/GPU pendente. |
| #176 — Plantas e bichos | Aberto, draft, não mergeable | main | O corpo declara dependência da branch do #177 e exige aprovação humana depois dele. |
| #177 — Ilha maior e coberta | Aberto, não draft, mergeable | main | Base funcional declarada 0.49; formato 18; aprovado pelo responsável humano segundo o corpo do PR. |

**Correção à auditoria AUD-001:** #174 já está mesclado. A herança não é mais uma entrega pendente de merge.

O status-check consultado para os HEADs de #173, #175 e #177 retornou listas vazias. Isso não significa CI verde nem CI falhando: o conector não apresentou status individual nessa consulta. Os corpos dos PRs registram resultados de testes em commits específicos, que precisam ser confirmados no estado integrado.

## 2. Dependências e sobreposições

A listagem de arquivos alterados mostra sobreposições relevantes:

- #173 × #175: 6 arquivos, incluindo CI, `project.godot`, `Main.cs` e documentação.
- #173 × #177: 7 arquivos, incluindo CI, `project.godot`, `Main.cs` e textos.
- #175 × #177: 9 arquivos, incluindo CI, `Main.cs`, `ColonyView.cs`, `Colony3D.cs` e documentação.
- #175 × #176: 7 arquivos.
- #176 × #177: 9 arquivos, incluindo apresentação 2D/3D, mundo e modelos.

O PR #176 declara que sua branch deriva do trabalho do #177. Portanto, não deve ser tratado como independente nem integrado antes de #177.

## 3. Sequência recomendada

### Etapa 0 — Preservar baseline
- Confirmar #174 merged.
- Registrar SHA atual de `main`.
- Preservar backups/saves de teste e política de rollback.
- Não reescrever histórico nem forçar push.

### Etapa 1 — Integrar #177 (ilha maior, exploração e neblina)
**Pré-condições:** revisar diff contra o HEAD atual de `main`; confirmar formato 18 e leitura de saves antigos; revisar migração de `SaveFile`, `GameData`, mapa e cenário; confirmar testes de neblina, exploração, 2D, 3D e salvamentos.

**Aceitação:** CI completa verde no commit integrado; abrir partidas antigas; criar partida nova 80×80; explorar e revelar território; validar câmera, terreno, água e transição 2D/3D. O teste em Windows com GPU permanece um gate separado, explicitamente pendente no relato do PR.

### Etapa 2 — Integrar #175 (ritmo e movimento)
Depois de #177 em `main`, atualizar/rebasear #175 sobre o novo HEAD e resolver conflitos, especialmente em:
- `Main.cs`
- `ColonyView.cs`
- `Colony3D.cs`
- `.github/workflows/ci.yml`
- documentos de ritmo, ciclo de vida e experiência inicial.

**Atenção de design:** #175 declara velocidade normal de 2 minutos de jogo por segundo; a velocidade rápida preserva o ritmo anterior. O próprio PR diz que metas da primeira hora só cabem na velocidade rápida. AG-03/AG-06 devem confirmar que essa experiência é intencional e que o onboarding não exige aceleração para cumprir o ritmo esperado.

**Aceitação:** CI completa verde após combinação com #177; testar ritmos normal/rápido/muito rápido, animações, 2D/3D, sucessão, paredes, famílias, propostas e abertura.

### Etapa 3 — Integrar #176 (flora e fauna decorativa)
Somente depois de #177 integrado e de a branch de #176 estar atualizada com o HEAD final. Confirmar que continua cosmético, não altera estado salvo nem introduz interações não aprovadas.

**Aceitação:** validar costa, mata, lagoa e riacho; neblina/descoberta; estações; 2D/3D; colisões e desvio visual; draw calls e CPU; ausência de impacto indevido na simulação. Teste Windows/GPU continua necessário para fechar risco visual/desempenho.

### Etapa 4 — Resolver #173 (dicas e controles)
#173 continua draft e aguarda teste/aprovação do responsável humano. Atualizar a branch sobre o `main` resultante das etapas anteriores e revisar:
- `Main.cs`, `project.godot`, CI e textos.
- Dicas e controles em 2D/3D.
- Escalas de texto 100%, 130% e 150%.
- Layout em 960×540.
- Compatibilidade com saves atuais (formato 18), sem reintroduzir pressupostos da versão 16.
- Preferências de dicas e reativação pelo menu.

**Gate humano:** o responsável deve jogar e aprovar explicitamente antes de retirar draft e integrar.

## 4. Matriz de gates

| Gate | Responsável | Evidência |
|---|---|---|
| Diff e dependências | AG-11 | Diff contra HEAD atualizado e conflitos resolvidos |
| Critérios de design | AG-03/04/05/06/08/09 | Parecer documentado |
| Build e testes | AG-14 / CI | Execução verde no commit integrado |
| Compatibilidade de saves | AG-11 / AG-14 | Migração e testes de saves antigos |
| Visual e hardware | AG-08/09/10 + responsável humano | Evidência em Windows com GPU |
| Auditoria final | AG-15 | Matriz requisito-evidência e achados resolvidos |
| Aprovação #173 | Responsável humano | Playtest e aprovação explícita |

## 5. Regras de merge

1. Não mesclar PR draft.
2. Não mesclar #176 antes de #177.
3. Atualizar branches sobre o HEAD real de `main` antes de resolver conflitos.
4. Não presumir que testes isolados garantem a integração conjunta.
5. Executar CI completa no estado integrado.
6. Não fechar pendências Windows/GPU sem evidência.
7. Não alterar formato de salvamento sem migração e testes.
8. Não fazer merge automático como parte deste plano; cada merge requer revisão e gates satisfeitos.

## 6. Riscos e decisões em aberto

- **Alto:** conflitos de código e CI entre #175 e #177.
- **Alto:** preservar migração de saves 17 → 18 e leitura de formatos anteriores.
- **Alto:** falta de validação Windows/GPU relatada em #175/#176/#177.
- **Médio:** #173 aguarda aprovação humana e sobrepõe código já alterado.
- **Médio:** ritmo normal mais lento pode conflitar com tempos planejados de onboarding.
- **Médio:** desempenho e leitura visual da vegetação/fauna na ilha ampliada.

## 7. Recomendação executiva

Sequência recomendada: **#177 → #175 → #176 → #173**, com #174 já integrado. A ordem #175/#176 é deliberada: #176 depende de #177 e conflita com #175 em apresentação e arquivos compartilhados. Validar primeiro a base da ilha e depois o ritmo reduz variáveis por rodada. #173 fica por último porque permanece draft, depende de playtest humano e toca vários arquivos de UI e CI.

Esta é uma recomendação, não autorização para mesclar. Parar em qualquer gate vermelho e retornar para correção.

## 8. Limites da revisão

Análise baseada em metadados, descrições, listas de arquivos alterados e status checks retornados pelo conector. Não foi executado build, teste local, profiling, inspeção visual em hardware ou merge nesta atividade. Status checks vazios não equivalem a sucesso.
