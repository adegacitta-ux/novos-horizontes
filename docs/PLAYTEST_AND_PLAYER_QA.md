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

## Operação contínua: pessoas, cadência e responsabilidade

O processo só existe de verdade quando há agenda, responsáveis, participantes e builds disponíveis. Esta seção transforma o protocolo em rotina operacional.

### Donos das etapas

Cada ciclo de playtest precisa nomear no registro:
- **Responsável pelo ciclo (Produção):** escolhe a pergunta de pesquisa, garante build, agenda, recruta e acompanha as correções.
- **Responsável pela sessão (UX Research / Playtest):** prepara tarefas neutras, conduz sem ensinar e entrega o relatório.
- **Responsável pelo produto (Game Design):** interpreta os achados junto com o contexto de design e decide quais hipóteses precisam mudar.
- **Responsável pela qualidade (QA):** reproduz defeitos, abre/relaciona issues, verifica correções e regressões.
- **Responsável pela decisão de aceite:** pessoa diferente do implementador principal, com autoridade para recomendar aprovação, ressalvas ou bloqueio.

Em equipes pequenas uma pessoa pode acumular funções, mas o relatório deve mostrar quem fez cada papel. O implementador não pode conduzir nem aprovar sozinho a própria mudança. Se não houver pessoa disponível para uma função, registrar a lacuna e não simular sua execução.

### Painel de participantes

Manter um grupo recorrente de participantes recrutados, com diversidade de experiência:
- pessoas que nunca jogaram Novos Horizontes;
- jogadores de city-builders;
- jogadores de survival/colony sim;
- jogadores menos familiarizados com estratégia/gestão;
- participantes que usem configurações de acessibilidade ou diferentes dispositivos de entrada, quando disponíveis.

Registrar apenas perfil de jogo relevante e consentimento. Não coletar dados pessoais desnecessários. Não tratar amigos da equipe ou desenvolvedores como substitutos do público externo. A equipe pode fazer testes internos exploratórios, claramente rotulados como internos.

### Cadência mínima de produção

- **A cada PR com mudança visível ou de fluxo:** teste funcional direcionado e revisão da experiência afetada; playtest humano quando a mudança alterar compreensão, decisão, ritmo, dificuldade ou satisfação.
- **A cada marco jogável integrado:** sessão de fluxo completo com participante que não conheça a versão, cobrindo a jornada principal.
- **Antes de cada release candidata:** rodada de regressão de experiência, incluindo abertura, partida em andamento, salvamento/retomada e progressão disponível.
- **Após correções de achados críticos/altos:** repetir o cenário que falhou e verificar a jornada adjacente.
- **Periodicamente em sessões longas:** avaliar repetição, monotonia, progressão, desempenho percebido e vontade de continuar.

A frequência e o tamanho da amostra devem crescer com o risco e a abrangência da mudança. Uma sessão exploratória pequena encontra problemas; não prova que eles não existem.

### Esteira de build para jogar

Nenhuma sessão é agendada sem build identificada e reproduzível. A esteira precisa:
1. produzir pacote executável para a plataforma-alvo;
2. registrar commit, versão, data e configurações;
3. disponibilizar instruções de instalação, controles e canal para reportar falhas;
4. preservar saves de teste e fornecer um save/cenário inicial quando necessário;
5. registrar limitações conhecidas sem esconder problemas;
6. permitir recolher logs e evidências com consentimento.

Build de editor, cena automatizada ou captura de tela não substitui pacote executável. A validação Windows requer execução em PC Windows real; se a equipe não tiver acesso, isso fica como bloqueio de validação de plataforma, não como tarefa presumida concluída.

### Reunião de triagem e ciclo de correção

Depois de cada rodada, Produção, Game Design e QA fazem triagem conjunta:
1. separar defeito, problema de usabilidade, problema de design/balanceamento e preferência individual;
2. agrupar ocorrências equivalentes sem apagar a frequência;
3. atribuir severidade, responsável, versão-alvo e evidência;
4. decidir corrigir, investigar, testar novamente ou aceitar temporariamente com justificativa;
5. acompanhar issue até correção verificada em build posterior;
6. atualizar o relatório e a decisão de aceite.

Não encerrar um achado apenas porque foi criado um ticket ou porque o código foi alterado. É necessário reproduzir a correção no build indicado.

### Indicadores de saúde da experiência

Acompanhar por versão, sem transformar números isolados em metas artificiais:
- tarefas concluídas sem ajuda / tarefas tentadas;
- pontos de abandono e pedidos de ajuda;
- problemas por jornada e severidade;
- reincidência de problemas já corrigidos;
- tempo até o jogador descobrir ações essenciais;
- frequência de decisões espontâneas e objetivos autoescolhidos;
- avaliação qualitativa de prazer, frustração, clareza e vontade de continuar.

Sempre exibir denominador, perfil da amostra e contexto. Não comparar versões com participantes ou condições muito diferentes sem ressalva.

### Bloqueios de produção

