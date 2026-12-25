# Telas de transição entre marcos

> Diretriz de experiência aprovada por Ronan em 2026-12-25. Especifica uma apresentação narrativa para as mudanças de marco; não afirma que as telas já estejam implementadas.

## 1. Objetivo

Cada marco importante do NOVOS HORIZONTES deve ter uma tela de transição própria, apresentada quando a comunidade alcança pela primeira vez aquela nova etapa. A tela transforma progressão sistêmica em um momento narrativo: mostra o que a sociedade construiu, o que mudou e quais responsabilidades começam agora.

Não é uma tela de carregamento obrigatória nem uma sequência repetida a cada sessão. É uma passagem de capítulo, com direção de arte, texto, som e imagens derivados do estado real da partida.

## 2. Princípios

1. **Uma transição por marco e por partida.** Mostrar uma vez quando o marco é oficialmente alcançado. Reabrir deve ser possível pelo histórico/cronologia, mas não repetir automaticamente ao carregar.
2. **Causalidade.** Texto, imagem, pessoas, edifícios e acontecimentos devem refletir fatos que realmente ocorreram na simulação. Não mostrar uma vila construída se ela ainda não existe.
3. **Identidade própria.** Cada marco tem composição, título, ritmo e foco visual próprios, mantendo a identidade geral da interface.
4. **Continuidade.** A tela não reinicia a partida, não altera o estado do mundo e não esconde perdas ou dificuldades.
5. **Brevidade.** É um momento de contemplação, não uma apresentação longa nem tutorial obrigatório.
6. **Controle do jogador.** O jogador pode avançar imediatamente, pular a sequência e rever transições anteriores.
7. **Sem punição de ritmo.** Não atrasar a simulação de forma inesperada. A transição pode pausar brevemente apenas durante sua própria apresentação, com indicação clara, e deve respeitar acessibilidade e opções de movimento/animação.
8. **Paridade.** A mesma transição, informação e temporização existem em 2D e 3D; só a captura visual de fundo pode usar o modo ativo.
9. **Acessibilidade.** Texto legível, legendas para áudio narrativo, contraste, opção de reduzir movimento e ausência de informação transmitida apenas por cor ou som.

## 3. Quando a transição acontece

A transição deve estar ligada a uma condição explícita de entrada no marco, não ao calendário isolado nem ao simples desbloqueio de um edifício.

- O domínio identifica que a comunidade alcançou o marco segundo seus critérios de conclusão.
- A apresentação recebe um evento/registro de progressão e abre a tela correspondente.
- O evento é persistido para evitar repetição após save/load.
- Se vários marcos forem alcançados em sequência, apresentar em ordem, sem sobrepor telas nem perder eventos.
- Se o jogador fechar ou pular a tela, o marco continua concluído.
- O jogador pode rever as telas em uma galeria de marcos ou crônica, sem mudar o estado da simulação.

A lógica de elegibilidade e conclusão permanece no domínio. A camada visual só apresenta o evento; não decide que um marco foi concluído.

## 4. Estrutura narrativa de cada tela

Cada transição contém:

1. **Identificação:** número e nome do marco.
2. **Imagem principal:** panorama cinematográfico do mundo real da partida.
3. **Frase de passagem:** uma ou duas frases curtas, sem promessas falsas.
4. **O que mudou:** até três fatos concretos que justificam a nova etapa.
5. **O novo desafio:** uma responsabilidade ou tensão que surge da evolução, apresentada sem revelar resultados futuros.
6. **Ação:** botão claro para continuar; opção de pular disponível.
7. **Som:** paisagem sonora e música pontual, com volume e silêncio respeitados.

Os fatos devem vir de dados existentes. Se não houver evidência de um item, omitir em vez de inventar.

## 5. Direção visual e sonora

- Linguagem cinematográfica adulta, sóbria e emocional, sem aparência de tela genérica de conquista.
- A imagem deve parecer um momento do próprio mundo: personagens reais, construções existentes, clima e hora coerentes, vestimentas e recursos do estágio.
- Composição pode usar planos amplos, detalhes de mãos/objetos, silhuetas, luz natural, fogo, chuva, vento e mudanças sazonais.
- Evitar renderizar um futuro idealizado que a comunidade ainda não alcançou.
- Usar a paleta e tipografia de `docs/UI_UX.md`: madeira escura, dourado discreto, painéis translúcidos e títulos serifados.
- Música entra apenas no momento de passagem e não toca em loop durante a partida. Respeitar mute e opções de áudio.
- A tela deve ser leve: usar captura da cena ou composição de apresentação sem instanciar milhares de entidades adicionais.

