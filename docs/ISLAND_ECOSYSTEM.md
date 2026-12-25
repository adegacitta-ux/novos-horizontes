# Ecossistema completo da ilha

> Proposta de design aprovada como direção pelo Ronan em 2026-12-25: ecossistema completo, com lobos que podem viver como indivíduos ou em matilhas. Este documento especifica uma direção futura; não afirma que as mecânicas descritas estejam implementadas.

## 1. Objetivo

A ilha deve funcionar como um ecossistema interligado, e não como um cenário com animais independentes colocados para caça ou decoração. Fauna, vegetação, água, clima, terreno e atividade humana devem influenciar uns aos outros por relações simuladas e explicáveis.

A fauna atual documentada inclui coelhos e javalis selvagens, lobos, galinhas soltas e animais de criação (galinhas e porcos). O documento não adiciona novas espécies obrigatórias. Primeiro deve aprofundar as relações entre as espécies existentes.

## 2. Estado conhecido e limites

### 2.1 Regras já registradas no projeto

- Coelhos e javalis circulam pela mata, fogem, reproduzem-se fora do inverno e podem acabar.
- A caça pode reduzir populações; os moradores poupam o último casal de cada espécie. Só o fundador, por ordem do jogador, pode extingui-la.
- Coelhos podem ser caçados com a faca do barco ou com lança; javalis, com lança.
- Lobos rondam o acampamento à noite. A fogueira acesa os mantém afastados e consome madeira.
- Barracas e lanças oferecem proteção; uma mordida de lobo pode ferir, mas não mata sozinha.
- Cercados fora da área iluminada ficam expostos. A cerca inteira segura seis em cada dez ataques, conforme decisão registrada.
- Tochas, liberadas a partir do dia 22, afastam lobos dos cercados; são permitidas até quatro e cada uma consome uma madeira por noite.
- Galinhas soltas aparecem a partir do dia 18; o chiqueiro é liberado no dia 21.
- Animais de criação comem do estoque e precisam de trato diário. Depois de dois dias sem trato, um foge por dia, e pode ser recapturado.
- A comunidade abate apenas excedentes ao casal, sob as condições registradas para cercados cheios ou falta de comida/pele.

Esses pontos devem ser conferidos no código antes de qualquer implementação. Este documento não presume que todas as regras estejam completas ou que a simulação já represente relações ecológicas além das explicitamente registradas.

### 2.2 Propostas deste documento

São propostas futuras: cadeia alimentar completa, dieta por espécie, habitats preferidos, população limitada pela capacidade ambiental, predadores caçando presas, territórios, matilhas, reprodução e dispersão de lobos, impacto mensurável da atividade humana, recuperação ambiental e indicadores ecológicos.

## 3. Modelo ecológico

O ecossistema deve ser formado por relações entre cinco camadas:

1. **Ambiente físico:** terreno, água, clima, estações, temperatura, chuva, neve e disponibilidade de abrigo.
2. **Vegetação e recursos naturais:** cobertura vegetal, frutos, ervas, brotos, sementes e regeneração.
3. **Fauna selvagem:** alimentação, deslocamento, reprodução, fuga, predação, mortalidade e competição.
4. **Animais sob cuidado humano:** alimentação, reprodução, abrigo, fugas, doenças ou ferimentos quando esses sistemas existirem.
5. **Atividade humana:** caça, coleta, corte de mata, cultivo, construção, cercas, criação e expansão do assentamento.

Nenhuma camada deve criar ou remover recursos sem uma causa registrada. O modelo deve ser simples o bastante para testar, mas conectado o suficiente para gerar consequências emergentes.

## 4. Alimentação e cadeia alimentar

### 4.1 Princípios

- Cada espécie deve ter necessidades alimentares compatíveis com seu papel ecológico.
- Um animal só pode consumir recursos que existam e estejam acessíveis no ambiente.
- A alimentação reduz a disponibilidade do recurso consumido; a vegetação precisa de regras de regeneração quando aplicáveis.
- Predação só ocorre quando predador, presa, localização, oportunidade e condições permitem.
- A simulação não deve forçar encontros só para produzir ação.
- A fome não deve causar morte instantânea nem inexplicável; avisos e estados intermediários devem existir se a mecânica for implementada.

### 4.2 Relações a estudar