- Sem build executável, não há playtest externo.
- Sem participante externo, a sessão é apenas teste interno.
- Sem relatório, não há evidência de playtest.
- Sem verificação da correção, o achado permanece aberto.
- Sem teste em hardware real, a plataforma não está validada.
- Sem sessão longa, não declarar validada a retenção, a progressão prolongada ou a ausência de monotonia.

## Abertura: validação dos primeiros 30 minutos

Esta seção absorve o plano originalmente proposto no PR #183. O objetivo é fazer os primeiros 30 minutos parecerem o começo de uma jornada, não um tutorial: o jogador entende o que está acontecendo, aprende os comandos enquanto resolve necessidades reais, reconhece pessoas diferentes e termina com vontade de continuar. A experiência preserva a direção aprovada: mundo natural, atmosfera equilibrada, narrativa cinematográfica, interface adaptável e o mapa como centro da experiência.

O plano foi fotografado na 0.49.3 (2026-12-27); a `main` atual já está na 0.57.2. Portanto, o estado abaixo é ponto de partida histórico, não foto da build a testar: antes da sessão, reverificar cada item na build identificada que será usada. Nada aqui declara playtest humano realizado nem abertura aprovada.

### Estado de partida a reverificar

| Parte | Estado registrado na 0.49.3 | Evidência citada então |
| --- | --- | --- |
| Prólogo do Constância e chegada à ilha | Implementado | `docs/FIRST_HOUR.md`, seção 3; `docs/OPENING_EXPERIENCE.md`, seção 3 |
| Escolha do local do acampamento e começo da sobrevivência | Implementado em versões anteriores | `docs/OPENING_EXPERIENCE.md`, seção 4 |
| Dicas de controles e localização das informações | Integrado na 0.49.3 | PR #173; `Hints.cs`, `Texts.Hints.cs`, `GameHud.Hints.cs` |
| Dicas curtas, uma por vez, sem pausar a simulação | Implementado | PR #173 e `docs/TUTORIAL_AND_KNOWLEDGE.md`, seção 3.2 |
| Conhecimento e consulta de controles/câmera | Implementado em parte | PR #173; lacunas de conhecimento prático documentadas |
| Roteiro narrativo de cinco capítulos na primeira hora | Aprovado como direção | `docs/FIRST_HOUR.md` |
| Ritmo das dicas com jogador iniciante | Não validado | Limite declarado no PR #173 |
| Experiência completa de 30 minutos com pessoa iniciante | Não validada | Sem resultado de playtest humano anexado |

Testes automatizados em 2D/3D comprovam aspectos de interface e comportamento; não comprovam que uma pessoa iniciante compreenda o jogo ou se envolva com a abertura.

### Sequência de experiência a validar

Os tempos são marcos de observação, não cronômetros que o jogo deve impor. Na velocidade normal registrada no plano original (12 minutos por dia), 30 minutos reais representam aproximadamente dois dias e meio de jogo sem pausas; confirmar a velocidade vigente na build testada. O jogador pode acelerar, pausar ou explorar, e o roteiro não deve forçar a passagem do tempo.

| Tempo real aproximado | Experiência esperada | Evidência observável |
| --- | --- | --- |
| 0–3 min | O naufrágio e a chegada apresentam o lugar, o grupo e o fundador | O jogador identifica quem controla e entende que chegou a uma ilha desconhecida |
| 3–5 min | Primeira descoberta do território | O jogador observa algo por iniciativa própria: recurso, paisagem, pessoa ou possibilidade |
| 5–10 min | Aprende movimentação, câmera e leitura do próximo passo enquanto explora | Consegue mover o fundador e a câmera sem ajuda externa; explica o objetivo imediato |
| 10–15 min | Escolhe onde acampar e começa a preparar abrigo | Entende que o local é uma decisão sua e percebe a resposta do grupo |
| 15–20 min | Acompanha coleta, transporte e construção; descobre a fogueira | Consegue explicar de onde vêm os materiais e o que está sendo construído |
| 20–25 min | Vê a primeira consequência concreta da preparação e reconhece necessidades do grupo | Liga uma ação a um resultado visível; identifica pelo menos um morador por comportamento ou característica |
| 25–30 min | Começa a lidar com água, alimento e estoque, conforme o estado real da partida | Encontra as informações necessárias sem abrir painéis aleatórios; sabe dizer qual problema pretende resolver em seguida |

Não exigir que todos atinjam a mesma etapa no mesmo minuto. Registrar o estado real da partida, a velocidade escolhida e o que o jogador fez.

### Regras de apresentação da abertura

