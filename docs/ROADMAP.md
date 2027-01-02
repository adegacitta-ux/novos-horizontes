# Roadmap de desenvolvimento

## Regra
Roadmap orientado a marcos verificáveis. Estimar datas apenas quando equipe, disponibilidade e experiência forem conhecidas.

## Regra dos desafios
Em todos os marcos, cada novo sistema entra aos poucos na partida, com aviso ao jogador. Os sistemas são desenvolvidos de forma independente, mas precisam afetar uns aos outros por causas reais, conforme `docs/ECOSYSTEM_PRINCIPLES.md`. Ao crescer, muda o tipo de problema que o jogador resolve, e não só os números (`docs/SURVIVAL_TO_CITYBUILDER_TRANSITION.md`).

## Marco 0 — Pré-produção técnica
Confirmar plataforma e Godot .NET; criar repositório/estrutura; convenções e testes; cena vazia e build; protótipo de grid/isométrico e câmera.
**Pronto quando:** projeto compila, abre, versiona e roda no PC de referência.

## Marco 1 — Protótipo de sobrevivência
Fundador controlado diretamente pelo jogador, com idade registrada; mapa pequeno; recursos coletáveis; estoque; necessidades de comida/água/abrigo; construção/demolição básica; relógio; save/load.
**Pronto quando:** grupo inicial sobrevive por vários ciclos e o jogador entende causas de falha.

## Marco 1B — Clima, estações e perigos da noite
Chuva e proteção contra ela; estações, com inverno mais frio, menos frutas e menos peixes; pesca; animais que ameaçam o grupo à noite; ferramentas, primeiro o machado velho e a faca que vieram no barco e se desgastam, depois as feitas à mão no acampamento com pedra, que passa a ser um recurso, e madeira; uma bancada de trabalho libera vara de pesca, rede, pá e serrote; caça de porcos selvagens e outros animais, com carne e pele, que vira roupa quente para o inverno, e o risco de esgotá-los. Cada elemento entra aos poucos, com aviso.
**Pronto quando:** o grupo atravessa um ano inteiro se preparando para o inverno, e o jogador entende o efeito de cada estação.

## Marco 2 — Assentamento funcional
Atribuição de trabalho; produção/consumo; moradias; população simplificada; humor e estresse simples, com uma primeira opção de entretenimento; chegada e partida de moradores; criação de galinhas e porcos, com ovos, carne, cercas e reprodução; relacionamentos simples, em que quem trabalha e convive junto vira amigo ou rival, e das amizades podem nascer casais; prioridades do assentamento, que cada morador atende conforme suas aptidões e seu humor; caminhos/logística, com trilhas que surgem sozinhas onde os habitantes mais passam; alertas e indicadores.

Também entram: avisos com antecedência, que dizem a causa e o que fazer; metas de estoque proporcionais à população; promessas do fundador, que mexem com a confiança e ficam na memória; visitantes, que passam uns dias e decidem se ficam; e pessoas e famílias que o jogador escolhe acompanhar. As construções se gastam e pedem conserto, e a variedade da comida pesa no humor. Uma crônica curta guarda os fatos do assentamento: chegadas, casais, mortes, escolhas e promessas. Cada morador guarda as próprias memórias importantes. Ainda não há dinheiro.

Com a sociedade formada, os animais deixam de atacar, mas a cidade precisa de formas de controlar as ameaças, ainda a definir.
**Pronto quando:** assentamento produz recursos essenciais e cresce de forma controlável; os moradores escolhem tarefas simples sozinhos, e o jogador entende e orienta as prioridades sem corrigir pessoa por pessoa.

**Entregue na versão 0.15,** à espera da opinião do Ronan. Uma ameaça já tem controle, as tochas contra os lobos. A versão 0.16 ocupa o tempo livre com afazeres que aparecem na tela: em partidas simuladas e bem cuidadas, o tempo sentado caiu de 55 a 60% para cerca de um terço do dia. A versão 0.16.1 acelera o começo: a primeira ferramenta sai no dia 1, e a bancada chega no dia 3. Segue em aberto o desempenho em um Windows de verdade.

## Marco 2B — Sucessão do fundador
Versão simples, antecipada do Marco 6: o fundador forma família, envelhece e morre; o jogador passa a controlar um herdeiro, que continua a gestão da cidade. O herdeiro tem aptidões e relações próprias, e os moradores reagem à troca.
**Pronto quando:** o jogador atravessa uma troca de geração, inclusive com save/load, sem perder o assentamento.

**Entregue na versão 0.17,** à espera da opinião do Ronan. Regras, números e medidas em `docs/SUCCESSION.md`.

