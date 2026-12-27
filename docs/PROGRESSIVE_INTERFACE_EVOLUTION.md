# Evolução progressiva da interface — Novos Horizontes

**Estado:** direção aprovada pelo Ronan em 2026-12-27.
**Tipo:** especificação de UX e princípio de progressão.
**Relação:** complementa `docs/UI_UX.md`, especialmente as seções 8, 16, 19 e 20, e `docs/GROWTH_AND_EXPANSION.md`.
**Limite:** este documento define a evolução da apresentação; não implementa sistemas de simulação nem antecipa funcionalidades futuras.

## 1. Decisão de direção

A interface de Novos Horizontes evolui de uma experiência centrada na sobrevivência individual para uma experiência de gestão social e territorial, sem abandonar a identidade das pessoas que construíram aquela civilização.

O jogador começa conhecendo e cuidando de poucos sobreviventes. Com o crescimento da comunidade, passa a compreender famílias, casas e bairros. Quando os sistemas de cidade e civilização existirem, poderá acompanhar instituições, infraestrutura, economia e relações territoriais. A ampliação da escala não apaga a escala humana.

**Regra fundamental:** a interface deve evoluir junto com a sociedade, e não simplesmente acumular botões, listas e indicadores.

## 2. Três escalas permanentes

As escalas coexistem durante toda a partida. A progressão muda qual delas recebe maior destaque, não elimina as demais.

### 2.1 Individual — a pessoa

Responde: **como está esta pessoa e o que está acontecendo com ela?**

Preservar, conforme conhecido pela simulação:
- nome, idade e condição;
- atividade, profissão e aptidões;
- necessidades, humor e causas;
- família, relações e vínculos;
- passado, lembranças e acontecimentos;
- desejos, intenções e possibilidades, claramente diferenciados de fatos;
- ações individuais válidas no estágio atual.

A ficha individual continua acessível mesmo em uma cidade grande. A escala coletiva nunca substitui o personagem por uma estatística anônima.

### 2.2 Comunitária — famílias, casas e bairros

Responde: **como vivem as pessoas juntas e onde está a causa do problema?**

Apresentar, conforme existirem dados:
- famílias e composição das casas;
- clima e condição das moradias;
- trabalho, ofícios e necessidades compartilhadas;
- relações entre famílias e acontecimentos locais;
- serviços e instituições que atendem a comunidade;
- diferenças entre áreas e grupos, sem ocultar quem é afetado.

A visão comunitária resume padrões, mas permite aprofundar até uma casa, uma pessoa ou um acontecimento conhecido.

### 2.3 Cidade e território — a sociedade

Responde: **como a sociedade está funcionando e quais decisões coletivas importam?**

Apresentar apenas quando houver sistemas correspondentes:
- população e distribuição territorial;
- produção, abastecimento, economia e infraestrutura;
- cobertura e funcionamento de serviços;
- instituições, políticas e orçamento;
- bairros, expansão e conexões;
- outras comunidades, rotas e relações externas.

Indicadores agregados devem explicar período, tendência e origem quando os dados estiverem disponíveis. Não criar números ou causas que a simulação não forneça.

## 3. Como a interface evolui

| Fase | Pergunta predominante | Prioridade de apresentação |
|---|---|---|
| Sobrevivência | Quem precisa de quê agora? | Pessoas, necessidades imediatas, trabalho, abrigo, comida, água e riscos |
| Formação da vila | Como as famílias estão vivendo? | Casas, famílias, ofícios, produção, relações e problemas comunitários |
| Cidade | Como os sistemas coletivos estão funcionando? | Bairros, serviços, instituições, economia e infraestrutura existentes |
| Civilização | Como comunidades e territórios se relacionam? | Rotas, comércio, diplomacia, expansão e história territorial implementados |

A mudança é gradual. Não há um número fixo de habitantes, um dia de calendário ou uma troca abrupta de HUD definida por este documento. Os marcos dependem do roadmap e dos sistemas reais da partida.

O crescimento não deve abrir de uma vez todas as categorias. Uma função aparece quando o jogador tem contexto para entendê-la e o sistema está realmente disponível.

## 4. Da ordem individual à orientação coletiva

A interface deve reduzir microgerenciamento repetitivo sem remover autonomia ou consequências.

### 4.1 Evolução esperada

- **Trabalho:** ordens individuais continuam possíveis; prioridades e regras coletivas só aparecem quando a simulação puder aplicá-las e explicar seus efeitos.
- **Moradia:** a inspeção de cada casa evolui para resumos por família e área, sem perder a consulta individual.
- **Abastecimento:** a visão de estoques e necessidades pode evoluir para produção, distribuição e gargalos, desde que os fluxos sejam registrados.
- **Educação e saúde:** a visão individual pode coexistir com instituições e cobertura comunitária quando esses sistemas existirem.
- **Economia:** contas locais podem ganhar visão consolidada de produção, circulação, mercado e orçamento conforme os sistemas forem implementados.
- **Governo:** políticas e instituições não devem ser meros comandos de menu; precisam ter causa, custo, alcance e consequência na simulação.

