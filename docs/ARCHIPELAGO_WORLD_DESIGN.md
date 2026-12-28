# Direção de mundo — Arquipélago de Novos Horizontes

**Estado:** direção aprovada pelo Ronan em 2026-12-27.
**Tipo:** decisão de direção de mundo e plano de implementação por etapas.
**Escopo deste documento:** geografia, leitura visual, progressão territorial e critérios de validação. Não declara que as ilhas navegáveis já existem no jogo.

## 1. Decisão

Novos Horizontes terá um **arquipélago com uma ilha principal dominante**, cercada por ilhas menores, ilhotas, rochedos, canais e passagens marítimas. A ilha principal continua sendo o centro emocional e o primeiro território da campanha; as demais terras ampliam gradualmente a escala do mundo.

A composição deve parecer um lugar geográfico coerente, não um conjunto de mapas independentes colocados lado a lado.

## 2. Composição geográfica

- **Ilha principal:** maior massa de terra, com relevo variado, enseadas, praias, mata, água doce, colinas e espaço para a vila crescer. É onde o Constância chega e onde começa a sobrevivência.
- **Ilhas próximas:** menores e visualmente distintas. Devem ser reconhecíveis a partir de pontos altos da ilha principal, mas não acessíveis a pé.
- **Ilhotas e rochedos:** marcam canais, recifes e rotas; ajudam a dar escala e profundidade ao horizonte. Não devem virar obstáculos repetitivos nem poluir a leitura.
- **Canais:** água suficiente para separar claramente as massas de terra, com passagens de larguras e formas variadas. Evitar o padrão de ilhas redondas igualmente espaçadas.
- **Horizonte distante:** outras silhuetas podem surgir em camadas de neblina, com contraste e detalhe reduzidos pela distância.

A distribuição final, o número exato de ilhas e suas dimensões ficam sujeitos a protótipo visual e validação de navegação. Não fixar números arbitrários antes de testar escala e legibilidade.

## 3. Identidade de cada ilha

As ilhas não devem ser cópias reduzidas da principal. Cada uma deve ter uma razão para existir e uma identidade geográfica e ecológica:

- silhueta costeira e relevo próprios;
- combinação distinta de mata, água, praias, rocha e áreas planas;
- recursos e capacidade de sustentar moradores diferentes;
- uma vantagem e uma limitação que criem escolhas;
- pontos de chegada e abrigo plausíveis.

A diversidade deve surgir da geografia e dos ecossistemas, não de bônus artificiais ou de depósitos de recursos colocados sem causa.

## 4. Progressão do jogador

1. **Naufrágio e sobrevivência:** o jogador conhece a ilha principal; o arquipélago existe no horizonte, mas não exige atenção nem oferece sistemas prematuros.
2. **Exploração da ilha principal:** a neblina se abre ao caminhar e alcançar pontos altos. A costa e as ilhas próximas passam a ser referências espaciais.
3. **Vila e porto:** a comunidade cresce, identifica limites reais de espaço e abastecimento e constrói capacidade de travessia.
4. **Primeira travessia:** uma família parte em um barco construído pela vila. A viagem tem preparação, custo, risco compreensível e consequências; notícias retornam pela Crônica.
5. **Segunda vila:** uma ilha menor recebe uma comunidade de até 15 pessoas, com liderança própria, necessidades e decisões próprias. O jogador continua ligado a quem lidera a comunidade de origem e visita/orienta a nova vila, sem controlar duas colônias em paralelo.
6. **Rede de ilhas:** rotas, trocas e novas comunidades surgem quando os sistemas de navegação e economia permitirem. Expansão não é compra instantânea de terreno.

A sequência respeita docs/GROWTH_AND_EXPANSION.md. A primeira travessia continua sendo o encerramento planejado da primeira versão pública, não uma obrigação da primeira hora.

## 5. Leitura visual

- O mundo vem primeiro: a interface não deve competir com a paisagem.
- A ilha principal deve dominar a composição; as ilhas vizinhas dão escala, profundidade e promessa de exploração.
- Usar perspectiva atmosférica: silhuetas mais distantes com menos contraste, saturação e detalhe.
- A neblina deve ocultar informação de forma coerente. Não revelar recursos, edifícios ou detalhes de ilhas ainda desconhecidas.
- Mar, canais, praias e falésias precisam de transições naturais. Evitar contornos geométricos duros ou costas com aparência de recorte.
- Manter a direção visual natural e equilibrada, com luz e cores consistentes com a Bíblia Visual.
- O arquipélago precisa funcionar em 2D isométrico e 3D durante a transição atual. Não criar uma composição que só seja legível em um dos modos.

