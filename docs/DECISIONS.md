# Registro de decisões

Uma linha por decisão, da mais nova para a mais antiga. Ao mudar uma decisão, acrescente uma linha nova e cite a anterior. Os itens da seção "Propostas" ainda podem mudar sem novo registro.

## Decididas

| Data | Decisão | Motivo |
| --- | --- | --- |
| 2026-12-25 | Ferramentas e equipamentos comunitários ficam em estoque compartilhado; cada unidade só pode ser usada por uma pessoa por vez e se gasta com o uso. Sem unidade livre, o habitante trabalha à mão, mais devagar, ou procura outra atividade quando ela exige a ferramenta, como a pesca e a caça. O conserto de ferramentas fica para depois, junto da oficina de ferramentas | Escolha do Ronan. O jogador administra a capacidade coletiva, não um inventário individual para cada cidadão. Confirma a decisão de 2026-12-24 sobre as ferramentas do grupo. Regras em `docs/EQUIPMENT_AND_SHARED_INVENTORY.md` |
| 2026-12-25 | O descanso natural do fundador acelera o tempo para 3x quando ele efetivamente entra em sono; ao despertar naturalmente, volta a 1x. Quem já joga em 10x continua em 10x. Se o jogador mudar manualmente a velocidade durante esse ciclo, a automação é cancelada para o restante do ciclo. A pausa global e dilemas mantêm suas regras próprias. | Escolha do Ronan para reduzir espera sem tirar o controle do jogador. Detalhes em `docs/GDD.md`, seção 4, "Tempo". |
| 2026-12-25 | Um clique em área vazia que fecha painel não executa ordem no mundo; clique em pessoa ou construção pronta apenas seleciona e abre seu contexto. Clique em árvore, água, bicho ou obra continua mandando o fundador trabalhar ali, e clique na barraca dele continua servindo para dormir. Há um painel principal, alterações não aplicadas não são descartadas silenciosamente, Esc segue hierarquia de camadas e ferramenta, e a seleção permanece destacada. | Escolha do Ronan ao consolidar regras de interação. Detalhes em `docs/UI_UX.md`. |
| 2026-12-25 | Clicar fora de um painel lateral, em área livre do mapa, fecha o painel; clicar em outra pessoa ou construção pronta substitui o painel contextual, e trocar de categoria alterna o painel. Cliques de ferramentas ativas e controles internos mantêm sua função. | Escolha do Ronan: fechamento contextual sem atrapalhar construção, interação ou preenchimento de campos. Especificação em `docs/UI_UX.md`. |
| 2026-12-25 | A interface usa organização híbrida: barra inferior para ações frequentes e painéis laterais para detalhes; abrir painéis da partida nunca pausa a simulação, e só o menu do Esc (salvar, carregar, opções e sair) para o tempo; densidade visual adaptável à evolução da civilização. | Escolha do Ronan. Especificação em `docs/UI_UX.md`. |
| 2026-12-25 | Os negócios entram no dia 36, com oficina, contratação, pagamento por carga e herança. Abre quem já tem boa prática no ofício, e não só mestre, como a proposta dizia | Quarta etapa do Marco 3. Exigir mestre atrasaria a novidade sem ganho para quem joga. Escolha do Claude; o Ronan pode mudar |
| 2026-12-25 | O negócio não define o próprio preço: vende pelo preço da banca e ajusta o pagamento e a equipe. A proposta dizia que ele ajustaria o preço | Um só preço por mercadoria é mais fácil de entender com dois ou três negócios. Preço próprio volta quando houver lojas |
| 2026-12-25 | O pagamento é por carga entregue, e uma casa já confortável passa quase todo o ganho a quem trabalha | Em simulação, uma única casa juntava quase todas as moedas, e as trocas paravam |
| 2026-12-25 | Quando a casa de quem lidera junta 45% das moedas, os outros se ressentem, e o jogador pode dividir. É o primeiro passo da ganância do fundador | Direção do Ronan: um fundador ganancioso demais leva a população a pedir outra forma de governar, o que fica para o Marco 5 |
| 2026-12-25 | As vacas pelo comércio saem da etapa dos negócios e ganham versão própria | Pedem bicho, cercado e arte nos dois mundos; juntas, deixariam a versão grande demais |
| 2026-12-25 | As moedas entram no dia 31, com a banca: divididas uma vez por cabeça, com uma parte para a caixa comum. Nenhuma operação cria ou some com moedas, e a partida salva é recusada se a soma não fecha | Terceira etapa do Marco 3, que o Ronan mandou avançar. Atende à regra já decidida de que o dinheiro não aparece nem some por engano |
| 2026-12-25 | O dinheiro complementa o estoque comum em vez de substituí-lo: ninguém passa fome por falta de moedas. A casa é a pessoa ou o casal com os filhos menores, e só vende quando o grupo está abastecido | Escolha do Claude, para a economia entrar aos poucos. Números em `data/rules/survival.json`; o Ronan pode mudar |
| 2026-12-25 | O chão diante do balcão fica livre: nada se constrói ali, nem um armazém que empilharia mercadoria nele | Quem compra e quem vende precisa aparecer diante da banca, sem ninguém sobreposto |
| 2026-12-25 | Toda entrada e saída do estoque leva um motivo e fica anotada por dia. O jogador passa a ver as contas no dia 17, um dia sem outra novidade | Segunda etapa do Marco 3, que o Ronan mandou avançar. Atende à regra de explicar para onde foi cada recurso e prepara as trocas |
| 2026-12-25 | O jogador pode guardar material para uma obra por vez. A reserva pesa na meta e trava só gastos por gosto; fogueira, consertos e ferramentas passam na frente | Escolha do Claude: guardar não pode deixar ninguém no frio. Números em `data/rules/survival.json` |
| 2026-12-25 | O Marco 3 começa por ofícios, sem dinheiro: a partir do dia 28, uma casa se dedica por conta própria ao que mais falta. As etapas seguintes estão propostas em `docs/ECONOMY.md` | Escolha do Claude, para não parar à espera; o Ronan pode mudar. Segue a direção dele: as famílias atendem à falta de algo, e daí nascem os negócios |
| 2026-12-25 | O jogador não escolhe o ofício de ninguém; a prioridade alta faz a falta contar em dobro. Quem lidera não tem ofício | Cidadãos livres, com incentivo em vez de ordem. Números em `data/rules/survival.json`, escolha do Claude |
| 2026-12-25 | No 3D, chão, areia, calçamento e capim em tons mais escuros e sóbrios; copas feitas de ramos que apontam para fora; a roda aproxima do lugar sob o cursor | O 3D tinha as funções do 2D, mas a luz estourada e as copas em bola destoavam do visual adulto aprovado |
| 2026-12-25 | A passagem para 3D segue em etapas: o 2D continua jogável, toda novidade funciona nos dois modos, o jogador escolhe em Opções, e o 3D substitui o 2D quando tiver paridade suficiente | Escolha do Ronan, que substitui a ideia de ficar só no 2D, dada por ele horas antes |
| 2026-12-25 | As pessoas do 2D são fotos dos modelos em 3D, tiradas pelo próprio Godot, com 12 quadros por passo. Todas as idades têm todas as posturas | Rosto, cabelo e mãos de perto, uma só fonte para os dois mundos, e nenhuma postura falta em uma idade |
| 2026-12-25 | A câmera anda com o mouse na borda da tela; dá para desligar em Opções. A aproximação é gradual e vai até 4 vezes, onde cada ponto do desenho é um ponto da tela | Pedido do Ronan. Mais perto que isso, os desenhos perderiam a nitidez |
| 2026-12-25 | O jogo passa a ser em 3D, em etapas, a começar pela ilha atual, com as mesmas regras e partidas salvas. O 2D é a versão jogável até o 3D fazer tudo o que ele faz | Escolha do Ronan entre duas amostras da mesma vila (2D no máximo e 3D), que ficaram no commit 221f8b8, na pasta amostras/vila |
| 2026-12-25 | O 3D é uma segunda apresentação (`src/Presentation/World3D`), que o jogador liga em Opções. Lugares, posturas e o que cada um leva continuam decididos em `ColonyView`, e os dois mundos mostram o mesmo | Nada da simulação muda, e a troca pode ser feita no meio da partida |
| 2026-12-25 | As pessoas em 3D partem da malha humana do MakeHuman (CC0, domínio público), moldada por `tools/art3d/people.py`; rosto, pele, cabelo e roupa são pintados por programa | De perto, as pessoas feitas só com formas simples pareciam bonecos. Nenhuma outra arte de terceiros entrou |
| 2026-12-25 | Nos dois mundos, a roupa de pele só é vestida no outono e no inverno | No calor, cada um mostra a própria roupa e se reconhece de longe. A regra do frio não mudou |
| 2026-12-25 | No 3D, objetos iguais são desenhados juntos (`PropBatch`, uma MultiMesh por modelo). Só pessoas e bichos têm um Node cada um, enquanto forem poucos | São até 20 pessoas; ao passar disso, medir antes, como manda a decisão sobre Nodes |
| 2026-12-25 | As pessoas em 3D têm ossos e dobram joelhos e cotovelos por cálculo, a partir das mesmas posturas do 2D; o passo segue a distância andada | O objeto fica preso à mão e o pé não escorrega |
| 2026-12-25 | Os modelos em 3D saem de `tools/art3d`, que reaproveita a arte de `tools/art` | Arte original e uma só fonte para os dois mundos |
| 2026-12-25 | O início fica mais rápido e o ritmo desacelera depois: ferramentas na tarde do dia 1, barraca no dia 2, frio e bancada (com a pesca) no dia 3, caça e primeira chuva no dia 4, lobos no dia 6. Do dia 10 em diante as datas não mudam, e o outono fica livre para preparar o inverno | Pedido do Ronan: no começo passavam vários dias, e a estação, antes da primeira ferramenta. As datas são escolha do Claude e substituem as anteriores (ferramentas no dia 6, bancada no 7, caça no 8, lobos no 9) |
| 2026-12-25 | O tempo livre vira ocupação visível a partir do dia 14: barraca, lições, bichos, mudas e passeios; o calçamento das trilhas chega no dia 26. Nada disso gasta madeira ou pedra que faça falta | O grupo equipado passava mais da metade do tempo parado. Escolha do Claude: ocupar as pessoas em vez de cortar recursos |
| 2026-12-25 | As rochas voltam a dar pedra em três dias | A pedra da ilha era finita e acabaria com o calçamento e as ferramentas |
| 2026-12-25 | O jogador escolhe com quem o fundador se casa, entre as amizades dele; os outros formam casais sozinhos. Casamento e filhos começam no dia 24 | Escolha do Claude, para o desafio entrar aos poucos; regras em `docs/SUCCESSION.md` |
| 2026-12-25 | Viajantes chegam depois dos visitantes conhecidos, e o luto por velhice pesa 40% do comum | Escolha do Claude: na simulação, faltava gente para a segunda geração |
| 2026-12-25 | Crianças e idosos têm folhas de desenho próprias, em 256 cores | Mais que dobram os desenhos de pessoas sem dobrar o tamanho do jogo |
| 2026-12-25 | A sucessão do fundador (Marco 2B) entra na 0.17 | A 0.16 trata primeiro do que o Ronan apontou jogando |
| 2026-12-24 | As pessoas envelhecem um ano por estação de três dias; o ano do calendário continua com doze dias. | Escolha do Ronan: ver os filhos crescerem sem esperas longas |
| 2026-12-24 | Se o fundador morrer sem filho adulto, alguém do grupo assume, com perda de confiança, e um filho menor pode assumir ao crescer. Só termina sem ninguém de 12 anos ou mais. Substitui o fim da partida com a morte do fundador | Escolha do Ronan: o erro custa caro, mas dá para se recuperar |
| 2026-12-24 | Toda ação aparece na tela com o objeto certo, e ninguém fica sobreposto nem atravessa construção. Vale para o jogo inteiro | Pedido do Ronan: "seja detalhista, sou chato com isso nos jogos" |
| 2026-12-25 | Beber, comer e guardar levam alguns minutos do jogo, em que a pessoa para e o gesto aparece. Uma ordem do jogador interrompe a pausa do fundador | Pedido do Ronan: não se via ninguém comer nem beber. Em 12 partidas simuladas de 70 dias, a dificuldade ficou parecida |
| 2026-12-25 | Os caminhos contornam a fogueira e as construções quando há volta, e bicho solto não passeia em volta da fogueira nem por cima de alguém | Pessoas atravessavam barracas e fogo |
| 2026-12-25 | No domínio várias pessoas cabem na mesma célula; o lugar exato de cada uma parada é só do desenho, em `ColonyView.Spots.cs` | A simulação continua simples e independente da tela |
| 2026-12-25 | O que se leva na mão é desenhado à parte (`held.png`) e preso ao ponto da mão ou do ombro gravado em cada pose de `data/sprites/people.json` | Um objeto novo não exige refazer as folhas de todas as pessoas |
| 2026-12-24 | A crônica guarda só fatos da simulação, com identificador, minuto e participantes. As memórias dos moradores leem a mesma lista: umas perdem força, as marcantes nunca somem | Memória seletiva, aprovada pelo Ronan no Observatório |
| 2026-12-24 | A confiança no fundador começa a contar no dia 23. Quem confia rende um pouco mais; quem desconfia ignora as prioridades do jogador, mas continua trabalhando | A promessa precisa de consequência, sem travar o assentamento |
| 2026-12-24 | Quem pede a promessa é o morador, uma de cada vez e com prazo; recusar custa pouco, e quebrar custa caro | Escolha com efeito e sem cobrança repentina |
| 2026-12-24 | Tochas a partir do dia 22, até quatro, cada uma com uma madeira por noite. Afastam os lobos dos cercados | Primeira forma de controlar a ameaça dos animais, pedida pelo Ronan |
| 2026-12-24 | Os dilemas do roubo, da mata e do ritmo de trabalho entram na 0.15. O roubo só acontece com alguém tenso e desconfiado, e substitui a espera por famílias | Dilemas aprovados pelo Ronan; a causa aparece no jogo |
| 2026-12-24 | Sete metas longas, em "Criar raízes", mostram que o assentamento se firmou. A partida continua depois delas | Faltava um objetivo depois do primeiro inverno |
| 2026-12-24 | Com pouca gente, os visitantes tendem mais a ficar | Nas simulações, uma partida descuidada terminava com o fundador sozinho para sempre |
| 2026-12-24 | Antes do assentamento, quem enche o estoque ajuda onde falta, e o quadro Próximo passo manda trocar a tarefa | O Ronan viu três pessoas paradas com a água cheia no primeiro dia |
| 2026-12-24 | O jogo abre em uma tela própria: o barco chegando à ilha ao amanhecer, com o menu ao lado. Céu e mar são pintados por shader; ilha e barco vêm do Blender | Pedido do Ronan. A partida por trás não é desenhada |
| 2026-12-24 | Os moradores falam em balões curtos, no máximo dois por vez, só sobre o que está acontecendo com eles, com um murmúrio sem palavras. As falas são apresentação: não mudam a partida nem o salvamento | O Ronan pediu uma versão simples para ter uma ideia; voz gravada fica para depois |
| 2026-12-24 | As poses das pessoas ficam em folhas aparadas, com a posição de cada quadro em `data/sprites/people.json`; o passo segue a distância andada | Mais quadros sem ocupar mais memória, e os pés acompanham o chão |
| 2026-12-24 | A claridade do mar perto da costa é calculada uma vez, em uma textura; as sombras e o capim são enviados em lotes por desenho; o painel atualiza uma pessoa por quadro | Medido com 14 moradores, para o jogo ficar leve com mais gente |
| 2026-12-24 | Memória seletiva: cada morador guarda só os acontecimentos importantes, que influenciam biografia, relações e decisões. Os antigos podem ser resumidos, e os marcantes nunca somem | Aprovado pelo Ronan no Observatório, a pesquisa dele sobre jogos do gênero |
| 2026-12-24 | Empresas semiautônomas: cuidam da própria operação e ganham independência conforme a sociedade se desenvolve. Toda decisão importante pode ser explicada ao jogador | Aprovado pelo Ronan no Observatório |
| 2026-12-24 | O jornal sai em edições periódicas, com fatos da simulação escolhidos por importância. A primeira versão entra no Marco 3. Substitui, no prazo, "um jornal quando houver cidade" | Aprovado pelo Ronan no Observatório |
| 2026-12-24 | Haverá bancos públicos e privados. O primeiro banco entra no Marco 3 | Aprovado pelo Ronan no Observatório |
| 2026-12-24 | O dinheiro começa físico; depósitos e pagamentos digitais vêm com a evolução. O saldo digital representa o mesmo dinheiro, não uma segunda moeda | Aprovado pelo Ronan no Observatório |
| 2026-12-24 | O jogador influencia os bancos por leis, impostos e políticas, sem decidir cada empréstimo | Aprovado pelo Ronan no Observatório |
| 2026-12-24 | O dinheiro só entra no Marco 3. O Observatório o previa já nos Marcos 1 e 2 | Ajuste aprovado pelo Ronan: o começo do jogo já ensina muita coisa |
| 2026-12-24 | As galinhas soltas aparecem no dia 18, e o chiqueiro é liberado no dia 21. Os bichos são pegos vivos; os porcos vêm de javalis, e só se a espécie não estiver ameaçada | Aprovado pelo Ronan (galinhas soltas, porcos do mato); um desafio por vez |
| 2026-12-24 | Bichos de criação comem do estoque e precisam de trato diário. Depois de dois dias sem trato, um foge por dia, e dá para pegá-lo de novo | A criação é uma troca, e o erro tem saída |
| 2026-12-24 | O grupo abate sozinho só o que passa do casal, quando o cercado enche ou, com ele pela metade, quando falta comida ou pele | Sem microgerenciamento e sem acabar com a criação |
| 2026-12-24 | O cercado ocupa quatro células e tem porteira. Fora da luz da fogueira, os lobos podem levar um bicho; a cerca inteira segura seis em cada dez ataques | Dá peso ao lugar escolhido, com o risco avisado antes |
| 2026-12-24 | A partir do dia 15, telhados e cercas se gastam com o tempo e a chuva, e o conserto usa madeira. Muito gastos, têm goteira ou deixam os bichos fugir | Antes disso sobrava trabalho e madeira depois que o grupo se equipava |
| 2026-12-24 | A partir do dia 20, a variedade da comida pesa no humor | Dá sentido a pescar, caçar, colher e criar ao mesmo tempo |
| 2026-12-24 | O limite do estresse baixou de 7500 para 6500, e quem decidiu partir só desiste quando volta a viver tranquilo. Ajusta os números da 0.13 | Na 0.13 ninguém chegava a ir embora, nem no descuido |
| 2026-12-24 | O jogo registra a própria história a partir de fatos da simulação: primeiro uma crônica do assentamento, e um jornal quando houver cidade | Direção proposta pelo Ronan na pesquisa de 2026-12-24 |
| 2026-12-24 | Os visitantes chegam a partir do dia 16, de barco, um ou dois por vez, e ficam dois dias. Quem gosta do lugar pede para morar, e o jogador decide | Aprovado pelo Ronan (visitantes antes de moradores); os números são provisórios |
| 2026-12-24 | O grupo vai até 12 pessoas nesta etapa | A comida da ilha já fica no limite; galinhas e porcos vêm na 0.14 |
| 2026-12-24 | Um morador infeliz por muito tempo avisa, depois decide partir e vai no próximo barco. Se melhorar antes, desiste; o parceiro pode ir junto | A perda é grave, mas nunca sem aviso nem sem saída |
| 2026-12-24 | As trilhas surgem onde o grupo mais passa, aceleram o passo e somem com o desuso | Decisão do Ronan: surgem sozinhas |
| 2026-12-24 | Cabe um armazém a cada seis pessoas | Dá espaço ao grupo maior sem virar estoque infinito |
| 2026-12-24 | Cada meta e cada fonte recebem só as pessoas de que precisam; quando falta para o dia, todos ajudam | Com 12 pessoas, o grupo inteiro corria atrás da mesma fruta |
| 2026-12-24 | Rivais não entram no mesmo trabalho, a não ser quando falta para o dia. Substitui o peso de 70% da 0.12 | Medido: o peso quase não mudava nada, e o jogo dizia ao jogador que eles se evitavam |
| 2026-12-24 | O humor entra no dia 14, um dia depois do assentamento. Cada causa tem um peso, e o estresse caminha até a soma delas, sem saltos | O jogador vê de onde o estresse vem e o que o alivia; um desafio por vez |
| 2026-12-24 | Quem está bem rende 10% a mais; quem está no limite rende 25% a menos e larga o trabalho por umas horas, mesmo quando falta algo. Os outros só tiram folga quando nada está em falta | O humor precisa ter efeito, sem travar a cidade: a folga sempre termina |
| 2026-12-24 | O fundador não tem humor, mas faz amigos e rivais, e não forma casal até o Marco 2B | Quem decide por ele é o jogador; a família dele é assunto da sucessão |
| 2026-12-24 | A convivência leva cada dupla à afinidade que o gênio dos dois permite; no máximo uma relação nova por dia. Amigos preferem o mesmo trabalho, e rivais se evitam | Pessoas diferentes a cada partida, com novidades que dão para acompanhar |
| 2026-12-24 | O primeiro lazer é a roda de conversa, com bancos. A fogueira distrai só até certo ponto | Dá motivo para construir e abre caminho para o entretenimento evoluir |
| 2026-12-24 | O jogador escolhe o nome do fundador, e o fim da partida mostra um resumo. Objetivos de longo prazo ficam para depois | Recomendação da revisão da 0.9; os objetivos dependem de visitantes e promessas |
| 2026-12-24 | A 0.11 traz o básico que faltava: salvamento automático, cinco espaços, menu inicial e de pausa, tela cheia e tamanho do texto. Humor, amizades e lazer passam para a 0.12, e as versões seguintes andam uma casa | Recomendação da revisão da 0.9; ordem escolhida pelo Claude, o Ronan pode mudar |
| 2026-12-24 | Sair, trocar de partida e voltar ao menu salvam antes, sem perguntar. O jogo só pergunta quando algo se perde: gravar por cima, ou sair sem conseguir salvar | Menos interrupções sem risco de perder o progresso |
| 2026-12-24 | O Marco 2 é entregue em versões: 0.10, trabalho por escolha própria, prioridades e metas; depois humor, amizades e lazer; trilhas, visitantes, chegadas e partidas; galinhas e porcos; e, por fim, promessas, pessoas acompanhadas e dilemas | Escolha do Claude, para o Ronan opinar cedo e os desafios entrarem aos poucos |
| 2026-12-24 | O acampamento vira assentamento ao amanhecer do dia 13, depois do primeiro inverno. A partir daí não há tarefa por pessoa: o jogador escolhe entre Parar, Baixa, Normal e Alta para seis metas | Cumpre a decisão do Ronan de o controle diminuir com o crescimento; o dia é provisório |
| 2026-12-24 | Três aptidões por enquanto: força, mãos habilidosas e olho para a mata. A prática melhora cada uma, até um limite. O raciocínio entra quando houver trabalho intelectual | Confirma a proposta de aptidões do SOCIETY; nenhuma aptidão entra antes de ter uso |
| 2026-12-24 | No assentamento, o grupo costura as roupas que faltam e refaz a última ferramenta de um tipo antes de ela quebrar. A primeira de cada tipo continua sendo escolha do jogador | Evita microgerenciamento sem tirar a decisão do jogador |
| 2026-12-24 | Público de 30 anos ou mais, com visual mais adulto e tom de cinema; as referências estão no GDD | Escolha do Ronan |
| 2026-12-24 | O detalhe dos desenhos acompanha o zoom: mais de perto e menos de longe, para aliviar o processamento. Vale para a arte nova | Escolha do Ronan |
| 2026-12-24 | Sons e músicas são calculados por `tools/audio/generate_audio.py`, sem gravações nem amostras de terceiros | O repositório é público; assim não há licença a cumprir |
| 2026-12-24 | A música entra na chegada, na troca de estação e, depois de um bom silêncio, ao amanhecer ou anoitecer. Ela se cala nos dilemas e nas mortes, e volta depois da escolha | Segue a direção de narrativa do Ronan |
| 2026-12-24 | Os volumes ficam em `user://preferencias.cfg`, fora da partida salva | Valem para todas as partidas |
| 2026-12-24 | Os dilemas dos náufragos e da comida no inverno entram no Marco 1B; o do roubo espera haver famílias. O jogo guarda as respostas, e as reações das pessoas vêm com o humor, no Marco 2 | O GDD já separava o dilema do roubo |
| 2026-12-24 | Os animais perigosos da noite são lobos. A fogueira acesa os mantém longe e queima madeira do estoque; barraca e lança também protegem. A mordida fere, mas não mata sozinha | Ameaça que se resolve com preparo, sem tirar a partida do jogador de surpresa |
| 2026-12-24 | Os moradores poupam o último casal de cada espécie; só o fundador, por ordem do jogador, pode extingui-la | O risco de esgotar a caça fica na mão do jogador |
| 2026-12-24 | A carne conta como comida, e a que não cabe no estoque estraga. A roupa de pele não se gasta | Simplificação do protótipo; o preparo da carne vem com a criação de animais |
| 2026-12-24 | As ferramentas são do grupo, uma pessoa por vez, e quebram com o uso. O grupo aprende a fabricá-las no dia 6; a bancada vem no dia 7. Peixe conta como comida | Entrada aos poucos e estoque simples; valores em `data/rules/survival.json` |
| 2026-12-24 | A versão 0.5 traz machado, martelo, balde, cesto, vara e rede. Faca e lança ficam para a versão da caça; pá e serrote, para quando houver trabalho que os use | Nenhuma ferramenta entra sem utilidade |
| 2026-12-24 | A cidade se expande em três fases: aproveitar a ilha, ocupar ilhas vizinhas e chegar ao continente | Escolha do Ronan |
| 2026-12-24 | Os desenhos do mundo vêm de modelos 3D feitos por programa no Blender e gravados em PNG; só os ícones são SVG. O terreno é pintado por shader | O Ronan aprovou a amostra do visual adulto. Mantém o jogo em 2D, leve, com luz e proporções reais |
| 2026-12-24 | O detalhe acompanha o zoom: de longe somem capim, frutas, suor e lascas; de perto surgem folhas caindo, fagulhas e a respiração no frio. O que está fora da tela não é desenhado | Pedido do Ronan, para poupar processamento. Com o mapa inteiro na tela, os desenhos enviados à placa de vídeo caíram de 1.228 para 393 |
| 2026-12-24 | A silhueta das sombras usa a cor, e não a transparência, para guardar o quanto escurece | No modo de compatibilidade a transparência do grupo só tem quatro níveis, e as bordas saíam em degraus |
| 2026-12-24 | Dificuldade padrão equilibrada: erros custam vidas, recursos e confiança, mas dá para se recuperar | Escolha do Ronan |
| 2026-12-24 | No inverno a barraca não basta: sem roupa de pele perde-se calor à noite, menos com a fogueira acesa, que gasta o dobro de lenha. O quadro Situação mostra no outono o que falta, e o aviso chega um dia antes | Nas simulações o inverno não custava nada. Agora quem se prepara passa bem, quem não junta lenha nem roupa perde saúde e se recupera, e quem também para de buscar comida pode perder o grupo |
| 2026-12-24 | Dez reclamações comuns em jogos parecidos são conferidas a cada versão, em `docs/AI_CONTEXT.md` | Pedido do Ronan |
| 2026-12-24 | Entram no Marco 2 os avisos com antecedência, as metas de estoque, as promessas do fundador, os visitantes e as pessoas acompanhadas; no Marco 2B, o herdeiro com aptidões e relações próprias | O Ronan aprovou as seis sugestões da matriz de jogos de referência |
| 2026-12-24 | A partida abre com o grupo chegando de barco | Escolha do Ronan |
| 2026-12-24 | No Marco 1, o grupo consome do estoque comum à distância | Simplificação do protótipo; rever com a logística do Marco 2 |
| 2026-12-24 | O controle direto dos moradores diminui aos poucos: tarefas individuais na sobrevivência, prioridades no assentamento e autonomia na cidade, influenciada por políticas e obras. O fundador ou herdeiro continua sob controle direto, e emergências permitem convocar as pessoas | Escolha do Ronan |
| 2026-12-24 | Havendo corpo de bombeiros, ele sempre atende os incêndios; antes disso, os moradores são convocados | Escolha do Ronan |
| 2026-12-24 | Amizades, rivalidades e casais simples antecipados do Marco 6 para o Marco 2 | Escolha do Ronan |
| 2026-12-24 | Ferramentas entram no Marco 1B: as do barco, as feitas à mão com pedra e madeira e as da bancada (vara, rede, pá e serrote). Elas deixam o trabalho mais rápido e menos cansativo. Depois vêm oficina com artesão, ferraria com minério e carvão, e fábrica | Escolha do Ronan |
| 2026-12-24 | Caça, com carne e pele, no Marco 1B; criação de galinhas e porcos no Marco 2; vacas chegam com o comércio, no Marco 3. Depois, famílias abrem granja, açougue, curtume e laticínio | Escolha do Ronan |
| 2026-12-24 | O trabalho gasta fôlego: a pessoa sua, para sozinha para descansar e retoma o que fazia. Cansaço não mata | Escolha do Ronan; os valores estão em `data/rules/survival.json` |
| 2026-12-24 | Dilemas em cada etapa, listados no GDD, e pessoas que se lembram das escolhas do jogador | Escolha do Ronan |
| 2026-12-24 | O Marco 1B é entregue em partes: chuva e estações na versão 0.4; depois ferramentas e pesca, caça e animais à noite | Escolha do Claude, para o Ronan poder opinar cedo |
| 2026-12-24 | Quatro estações de três dias. A primeira chuva é certa no dia 5, e as outras saem da semente da partida. No inverno nenhuma fruta cresce, o frio dobra e a fome triplica | Clima foi escolha do Ronan; os valores são provisórios e estão em `data/rules/survival.json` |
| 2026-12-24 | Trilhas surgem sozinhas onde os habitantes mais passam, no Marco 2 | Escolha do Ronan |
| 2026-12-24 | Cada habitante monta a própria barraca, no lugar dos abrigos coletivos, e o grupo se ajuda | Escolha do Ronan |
| 2026-12-24 | O que é de todos fica em um armazém central, um por assentamento no Marco 1 | Escolha do Ronan |
| 2026-12-24 | O jogo ensina um passo por vez, com texto, seta no mapa e botão em destaque | Escolha do Ronan: ele não soube resolver a falta de abrigo na versão 0.1 |
| 2026-12-24 | Ícones nos botões, tarefas e estoque; obras aparecem subindo por etapas | Escolha do Ronan |
| 2026-12-24 | Clima, estações, pesca e animais à noite entram no Marco 1B, logo após o protótipo de sobrevivência | Escolha do Ronan pelo tema; etapa própria para os desafios entrarem aos poucos |
| 2026-12-24 | Desafios entram aos poucos na partida, com aviso | Escolha do Ronan |
| 2026-12-24 | O jogador controla a velocidade do tempo | Escolha do Ronan |
| 2026-12-24 | A população muda por nascimentos, chegadas, partidas e mortes | Escolha do Ronan |
| 2026-12-24 | Pull requests podem ser mesclados sem revisão do Ronan, com os testes aprovados | Escolha do Ronan |
| 2026-12-24 | A primeira versão jogável reúne os Marcos 1 e 2; o Marco 1 sozinho é um protótipo | README, CLAUDE.md e roadmap divergiam |
| 2026-12-24 | A simulação fica dentro de `src/Domain` | Um só projeto em C# puro; os documentos divergiam |
| 2026-12-24 | Salvamento em JSON com número de versão | 20.000 pessoas simples ocupam 2,7 MB; SQLite não é necessário agora |
| 2026-12-24 | Habitantes não são um Node cada um | Com 20.000 Nodes, o quadro levou 12,5 ms; com dados em C#, as regras e o envio das posições somaram 1,1 ms |
| 2026-12-24 | Mapa feito à mão até o fim do Marco 2 | Mais simples de validar; o domínio aceita qualquer origem |
| 2026-12-24 | O jogador controla o fundador, que envelhece e é sucedido pela família | Escolha do Ronan |
| 2026-12-24 | Orçamento no Marco 3 e pesquisa no Marco 4 | Escolha do Ronan: seguir o roadmap |
| 2026-12-24 | Godot 4.8 .NET e .NET 10 | Versões estáveis; o Godot 4.8 exige .NET 10. Não há exportação para navegador |