- Coelhos: herbívoros pequenos, dependentes de vegetação baixa, folhas, ervas e brotos.
- Javalis: onívoros, com dieta mais ampla e impacto potencial sobre solo e vegetação.
- Lobos: predadores; podem procurar presas compatíveis e também evitar humanos e áreas protegidas.
- Galinhas soltas: procuram alimento disponível no ambiente; a dieta exata deve ser definida a partir dos recursos existentes.
- Porcos domésticos: dependem do trato e do estoque comunitário conforme as regras já registradas.

Não estabelecer taxas de consumo, probabilidades de caça, dieta detalhada ou quantidade de alimento por dia sem balanceamento e testes.

### 4.3 Predação

Uma tentativa de caça deve considerar, no mínimo:
- espécie e condição do predador;
- espécie, condição e quantidade de presas disponíveis;
- distância, visibilidade e cobertura do terreno;
- presença humana, fogo e outras ameaças;
- possibilidade de fuga;
- resultado e custo energético da tentativa.

O predador pode desistir ou falhar. Nem toda aproximação resulta em ataque. Uma presa só desaparece da população quando uma morte real é registrada.

## 5. Lobos: indivíduos e matilhas

A direção aprovada é permitir indivíduos e matilhas, sem obrigar que todo lobo pertença sempre a um grupo.

### 5.1 Indivíduos

Um lobo isolado pode:
- circular e explorar áreas;
- procurar alimento e oportunidades de caça;
- evitar humanos, fogo e estruturas protegidas;
- fugir de ameaças ou competir por recursos;
- permanecer isolado por idade, dispersão, perda do grupo ou outras causas somente quando tais causas forem modeladas.

Não atribuir motivação ou história pessoal a um lobo sem estado simulado que a sustente.

### 5.2 Matilhas

Uma matilha pode ser representada como grupo com:
- identidade persistente durante sua existência;
- conjunto de membros e composição variável;
- área de circulação/território, se esse sistema for implementado;
- coesão e distância entre membros;
- comportamento coletivo limitado pelas condições reais;
- possibilidade de dispersão, formação ou dissolução.

A matilha não deve agir como uma entidade sobrenatural: seus membros precisam estar em posições plausíveis, deslocar-se pelo ambiente e poder se separar. A simulação pode agregar decisões do grupo quando distante do jogador e detalhar indivíduos quando próximos.

### 5.3 Relação entre indivíduo e matilha

- Um lobo pode viver sozinho ou integrar uma matilha.
- A formação de matilhas deve depender de condições e não de uma frequência arbitrária de spawn.
- A composição pode mudar por nascimento, morte, dispersão ou encontro, somente se esses eventos forem simulados.
- Não definir tamanho fixo, hierarquia, reprodução, ciclo de vida ou taxa de dispersão antes de testes e decisão de balanceamento.
- A presença de uma matilha não deve significar ataque automático ao assentamento.

### 5.4 Território e deslocamento

Territórios são uma proposta futura. Se implementados:
- devem ser áreas aproximadas, não barreiras invisíveis;
- podem mudar conforme alimento, água, abrigo, perturbação e presença de outras matilhas;
- devem permitir sobreposição ou disputa somente quando houver regra clara;
- devem influenciar deslocamento e encontros sem impedir caminhos fisicamente possíveis;
- o jogador deve poder perceber sinais, como rastros e uivos, antes de conhecer todos os detalhes.

## 6. Populações e equilíbrio

As populações devem responder a nascimentos, mortes, alimentação, habitat, predação, clima e atividade humana.

### 6.1 Capacidade ambiental

A ilha tem limites. A quantidade sustentável de animais depende dos recursos e do espaço disponíveis. Evitar:
- reprodução ilimitada;
- população que se recupera instantaneamente após caça;
- aparecimento de animais sem origem;
- extinção causada por uma única variação aleatória invisível;
- população congelada que ignora mudanças no ambiente.

### 6.2 Preservação de espécies

A regra existente de preservar o último casal de cada espécie deve ser mantida para ações autônomas de caça/abate, conforme escopo original. Para outras situações de mortalidade ecológica, não criar exceções silenciosas: as regras precisam ser definidas e avisadas. A proteção do último casal não deve fazer a espécie imortal; ela protege contra a extinção por decisão automática dos habitantes, não elimina riscos naturais.

### 6.3 Sinais de desequilíbrio

O jogador deve conseguir perceber tendências:
- queda ou crescimento persistente de uma população;
- redução de alimento ou cobertura vegetal;
- aumento de pressão de caça;
- aproximação de predadores;
- perda de animais de criação;
- regeneração insuficiente de áreas exploradas.