## 6. Requisitos técnicos e limites

A arquitetura atual carrega um mapa por cenário (GameData/ScenarioId), e a simulação da ilha principal pressupõe conectividade a pé entre as células caminháveis. Não adicionar terras desconectadas ao mapa atual como se fossem apenas mais células: isso quebraria pressupostos de navegação, exploração, animais, caminhos e testes.

Cada ilha deve ser um mapa próprio, como já determina a escolha registrada em docs/GROWTH_AND_EXPANSION.md. O mundo do arquipélago precisará de uma camada territorial que relacione mapas por rotas e viagens, sem misturar as coordenadas locais de cada ilha. A travessia deve ser um sistema explícito; não simular acesso a pé, teletransporte ou troca instantânea de mapa.

Princípios de implementação:

- preservar a ilha principal e a posição inicial da campanha;
- manter os mapas locais independentes e conectados por identificadores estáveis;
- separar estado local da ilha, estado agregado da comunidade distante e estado da viagem;
- manter a simulação determinística e os resultados explicáveis;
- persistir viagens, ilhas descobertas, comunidades e rotas de modo compatível com saves;
- não criar uma segunda implementação de população, economia ou recursos para as ilhas;
- começar com uma única rota e uma única segunda ilha, antes de generalizar;
- medir desempenho antes de ampliar a simulação simultânea.

## 7. Etapas de entrega

| Etapa | Entrega | Critério de saída |
|---|---|---|
| A. Silhueta do arquipélago | Protótipo visual de ilha principal, ilhas próximas, ilhotas e canais nos dois modos | Composição legível em zoom distante e sem prejudicar a leitura da ilha principal |
| B. Costa e horizonte | Integração visual com neblina, água, relevo e limites de câmera | Sem revelar conteúdo desconhecido nem mostrar vazios/limites artificiais |
| C. Viagem | Modelo determinístico de rota, preparação, duração, custo, risco e retorno de notícias | Testes de viagem, interrupção, chegada e save/load |
| D. Segunda ilha | Mapa próprio, identidade ecológica e primeira comunidade distante | Acesso apenas por viagem; simulação e persistência coerentes |
| E. Rede de ilhas | Novas rotas e comunidades em escala | Desempenho e economia validados em partidas longas |

As etapas A e B podem ser prototipadas sem introduzir uma segunda vila. As etapas C e D dependem da implementação explícita de viagem e múltiplos mapas.

## 8. Testes e critérios de aceite

- A ilha principal continua sendo o foco e mantém a abertura atual.
- As ilhas vizinhas são claramente separadas por água e não podem ser alcançadas a pé.
- A silhueta do arquipélago tem variedade natural, sem repetição de formas ou espaçamento mecânico.
- A composição funciona nos dois modos visuais e nas três faixas de zoom.
- A neblina não antecipa recursos ou conteúdo não descoberto.
- O jogador consegue distinguir ilha principal, ilhas próximas e horizonte distante sem depender de rótulos.
- Nenhuma ilha adicional pode ser acessada antes de existir uma viagem válida.
- Uma viagem não altera o estado de outra ilha sem uma causa simulada e registrada.
- Saves preservam descoberta, posição, rota, viagem e estado das comunidades.
- A expansão não remove nomes, famílias, relações, histórias ou fatos da Crônica.

## 9. Fora do escopo imediato

- Continentes, países e cidades estrangeiras.
- Diplomacia, guerra e conquista.
- Comércio internacional completo.
- Controle simultâneo direto de várias colônias.
- Geração procedural irrestrita de arquipélagos.
- Definição final do número de ilhas, distâncias e recursos antes de protótipos e testes.

## 10. Relação com documentos existentes

- docs/GROWTH_AND_EXPANSION.md: sequência aprovada da vila à primeira travessia e segunda vila.
- docs/ISLAND_ECOSYSTEM.md: coerência ecológica e espécies.
- docs/ARCHITECTURE.md: separação entre domínio, apresentação e persistência.
- docs/UI_UX.md: mundo primeiro e direção visual.
- docs/OPENING_EXPERIENCE.md: abertura permanece concentrada na ilha principal.

Este documento registra a direção aprovada e prepara a implementação. Ele não substitui testes, protótipos visuais, revisão humana ou aprovação de PRs de código.