## 6. Conteúdo por marco

Os textos abaixo são direções editoriais, não copy final. A composição deve usar fatos da partida.

### Marco 0 — O começo de um mundo

**Ideia:** antes de existir uma comunidade, existe um território a descobrir.

**Imagem:** ilha ainda intocada, horizonte oceânico, mapa e terreno; sem construções humanas que não existam.

**Frase:** “Tudo o que virá começa com um lugar desconhecido.”

**Foco:** mundo, terreno, clima, recursos naturais e primeira exploração.

### Marco 1 — Sobreviver

**Ideia:** o grupo deixa de apenas chegar e começa a resistir às condições da ilha.

**Imagem:** sobreviventes reunidos perto do primeiro abrigo e da fogueira, se esses elementos existirem na partida; clima e estação reais.

**Frase:** “O primeiro desafio não é conquistar a ilha. É atravessar a próxima noite.”

**Foco:** água, alimento, abrigo, ferramentas e preparação para o clima.

### Marco 1B — Aprender a viver com a ilha

**Ideia:** as estações e os perigos tornam o ambiente um sistema que precisa ser compreendido.

**Imagem:** mudança de estação, chuva, floresta, costa ou fauna presentes no mundo da partida.

**Frase:** “A ilha tem seus próprios ritmos. Sobreviver exige aprender a respeitá-los.”

**Foco:** clima, sazonalidade, fauna, ferramentas, pesca/caça e limites ecológicos que já existam.

### Marco 2 — O assentamento ganha vida

**Ideia:** o acampamento torna-se uma comunidade com rotinas, relações e responsabilidades.

**Imagem:** panorama do assentamento real, moradores trabalhando, convivendo e usando construções existentes.

**Frase:** “Já não são apenas sobreviventes dividindo um abrigo. É uma comunidade começando a criar raízes.”

**Foco:** moradias, tarefas, produção, humor, relações, visitantes e vida coletiva.

### Marco 2B — Uma geração dá lugar à próxima

**Ideia:** a comunidade continua além da vida do fundador.

**Imagem:** fundador e herdeiro, família e assentamento em um momento compatível com a história real; não encenar morte ou sucessão ainda não ocorrida.

**Frase:** “Uma vida termina. O que foi construído pode continuar.”

**Foco:** envelhecimento, família, legado e continuidade. A transição deve respeitar o momento real da sucessão e não antecipar a morte do fundador.

### Marco 3 — A sociedade produz e troca

**Ideia:** necessidades recorrentes dão origem a ofícios, negócios e relações econômicas.

**Imagem:** oficinas, banca, casas de ofício, mercadorias e moradores envolvidos em atividades que existam de verdade.

**Frase:** “O trabalho já não sustenta apenas cada pessoa. Começa a conectar toda a comunidade.”

**Foco:** profissões, produção, estoque, moedas, negócios, contratos e dependências econômicas.

### Marco 4 — Conhecimento e infraestrutura

**Ideia:** a comunidade passa a resolver problemas que exigem especialização, pesquisa e manutenção organizada.

**Imagem:** infraestrutura e locais de conhecimento realmente construídos, com pessoas operando-os; não mostrar tecnologias futuras ainda indisponíveis.

**Frase:** “Crescer é aprender a cuidar do que mantém todos vivos.”

**Foco:** água, saneamento, saúde, educação, pesquisa, especialização, reparo e infraestrutura.

### Marco 5 — Governo e vida pública

**Ideia:** decisões coletivas tornam-se instituições, políticas e serviços.

**Imagem:** espaço público e pessoas participando de atividades comunitárias realmente presentes na simulação.

**Frase:** “Quando a comunidade cresce, suas escolhas passam a moldar a vida de todos.”

**Foco:** leis, serviços, orçamento, impostos, legitimidade, conflitos e responsabilidades públicas.

### Marco 6 — Famílias e gerações

**Ideia:** a história deixa de ser a trajetória de um fundador e passa a abranger várias gerações.

