# Arquitetura técnica — NOVOS HORIZONTES

## Stack
- Godot 4.8 .NET com `Godot.NET.Sdk` 4.8.0 e SDK do .NET 10, fixados no Marco 0.
- C# para domínio, simulação, economia, população e serviços.
- GDScript quando simplificar cenas, protótipos ou integração.
- Git/GitHub para versionamento.
- Testes automatizados para regras de domínio.
- Salvamentos locais versionados; avaliar SQLite apenas quando a escala justificar.

Antes de mudar versões, confirmar compatibilidade da engine .NET, SDK, export templates e plugins.

## Princípios
- Separar simulação, apresentação e persistência.
- Estado do jogo em modelos de domínio, não dependente da árvore de Nodes.
- Regras testáveis sem abrir cenas.
- IDs estáveis para entidades.
- Evitar singletons globais excessivos e referências circulares.
- Não criar um Node por cidadão/recurso/veículo em grande escala.
- Medir antes de otimizar prematuramente.

## Camadas
1. **Presentation:** cenas Godot, câmera, mapa visual, UI, animações e feedback.
2. **Application:** comandos/casos de uso como construir, demolir, atribuir trabalho, aprovar política, iniciar pesquisa e negociar.
3. **Domain/Simulation:** entidades, regras, sistemas e eventos; C# puro sempre que possível.
4. **Infrastructure:** salvar/carregar, serialização, relógio, geração de mundo e adaptadores da engine.

### Projetos C#
- `src/Domain/NovosHorizontes.Domain.csproj`: C# puro, sem referência ao Godot. O compilador garante a separação.
- `NovosHorizontes.csproj`: projeto do Godot, com a apresentação em `src/Presentation`.
- `tests/Domain.Tests`: testes de domínio com xUnit, executados sem abrir a engine.

- `tests/Scenes`: testes que abrem a cena principal e simulam mouse e teclado.

A simulação fica dentro de `Domain`, sem projeto próprio. Os comandos do jogador também ficam no domínio por enquanto; `Application` só será criada se eles crescerem. `Infrastructure` lê os dados e salva a partida, em outro projeto C# puro.

`Colony` reúne o estado da partida e os comandos do jogador. A simulação avança em `Colony.Tick()`, um minuto de jogo por vez e sem sorteios: o mesmo estado com os mesmos comandos dá o mesmo resultado. A apresentação só lê o estado e chama comandos; `Main` converte tempo real em minutos conforme a velocidade escolhida.

`Guide.Next` escolhe, a partir do estado da partida, o único passo que o jogo ensina no momento; a apresentação cuida do texto, da seta e do destaque dos botões.

As ferramentas são do grupo. Quem começa um trabalho reserva a melhor livre daquele tipo (`Tool.HolderId`) e a devolve quando muda de trabalho. `ToolRule` define a fonte ou a obra a que ela serve, o rendimento, o esforço, os usos e o custo. `CraftJob` é a fabricação em andamento, feita no acampamento ou na bancada.

Animais são dados em `Colony.Animals`, sem Node próprio. Coelhos e javalis passeiam em volta de casa, e os lobos só existem durante a noite em que aparecem. Passos, fugas, nascimentos e o resultado da caça usam o mesmo sorteio estável do clima, a partir da semente e do minuto. A roupa de pele é uma ferramenta que fica com a pessoa.

Um dilema fica em `Colony.PendingDilemma` até o jogador responder com `Decide`. As respostas são guardadas em `Colony.Decisions`, para as pessoas se lembrarem delas quando houver humor e relações. A interface para o tempo enquanto pergunta.

Balanceamento em `data/rules/survival.json`, incluindo o dia em que cada desafio começa. Situação inicial em `data/scenarios/*.json`.

### Regras do domínio
- Entidades têm identificadores permanentes.
- O relógio avança em passos fixos, independentes dos quadros por segundo.
- Sorteios usam uma semente guardada no salvamento.
- A apresentação muda o estado do jogo apenas por comandos.

## Autonomia e tomada de decisão
A autonomia de habitantes e empresas deve ser implementada no domínio como sistemas de decisão determinísticos e testáveis, separados da apresentação. Cada decisão deve considerar apenas fatores relevantes ao contexto (necessidades, aptidões, relações, localização, recursos, preços, oportunidades, políticas e histórico), com prioridades e motivos registráveis para depuração e explicação na UI.

