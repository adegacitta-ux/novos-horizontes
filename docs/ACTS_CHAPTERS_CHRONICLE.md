# Atos, capítulos e Crônica da civilização — Novos Horizontes

**Estado:** direção aprovada pelo Ronan em 2026-12-27.
**Tipo:** estrutura narrativa, apresentação e memória da campanha.
**Relação:** complementa `docs/SURVIVAL_TO_BUILDER_TRANSITION.md`, `docs/OPENING_EXPERIENCE.md`, `docs/FIRST_HOUR.md`, `docs/CONSTANCIA_STORY.md` e `docs/UI_UX.md`.
**Limite:** esta especificação define uma estrutura narrativa. Não declara que capítulos, cenas, capturas históricas ou arquivo visual já estejam implementados.

## 1. Decisão

A campanha de Novos Horizontes será apresentada como uma grande história histórica, com três níveis:

1. **Atos:** grandes períodos da história da civilização. Podem receber uma apresentação cinematográfica especial.
2. **Capítulos:** transformações importantes da comunidade dentro de um ato. Recebem título, texto curto e registro permanente.
3. **Acontecimentos:** fatos da vida e da simulação, como nascimento, casamento, morte, descoberta, crise, construção ou partida. São registrados na Crônica, sem interromper a partida a cada ocorrência.

A história não será uma sequência de fases fechadas. O jogador continua livre para construir, explorar e administrar; atos e capítulos organizam e celebram o que aconteceu, não funcionam como missões obrigatórias.

## 2. Tom e linguagem

A apresentação deve transmitir a sensação de acompanhar uma série histórica, mas a história é produzida pela partida. O jogo não impõe um roteiro de acontecimentos que não ocorreram.

- Títulos breves, memoráveis e ligados à transformação real.
- Narração contida, com linguagem humana e histórica, sem exagero épico constante.
- Tipografia serifada para títulos, texto simples e legível, tons naturais, madeira escura, carvão e dourado envelhecido como detalhe.
- O mundo e as pessoas continuam visíveis sempre que possível.
- Evitar telas de carregamento, longos textos, janelas repetitivas ou confirmações obrigatórias.
- A apresentação cinematográfica é reservada a mudanças de escala e marcos raros; acontecimentos menores não recebem a mesma interrupção.

## 3. Estrutura inicial proposta

A lista abaixo é uma organização editorial inicial, não uma sequência de desbloqueios rígidos. Os capítulos concretos devem ser nomeados e registrados quando os critérios reais forem atendidos.

| Ato | Tema | Capítulos ou marcos possíveis |
|---|---|---|
| I — O começo | Chegada e sobrevivência | A chegada do Constância; O primeiro abrigo; Aprender a sobreviver |
| II — As raízes | Formação da comunidade | Um lugar para chamar de lar; Famílias e ofícios; A vila encontra seu ritmo |
| III — A cidade | Organização e crescimento urbano | A cidade desperta; Novas responsabilidades; A sociedade se organiza |
| IV — Além do horizonte | Navegação e outras comunidades | Preparar a travessia; A primeira travessia; Uma nova comunidade |
| V — Civilizações | Relações entre territórios | Rotas e intercâmbio; Interesses e acordos; Um mundo conectado |
| VI — O legado | Gerações e memória | A herança; O que permanece; O futuro escrito pelas gerações |

Não é obrigatório que todos os atos tenham exatamente três capítulos. Os títulos e a quantidade podem mudar conforme a campanha e os sistemas efetivamente implementados. Não criar capítulo de cidade, diplomacia ou civilizações antes de haver conteúdo real que sustente esse período.

## 4. Apresentação de um ato

A abertura de um ato é um momento raro e especial, reservado a uma mudança histórica ampla. Deve:
- usar o cenário real da partida e a câmera de forma cinematográfica;
- apresentar o número e o título do ato;
- incluir uma frase curta de contexto;
- permitir pular ou acelerar, conforme viabilidade;
- não reiniciar a partida nem alterar regras, recursos ou estado;
- terminar devolvendo o controle ao jogador, preservando câmera, seleção e contexto quando possível.

O primeiro ato começa na abertura do Constância. A passagem da sobrevivência para a comunidade/city builder, definida em `docs/SURVIVAL_TO_BUILDER_TRANSITION.md`, é um marco de transição e pode inaugurar o Ato II, após os critérios de prontidão serem validados.

A primeira travessia é um marco posterior e distinto. Ela pode inaugurar o Ato IV quando a progressão territorial real justificar essa mudança.

## 5. Apresentação de um capítulo

