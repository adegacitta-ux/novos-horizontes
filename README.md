# NOVOS HORIZONTES — Documentação inicial

## Visão geral
**Novos Horizontes** é um simulador 2D de sobrevivência, colonização, construção de cidades e desenvolvimento de civilizações para PC. O jogador chega a uma ilha ou território desconhecido com um pequeno grupo de sobreviventes. Começa tentando garantir água, comida e abrigo; depois funda uma comunidade, atrai população, desenvolve empresas, pesquisa tecnologias, estabelece relações com outras cidades e cria instituições e políticas públicas.

A identidade do jogo está na simulação de uma **sociedade viva**: pessoas têm vidas, relacionamentos, famílias, profissões e interesses; empresas podem nascer, crescer, fundir-se e mudar de proprietários; cidades evoluem ao longo de gerações.

## Pilares oficiais
1. **Sociedade:** indivíduos, necessidades, personalidades, relações, famílias, gerações e dinastias.
2. **Economia:** recursos, produção, consumo, empregos, empresas, propriedade, concorrência e comércio.
3. **Civilização:** assentamentos, cidades, governos, leis, políticas públicas e serviços.
4. **Ciência e tecnologia:** educação, pesquisa, invenções, difusão tecnológica e infraestrutura.
5. **Diplomacia:** cidades e territórios independentes, acordos, comércio, alianças e conflitos de interesse.
6. **Ambiente:** clima, ecossistemas, recursos naturais, poluição, conservação e sustentabilidade.

## Direção inicial
- Plataforma: PC, Windows como alvo prioritário.
- Visual: 2D isométrico, a validar com protótipo.
- Engine: Godot 4.x .NET.
- Linguagem principal sugerida: C# para simulação e sistemas de domínio.
- GDScript: cenas, integração e protótipos quando simplificar o trabalho.
- Salvamentos locais versionados.
- Arte: 2D legível, modular e escalável; pixel art ainda é decisão aberta.

## Princípios
- Sistemas conectados: decisões em um sistema afetam outros.
- Separar simulação, apresentação e persistência.
- Escala progressiva: validar o núcleo antes de ampliar.
- Consequências legíveis e explicáveis.
- Habitantes e empresas têm autonomia dentro de regras compreensíveis.
- Usar níveis de detalhe e agregação para escalar população.
- Não construir conteúdo em massa antes de validar o ciclo central.

## Ciclo central
1. Observar necessidades e oportunidades.
2. Recolher recursos e definir prioridades.
3. Construir moradias, produção e infraestrutura.
4. Atrair habitantes e organizar trabalho.
5. Resolver problemas sociais, econômicos e ambientais.
6. Educar e pesquisar para desenvolver capacidades.
7. Expandir comércio, diplomacia e território.
8. Rever políticas e preparar a cidade para o futuro.

## MVP
Uma ilha pequena, grupo inicial de sobreviventes, recursos limitados, construção básica, necessidades de comida/água/abrigo, atribuição de trabalho, produção/consumo simples, crescimento populacional controlado e salvamento/carregamento.

## Fora do primeiro protótipo
Diplomacia complexa, árvores genealógicas profundas, casamentos e heranças completas, fusões empresariais, guerras em grande escala, milhares de agentes individuais, multiplayer e modding público. Esses sistemas devem ser considerados na arquitetura, mas não implementados antes de validar o núcleo.