O jogador altera condições e incentivos por comandos explícitos — políticas, infraestrutura, investimentos, oportunidades e decisões econômicas. Evitar acoplamento em que a UI precise emitir ordens individuais continuamente. Decisões autônomas devem respeitar limites de frequência e níveis de detalhe para não exigir atualização completa de toda a população a cada tick.

### Gerações e continuidade
IDs persistentes, relações familiares, idade, estado de vida, propriedade e sucessão precisam sobreviver a save/load e migrações. Crianças, envelhecimento, herança e sucessão serão adicionados em etapas; a arquitetura deve permitir que empresas e patrimônio continuem existindo quando seus proprietários mudarem. Não implementar genealogia profunda antes dos marcos definidos no roadmap.

### Dificuldade e recuperação
Regras de crise devem ter causas reproduzíveis e observáveis. Balanceamento deve evitar espirais de colapso sem saída; registrar indicadores e testar cenários de recuperação após escassez, dívida, doença ou falha de infraestrutura.

## Módulos
World; Survival; Construction; Population; Society; Economy; Businesses; Technology; Infrastructure; Government; Diplomacy; Environment; Simulation.

## Simulação
Adotar eventos e ticks de frequências diferentes. Renderização pode rodar a 60 FPS, mas sistemas não precisam atualizar no mesmo ritmo. Frequências finais devem ser definidas por testes. Exemplos: visual por frame; movimento próximo várias vezes por segundo; necessidades em intervalos curtos; produção/consumo por período; economia agregada por hora/dia; envelhecimento por evento.

## População em escala
- Agentes detalhados para habitantes próximos ou envolvidos em eventos.
- Simulação simplificada para habitantes ativos distantes.
- Agregação estatística para grupos pouco relevantes no momento.
Preservar resultados importantes ao alternar níveis de detalhe.

## Mapa
Grid/chunks configuráveis; dados de terreno separados da representação; construções e redes por coordenadas/IDs; carregamento seletivo. Avaliar TileMapLayer, desenho em lote e instancing conforme benchmark.

O protótipo lê o terreno de `data/maps/*.txt`, um caractere por célula. Um `TileMapLayer` invisível, com células de 64x32, só converte coordenadas; quem pinta terra e água é `assets/shaders/ground.gdshader`, em um único polígono, a partir de uma textura com um pixel por célula. Pessoas, construções e fontes são desenhadas por um só Node, `ColonyView`. Mapas procedurais ou manuais continuam em aberto: o domínio recebe um `WorldMap` pronto, qualquer que seja a origem.

## Trânsito e logística
Ruas e rotas como grafos. Começar com caminhos simples e A*. Adicionar capacidade, congestionamento, interseções e transporte público gradualmente. Usar fluxo agregado quando veículos individuais forem desnecessários.

## Persistência
Salvar versão do formato, semente/configuração do mundo, tempo, IDs e entidades, estoques, edifícios, redes, políticas, pesquisas, relações e eventos pendentes necessários. Criar migrações e backups. O formato é JSON com número de versão, e cada migração tem um teste.

### Formato atual
Um arquivo JSON em `user://saves/partida.json`, com `version` e `game` (`ColonySnapshot`). A gravação usa um arquivo temporário e guarda o save anterior como `.bak`, lido quando o principal falha. O mapa e as regras vêm dos dados do jogo, não do save. A versão 2 trocou os abrigos coletivos por barracas com dono; saves da versão 1 são convertidos ao abrir. O clima não é salvo: chuva e estação saem do dia e da semente da partida. Um campo novo com valor padrão seguro, como o fôlego e a semente, não muda a versão. Ao abrir um save antigo, o cenário completa as fontes, as ferramentas e os animais que ainda não existiam. Ao mudar o formato, aumente `SaveFile.CurrentVersion` e converta as versões antigas.

## Testes
Unitários para economia, necessidades, produção, políticas e pesquisa; integração para cadeias e infraestrutura; testes de save/load; determinismo; desempenho com mapas e populações crescentes.

## Estrutura sugerida
```text
novos-horizontes/
  project.godot
  addons/
  assets/
  data/
  scenes/{main,world,buildings,characters,ui}/
  src/{Domain,Application,Infrastructure,Presentation}/
  tests/
  docs/{GDD,ARCHITECTURE,SOCIETY,ECONOMY,TECHNOLOGY,ROADMAP,AI_CONTEXT,DECISIONS}.md
  CLAUDE.md
  README.md
```

## Decisões pendentes
Confirmar isométrico e estilo; desempenho no PC de referência; formato dos dados de recursos e construções.