**Corrigido depois:** a idade avança um ano por ano do calendário, e não por estação, sem mudar a idade de ninguém nas partidas salvas. Detalhes em `docs/LIFE_CYCLE_AND_FAMILIES.md`.

Fora deste marco: herança de bens, genealogia profunda e dinastias completas.

## Passagem para 3D
Em paralelo aos marcos, a partir de 2026-12-25, por escolha do Ronan. Etapas: (1) a ilha atual inteira em 3D, ligada em Opções, com o 2D como padrão; (2) o Ronan confere no PC dele a aparência e os quadros por segundo; (3) o que falta para igualar o 2D, em ARCHITECTURE.md, com as pessoas refeitas (pronto em 2026-12-25); (4) com paridade suficiente, o 3D vira o padrão e o 2D sai. Até lá, o 2D segue jogável e toda novidade, visual ou de função, aparece nos dois.

## Evolução visual
Também em paralelo, em uma só frente e em entregas pequenas: interface, natureza da ilha, assentamento, pessoas e movimentos, câmera e luz. Correções do que o Ronan aponta jogando vêm antes. Detalhes em `docs/UI_UX.md`, seções 17 e 18. Cada etapa alcançada aparece no próprio mundo e em uma página da Crônica, sem tela de passagem (`docs/FIRST_HOUR.md`, seção 6).

## Fila do playtest, dentro do Marco 3
Aprovada pelo Ronan em 2026-12-26, a partir das issues que ele abriu ao jogar. Entra depois da 0.28 e dos consertos da câmera (issue 116) e dos lobos (issue 123). O que já entrou está marcado em cada item, e cada entrega espera ele jogar e aprovar.

1. **Vida fora do trabalho** (121, 122): fim da tarde livre desde a primeira semana, cancelado só por falta de água, comida ou lenha; recolhimento em horários diferentes; sem a janela do dia 14; manhã mais clara. Entram aqui os gestos de Ana, Bento e Clara (`docs/FIRST_HOUR.md`, seção 4). Feito na 0.29.
2. **Rumo e história** (112, 111, 125, 113, 132): uma meta por etapa sempre à vista; moradores propõem a próxima obra; Crônica em capítulos, com nomes e lugares clicáveis; escolha da aparência e do pronome do fundador, sem diferença de habilidade. Sai em duas versões, conforme `docs/FIRST_HOUR.md`:
   - **2a:** o que está acima, com os capítulos da primeira hora como metas, menos janelas que param o tempo, a página do ano na Crônica e o registro do que hoje se perde. Depois da primeira hora, a meta segue os atos de `docs/NARRATIVE_DIRECTION.md`. Feito na 0.30, menos as obras propostas pelos moradores e a aparência do fundador, feitas na 0.31.
   - **2b:** naufrágio, casco na praia e a promessa para quem vem depois. Feito na 0.33, menos o nome antigo sob a tinta da proa.
   - **2c:** o primeiro inverno como encontro, conforme `docs/LEGACY_AND_MEMORY.md`, seção 2. Feito na 0.35.
3. **Casa e ferramentas** (118, 120, 127): troncos para sentar, suporte com as ferramentas livres, barraca que vira cabana e casa por cuidado, material e trabalho, conserto de ferramentas na bancada e roda de conversa a partir do dia 8. Feito na 0.37: troncos, suporte, conserto e roda. Feito na 0.38: a barraca que vira cabana e casa, e a casa do casal (`docs/LIFE_CYCLE_AND_FAMILIES.md`, seção 3). O clima de cada casa veio em uma versão própria, a 0.41.
4. **A mata que cresce** (110), feita na 0.42: toco, muda, jovem e adulta, com simulação de partidas longas antes de entrar. A mata poupada ou perdida ganha nome, e uma mata pode ser mais rica que a outra.
   - **4b** (feita na 0.43): os moradores passam a conhecer as matas e os pontos de pesca, ensinam uns aos outros e registram na Crônica (`docs/TERRITORY_KNOWLEDGE.md`).
5. **Caça e lobos** (119, 109), feita na 0.45: caça em etapas visíveis, sem mudar as chances; a lança ajuda contra lobos, mas deixa de ser garantia. A trilha dos lobos vira um lugar a conhecer.
6. **Família e chegadas** (126, 124), em duas versões:
   - **Família**, feita na 0.46: casamento visível junto da fogueira, que passa a ser o começo da obra da casa, gravidez, adoção, o nome da criança do inverno duro e a primeira criança chamada Ronan.
   - **Chegadas**, feita na 0.47: morador que recebe quem chega, a rua com o nome do fundador e os pais que levam os filhos aos lugares que conhecem.