Indicadores podem usar faixas qualitativas no início. Números detalhados só devem aparecer quando a simulação conseguir medi-los com confiabilidade.

## 7. Habitat, vegetação e água

### 7.1 Habitat

Espécies podem preferir diferentes combinações de vegetação, água, abrigo, terreno e perturbação humana. A preferência não deve funcionar como bloqueio absoluto: animais podem atravessar áreas menos favoráveis.

### 7.2 Vegetação

Como proposta:
- coleta e corte reduzem recursos e cobertura local;
- vegetação pode regenerar conforme clima, solo e pressão de consumo;
- a regeneração deve levar tempo;
- áreas degradadas podem sustentar menos animais;
- áreas protegidas podem recuperar cobertura quando as condições permitirem.

Não introduzir sistema complexo de solo, sementes ou sucessão vegetal sem necessidade demonstrada. Começar com variáveis agregadas e observáveis.

### 7.3 Água

Fontes de água podem influenciar presença e deslocamento da fauna. Não permitir que animais consumam água de fontes inexistentes ou inacessíveis. Poluição e saneamento só devem afetar fauna quando esses sistemas forem modelados.

## 8. Clima e estações

Clima e estações devem influenciar disponibilidade de alimento, abrigo, deslocamento e reprodução. O inverno já afeta recursos e sobrevivência no jogo; a fauna pode sentir esses efeitos conforme regras próprias por espécie.

- Não aplicar a mesma resposta a todas as espécies.
- Não presumir que toda espécie hiberna, migra ou deixa de reproduzir sem definição.
- Eventos climáticos devem produzir consequências proporcionais e recuperáveis.
- A simulação deve evitar extinções em cascata por números mal calibrados.

## 9. Relação com a comunidade

A presença humana altera o ecossistema por caça, coleta, corte de mata, cultivo, construção e criação.

Possíveis consequências:
- animais evitam áreas muito movimentadas;
- coelhos podem acessar plantações se houver alimento e acesso;
- javalis podem disputar recursos ou danificar áreas cultivadas se isso for modelado;
- lobos podem se aproximar de animais de criação vulneráveis;
- cercas, fogo e outras proteções mudam o risco;
- exploração excessiva reduz a disponibilidade local e pode deslocar fauna.

Essas consequências devem ser implementadas uma por vez, com aviso, causa verificável e alternativas. Não gerar dano automático apenas porque um animal está próximo.

A comunidade pode reagir autonomamente por prioridades e sistemas existentes. Não criar um subsistema paralelo de habitantes para fauna.

## 10. Informação, sinais e crônica

O jogador não precisa ver toda a simulação para entendê-la. Sinais possíveis:
- pegadas e rastros;
- uivos e sons;
- vegetação consumida;
- avistamentos;
- trilhas de animais;
- restos de caça, quando representados;
- mudanças persistentes na abundância de uma espécie.

Sinais são indícios, não prova de uma causa. A interface deve distinguir observação, hipótese e fato confirmado.

A Crônica só registra eventos reais do domínio. Pode registrar avistamentos, caçadas, nascimentos, mortes, ataques, fugas, deslocamentos ou alterações ambientais somente quando esses eventos existirem na simulação. Não inventar fome, intenção, disputa territorial, parentesco ou motivação.

## 11. Autonomia e comportamento emergente

A fauna deve agir sem esperar o jogador:
- procurar recursos acessíveis;
- deslocar-se entre áreas;
- reagir a ameaças;
- fugir, esconder-se ou aproximar-se conforme condições;
- reproduzir-se e morrer conforme regras próprias;
- formar ou deixar grupos quando houver sistema para isso.

A causa deve preceder a animação. A apresentação não pode inventar comportamento que o domínio não decidiu. A mesma semente, estado e comandos devem produzir o mesmo resultado.

## 12. Arquitetura, escala e determinismo

- Manter regras no domínio C# puro, separadas de Godot e da apresentação.
- Reutilizar sistemas existentes de animais, clima, recursos, tarefas, estoque, cercas e crônica.
- Não criar uma entidade Node por animal em grandes populações sem benchmark.
- Usar simulação agregada para fauna distante e detalhe individual para animais próximos ou relevantes.
- A mudança entre níveis de detalhe não pode alterar o resultado da simulação.
- Usar semente determinística e ordenação estável para decisões e eventos.
- Evitar cálculos quadráticos entre todos os animais; usar células, regiões, vizinhanças ou atualização por eventos quando apropriado.
- Salvar grupos, identidades, estado ecológico e eventos relevantes quando forem parte persistente da simulação.
- Preservar compatibilidade de saves ou criar migração versionada.
- Os dois modos de apresentação, 2D e 3D, devem mostrar a mesma simulação.