O capítulo é menos intrusivo que um ato:
- faixa ou sobreposição discreta sobre o mundo;
- título e uma frase;
- breve animação de entrada e saída;
- sem pausar o tempo por padrão;
- sem exigir clique para fechar;
- opção de rever na Crônica.

A apresentação automática só ocorre quando o marco é importante, persistente e claramente reconhecível. Se o jogador estiver em uma decisão, janela importante ou outra cena, a apresentação aguarda um momento seguro. O capítulo não deve competir com alertas urgentes.

## 6. Acontecimentos e Crônica

A Crônica é o registro permanente da história daquela partida. Ela deve separar claramente:
- **Atos e capítulos:** estrutura editorial e marcos de progressão.
- **Acontecimentos:** fatos datados, ligados às pessoas e lugares envolvidos quando conhecidos.
- **Consequências:** novos registros ligados ao fato anterior, sem reescrever o passado.
- **Memórias e relatos:** conteúdo subjetivo, sempre identificado como lembrança, opinião ou relato, e não como fato objetivo.

Cada acontecimento deve guardar somente o que a simulação conhece: o que ocorreu, quando, quem participou e, se disponível, onde e por quê. Não inventar causas, intenções, locais, relações ou datas.

O sistema existente da Crônica continua sendo a fonte de fatos. A nova camada de atos e capítulos não duplica nem substitui o histórico de domínio.

## 7. Memória visual da campanha

A visão geral da Crônica pode mostrar uma linha do tempo ilustrada:
- atos e capítulos como divisões principais;
- acontecimentos importantes dentro de cada capítulo;
- retratos, locais e imagens históricas apenas quando houver fonte persistente e fiel;
- mudanças da vila e do território registradas ao longo da campanha.

Não prometer fotografias automáticas ou reconstrução visual de estados antigos se o jogo não guardar dados suficientes para reproduzi-los. Uma imagem de arquivo deve corresponder àquele momento; se não houver captura confiável, usar ilustração editorial identificada como tal ou somente texto.

A possibilidade de consultar o passado não deve exigir recarregar um save antigo nem alterar o estado atual.

## 8. Regras de frequência e interrupção

- Ato: apresentação cinematográfica especial, rara.
- Capítulo: título breve, discreto e sem interrupção longa.
- Acontecimento comum: entra na Crônica e/ou no fluxo de notícias, sem janela modal.
- Acontecimento urgente ou decisão: segue as prioridades de `docs/UI_UX.md` e `docs/EMERGENT_BEHAVIOR.md`.
- Vários capítulos ou acontecimentos próximos devem ser agrupados ou enfileirados sem cobrir o mundo repetidamente.
- Não apresentar um capítulo só porque o calendário avançou. O marco precisa ter sido alcançado.
- Não exigir leitura, confirmação ou sequência linear para continuar jogando.

## 9. Critérios de aceite

1. Os atos refletem grandes mudanças reais de escala da campanha.
2. Os capítulos correspondem a transformações importantes, não a tarefas triviais ou dias arbitrários.
3. Acontecimentos comuns não interrompem o jogo com telas cinematográficas.
4. A Crônica preserva fatos e consequências sem reescrever o passado.
5. Relatos subjetivos são diferenciados de fatos objetivos.
6. A apresentação pode ser revista sem alterar a partida.
7. Nenhum capítulo afirma que um sistema futuro já existe.
8. A interface segue a direção visual e as regras de prioridade, pausa e painéis já aprovadas.
9. O sistema funciona em 2D e 3D, com acessibilidade e controles compatíveis.
10. Testes cobrem disparo único, enfileiramento, adiamento, revisão e fidelidade dos registros.

## 10. Fora do escopo

Esta direção não implementa automaticamente:
- novas cenas cinematográficas;
- captura de imagens históricas ou replay de estados antigos;
- novos eventos de simulação;
- capítulos lineares obrigatórios;
- novas missões ou objetivos;
- sistemas de diplomacia, governo, cidades ou gerações;
- um calendário de capítulos predeterminado.

Cada marco depende dos sistemas e eventos reais, do roadmap, de aprovação própria e de validação técnica.

## 11. Documentos relacionados

- `docs/SURVIVAL_TO_BUILDER_TRANSITION.md`: marco da sobrevivência à construção.
- `docs/GROWTH_AND_EXPANSION.md`: evolução da vila à cidade e às outras ilhas.
- `docs/OPENING_EXPERIENCE.md` e `docs/FIRST_HOUR.md`: abertura e primeira hora.
- `docs/CONSTANCIA_STORY.md`: história do Constância e legado.
- `docs/UI_UX.md`: navegação, apresentação e Crônica.
- `docs/EMERGENT_BEHAVIOR.md`: acontecimentos, notícias e prioridades.
