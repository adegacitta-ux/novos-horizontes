# Autonomia do fundador

## Objetivo

Quando não houver uma ordem manual ativa, o fundador deve escolher atividades úteis e coerentes com a situação da comunidade, em vez de permanecer parado aguardando um clique. O jogador continua tendo controle direto: ordens manuais prevalecem sobre escolhas autônomas.

Esta é uma especificação de design; não afirma que a autonomia já esteja implementada.

## Princípios

1. **Controle do jogador primeiro:** uma ordem manual válida não pode ser substituída por uma escolha autônoma.
2. **Autonomia contextual:** sem ordem manual, avaliar necessidades, oportunidades, prioridades e tarefas dos demais.
3. **Continuidade:** ao concluir uma atividade, reavaliar e escolher outra quando houver opção útil.
4. **Causalidade:** toda atividade responde a uma necessidade ou oportunidade real.
5. **Sem duplicação:** respeitar estoque, reservas, capacidade, ferramentas, limites de trabalhadores e tarefas já cobertas.
6. **Limites humanos:** respeitar sede, fome, saúde, cansaço, frio, abrigo, noite e segurança.
7. **Explicabilidade:** mostrar por que escolheu uma tarefa ou por que não há opção viável.
8. **Determinismo e persistência:** preservar comportamento reproduzível e coerência em save/load.
9. **Paridade:** autonomia idêntica na simulação 2D e 3D.

## Modos

### Ordem manual ativa
O fundador atende ao comando do jogador. Se a ordem se tornar inválida, impossível ou for cancelada, retorna à autonomia. Interrupções devem ocorrer em ponto seguro, sem perder carga, materiais, ferramentas ou progresso.

### Sem ordem manual
O fundador avalia tarefas existentes e escolhe uma opção válida. Exemplos, somente quando os sistemas correspondentes permitirem:
- buscar água ou alimento;
- coletar madeira e pedra;
- transportar materiais ao estoque;
- ajudar em construções e reparos;
- fabricar ferramentas;
- cuidar de animais;
- apoiar tarefas comunitárias;
- descansar ou realizar atividades de lazer.

Não é uma lista de tarefas obrigatórias nem uma rotina fixa.

### Após concluir uma atividade
Reavaliar o contexto e escolher a próxima tarefa. Usar uma cadência de decisão adequada para evitar oscilação e reavaliações desnecessárias a cada minuto.

## Critérios de decisão

Considerar segurança e necessidades pessoais urgentes, ordens manuais, necessidades comunitárias, tarefas prioritárias, oportunidades de produção e manutenção, atividades de desenvolvimento e descanso. Essa hierarquia orienta o design, mas não deve substituir sem auditoria a lógica de pontuação existente.

Antes de escolher:
- verificar se há demanda real;
- verificar estoque, reservas e capacidade;
- verificar ferramentas, conhecimento, materiais e acessibilidade;
- verificar quantas pessoas já estão na tarefa;
- respeitar limites de trabalhadores por obra/fonte;
- evitar interromper trabalho comunitário já bem atendido;
- evitar coletar sem destino útil.

O fundador é especial: não recebe automaticamente a mesma atribuição persistente dos moradores e não deve competir cegamente com eles. A lógica existente de escolha de trabalho pode ser reutilizada, mas sem apagar essa distinção.

## Bloqueios e explicação

A interface deve distinguir ordem manual, atividade autônoma, necessidade pessoal, bloqueio e ausência de trabalho viável. Exemplos de mensagens:
- “Foi buscar madeira: o estoque está baixo.”
- “Está ajudando na construção: faltam trabalhadores.”
- “Está descansando: está cansado.”
- “Aguardando: não há trabalho útil disponível.”

Mensagens devem refletir dados reais do domínio; não inventar intenções ou causas.

## Implementação incremental

1. Auditar como cliques, movimento, coleta, caça, construção, transporte, cancelamento e saves representam ordens do fundador.
2. Distinguir explicitamente ordem manual e atividade autônoma, preservando saves antigos.
3. Implementar primeira autonomia restrita para ajudar em construção ou tarefa comunitária já elegível, respeitando limites.
4. Expandir para coleta e transporte quando houver demanda e capacidade.
5. Integrar necessidades pessoais e descanso sem duplicar mecanismos existentes.
6. Adicionar explicações na interface.
7. Expandir para fabricação, animais e demais atividades após validar cada sistema.

Não implementar todas as atividades de uma vez.

## Testes obrigatórios

- Sem ordem manual, escolhe tarefa útil quando existe opção viável.
- Sem trabalho útil, não entra em ciclos de tentativa nem produz sem demanda.
- Ordem manual prevalece e não é abandonada por pontuação autônoma.
- Ao concluir, reavalia e pode escolher outra atividade.
- Não excede limites de trabalhadores nem capacidade de estoque.
- Respeita reservas, ferramentas, materiais, necessidades e segurança.
- Interrupção/cancelamento não perde carga, ferramenta ou progresso.
- Save/load mantém estado coerente.
- Mesmas condições, comandos e semente produzem decisões determinísticas.
- Comportamento equivalente em 2D e 3D.

## Relação com outros documentos

Complementa `docs/AUTONOMOUS_BEHAVIOR_SYSTEM.md`, `docs/ORGANIC_PROGRESSION.md`, `docs/BUILDING_LIFECYCLE_AND_REUSE.md`, `docs/BUILDING_SYSTEM_AUDIT.md` e `docs/UI_UX.md`.

## Fora do escopo

Não remove o controle direto do jogador, não concede recursos ou produtividade artificiais, não permite atividades sem requisitos e não reescreve de uma só vez a autonomia geral dos moradores.