## 13. Etapas sugeridas

### Etapa A — Auditoria da fauna existente
Confirmar no código e testes como coelhos, javalis, lobos, galinhas e porcos são representados hoje. Mapear reprodução, movimento, caça, fugas, cercados, fogueira, tochas e salvamento. Não adicionar mecânicas nesta etapa.

### Etapa B — Recursos e população
Introduzir, se necessário, alimentação e capacidade ambiental com regras simples, rastreáveis e testáveis. Validar equilíbrio e recuperação.

### Etapa C — Predação e lobos
Evoluir comportamento de caça e fuga e permitir lobos individuais e matilhas. Começar com regras simples; só depois adicionar territórios e dinâmica social.

### Etapa D — Habitat e impacto humano
Conectar vegetação, água, cobertura, expansão do assentamento, plantações e proteção de animais. Introduzir sinais e alertas.

### Etapa E — Ciclo ecológico e observabilidade
Conectar clima, regeneração, tendências populacionais, crônica e indicadores ambientais. Testar partidas longas e cenários de pressão humana.

As etapas são propostas de sequência, não datas nem promessa de implementação imediata.

## 14. Critérios de aceite para futuras implementações

- Animais só consomem recursos disponíveis e acessíveis.
- A disponibilidade de recursos influencia a condição e a população conforme regras definidas.
- Predação exige oportunidade plausível e pode falhar.
- Lobos podem existir isolados ou em matilhas; nenhum modo é obrigatório para todos.
- Matilhas têm membros e estados consistentes, sem teleportes ou ataques automáticos.
- Populações não crescem sem limite nem desaparecem sem causas rastreáveis.
- A caça autônoma respeita a regra de preservação do último casal.
- Clima e estação têm efeitos coerentes por espécie.
- A atividade humana afeta o ambiente de forma visível e explicável.
- A crônica relata somente fatos simulados.
- Salvamento/carregamento preserva estado e identidade.
- Resultados são determinísticos.
- 2D e 3D representam a mesma simulação.
- Desempenho é medido com população crescente e fauna em diferentes níveis de detalhe.

## 15. Fora do escopo imediato

Este documento não implementa:
- novas espécies;
- reprodução, genética ou hierarquia detalhada de lobos;
- tamanho ou composição fixa de matilhas;
- doenças, parasitas ou cadeia de decomposição;
- sistema avançado de solo e botânica;
- migração sazonal;
- caça tática ou combate complexo;
- zoológicos, veterinários ou manejo avançado;
- novos produtos, negócios ou estruturas.

Cada um desses sistemas exige justificativa, escopo e decisão próprios.

## 16. Referências internas

- `docs/GDD.md`: pilares de ambiente, fauna e clima.
- `docs/DECISIONS.md`: regras já decididas de fauna, caça, criação, cercados e proteção.
- `docs/EMERGENT_BEHAVIOR.md`: comportamento emergente.
- `docs/AUTONOMOUS_BEHAVIOR_SYSTEM.md`: autonomia e tomada de decisão.
- `docs/WILD_RABBIT_AND_CUNICULTURE.md`: coelho selvagem e criação futura.
- `docs/WILD_BOAR_AND_PIG_FARMING.md`: javali e criação de porcos.
- `docs/WILDLIFE_AND_WOLVES.md`: regras e direção específica dos lobos, quando integrado.
- `docs/ARCHITECTURE.md`: separação entre domínio e apresentação.

## 17. Fidelidade biológica e ilha fictícia baseada em ecossistemas reais

A ilha é fictícia, mas sua fauna e flora devem ser próximas do mundo real. A ficção está na geografia e na composição do território; não é licença para inventar biologia ou misturar espécies sem coerência ecológica.

### 17.1 Referência ecológica
- Definir para a ilha uma região biogeográfica e um conjunto coerente de condições: latitude aproximada, clima, regime de chuvas, temperatura, relevo, altitude, solos, água doce, costa e tipos de habitat.
- Usar ecossistemas reais como referência para cada ambiente da ilha. A ilha pode combinar habitats que coexistam plausivelmente numa mesma região, respeitando gradientes de altitude, exposição, solo e umidade.
- Não precisa corresponder a um lugar real específico, mas deve ter uma explicação geográfica e climática consistente.
- Espécies reais só entram se sua distribuição, tolerância ambiental e requisitos de habitat forem compatíveis com a ilha. Não juntar espécies de continentes ou biomas incompatíveis apenas por variedade.

