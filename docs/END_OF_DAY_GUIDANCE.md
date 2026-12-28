# Orientação de fim de dia e retorno ao acampamento

## Problema

O relógio da faixa superior informa dia e hora, mas não transforma a aproximação da noite em uma orientação contextual. Quem está explorando ou trabalhando pode continuar longe do acampamento sem perceber que é hora de voltar. Um aviso genérico e repetido vira ruído e não deve interromper a simulação.

## Experiência desejada

O fim do dia deve ser percebido primeiro pelo mundo (luz, céu, sons e rotina dos moradores) e reforçado por uma mensagem curta, discreta e acionável.

### Estados de orientação

1. **Tarde / preparar o retorno** — quando o período de luz estiver se aproximando do fim: “O dia está terminando. É melhor começar a voltar ao acampamento.”
2. **Escurecendo / retorno recomendado** — se o fundador estiver longe do acampamento: “Está ficando tarde. Volte ao acampamento; os outros também estão se recolhendo.”
3. **Noite / contexto local** — se o fundador já estiver no acampamento: não mostrar instrução para voltar. Se ainda estiver fora, orientar sem bloquear movimento: “A noite chegou. Procure voltar ao acampamento.”
4. **Manhã** — encerrar os avisos de retorno; não reapresentar mensagens antigas.

Os textos são exemplos de intenção. A implementação deve usar a linguagem e os dados reais da simulação, sem afirmar que moradores estão voltando se o comportamento ainda não fizer isso.

## Regras de apresentação

- Não pausar o tempo, não mover o fundador automaticamente e não impedir ações.
- Não repetir o mesmo aviso a cada atualização. Cada estágio aparece uma vez por ciclo de dia, com transição clara entre eles.
- Não mostrar “volte” se o fundador já estiver no acampamento ou suficientemente perto dele.
- Se o fundador estiver executando uma tarefa distante, avisar com antecedência; não cancelar nem substituir a ordem.
- Não competir com alertas urgentes de sobrevivência, perigo, fogo ou frio.
- Mensagens devem ser discretas, no sistema de orientação já existente, e desaparecer sem cobrir o mapa.
- Respeitar pausa e aceleração do tempo: os gatilhos usam o relógio simulado, não o relógio real.
- Não criar penalidade nova por permanecer fora. O aviso informa a situação e deixa a decisão com o jogador.

## Tempo e estações

A simulação já expõe GameTime (dia, hora e minuto) e regras de início/fim da noite. A implementação deve consultar a regra oficial do mundo para identificar o entardecer e o início da noite. Não codificar um horário fixo em vários lugares nem presumir que todas as estações tenham o mesmo período de luz. Se ainda não existir uma definição sazonal de entardecer, primeiro identificar com o responsável pelo calendário qual regra é a fonte de verdade; não inventar um nascer/pôr do sol paralelo.

## Apresentação visual e áudio

- A iluminação do mundo deve fazer a transição gradual para o entardecer e para a noite, reaproveitando o sistema de céu/luz existente.
- A trilha sonora e os sons ambientais podem acompanhar a transição, sem adicionar sons artificiais de alarme.
- A rotina dos moradores deve ser observável: retorno, recolhimento ou conclusão segura das tarefas, conforme o comportamento real implementado.
- O aviso textual é apoio, não substituto da leitura visual do mundo.

## Critérios de aceite

- [ ] O jogador percebe a aproximação da noite sem depender apenas de olhar o relógio.
- [ ] Um aviso de preparação aparece antes de escurecer, baseado no calendário/estação do jogo.
- [ ] Se estiver longe do acampamento, recebe uma orientação clara para voltar.
- [ ] Se já estiver no acampamento, não recebe instrução redundante.
- [ ] O aviso não interrompe, teletransporta ou pune o jogador.
- [ ] Cada estágio não fica repetindo em loop; um novo ciclo só começa no dia seguinte.
- [ ] Alertas urgentes mantêm prioridade.
- [ ] Moradores só são descritos como retornando/recolhendo quando a simulação realmente executar esse comportamento.
- [ ] Testes cobrem transições de horário, distância do acampamento, virada do dia, pausa/aceleração e variações sazonais.
- [ ] Playtest humano confirma que a orientação é percebida sem poluir a interface.

## Fora do escopo desta especificação

- Alterar duração do dia ou equilíbrio de sobrevivência.
- Criar penalidades novas por estar fora à noite.
- Forçar o fundador a retornar.
- Implementar um sistema novo de rotina dos moradores sem antes avaliar o comportamento já existente.
- Declarar a experiência validada sem build e playtest.

## Rastreabilidade

- Origem: decisão aprovada por Ronan em 28 dez 2026.
- Agente: ChatGPT.
- Tipo: game design / UX.
- Base consultada: main em 3337f21c87ad1d7614df670f07f81ca35b57449a.
- Estado: especificação documental; implementação, testes e playtest pendentes.

Agent: ChatGPT
Agent-Role: documentation
Validation: not run
Validation-Reason: documentation only
