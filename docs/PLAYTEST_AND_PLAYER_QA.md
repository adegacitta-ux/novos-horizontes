# Playtest, QA de experiência e qualidade de jogo

## Objetivo

Garantir que Novos Horizontes seja avaliado como jogo jogável, não apenas como software que compila e passa em testes automatizados. A qualidade de experiência é uma frente permanente de produção e um critério de aceite de versões.

Este documento define o processo. **Não afirma que sessões com jogadores já foram realizadas**: resultados só podem ser registrados depois de uma sessão real, com build identificada e evidências.

## Responsabilidades

As responsabilidades abaixo são funções de produção. Podem ser acumuladas em uma equipe pequena, mas a pessoa que implementou uma mudança não deve ser a única a avaliá-la.

- **Game Design:** define a intenção da experiência, hipóteses, decisões esperadas, ritmo e critérios de diversão.
- **QA funcional:** verifica regras, regressões, estabilidade, compatibilidade, controles e reprodução de defeitos.
- **Playtest / UX Research:** recruta e observa jogadores, sem ensinar durante a sessão; registra comportamento, dúvidas, estratégias e comentários.
- **Level Design e UX:** avaliam orientação espacial, leitura do mundo, descoberta, câmera, interface e fluxo de objetivos.
- **Direção de arte e áudio:** avaliam legibilidade, atmosfera, animação, som, feedback e coerência da apresentação.
- **Balanceamento e análise:** examinam economia, dificuldade, ritmo, progressão e resultados de partidas; distinguem simulação automatizada de experiência humana.
- **Produção:** agenda sessões, mantém a matriz de cobertura, prioriza problemas e impede que resultados não realizados sejam apresentados como validação.

Quem implementa pode acompanhar a sessão em silêncio, mas não deve conduzir o jogador nem explicar como superar dificuldades. Sempre que possível, a análise é feita por alguém que não implementou a funcionalidade.

## Tipos de avaliação — não são intercambiáveis

1. **Testes automatizados:** verificam regras e cenários reproduzíveis.
2. **QA funcional e de regressão:** verifica se o build funciona nas plataformas, resoluções e configurações previstas.
3. **Playtest observado:** verifica o que pessoas reais fazem, entendem, sentem e escolhem.
4. **Avaliação especializada:** examina design, arte, áudio, acessibilidade e balanceamento.
5. **Teste de continuidade:** observa sessões longas, repetição, fadiga, estabilidade do ritmo e motivação para continuar.

Passar em uma categoria não substitui as outras. Simulações de dias de jogo não contam como sessões com jogadores.

## Protocolo de sessão

### Preparação

Registrar antes da sessão:

- identificador e versão do build, commit e plataforma;
- objetivo e perguntas de pesquisa;
- perfil relevante do participante (por exemplo: nunca jogou o projeto, experiência com city-builders ou survival), sem coletar dados pessoais desnecessários;
- cenário, duração prevista, controles e configurações;
- critérios observáveis de sucesso e riscos conhecidos;
- autorização para gravação, quando houver. A participação não depende de aceitar gravação.

Usar uma build reproduzível. Não atualizar o jogo durante uma sessão. Registrar resolução, escala de UI, modo 2D/3D, dispositivo de entrada e qualquer condição que possa afetar o resultado.

### Condução

- Explicar apenas a tarefa da pesquisa, não os comandos ou a solução.
- Pedir que o participante pense em voz alta quando isso não atrapalhar a experiência.
- Não corrigir, sugerir caminhos nem defender decisões de design.
- Registrar ações, hesitações, erros, retornos, consultas a menus, abandono de objetivos e pedidos de ajuda.
- Distinguir observação (“tentou clicar três vezes no recurso”) de interpretação (“não entendeu que era interativo”).
- Ao final, perguntar o que foi prazeroso, frustrante, confuso, surpreendente e o que faria a pessoa parar ou continuar jogando.

### Registro obrigatório

Cada sessão gera um relatório com:

- build/commit, data, plataforma e configuração;
- perfil agregado do participante, sem identificação pessoal;
- tarefa e contexto;
- linha do tempo dos eventos importantes;
- observações objetivas e falas curtas relevantes;
- problemas, severidade, frequência e evidência;
- pontos de prazer, tensão, descoberta e frustração;
- hipóteses e recomendações, separadas dos fatos observados;
- limitações da sessão e próximos testes.

Não inventar falas, métricas, participantes ou resultados. Não transformar opinião isolada em consenso.

## Cobertura mínima da experiência

A matriz é aplicada progressivamente conforme o conteúdo existente no build. Funcionalidades ainda não implementadas são marcadas como “não disponível”, nunca como aprovadas.

| Jornada | O que observar |
| --- | --- |
| Primeira partida e naufrágio | Entendimento do contexto, objetivo, controles e primeiro passo sem explicação externa |
| Primeiros 15 minutos | Orientação, câmera, interação com mundo, leitura de avisos e autonomia |
| Sobrevivência inicial | Clareza de causas e consequências, pressão, escolhas e possibilidade de recuperação |
| Moradores e trabalho | Compreensão de necessidades, tarefas, prioridades, ferramentas e comportamento dos habitantes |
| Construção do acampamento/vila | Descoberta de opções, leitura de custos e bloqueios, satisfação e feedback da obra |
| Crescimento da vila | Ritmo, carga de gestão, microgerenciamento, legibilidade e desempenho |
| Progressão longa | Novos objetivos, variedade de decisões, consequências, repetição e motivação para continuar |
| Interface e acessibilidade | Descoberta de funções, legibilidade, escalas, teclado/mouse e sobreposições |
| Apresentação audiovisual | Câmera, animações, iluminação, áudio, atmosfera e feedback de ações |

