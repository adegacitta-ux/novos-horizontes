# Plano diretor do projeto — 2027

**Estado:** referência operacional aprovada pelo responsável pelo projeto; documentação proposta em PR, ainda não vigente na `main`.
**Data do registro:** 2027-01-02
**Natureza:** direção de produto, prioridades e governança.
**Regra central:** este documento orienta decisões e coordenação. Registrar um plano não autoriza automaticamente implementação, alteração de PR, fechamento de issue ou merge.

## 1. Direção do produto

A prioridade do Novos Horizontes é ser um jogo divertido e envolvente de construir, observar e desenvolver uma sociedade viva. A complexidade da simulação deve servir à experiência — nunca ser um objetivo isolado.

Princípios de produto:
- Diversão acima da complexidade e do realismo sem propósito.
- Sociedade viva, com habitantes autônomos, relações, famílias e trajetórias.
- Sistemas interconectados por relações causais reais e compreensíveis.
- Profundidade sem microgerenciamento constante.
- Progressão perceptível e recompensadora.
- Atmosfera acolhedora, com espaço para curiosidade e contemplação.
- Histórias emergentes específicas de cada partida.
- Clareza, controle, desempenho, estabilidade e confiança.

O detalhamento dos princípios e das perguntas de avaliação está em `docs/PRODUCT_DIRECTION_AND_FUN.md` (PR #297). Esse documento é complementar a este plano; nenhum dos dois substitui especificações técnicas ou decisões canônicas de sistemas.

## 2. Ordem de prioridade do trabalho

1. **Entregar uma versão jogável.** Distinguir explicitamente: CI verde, PR aprovado, merge, build gerado, build testado e publicação/entrega. Nenhum desses estados implica automaticamente o seguinte. Não declarar versão entregue sem artefato e evidência de execução/validação compatíveis.
2. **Confiabilidade do ciclo central.** Preservar estabilidade da simulação, determinismo, integridade de save/load, clareza de UX e desempenho. Testar mudanças no escopo afetado e não confundir testes automatizados com playtest.
3. **Cobertura de Emergência — Fase 1.** Validar a fundação persistível e a primeira cobertura de uma unidade de coleta, sem ampliar o escopo antes de verificar regras, determinismo, elegibilidade, interrupções e save/load.
4. **Resolver a fila existente.** Reavaliar PRs pendentes, bases, dependências, diffs e CI antes de criar frentes paralelas.
5. **Costura entre sistemas.** Manter como plano de design/auditoria até autorização explícita para implementação. Identificar cadeias causais já suportadas pelo código, lacunas e uma possível vertical slice; não inventar receitas, habilidades, bancadas, efeitos ou sistemas que não existam.

## 3. Estado das frentes e PRs no registro

Snapshot consultado em 2027-01-02. GitHub é a fonte de verdade para o estado atual; qualquer agente deve consultar novamente PR, branch, head, base e checks antes de agir.

### PR #297 — direção de produto e diversão
- Documento: `docs/PRODUCT_DIRECTION_AND_FUN.md`.
- Estado no snapshot: aberto, aguardando revisão; documentação apenas.
- Não altera comportamento do jogo.
- Este plano é complementar; não duplicar nem reescrever o trabalho dessa branch sem coordenação.

### PR #295 — fundação persistível da Cobertura de Emergência
- Estado no snapshot: aberto, sem merge.
- Introduz estado e persistência da cobertura; não ativa por si só a mecânica no ciclo de trabalho.
- Validar o diff, migração/compatibilidade de saves e checks no head atual antes de qualquer decisão.
- Não tratar como funcionalidade jogável completa.

### PR #296 — Cobertura de Emergência jogável, Fase 1
- Estado no snapshot: aberto, sem merge; empilhado sobre a branch do PR #295.
- Escopo declarado: cobertura de uma unidade de coleta comum quando o residente original está em pausa de refreshment e existe substituto elegível e ocioso com a mesma atribuição.
- Não inclui caça, pesca, construção, trabalho doméstico ou venda.
- Dependência: não integrar antes da fundação do #295. Validar seleção determinística, elegibilidade, cancelamentos/interrupções, ausência de disputa pelo nó e persistência aplicável.
- Não ampliar o escopo antes de validar a Fase 1.

### PR #281 — simulação de três anos
- Estado no snapshot: aberto, sem merge.
- A base registrada no PR estava atrás da `main` consultada. Antes de qualquer integração, atualizar a base em coordenação com o responsável, inspecionar isolamento e validade do teste e executar CI no novo head.
- Não fechar nem fazer merge sem autorização explícita.

## 4. Costura entre sistemas — direção, não autorização de implementação

Objetivo: fazer com que sistemas existentes produzam consequências produtivas, sociais e narrativas conectadas, sem criar complexidade artificial.

A auditoria deve:
1. Mapear o que existe hoje no código e separar claramente implementação, documentação e hipótese.
2. Identificar entradas, transformações, saídas, dependências de pessoas/ofícios, consumo, perdas e efeitos observáveis.
3. Verificar conservação e rastreabilidade de recursos, determinismo e comportamento em save/load.
4. Identificar consequências legíveis no mundo e na Crônica apenas quando houver fatos reais da simulação e APIs existentes.
5. Propor uma única vertical slice pequena, com critérios de diversão, clareza e validação, antes de qualquer implementação.

Exemplos de perguntas para investigar — não são requisitos aprovados:
- Que transformação real já existe entre recursos, ferramentas, construções e trabalho?
- Que dependências de pessoas e ofícios estão efetivamente implementadas?
- Que consequências o jogador consegue observar e explicar?
- Onde uma ausência ou interrupção já afeta outros sistemas, e onde isso ainda é apenas uma ideia?

Não assumir que humor aumenta produção, que comida preparada existe como cadeia de cozinha, ou que madeira vira tábuas: confirmar cada mecanismo no código antes de especificar.

## 5. Critérios permanentes de decisão

Toda proposta relevante deve responder:
- Melhora a diversão, a compreensão ou o apego à sociedade?
- Cria uma escolha, descoberta, consequência ou história que o jogador perceba?
- O jogador consegue entender o que aconteceu, por que aconteceu e o que pode fazer?
- Reduz ou aumenta microgerenciamento e carga cognitiva?
- O benefício justifica complexidade, custo de manutenção e impacto no desempenho?
- Preserva determinismo, integridade de saves e compatibilidade?
- Como será validada em teste automatizado, cena, build ou playtest — e o que cada evidência não cobre?

Se o benefício não for demonstrável, simplificar, adiar ou rejeitar.

## 6. Governança e limites de autoridade

- Nenhum agente trabalha diretamente na `main`; usar branch própria e PR.
- Não alterar branch, PR ou diagnóstico de outra frente sem coordenação.
- Não fazer merge sem autorização explícita de Ronan, mesmo com CI verde.
- Não fechar PR ou issue de outro agente sem autorização explícita.
- Não transformar auditoria, hipótese ou plano em requisito de implementação sem decisão.
- PRs de documentação não devem carregar mudanças funcionais.
- Relatar com precisão o que foi executado, o SHA validado, os checks, o que não foi testado e o que permanece pendente.
- GitHub é a fonte única da verdade para estado de branches, PRs, issues, CI e releases; este documento é uma diretriz, não um espelho automático desses estados.

## 7. Como usar este documento

Claude e os demais agentes devem ler este plano junto com `AGENTS.md`, `CLAUDE.md`, `docs/AI_CONTEXT.md`, `docs/DECISIONS.md` e os documentos específicos do módulo antes de propor ou executar trabalho. Em caso de conflito com código, especificações ou decisões canônicas, apontar o conflito e pedir decisão; não resolver silenciosamente.

Atualizar este documento somente quando houver decisão de produto ou mudança relevante de prioridade. Atualizações de estado dos PRs devem ser verificadas no GitHub antes de cada ação, não presumidas a partir deste snapshot.

---

Agent: ChatGPT
Agent-Role: documentation
Validation: not run
Validation-Reason: documentation only
