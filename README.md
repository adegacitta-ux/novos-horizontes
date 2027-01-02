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
- Visual: 2D isométrico, em passagem para 3D por etapas. O jogador escolhe entre os dois em Opções, no menu.
- Engine: Godot 4.8 .NET.
- Linguagem principal: C# (.NET 10) para simulação e sistemas de domínio.
- GDScript: cenas, integração e protótipos quando simplificar o trabalho.
- Salvamentos locais versionados.
- Arte: 2D legível, modular e escalável; desenhos feitos a partir de modelos 3D, em tons de terra.

## Como executar
Requisitos: [Godot 4.8 .NET](https://godotengine.org/download) e [SDK do .NET 10](https://dotnet.microsoft.com/download).

1. Abra a pasta do repositório no Godot e pressione F5.
2. Para rodar os testes de domínio: `dotnet test`.
3. Para rodar os testes de cena: `godot --path . -s tests/Scenes/map_and_camera_test.gd`. O menu principal tem o seu em `tests/Scenes/title_menu_test.gd`, e o texto grande, os botões da câmera e a página Caderno, em `tests/Scenes/comfort_test.gd`; o uso só com o teclado e a opção de reduzir movimento, em `tests/Scenes/access_test.gd`.
4. Para gerar a versão Windows: instale os modelos de exportação do Godot, crie a pasta `build/windows` e rode `godot --headless --export-release Windows`.

### Controles
| Ação | Controle |
| --- | --- |
| Mover a câmera | WASD ou setas, botão direito arrastado ou mouse na borda da tela |
| Voltar ao fundador e ver o acampamento | F e H |
| Andar com o fundador, coletar, caçar, pegar e tratar os bichos, trabalhar na obra, fabricar ou entrar na sua barraca | Clique esquerdo |
| Ver de perto uma pessoa, uma construção ou um objeto | Clique esquerdo |
| Cancelar construção ou demolição | Clique direito sem arrastar, Esc ou o botão Largar |
| Fechar o painel e, de novo, tirar o destaque | Esc |
| Pausar | Espaço |
| Velocidade normal, rápida e muito rápida | 1, 2 e 3 |
| Zoom | Roda do mouse, + e -, ou os botões da barra de baixo |
| Girar o mundo, só no 3D | Botão do meio arrastado, Q e E, ou os botões da barra de baixo |
| Recolher ou abrir as colunas | Tab |
| Salvar e carregar | F5 e F9; o jogo também salva sozinho ao amanhecer e ao sair |
| Menu e tela cheia | Esc e F11 |
| Silenciar e devolver o som | M |

Na primeira partida, dicas curtas ensinam esses controles um por vez; o menu, em **Controles**, as mostra de novo.

Todas as teclas, menos Esc e Enter, podem ser trocadas no menu, em **Controles**.

**Estado atual:** Marcos 1, 1B, 2 e 2B do [roadmap](docs/ROADMAP.md), e o começo do Marco 3. O jogador controla o fundador, distribui tarefas a três sobreviventes e enfrenta sede, fome e noites frias, um desafio por vez. A partida abre com a história do Constância, contada em seis cenas que o jogador pode passar ou pular; a última é o naufrágio do grupo na praia. No primeiro dia, ele conhece o entorno, escolhe onde acampar, ergue a primeira barraca com todos, carregando o material nas mãos, e acende a fogueira. Até o dia 7, cada dia tem objetivos próprios, o grupo decide o que fazer com os mantimentos do barco, e os companheiros contam junto do fogo de onde vieram e o que desejam. O quadro **Próximo passo** e a seta no mapa ensinam o que fazer a cada desafio. Cada habitante monta a própria barraca no tempo livre, o grupo se ajuda nas obras, e o que é de todos fica em um armazém central. O trabalho cansa: eles suam, param para recuperar o fôlego e dormem nas barracas à noite. O ano tem quatro estações de três dias, com chuva, neve e um inverno sem frutas, que cobra de quem não guardou comida e lenha nem fez roupas de pele. O machado velho do barco se desgasta; com pedra e madeira o grupo faz ferramentas à mão e, depois, na bancada, que libera a pesca e o conserto das gastas. As que estão livres ficam penduradas à vista, e o grupo se senta em troncos em volta da fogueira. Coelhos e javalis vivem na mata: a caça dá carne e peles para roupas quentes, e quem caça demais fica sem eles. À noite, lobos rondam o acampamento, e a fogueira que os afasta gasta madeira. No inverno surgem os primeiros dilemas: repartir a comida e acolher náufragos. O mar, o clima, a fogueira e o trabalho têm som, e a música marca os momentos importantes; o botão no canto da tela ajusta os volumes. Depois do primeiro inverno, o acampamento vira assentamento: o jogador define prioridades, e cada morador escolhe o próprio trabalho pela falta, pela aptidão e pela distância. Os moradores têm humor, que depende de lazer, conforto, perdas e decisões; da convivência nascem amizades, rivalidades e casais, e a roda de conversa descansa o grupo. A partir do dia 16, barcos trazem visitantes, que observam o lugar por dois dias e podem pedir para ficar; quem passa tempo demais infeliz avisa e vai embora no barco. Onde o grupo mais passa surgem trilhas, em que se anda mais depressa. Quando nada falta, os moradores ocupam o tempo livre: melhoram a barraca com tapete, varal e canteiro, ensinam uns aos outros, visitam os bichos, calçam as trilhas com pedra, plantam mudas onde a mata foi cortada e passeiam na praia, sozinhos ou em dupla. O tempo e a chuva gastam telhados e cercas, que os moradores consertam com madeira, e comer sempre a mesma coisa cansa. Galinhas soltas e, depois, javalis pegos vivos vão para cercados: com trato diário dão ovos, crias, carne e pele; sem trato, fogem. Tochas afastam os lobos dos cercados. Os moradores se lembram do que viveram e confiam mais ou menos no fundador: pedem promessas com prazo, e quem desconfia ignora as prioridades. Roubo, mata rala e o ritmo do outono pedem decisões. A Crônica conta a história do lugar, e o jogador escolhe quem acompanhar. O fundador se casa, tem filhos, envelhece e morre; um herdeiro continua a gestão, com aptidões e relações próprias, e cada morador reage à troca. Quando algo falta muitas vezes, uma casa resolve viver disso: cuida desse serviço antes do resto, melhora até virar mestre e pode passar o ofício aos filhos. A barraca bem cuidada vira cabana e depois casa, e quem se casa ergue a casa dos dois. Há coleta, estoque, construção, demolição, velocidade do tempo, vários salvamentos, menu, tela cheia e tamanho do texto.

Os desenhos do mundo são modelos 3D originais, montados por `tools/art/render_scenery.py` e gravados em PNG, com os pacotes `bpy` (Blender) e `pillow`. As folhas de pessoas, em WebP, são fotos dos modelos de `assets/world3d`: `tools/art/render_sheets.py` abre o Godot, põe cada pessoa em cada postura e arruma os quadros. Mudou uma aparência ou postura em `render_people.py`? Rode `tools/art3d/people.py` e depois `render_sheets.py`. A ilha e o barco da tela de abertura saem de `tools/art/render_title.py`, e as cenas da história do barco, de `tools/art/render_opening.py`, que usa as pessoas em 3D do jogo (`tools/art/crew.py`). As pessoas em 3D partem da malha humana do MakeHuman, de domínio público (CC0). A letra do título é a Cinzel, e a da tela principal é a Alegreya Sans, e a do livro da Crônica é a Alegreya, todas livres pela licença OFL, em `assets/fonts`. Os ícones são SVGs de `python3 tools/art/generate_icons.py`. Depois de criar um desenho novo, abra o projeto no Godot e importe o PNG com mipmaps, ou o SVG com escala 4 e mipmaps, como os outros. Os retratos da galeria de moradores saem dos mesmos modelos, com `tools/art/render_portraits.gd`, e os desenhos das obras e ferramentas, com `tools/art/render_pictures.gd`. As gravuras do livro e do jornal são capturas do jogo em 3D passadas por `tools/art/book_pictures.py`.

Os sons e as músicas de `assets/audio` são originais, calculados por `python3 tools/audio/generate_audio.py`, que precisa de numpy e ffmpeg.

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
Reúne os Marcos 1 e 2 do [roadmap](docs/ROADMAP.md): uma ilha pequena, grupo inicial de sobreviventes, recursos limitados, construção básica, necessidades de comida/água/abrigo, atribuição de trabalho, produção/consumo simples, crescimento populacional controlado e salvamento/carregamento.

## Fora do primeiro protótipo
Diplomacia complexa, árvores genealógicas profundas, casamentos e heranças completas, fusões empresariais, guerras em grande escala, milhares de agentes individuais, multiplayer e modding público. Esses sistemas devem ser considerados na arquitetura, mas não implementados antes de validar o núcleo.