7. **Herança entre gerações** (133, 134): promessa que o herdeiro mantém, adapta ou abandona, valores da família tirados de fatos, herdeiro com opinião, crianças que aprendem um ofício e lugares abandonados. O resto dessas issues se divide entre as entregas anteriores, conforme `docs/NARRATIVE_DIRECTION.md`. A primeira parte, promessa, valores e opinião, é a 0.49; ofício das crianças e lugares abandonados vêm depois da 0.51.

**A história do Constância** (`docs/CONSTANCIA_STORY.md`), aprovada em 2026-12-26: a abertura narrada antes do naufrágio, feita na 0.39; as descobertas do primeiro ano, feitas na 0.40; o que contar às crianças, feito na 0.49; o nome do barco e o fim, com a primeira viagem.

**Novidades por necessidade:** onze gatilhos aprovados substituem datas (`docs/ORGANIC_PROGRESSION.md`). Encaixe sugerido pelo Claude: o do casamento na entrega 6; os outros dez, em uma versão própria depois das sete entregas, com partidas longas simuladas antes e depois. Os avisos na fala dos moradores (134) entram junto.

Depois das sete entregas: a Crônica de uma partida como lenda em outra (`docs/LEGACY_AND_MEMORY.md`, seção 4).

**Da vila à cidade.** Aprovado pelo Ronan em 2026-12-26, em `docs/GROWTH_AND_EXPANSION.md`, e encaixado nesta fila: o clima de cada casa, feito na 0.41; a primeira lavoura, feita na 0.44; a vila que passa de 16 e chega a 40, feita na 0.48. Em seguida vêm abrir lugar na ilha e a primeira travessia, que fecha a primeira versão pública.

**A dificuldade da vila grande.** Aprovado pelo Ronan em 2026-12-27, um problema por vez, com aviso antes e solução, sem mudar o começo: consumo e trabalho que crescem com a gente (o consumo é a 0.51, a disposição de cada dia, a 0.55, aprender, a 0.57, e o risco, a 0.59; trabalho ruim vem em seguida); o desafio da ilha, com invernos diferentes a cada ano, perigos da própria ilha e a escolha entre tranquilo, equilibrado e difícil; água e sujeira, com doenças; convivência; fogo entre casas juntas.

Conservação de comida e pomares vêm depois da primeira lavoura, em versão própria; água segura e doenças, com o Marco 4; cais, com o comércio por barco; outras terras, com o Marco 7.

## Marco 3 — Sociedade e economia
Pessoas com habilidades/profissões; famílias/grupos domésticos simplificados; empresas básicas; emprego, salários, receitas, custos e comércio local. Famílias assumem atividades para atender às necessidades da cidade, como a falta de madeira, e delas nascem os primeiros comércios e indústrias. O entretenimento também pode virar atividade comercial. O fundador e sua família também podem abrir negócios. Relatórios mostram produção, consumo, perdas e gargalos de cada recurso, com estoque reservado para obras importantes. O comércio segue oferta, demanda, encomendas e contratos, sem depender da sorte.

O dinheiro surge aqui, em moedas. As empresas são semiautônomas: contratam, produzem e ajustam preços dentro de limites, e podem prosperar ou falir. Depois que esse ciclo funcionar, entram a primeira versão do jornal e o primeiro banco, com depósitos e crédito simples para empresas.
**Pronto quando:** trabalho, produção e consumo formam ciclo coerente.

**Em andamento.** A versão 0.18 traz os ofícios, a 0.19, as contas do estoque e o material guardado para obras, a 0.20, as moedas e a banca em que as casas trocam, e a 0.21, os primeiros negócios, com oficina, contratação e pagamento. A 0.22 volta ao começo da partida, a pedido do Ronan, com a primeira missão, e a 0.23 a continua até o dia 7, com uma escolha, as histórias dos companheiros e objetivos por dia. A 0.24 traz a temperatura em °C e a neve que se acumula e derrete aos poucos, a 0.25, o jornal no mural, a 0.26, o primeiro banco, aberto por uma casa, a 0.27, o fundador que ajuda sozinho quando está sem ordem, e a 0.28, os cardumes que diminuem e voltam conforme o que sobrou. As etapas propostas estão em `docs/ECONOMY.md`.