1. **A história abre a porta; o jogador assume o controle.** Evitar uma segunda introdução textual depois da sequência do naufrágio.
2. **Uma orientação principal por vez.** A dica contextual ensina o comando; o quadro Próximo passo explica a necessidade e o objetivo. Não duplicar o mesmo texto nos dois.
3. **Não ensinar por antecipação.** Estoque, ferramentas, clima e outros sistemas entram quando aparecem ou se tornam relevantes.
4. **Não transformar conversa em missão.** As falas e gestos dos moradores dão personalidade; não devem virar lista de tarefas.
5. **A simulação continua.** Dicas e painéis da partida não pausam o tempo. O jogador pode dispensar, ignorar e consultar depois.
6. **Mostrar a consequência no mundo.** Preferir moradores carregando materiais, montando abrigos, acendendo a fogueira e mudando a rotina a mensagens que apenas anunciam o resultado.
7. **Preservar o mapa.** Evitar cartões grandes, excesso de indicadores, sobreposição de painéis e instruções simultâneas.
8. **Não fabricar drama.** Descobertas, riscos, diálogos e consequências derivam do estado real da partida.

### Observação específica da abertura

Além do protocolo geral de sessão, convidar de 3 a 5 pessoas que nunca jogaram Novos Horizontes, individualmente, sem explicar controles ou sugerir o que fazer; o criador do jogo não é participante representativo. Restaurar as preferências de dicas para cada participante e começar partida nova com configurações padrão.

Anotar, sem interromper: primeira ação voluntária após receber o controle; primeira descoberta comentada espontaneamente; tempo até mover fundador, câmera e zoom; se compreende o Próximo passo sem explicação; se distingue clicar para trabalhar de clicar para selecionar/inspecionar; se entende como escolher o local e iniciar uma construção; se percebe quem trabalha e para onde vão os materiais; se localiza estoque, pessoas, relógio e menu; quando ignora, fecha ou perde uma dica; cada espera sem atividade útil; cada tentativa repetida, erro, hesitação ou pedido de ajuda; qual morador reconhece e por quê; e o que pretende fazer depois dos 30 minutos.

Perguntas abertas ao final, sem sugerir respostas: o que aconteceu até aqui; qual é o problema mais importante do grupo e como sabe; o que descobriu que não esperava; de quais pessoas se lembra e o que as diferencia; qual decisão sua teve consequência percebida; o que gostaria de fazer em seguida; e em que momento ficou sem saber o que fazer ou onde encontrar uma informação.

### Critérios de aceite da abertura

A abertura só pode ser considerada validada quando, na amostra de 5 participantes:

- pelo menos 4 explicam o objetivo imediato sem ajuda;
- pelo menos 4 executam movimentação, câmera e zoom sem instrução externa;
- pelo menos 4 iniciam uma construção e explicam de forma razoável os materiais e o trabalho envolvidos;
- pelo menos 4 localizam estoque e informações dos moradores;
- pelo menos 3 identificam espontaneamente um morador por algo além do nome;
- pelo menos 3 explicam uma cadeia simples de causa e consequência;
- pelo menos 3 dizem espontaneamente o que querem fazer em seguida;
- não existe bloqueio técnico, dica ilegível, painel essencial inacessível ou erro que impeça a progressão.

Esses limiares são critérios iniciais de produto, não métricas de retenção. Resultado abaixo do limiar gera investigação da causa, não adição automática de mais tutorial.

### Matriz de correção da abertura

| Problema observado | Resposta preferida | Evitar |
| --- | --- | --- |
| Não sabe para onde ir | Melhorar hierarquia e contexto do Próximo passo | Adicionar várias setas e notificações |
| Não entende um controle | Ajustar a dica específica e seu momento | Repetir todas as instruções |
| Não entende por que construir | Mostrar necessidade, custo e consequência | Obrigar a construir por exercício |
| Não percebe o trabalho dos moradores | Melhorar legibilidade de transporte, tarefas e progresso | Substituir a simulação por barras genéricas |
| Não cria vínculo com pessoas | Melhorar apresentação de gestos, histórias e diferenças observáveis | Forçar eventos emocionais |
| Não encontra informação | Ajustar rótulo, ícone, agrupamento ou dica contextual | Abrir painéis automaticamente em sequência |
| Fica esperando | Verificar ritmo de tarefas e atividades paralelas | Acelerar artificialmente o relógio |
| A tela parece carregada | Remover redundância e revelar informação por contexto | Adicionar mais cartões e listas |

### Execução e limites

Ordem da próxima execução: revisar a abertura atual contra esta sequência em 2D e 3D; conferir ordem das dicas sem sobreposição com o Próximo passo nem cobertura do mapa; conferir a passagem do prólogo para o controle e o primeiro ciclo de abrigo/fogueira; verificar o primeiro amanhecer e a entrada de água e alimento; preparar build identificada; executar o protocolo com 3 a 5 participantes e anexar resultados e evidências; só então propor alterações de código ou considerar a abertura validada.

Limites preservados: não criar tela de tutorial concluído; não exigir exercícios nem bloquear a simulação para ensinar; não alterar duração do dia, dificuldade, economia ou progressão sem evidência do playtest e aprovação; não transformar os cinco capítulos de `docs/FIRST_HOUR.md` em missões lineares; não afirmar que o jogo já cumpre as metas de envolvimento; aprovar este plano não equivale a aprovar a abertura final.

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