### 17.2 Fichas de espécies
Antes de adicionar uma espécie, registrar fontes e evidências para: identificação taxonômica; distribuição natural; habitat; dieta ou necessidades nutricionais; ciclo de vida; reprodução; comportamento; sazonalidade; predadores, presas e competidores; papel ecológico; relação com humanos; e incertezas relevantes.

Para plantas, incluir também exigências de luz, água e solo, forma de crescimento, fenologia, polinização, dispersão de sementes, regeneração e interações com herbívoros e outras plantas, quando aplicável.

### 17.3 Evidência e simplificação
- Priorizar fontes científicas, órgãos ambientais, universidades, museus de história natural e bases reconhecidas de biodiversidade.
- Distinguir claramente fatos bem estabelecidos, variação regional, inferências de design e simplificações de simulação.
- Não inventar taxas, períodos, dietas ou comportamentos específicos quando não houver evidência suficiente.
- Simplificações são permitidas para desempenho e legibilidade, desde que preservem relações causais e não contradigam a biologia essencial.
- Se houver incerteza ou conflito entre fontes, registrar a incerteza e evitar transformar uma hipótese em regra definitiva.

### 17.4 Coerência do conjunto
- Avaliar a comunidade ecológica inteira, não apenas uma espécie isolada.
- Verificar se alimento, abrigo, água, clima, reprodução, predadores, presas, competição e dispersão podem coexistir na ilha.
- A presença de uma espécie deve ter origem plausível na história biogeográfica fictícia da ilha; não criar populações por conveniência de gameplay.
- Fauna e flora devem responder às mudanças ambientais e humanas por mecanismos plausíveis.
- Espécies introduzidas por humanos, domesticadas ou invasoras devem ser identificadas como tais e ter consequências ecológicas coerentes.

### 17.5 Critério para novas espécies
Nenhuma nova espécie de fauna ou flora deve ser adicionada antes de verificar sua compatibilidade com o modelo biogeográfico da ilha e documentar sua ficha ecológica. A gaivota, por exemplo, deve ser definida a partir da espécie ou grupo de gaivotas que seria plausível na região de referência, e não como uma gaivota genérica com atributos arbitrários.

### 17.6 Critérios de aceite
- A ilha tem uma base climática, geográfica e biogeográfica coerente.
- Cada espécie tem habitat e distribuição compatíveis com essa base.
- Dieta, reprodução e comportamento têm suporte em referências confiáveis ou são explicitamente identificados como aproximações.
- As relações entre espécies formam uma comunidade ecologicamente plausível.
- Simplificações preservam causalidade, determinismo e limites ambientais.
- Não há mistura arbitrária de espécies de regiões incompatíveis.

## 18. Base biogeográfica escolhida para a ilha

**Decisão de design aprovada em 2026-12-25:** a ilha fictícia terá inspiração em um ambiente **subtropical com influência oceânica**. A escolha é uma direção climática e ecológica, não a definição de uma localização real nem uma licença para combinar espécies incompatíveis.

A ilha deverá oferecer variedade de habitats costeiros e interiores, definidos por geografia plausível: litoral, áreas rochosas, praias, cursos d'água, lagos ou áreas úmidas quando justificadas, campos e formações florestais compatíveis com o clima, relevo, solos e regime de chuvas que forem estabelecidos.

As quatro estações devem ser perceptíveis, com variações sazonais de temperatura, chuva, disponibilidade de alimento e ciclos de vida. A intensidade e os efeitos concretos ainda precisam ser definidos por um modelo climático consistente; não assumir que toda espécie responde da mesma forma.

Esta decisão não fixa ainda a lista de espécies, a posição geográfica, a latitude, a extensão da ilha, nem os valores de temperatura e precipitação. Esses elementos serão definidos em etapa própria, antes da seleção definitiva de fauna e flora.

Critérios:
- A geografia e o clima devem explicar a existência dos habitats escolhidos.
- A flora deve ser compatível com solo, água, exposição e sazonalidade locais.
- A fauna deve pertencer a conjuntos biogeográficos plausíveis para a região de referência.
- A diversidade deve vir da variedade de habitats e relações ecológicas, não da mistura arbitrária de espécies.
- O litoral deve ter ecologia própria e não ser apenas uma borda visual do mapa.