As medições foram feitas em um servidor Linux sem placa de vídeo e não incluem o desenho na tela.

## Propostas do plano técnico

Aprovadas com o plano em 2026-12-24 como ponto de partida, a confirmar jogando.

| Tema | Proposta | Rever em |
| --- | --- | --- |
| Duração do ano | 12 dias por ano, com 4 minutos por dia na velocidade normal; 40 anos levam 32 horas sem acelerar | Marco 2B |
| População-alvo | 200 habitantes no Marco 2; 5.000 como meta de longo prazo | Marco 2 |
| Ordens do jogador | O fundador recebe ordens diretas; os demais recebem prioridades e decidem como cumpri-las | Marco 2 |
| Sucessão | Escolher entre os filhos adultos; sem herdeiro, um membro do grupo assume | Marco 2B |
| Primeiras pesquisas | Pagas pela comunidade, antes de haver governo | Marco 4 |
| Intervalo do jornal | Uma edição por estação. O Observatório sugere edição semanal ou mensal, mas o ano do jogo tem 12 dias, sem semanas nem meses | Marco 3 |
| PC de referência | O PC do Ronan | Fechamento do Marco 0 |


| 2026-12-25 | A ilha fictícia terá inspiração subtropical com influência oceânica | Escolha do Ronan; direção climática/ecológica, sem localização geográfica ou lista de espécies definida |