### 4.2 Automação legível

Automação não significa ausência de explicação. Quando uma tarefa coletiva é executada:
- mostrar qual regra ou prioridade orientou a decisão;
- indicar o que foi atendido e o que continua pendente;
- revelar gargalos e causas confirmadas;
- permitir inspecionar os grupos e pessoas afetados;
- não esconder consequências adversas atrás de uma média positiva.

Não criar automação que prometa resolver problemas que a simulação ainda não sabe resolver.

## 5. Princípio de leitura dos problemas

A experiência deve manter o princípio já aprovado para Novos Horizontes: **o morador comunica a dor; o painel confirma a dimensão e a causa.**

Um problema coletivo deve responder, quando os dados existirem:
1. O que está acontecendo?
2. Desde quando?
3. Quem ou quais casas estão sendo afetados?
4. Qual causa foi confirmada?
5. O que está sendo feito e o que o jogador pode decidir?

O resumo da cidade não deve apagar exceções importantes. Uma média de abastecimento adequada, por exemplo, não pode esconder uma família sem comida. O jogador deve conseguir descer da visão agregada até a origem conhecida.

## 6. Navegação e hierarquia visual

A evolução respeita a direção aprovada em `docs/UI_UX.md`, seção 19:
- o mundo continua sendo o centro visual;
- os cinco grupos atuais permanecem como base da navegação até que a progressão aprovada os amplie;
- categorias futuras só entram quando os sistemas correspondentes existirem;
- painéis são recolhíveis e há no máximo um painel principal;
- a navegação entre escalas preserva câmera, seleção, contexto e ferramenta;
- detalhes ficam em painéis contextuais; o panorama mostra resumo, tendência e alertas;
- não criar botões soltos, telas administrativas redundantes ou pilhas de janelas.

A linguagem visual continua natural e coerente com a direção aprovada: madeira escura, carvão, tons naturais, dourado envelhecido como detalhe, transparência discreta e tipografia legível. A evolução de escala não deve transformar a interface em um painel corporativo ou em uma planilha.

## 7. Aplicação à reformulação atual

A reformulação de moradores, ficha individual, casas e história de vida é a primeira entrega desta direção, não uma interface descartável da fase de sobrevivência.

Requisitos para essa entrega:
- a ficha individual deve ser estruturada para receber novas informações sem virar uma coluna interminável;
- moradores devem ser encontrados por filtros e sinais de atenção, sem expor todas as métricas em cada cartão;
- casas devem destacar a família e a condição comunitária;
- a história de vida deve distinguir fatos, lembranças, opiniões e possibilidades;
- os componentes devem permitir acrescentar resumos comunitários no futuro sem duplicar a fonte de dados;
- nenhuma aba ou campo deve ser apresentado como funcional se os dados correspondentes não existirem.

A implementação permanece por etapas, com PRs e validações próprios. Esta decisão não autoriza um redesenho integral de uma só vez.

## 8. Critérios de aceite

1. A pessoa continua identificável e consultável em todas as fases.
2. As visões comunitária e urbana usam a mesma fonte de dados da simulação.
3. O jogador pode aprofundar um indicador coletivo até a casa, pessoa ou fato de origem quando conhecido.
4. A interface reduz repetição de ordens sem esconder problemas ou retirar escolhas significativas.
5. Categorias, indicadores e ações futuras não aparecem como sistemas já funcionais.
6. A interface respeita regras de seleção, tempo, ferramentas, navegação e painéis de `docs/UI_UX.md`.
7. O mundo permanece visível e a leitura funciona em 2D e 3D, em resoluções e escalas de texto suportadas.
8. As mudanças são validadas por etapa, com testes direcionados e conferência visual quando alterarem apresentação.

## 9. Fora do escopo

Esta decisão não implementa nem declara existentes:
- bairros simulados;
- serviços públicos, hospitais ou escolas;
- impostos, leis, orçamento ou políticas;
- simulação por casa ou delegação de governo;
- múltiplas cidades controláveis;
- diplomacia ou comércio entre territórios;
- novos indicadores sem fonte de dados.

Esses sistemas continuam sujeitos aos documentos de domínio, ao roadmap, à aprovação do Ronan e à validação técnica. A interface só os apresenta quando estiverem implementados.

## 10. Relação com decisões existentes

- `docs/UI_UX.md`: navegação híbrida, densidade adaptável, mundo primeiro e comportamento dos painéis.
- `docs/GROWTH_AND_EXPANSION.md`: evolução da vila à cidade e às outras ilhas.
- `docs/EMERGENT_BEHAVIOR.md`: comportamento autônomo e explicabilidade.
- `docs/ORGANIC_PROGRESSION.md`: instituições surgem de necessidades reais.
- `docs/ECOSYSTEM_PRINCIPLES.md`: relação entre sistemas e legado.
- `docs/AI_CONTEXT.md`: limites entre funcionalidades existentes e direção futura.

Este documento complementa essas decisões; não substitui regras de simulação, limites de progressão ou requisitos técnicos já registrados.
