# Notas técnicas, validações e riscos

## Objetivo

Manter um registro técnico útil para reproduzir problemas, entender regressões e preservar decisões. Este documento é um índice e um protocolo: não afirma que testes ou medições foram executados quando não há registro.

## Estado inicial

Na criação deste documento, não há aqui uma lista de bugs confirmados nem resultados novos de teste. Isso não significa ausência de bugs; significa apenas que nenhuma ocorrência foi registrada nesta página.

A situação dos marcos e das frentes de desenvolvimento está em [DEVELOPMENT_STATUS.md](DEVELOPMENT_STATUS.md). Os critérios de escopo permanecem em [ROADMAP.md](ROADMAP.md).

## Registro de validação

Para cada validação relevante, registrar:

- **Data:**
- **Objetivo/hipótese:**
- **Commit (SHA completo):**
- **Branch:**
- **Ambiente:** sistema operacional, hardware relevante, versão do Godot/.NET e configuração.
- **Build/comando executado:**
- **Testes/cenários executados:**
- **Dados de entrada:** seed, save inicial, duração e população, quando aplicável.
- **Resultado observado:** números, logs ou comportamento reproduzível.
- **Resultado esperado:**
- **Conclusão:** passou, falhou, inconclusivo ou não executado.
- **Limitações e próximos passos:**

Não registrar apenas “testado” ou “funciona”. Informar o que foi exercitado e em qual ambiente. Não generalizar um resultado de uma máquina para todas as plataformas.

## Riscos e regressões

Ao investigar uma regressão, registrar:

1. sintoma observável e impacto no jogador;
2. primeira versão/commit em que foi observado, se conhecido;
3. versão/commit em que não ocorria, se conhecido;
4. passos mínimos para reproduzir;
5. frequência e condições;
6. sistemas envolvidos e possíveis efeitos em cadeia;
7. hipótese de causa, claramente separada da causa confirmada;
8. correção aplicada e teste de regressão;
9. risco residual e acompanhamento necessário.

Priorizar riscos que afetem a integridade do save, a coerência da simulação, a autonomia dos habitantes, a economia/ecologia, a estabilidade e o desempenho de partidas longas.

## Protocolo de regressão da simulação

Uma alteração pequena pode mudar resultados muito depois, especialmente quando altera ordem de atualização, temporização, seleção de tarefas ou disponibilidade de recursos. A avaliação deve considerar os efeitos indiretos e não apenas o comportamento imediato.

Quando aplicável:

- repetir cenários com seed e estado inicial registrados;
- comparar antes/depois no mesmo cenário e configuração;
- observar vários ciclos de jogo, estações e transições relevantes;
- verificar necessidades, estoques, produção/consumo, emprego, relações, autonomia e eventos afetados;
- observar partidas longas e crescimento de população quando o sistema alterado puder acumular efeitos;
- comparar logs e métricas, distinguindo variação esperada de regressão;
- testar save/load antes e depois da mudança;
- registrar custo de CPU/memória e condições de medição quando desempenho estiver em questão.

Se a simulação não for determinística, registrar essa limitação e usar repetições suficientes para não tirar conclusões de uma única execução. Não declarar equivalência entre execuções sem critério definido.

## Salvamentos e dados persistidos

Para qualquer alteração em dados persistidos, documentar:

- versão do formato de save antes/depois;
- campos adicionados, removidos ou reinterpretados;
- estratégia de migração e comportamento em caso de falha;
- testes com saves representativos de versões anteriores;
- confirmação de que save/load preserva estado e relações relevantes.

A versão do jogo não substitui a versão do formato de save. Mudanças incompatíveis precisam de decisão explícita e comunicação clara.

## Instrumentação e ferramentas temporárias

Harnesses, hooks, logs verbosos, flags e instrumentação de diagnóstico devem ter objetivo, escopo e forma de remoção documentados. Antes de uma entrega, verificar se:

- a instrumentação é necessária no produto ou deve ser removida;
- não altera indevidamente a ordem, o tempo ou o resultado da simulação;
- não expõe dados internos ou degrada desempenho;
- não depende de configuração local não reproduzível;
- os arquivos temporários e artefatos de diagnóstico não foram incluídos por acidente.

Uma ferramenta temporária pode ser útil durante a investigação, mas não deve se tornar parte da build distribuída sem decisão deliberada.

## Known issues

Registrar aqui apenas problemas observados e reproduzíveis, com impacto e condição conhecidos. Não preencher esta seção com suspeitas.

| Problema | Impacto | Condição/versão | Contorno | Estado |
| --- | --- | --- | --- | --- |
| Nenhum problema confirmado registrado nesta página. | — | — | — | Não avaliado |

A linha acima descreve o estado do registro, não garante que o jogo esteja livre de problemas.

## Decisões técnicas

Para decisões duradouras, registrar:

- contexto e problema;
- opções consideradas;
- decisão e justificativa;
- consequências e trade-offs;
- sistemas/documentos afetados;
- condição que justificaria rever a decisão.

Quando a decisão já estiver documentada em um documento especializado, referenciar esse documento em vez de duplicar a especificação.

## Pós-incidente / post-mortem

Após uma regressão ou falha importante, registrar sem atribuição de culpa:

- o que aconteceu e quem/que sistemas foram afetados;
- como foi detectado;
- linha do tempo em nível suficiente para entender o incidente;
- causa raiz confirmada e fatores contribuintes;
- por que os testes/controles existentes não detectaram antes;
- correção e medidas preventivas;
- responsáveis e critérios de conclusão, quando definidos;
- lições que devem alterar processo, arquitetura ou testes.

Não transformar hipótese em causa raiz sem evidência.