Para cada marco, selecionar as jornadas afetadas e pelo menos uma jornada anterior para verificar regressões de experiência.

## Métricas e evidências

Não usar uma nota única de “diversão”. Combinar evidências:

- conclusão da tarefa sem ajuda;
- tempo e tentativas até descobrir uma ação;
- erros, cliques sem efeito e caminhos abandonados;
- vezes em que o participante abriu/fechou painéis ou perdeu o contexto;
- momentos de confusão, frustração, surpresa e satisfação relatados;
- decisões espontâneas e objetivos que o jogador escolheu perseguir;
- intenção declarada de continuar e motivo — tratada como opinião, não como prova isolada.

Quando houver amostra suficiente, comparar participantes e versões. Sempre informar o tamanho e o perfil da amostra. Não estabelecer metas numéricas arbitrárias antes de obter uma linha de base.

## Severidade e triagem

- **Bloqueador:** impede iniciar ou continuar, causa perda de progresso, corrupção de save ou impede concluir a jornada central.
- **Crítico:** torna uma mecânica central incompreensível, injusta ou impraticável para o público pretendido.
- **Alto:** gera confusão recorrente, microgerenciamento excessivo, feedback enganoso ou quebra importante de ritmo.
- **Médio:** atrito localizado, baixa clareza ou apresentação inconsistente com alternativa viável.
- **Baixo:** polimento, preferência ou ocorrência rara sem impacto relevante.

Cada achado deve conter passos para reproduzir, resultado esperado/observado, build, frequência, evidência e impacto no jogador. Problemas de experiência devem virar issues rastreáveis, ligados à versão e ao relatório da sessão.

## Gate de qualidade por versão

Uma versão só pode ser declarada **validada em experiência** quando:

1. os testes automatizados e QA funcional aplicáveis têm resultado registrado;
2. as jornadas afetadas foram avaliadas em build identificada;
3. houve playtest humano adequado ao risco da mudança — ou a ausência foi explicitamente registrada como pendência;
4. problemas bloqueadores e críticos foram resolvidos ou a versão foi bloqueada;
5. problemas altos têm decisão explícita: corrigir antes, aceitar temporariamente com justificativa, ou adiar com responsável e marco;
6. a revisão não foi feita exclusivamente por quem implementou;
7. o relatório registra limitações, plataforma não testada e cobertura ausente.

Sem jogador real, usar o estado **“não validada por playtest”**. Não substituir por “aprovada”, “testada” ou “divertida” com base em CI, simulações ou opinião da equipe.

## Aplicação imediata ao projeto

- A próxima versão que alterar abertura, câmera, interface, sobrevivência, trabalho ou construção deve incluir uma sessão observada cobrindo o fluxo afetado.
- A 0.57.3 — Construir e Trabalho — precisa de avaliação em partida real: descobrir uma construção, interpretar custo/falta, iniciar/cancelar uma obra, abrir Trabalho, alterar prioridades e ferramentas, voltar ao mundo e continuar a partida sem orientação do observador.
- A avaliação deve ocorrer em Windows no hardware de referência, além das verificações automatizadas 2D/3D. Se o hardware não estiver disponível, registrar a lacuna; não declarar validação de plataforma.
- Antes de declarar a primeira hora validada, realizar sessões com jogadores que não conheçam o projeto. Incluir também jogadores experientes em jogos de sobrevivência e construção para avaliar profundidade e ritmo.
- Depois de cada sessão, priorizar correções, atualizar issues e repetir somente os cenários afetados e as regressões necessárias.

## Modelo de relatório

```markdown
# Playtest — [versão / build]

- Commit:
- Data:
- Plataforma / hardware:
- Modo / resolução / escala:
- Perfil agregado:
- Observador:
- Objetivo da sessão:

## Tarefas
1.
2.

## Linha do tempo e observações
| Momento | Ação observada | Fala (se relevante) | Impacto |
| --- | --- | --- | --- |

## Achados
| ID/issue | Severidade | Frequência | Evidência | Próxima ação |
| --- | --- | --- | --- | --- |

## Experiência percebida
- Prazer:
- Confusão:
- Frustração:
- Descoberta:
- Vontade de continuar e motivo:

## Limitações e cobertura ausente

## Decisão
- [ ] Validada em experiência
- [ ] Validada com ressalvas
- [ ] Não validada por playtest
- [ ] Bloqueada

Responsável pela decisão:
Justificativa:
Próxima verificação:
```

## Princípio final

O objetivo não é fazer o jogador confirmar o que a equipe já acredita. É descobrir, observando o que ele realmente faz, onde o jogo funciona, onde falha e o que merece mudar. A diversão não é presumida pelo time: é investigada e continuamente melhorada.
