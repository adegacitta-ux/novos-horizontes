# Plano de validação — abertura dos primeiros 30 minutos

> Documento de produto e QA. Consolida o que já existe e define como validar a primeira experiência de uma pessoa que nunca jogou NOVOS HORIZONTES.
> Não declara que o playtest humano foi realizado nem que os critérios já foram aprovados.
> Base documental: versão 0.49.3 e documentos de abertura consultados em 2026-12-27.

## 1. Objetivo

Fazer os primeiros 30 minutos parecerem o começo de uma jornada, não um tutorial. O jogador deve entender o que está acontecendo, aprender os comandos enquanto resolve necessidades reais, reconhecer pessoas diferentes e terminar com vontade de continuar.

A experiência deve preservar a direção aprovada: mundo natural, atmosfera equilibrada, narrativa cinematográfica, interface adaptável e o mapa como centro da experiência.

## 2. Estado confirmado

| Parte | Estado documental | Evidência |
|---|---|---|
| Prólogo do Constância e chegada à ilha | Implementado | `docs/FIRST_HOUR.md`, seção 3; `docs/OPENING_EXPERIENCE.md`, seção 3 |
| Escolha do local do acampamento e começo da sobrevivência | Implementado em versões anteriores | `docs/OPENING_EXPERIENCE.md`, seção 4 |
| Dicas de controles e localização das informações | Integrado na 0.49.3 | PR #173, mesclado; `Hints.cs`, `Texts.Hints.cs`, `GameHud.Hints.cs` |
| Dicas curtas, uma por vez, sem pausar a simulação | Implementado | PR #173 e `docs/TUTORIAL_AND_KNOWLEDGE.md`, seção 3.2 |
| Conhecimento e consulta de controles/câmera | Implementado em parte | PR #173; lacunas de conhecimento prático continuam documentadas |
| Roteiro narrativo de cinco capítulos na primeira hora | Aprovado como direção | `docs/FIRST_HOUR.md` |
| Ritmo das dicas com jogador iniciante | Não validado | Limite declarado no PR #173 |
| Experiência completa de 30 minutos com pessoa iniciante | Não validada | Não há resultado de playtest humano anexado |

**Distinção:** testes automatizados em 2D/3D comprovam aspectos de interface e comportamento, não comprovam que uma pessoa iniciante compreenda o jogo ou se envolva com a abertura.

## 3. Sequência de experiência a validar

Os tempos abaixo são marcos de observação, não cronômetros que o jogo deve impor. A velocidade normal atual é de 12 minutos por dia; portanto, 30 minutos reais representam aproximadamente dois dias e meio de jogo sem pausas. O jogador pode acelerar, pausar ou explorar, e o roteiro não deve forçar a passagem do tempo.

| Tempo real aproximado | Experiência esperada | Evidência observável |
|---|---|---|
| 0–3 min | O naufrágio e a chegada apresentam o lugar, o grupo e o fundador | O jogador identifica quem controla e entende que chegou a uma ilha desconhecida |
| 3–5 min | Primeira descoberta do território | O jogador observa algo por iniciativa própria: recurso, paisagem, pessoa ou possibilidade |
| 5–10 min | Aprende movimentação, câmera e leitura do próximo passo enquanto explora | Consegue mover o fundador e a câmera sem ajuda externa; explica o objetivo imediato |
| 10–15 min | Escolhe onde acampar e começa a preparar abrigo | Entende que o local é uma decisão sua e percebe a resposta do grupo |
| 15–20 min | Acompanha coleta, transporte e construção; descobre a fogueira | Consegue explicar de onde vêm os materiais e o que está sendo construído |
| 20–25 min | Vê a primeira consequência concreta da preparação e reconhece necessidades do grupo | Liga uma ação a um resultado visível; identifica pelo menos um morador por comportamento ou característica |
| 25–30 min | Começa a lidar com água, alimento e estoque, conforme o estado real da partida | Encontra as informações necessárias sem abrir painéis aleatórios; sabe dizer qual problema pretende resolver em seguida |

Não exigir que todos os jogadores atinjam a mesma etapa no mesmo minuto. Registrar o estado real da partida, a velocidade escolhida e o que o jogador fez.

## 4. Regras de apresentação

1. **A história abre a porta; o jogador assume o controle.** Evitar uma segunda introdução textual depois da sequência do naufrágio.
2. **Uma orientação principal por vez.** A dica contextual ensina o comando; o quadro Próximo passo explica a necessidade e o objetivo. Não duplicar o mesmo texto nos dois.
3. **Não ensinar por antecipação.** Estoque, ferramentas, clima e outros sistemas entram quando aparecem ou se tornam relevantes.
4. **Não transformar conversa em missão.** As falas e gestos de Ana, Bento e Clara dão personalidade; não devem virar uma lista de tarefas.
5. **A simulação continua.** Dicas e painéis da partida não pausam o tempo. O jogador pode dispensar, ignorar e consultar depois.
6. **Mostrar a consequência no mundo.** Preferir moradores carregando materiais, montando abrigos, acendendo a fogueira e mudando sua rotina a mensagens que apenas anunciam o resultado.
7. **Preservar o mapa.** Evitar cartões grandes, excesso de indicadores, sobreposição de painéis e instruções simultâneas.
8. **Não fabricar drama.** Descobertas, riscos, diálogos e consequências devem derivar do estado real da partida.