| 2026-12-25 | Acontecimentos devem surgir de causas reais da simulação, gerar consequências sistêmicas persistentes e continuar evoluindo; nem todo evento deve interromper a partida, pois alguns são observados ou resolvidos autonomamente. Pessoas e animais mantêm trajetórias coerentes com seus estados e com o mundo | Escolha do Ronan após avaliar eventos de descoberta de galinhas e chegada de uma visitante; detalhes em docs/EMERGENT_BEHAVIOR.md, seção 10 |

| 2026-12-25 | O conhecimento sobre plantas medicinais pode surgir tanto de observação e experiência prática quanto de estudo e pesquisa; os caminhos se complementam e devem respeitar evidência, incerteza e riscos | Escolha do Ronan; detalhes em docs/BOTANY_AND_MEDICINAL_KNOWLEDGE.md |

| 2026-12-25 | As transições entre estações devem ser climáticas e graduais; a virada do calendário não pode congelar instantaneamente o ambiente. Geada, neve, gelo e degelo dependem de condições simuladas, e eventos extremos exigem causa explícita | Escolha do Ronan após observar congelamento abrupto na mudança de estação; especificação em docs/GDD.md, seção 10 |

| 2026-12-25 | A interface principal deve mostrar a temperatura atual em °C e sua tendência quando disponível; alertas climáticos devem ser causais e não apresentar previsões como fatos | Concordância do Ronan após observar que não há indicador de temperatura e aprovar a recomendação de torná-lo visível sem abrir painel |