**Imagem:** gerações e famílias que realmente existam na partida, com marcas visíveis da passagem do tempo.

**Frase:** “O futuro pertence a quem ainda está aprendendo a história que começamos.”

**Foco:** genealogia, herança, educação, legado e continuidade familiar.

### Marcos posteriores

Novos marcos devem receber a mesma estrutura, mas não podem ser inventados antes de o roadmap definir seus objetivos e critérios. Cada tela é adicionada junto da aprovação do respectivo marco.

## 7. Personalização baseada na partida

A tela pode selecionar detalhes reais:
- nome da comunidade, se definido;
- fundador, herdeiro ou moradores relevantes;
- edifícios e locais existentes;
- estação, clima e hora;
- eventos importantes registrados na crônica;
- conquistas, perdas e dificuldades que marcaram o marco.

Não criar ranking de “melhor comunidade” nem avaliar moralmente o jogador. Evitar expor uma lista de fracassos como punição; selecionar fatos significativos e contextualizados.

A frase narrativa pode ter variantes conforme o estado, mas cada variante precisa de condições explícitas e testáveis. Se não houver dados suficientes, usar a versão neutra.

## 8. Fluxo de interface

1. O marco é concluído no domínio.
2. A simulação registra o evento de progressão.
3. A apresentação abre a tela do marco correspondente.
4. O jogador lê/ouve e pode continuar ou pular.
5. A partida retoma exatamente no estado em que estava, sem alterar relógio, ordens, câmera ou seleção além do necessário.
6. A transição fica disponível para revisão no histórico.

A tela deve ser compatível com mouse e teclado, controles de janela, resoluções diferentes e modo de tela cheia. Não abrir sobre dilema pendente nem interromper uma ação crítica sem regra explícita. Se houver conflito com um evento prioritário, enfileirar a transição até o momento seguro.

## 9. Persistência e determinismo

- Persistir quais marcos foram concluídos e quais transições já foram apresentadas.
- Save durante ou logo após uma transição não pode duplicá-la nem perder a conclusão.
- Carregar um save não reproduz transições antigas automaticamente.
- Rever uma transição não altera a simulação.
- A escolha de imagem/texto não pode consumir RNG da simulação nem alterar seu resultado.
- Os mesmos dados da partida devem produzir o mesmo conteúdo factual; variações puramente visuais não mudam o domínio.

## 10. Testes e critérios de aceite

1. Cada marco elegível abre sua transição uma única vez por partida.
2. Save/load durante e após a transição não duplica nem perde eventos.
3. Marcos alcançados em sequência aparecem em ordem.
4. Pular ou fechar a transição não desfaz o marco.
5. Rever uma tela não altera o estado da partida.
6. A tela usa apenas pessoas, construções, clima e eventos existentes no save.
7. Não apresenta tecnologias ou edifícios futuros como fatos.
8. Não interrompe dilemas nem eventos prioritários; enfileira quando necessário.
9. Respeita mute, volume, legendas e redução de movimento.
10. Apresenta o mesmo conteúdo factual em 2D e 3D.
11. Não altera RNG, relógio, ordens, câmera ou seleção indevidamente.
12. Funciona em diferentes resoluções e pode ser pulada por teclado e mouse.

## 11. Implementação incremental

1. Auditar a representação atual dos marcos, eventos, save/load, crônica e sistema de cenas.
2. Criar um evento de progressão persistente no domínio, sem ligar ainda a uma tela.
3. Implementar a apresentação reutilizável e uma primeira transição (Marco 1), com captura do mundo real.
4. Validar em Windows, 2D e 3D, incluindo save/load e pular.
5. Adicionar as demais transições conforme marcos e dados necessários existirem.
6. Só depois avaliar animação cinematográfica mais elaborada, vozes e composições específicas.

Não construir oito telas independentes com lógica duplicada. Usar um componente de apresentação e dados de conteúdo por marco.

## 12. Fora do escopo

- Não criar tela de loading para cada troca de painel ou construção.
- Não forçar uma cinemática longa a cada sessão.
- Não criar cenas ou personagens fictícios para preencher a tela.
- Não alterar o momento em que os marcos são concluídos.
- Não antecipar conteúdo futuro nem transformar a transição em tutorial obrigatório.
- Não implementar todos os marcos de uma vez sem testar a primeira fatia.
