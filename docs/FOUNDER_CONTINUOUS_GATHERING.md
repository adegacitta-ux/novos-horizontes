# Coleta contínua do fundador por meta

## Objetivo

Quando o jogador dá ao fundador uma ordem de coleta clicando em uma árvore, a ordem deve representar uma intenção de trabalho contínuo, e não apenas o corte de uma única árvore. O fundador deve continuar coletando até cumprir a meta de madeira vigente, salvo interrupção ou impedimento.

Esta é uma diretriz de comportamento. Não afirma que a mecânica já esteja implementada.

## 1. Comportamento esperado

1. O jogador clica em uma árvore válida.
2. O fundador se desloca até ela e executa o corte conforme as regras atuais.
3. Ao concluir, o sistema atualiza o estoque e recalcula a necessidade/meta de madeira.
4. Se ainda faltar madeira, houver árvores acessíveis e a ferramenta/condição permitir, o fundador seleciona outra árvore e continua.
5. O ciclo termina quando a meta é atingida ou quando a atividade deixa de ser válida.

A ordem deve respeitar o limite da meta, evitando coleta excedente desnecessária. Se uma árvore inteira produzir mais madeira do que o necessário para completar a meta, a regra de corte deve respeitar a granularidade real da mecânica e informar eventual excedente, sem descartar ou duplicar recursos.

## 2. Condições de parada e interrupção

A coleta contínua deve parar quando:
- a meta de madeira for atingida;
- não houver árvore válida, acessível e disponível;
- ferramenta necessária estiver ausente ou quebrada;
- surgir necessidade urgente que, pelas regras de autonomia, deva interromper o trabalho;
- o jogador emitir uma ordem incompatível ou cancelar a atividade;
- a área ou o destino se tornar indisponível.

Ao parar, o sistema deve apresentar a causa conhecida: meta atingida, ausência de árvores acessíveis, ferramenta indisponível, interrupção por necessidade ou ordem substituída. Não inventar motivo.

## 3. Integração com prioridades e autonomia

- A meta deve vir das necessidades/prioridades já existentes, não de uma meta paralela específica para o fundador.
- O fundador deve usar a mesma lógica de tarefas, acessibilidade, ferramentas e recursos que os demais habitantes, respeitando as particularidades do controle direto.
- A ordem manual tem prioridade enquanto válida, mas não deve ignorar necessidades críticas ou regras de segurança já existentes.
- Quando a meta for cumprida, o fundador retorna ao estado de disponibilidade/prioridades previsto pelo sistema atual.
- Não criar uma fila infinita de árvores nem continuar cortando quando não houver demanda de madeira.

## 4. Controle do jogador

Um clique em outro destino ou uma nova ordem deve substituir/interromper a coleta de forma previsível. O jogador deve poder cancelar a atividade com os controles já existentes. A UI deve deixar claro quando o fundador está em coleta contínua e qual meta está tentando cumprir, se essa informação existir no domínio.

## 5. Critérios de aceite

- Um clique em uma árvore inicia uma ordem de coleta contínua, não limitada a uma única árvore.
- O fundador procura outra árvore válida enquanto a meta ainda não foi cumprida.
- A coleta termina quando a meta de madeira é atingida.
- Não há coleta sem demanda apenas para manter o fundador ocupado.
- Ferramenta, acessibilidade, necessidades urgentes e ordens do jogador são respeitadas.
- Recursos são adicionados uma única vez e o estoque permanece consistente.
- A causa de parada é identificável e exibida sem inventar estados.
- O comportamento é determinístico e funciona com save/load.
- A lógica reutiliza o sistema existente de tarefas/prioridades, sem criar um subsistema paralelo.

## 6. Auditoria antes da implementação

Antes de alterar código, localizar o fluxo atual do clique na árvore, criação/conclusão da tarefa de corte, atualização do estoque e retorno do fundador ao estado de espera. Identificar por que a tarefa termina após uma árvore e decidir o menor ajuste que permita encadear a próxima tarefa. Adicionar testes para meta cumprida, falta de árvores, ferramenta indisponível, cancelamento, nova ordem, necessidade urgente e consistência do estoque.