## Marco 4 — Infraestrutura e tecnologia
Problemas de água/saneamento; pesquisa; formação profissional e atração de especialistas; construção/manutenção; efeitos sobre saúde e produtividade. Doenças precisam de diagnóstico e pesquisa de vacinas e curas, e afetam a produção. As plantas medicinais entram aqui, com o saber vindo da experiência e do estudo, conforme `docs/BOTANY_AND_MEDICINAL_KNOWLEDGE.md`. Desgaste, reforma e mudança de uso das construções seguem `docs/BUILDING_LIFECYCLE_AND_REUSE.md`.
**Pronto quando:** pesquisa resolve problema observável e tem custos recorrentes.

## Marco 5 — Cidade e governo
Serviços públicos, segurança pública, corpo de bombeiros, que sempre atende os incêndios, impostos, orçamento, políticas, indicadores sociais, eventos e crises. Políticas podem incentivar comércios e indústrias de que a cidade precisa. A população pode pedir outra forma de governo se o fundador for ganancioso demais. Os impostos surgem quando a sociedade precisa pagar educação, saneamento básico e saúde.

O saneamento inicial do Marco 4 é pago com trabalho e recursos da comunidade; a partir deste marco, os impostos passam a mantê-lo e ampliá-lo.

Com a cidade grande entram a busca e a seleção de várias construções, a melhoria em lote e as áreas de cobertura no mapa. O jornal passa a cobrir governo e serviços. Surgem os bancos públicos e as regras para os privados.

## Marco 6 — Famílias e gerações
Aprofunda a sucessão simples do Marco 2B para toda a população.
Relacionamentos completos, a partir da versão simples do Marco 2; casais, descendentes, envelhecimento, herança, sucessão, dinastias e empresas familiares. A direção para relações e fases da vida está em `docs/LIFE_CYCLE_AND_FAMILIES.md`.

## Marco 7 — Mundo externo
Cidades independentes, comércio internacional, rotas, contratos, diplomacia e acordos científicos. O comércio traz navios mais pesados, caminhões maiores e pedidos de estação de trem, e engenheiros especialistas precisam resolver a logística. A segurança entre divisas inclui a criação de um exército.

A cidade se expande para ilhas vizinhas e depois para o continente, conforme o GDD. A primeira travessia e a segunda vila vêm antes deste marco, conforme `docs/GROWTH_AND_EXPANSION.md`.

## Governo e expansão, entre os marcos
Instituições, orçamento e os primeiros regimes entram no Marco 5; sucessão conforme o regime, no Marco 6; outras sociedades, diplomacia, rotas e exército, no Marco 7. Federações, impérios e vários continentes vêm depois, sem data. Detalhes em `docs/POLITICAL_SYSTEM.md`, `docs/SUCCESSION_AND_LEGACY.md` e `docs/TERRITORIAL_GOVERNANCE.md`.

## Natureza da ilha, entre os marcos
Entra em passos pequenos, um por vez, sem abrir várias frentes. Feno, pasto e as primeiras lavouras começam no Marco 3 (`docs/GRASSLAND_AND_AGRICULTURE.md`). Fontes de água que variam podem vir antes da saúde; água segura, tratamento e saneamento acompanham o Marco 4 (`docs/FRESHWATER.md`). A mata que nasce em outros pontos e a vida própria dos bichos estão em `docs/ISLAND_ECOSYSTEM.md`, seções 3.6 e 12. A areia como material espera a construção e a técnica que a usem (`docs/SAND_AND_COASTAL_SEDIMENTS.md`). O calor e os outros riscos entram um por vez, conforme `docs/ISLAND_SURVIVAL_RISKS_AND_FAILURE_CHAINS.md`.

## Marco 8 — Alpha e produto
Conteúdo, tutorial, balanceamento, otimização, testes de escala, acessibilidade, saves robustos e preparação para distribuição. Mapas e cenários variados, e três configurações de partida: Construtor, com menos pressão; Administrador, com mais economia; e Sobrevivente, com mais escassez. Modificações da comunidade ficam para depois.

## Autonomia dos moradores
Atravessa os marcos, sem substituí-los. Começa por testar e tornar estável a escolha de trabalho atual; dependências curtas, cooperação, logística e aprendizado entram com os marcos correspondentes. Etapas em `docs/AUTONOMOUS_BEHAVIOR_SYSTEM.md`. O fundador também passa a ajudar depois de um tempo parado sem ordem (`docs/FOUNDER_AUTONOMY.md`).

## Critério de avanço
Cada marco exige testes, inclusive de recuperação depois de uma crise, demonstração jogável, documentação atualizada e revisão de desempenho. O começo da partida também é avaliado pelas metas dos primeiros 45 minutos, em `docs/OPENING_EXPERIENCE.md`, seção 13.1.