| 2026-12-25 | A pesca deve ser um sistema ecológico e econômico vivo: populações se reproduzem, crescem, migram e sofrem mortalidade; a captura afeta estoques e recuperação; exploração, conhecimento, tecnologia, comércio e gestão evoluem conectados. Aquicultura é distinta da pesca extrativa | Concordância do Ronan com a proposta de ecossistema pesqueiro; detalhes em docs/FISHERIES_AND_AQUATIC_ECOSYSTEM.md |

| 2026-12-25 | Preservar a estrutura atual da interface e evoluí-la incrementalmente, melhorando hierarquia visual, leitura dos moradores e narrativa baseada em acontecimentos reais. Ociosidade e tarefas bloqueadas devem explicar causas confirmadas; a interface não deve esconder problemas da simulação | Concordância do Ronan após avaliar a tela do jogo; detalhes em docs/UI_UX.md, seção 15 |

| 2026-12-25 | Personagens devem manter continuidade de vida além dos eventos: acolhimento e recusa geram trajetórias persistentes e coerentes; custos e benefícios apresentados precisam ser sustentados por dados reais, e habilidades só têm efeito quando houver sistemas compatíveis | Concordância do Ronan após avaliar a chegada de Heitor; detalhes em docs/EMERGENT_BEHAVIOR.md, seção 11 |