## 5. Protocolo de playtest sem ajuda

### Participantes

Convidar de 3 a 5 pessoas que nunca jogaram NOVOS HORIZONTES. Testar individualmente, sem explicar controles ou sugerir o que fazer. Não usar o criador do jogo como participante representativo.

### Preparação

- Usar a mesma build identificada e registrar seu commit/versão.
- Restaurar preferências de dicas para cada participante.
- Começar uma partida nova, com configurações padrão e apresentação 2D padrão.
- Registrar resolução, escala de interface, controles, velocidade do tempo e duração.
- Gravar tela e áudio somente com consentimento.
- Não corrigir o jogador durante a sessão; intervir apenas para resolver falha técnica ou encerrar por desconforto.

### Observação

O observador deve anotar, sem interromper:

- primeira ação voluntária após receber controle;
- primeira descoberta que o participante comenta espontaneamente;
- tempo até mover o fundador, mover a câmera e usar zoom;
- se compreende o quadro Próximo passo sem explicação;
- se distingue clicar para trabalhar de clicar para selecionar/inspecionar;
- se entende como escolher o local e iniciar uma construção;
- se percebe quem está trabalhando e para onde vão os materiais;
- se localiza estoque, pessoas, relógio e menu;
- quando ignora, fecha ou perde uma dica;
- cada momento de espera sem atividade útil;
- cada tentativa repetida, erro, hesitação ou pedido de ajuda;
- qual morador consegue reconhecer e por quê;
- o que diz que pretende fazer depois dos 30 minutos.

### Perguntas após a sessão

Fazer perguntas abertas, sem sugerir respostas:

1. O que aconteceu até aqui?
2. Qual é o problema mais importante do grupo agora? Como você sabe?
3. O que você descobriu que não esperava?
4. Quem são as pessoas de quem você se lembra? O que as diferencia?
5. Qual decisão sua teve uma consequência que você percebeu?
6. O que você gostaria de fazer em seguida?
7. Em que momento ficou sem saber o que fazer ou onde encontrar uma informação?

## 6. Critérios de aceite

A abertura só pode ser considerada validada quando:

- pelo menos 4 de 5 participantes conseguem explicar o objetivo imediato sem ajuda;
- pelo menos 4 de 5 executam movimentação, câmera e zoom sem instrução externa;
- pelo menos 4 de 5 iniciam uma construção e explicam de forma razoável os materiais e o trabalho envolvidos;
- pelo menos 4 de 5 localizam estoque e informações dos moradores;
- pelo menos 3 de 5 identificam espontaneamente um morador por algo além do nome;
- pelo menos 3 de 5 explicam uma cadeia simples de causa e consequência;
- pelo menos 3 de 5 dizem espontaneamente o que querem fazer em seguida;
- não existe bloqueio técnico, dica ilegível, painel essencial inacessível ou erro que impeça a progressão.

Esses limiares são critérios iniciais de produto, não métricas de retenção. Um resultado abaixo do limiar deve gerar investigação da causa, não adição automática de mais tutorial.

## 7. Matriz de correção

| Problema observado | Resposta preferida | Evitar |
|---|---|---|
| Não sabe para onde ir | Melhorar hierarquia e contexto do Próximo passo | Adicionar várias setas e notificações |
| Não entende um controle | Ajustar a dica específica e seu momento | Repetir todas as instruções |
| Não entende por que construir | Mostrar necessidade, custo e consequência | Obrigar a construir por exercício |
| Não percebe o trabalho dos moradores | Melhorar legibilidade de transporte, tarefas e progresso | Substituir a simulação por barras genéricas |
| Não cria vínculo com pessoas | Melhorar apresentação de gestos, histórias e diferenças observáveis | Forçar eventos emocionais |
| Não encontra informação | Ajustar rótulo, ícone, agrupamento ou dica contextual | Abrir painéis automaticamente em sequência |
| Fica esperando | Verificar ritmo de tarefas e atividades paralelas | Acelerar artificialmente o relógio |
| A tela parece carregada | Remover redundância e revelar informação por contexto | Adicionar mais cartões e listas |

## 8. Escopo da próxima execução

1. Revisar a implementação atual da abertura contra esta sequência, em 2D e 3D.
2. Conferir se as dicas aparecem na ordem certa, sem sobreposição com o Próximo passo e sem cobrir o mapa.
3. Conferir a passagem do prólogo para o controle e o primeiro ciclo de abrigo/fogueira.
4. Verificar o primeiro amanhecer e a entrada das necessidades de água e alimento.
5. Preparar uma build identificada para playtest humano.
6. Executar o protocolo com 3 a 5 participantes e anexar resultados, observações e evidências.
7. Só então propor alterações de código ou considerar a abertura validada.

## 9. Limites e decisões preservadas

- Não criar uma tela de tutorial concluído.
- Não exigir exercícios nem bloquear a simulação para ensinar.
- Não alterar duração do dia, dificuldade, economia ou progressão sem evidência do playtest e aprovação.
- Não transformar os cinco capítulos de `docs/FIRST_HOUR.md` em missões lineares.
- Não afirmar que o jogo já cumpre as metas de envolvimento; elas precisam ser medidas com pessoas.
- A aprovação deste plano não equivale à aprovação da abertura final.
