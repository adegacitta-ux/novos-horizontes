# Animais e ecossistema da ilha

> Documento único sobre os animais e o ambiente da ilha. A seção 1 descreve o que o jogo faz hoje. O resto é direção aprovada pelo Ronan em 2026-12-25 e ainda não está no jogo. Números, dias e chances valem os de `data/rules/survival.json`; os citados aqui são os da versão 0.21.1.

A ilha deve funcionar como um ecossistema, e não como um cenário com bichos soltos para caçar. Animais, mata, água, clima e pessoas afetam uns aos outros por causas simuladas, que o jogador consegue entender. Primeiro se aprofundam as espécies que já existem; nenhuma nova é obrigatória.

## 1. Como é hoje

### 1.1 Lobos
- Só existem nas noites em que aparecem. Chegam às 21h, sempre em dupla, saindo da mata, e voltam para ela ao amanhecer.
- A primeira visita é certa, na noite do dia 6, com aviso ao meio-dia. Depois, a chance depende da estação: maior no inverno, menor no verão.
- Procuram quem está fora da barraca e da luz. Se não há ninguém exposto, vão aos cercados fora da luz. Com a fogueira apagada, também levam comida do estoque.
- A fogueira acesa os mantém longe e, a partir desse aviso, gasta madeira à noite. Até quatro tochas protegem outros lugares, com uma madeira por noite cada; o dia em que são liberadas está em `survival.json`.
- Quem tem lança os espanta. Uma mordida fere, mas nunca mata sozinha.
- Uma cerca inteira segura seis em cada dez ataques. Cerca gasta não segura.

### 1.2 Coelhos e javalis
- Passeiam pela mata, cada um perto da sua toca, e correm para longe quando a caça falha. O javali que escapa fere o caçador.
- Enquanto houver ao menos dois da espécie, podem ter filhotes ao amanhecer, fora do inverno, até o limite de cada uma. O jogo não registra sexo nem idade dos bichos soltos, e a comida e o espaço ainda não contam.
- A caça é liberada no dia 4. O coelho pede faca ou lança; o javali, lança.
- Os moradores sozinhos poupam o último casal. Quando a espécie fica rara, o jogo avisa.
- Quando restam dois ou menos, o jogo pergunta antes de o fundador caçar ou pegar um deles e diz o que se perde. A escolha é do jogador: nada é proibido. O aviso fala em "casal" e diz que os dois "voltam a se multiplicar", o que precisa mudar (seção 3.5).

### 1.3 Galinhas e porcos
- As galinhas soltas aparecem no dia 18, e o chiqueiro é liberado no dia 21.
- Os bichos são pegos vivos. Um javali levado ao chiqueiro vira porco na hora. Os moradores só pegam javali quando a espécie está farta, e só até formar o casal.
- Os animais comem do estoque e precisam de trato todo dia. Depois de dois dias sem trato, foge um por dia, e ele pode ser pego de novo. Cerca gasta também deixa fugir.
- Com trato, as galinhas botam ovos, em menor número no inverno, e as duas espécies têm filhotes fora dele.
- O grupo só abate o que passa do casal: com o cercado cheio ou, passando da metade, quando falta comida ou pele.

### 1.4 O que ainda não existe
Lobo que caça coelho ou javali, matilhas de tamanho variado, território, rastros, animais que comem a vegetação, plantações, captura de coelhos, etapa de domesticação e população limitada pelo ambiente.

## 2. Princípios
1. **Bicho, não monstro.** O lobo age como animal selvagem. Prevenir com fogo, abrigo e cerca vale mais que lutar.
2. **Causa antes da consequência.** Nada aparece, morre ou some sem um motivo que a simulação conheça.
3. **Aviso antes da perda.** O jogador sabe o que está em risco, por que e o que pode fazer. Um incidente isolado não acaba com a partida.
4. **Preservar sem proibir.** Os moradores poupam os últimos de cada espécie. Ao jogador, o jogo pergunta antes de caçar ou capturar. Isso não torna a espécie imortal: riscos naturais continuam valendo.
5. **A comunidade cuida sozinha.** Trato, consertos e recaptura usam as tarefas que já existem, sem um segundo sistema de manejo.
6. **Poucas relações por vez.** Cada novidade entra com aviso, causa visível e saída.

## 3. Direção para o ecossistema

### 3.1 Alimento e população
- Coelhos comem vegetação baixa; javalis comem de quase tudo e remexem o solo; lobos são predadores.
- Um animal só come o que existe e está ao alcance, e o que ele come faz falta até crescer de novo.
- O alimento, o abrigo e o espaço passam a limitar cada população, no lugar do limite fixo de hoje.
- A fome enfraquece aos poucos e dá sinais; não mata de repente.
- Uma população não volta de um dia para o outro depois da caça.

### 3.2 Lobos sozinhos ou em matilha
Alguns lobos vivem sozinhos e outros em grupo, como escolheu o Ronan.
- Lobos passam a existir também fora das noites de visita, com lugar e caminho próprios.
- Matilhas se formam, mudam e se desfazem por nascimento, morte, encontro ou separação, quando isso for simulado.
- O lobo pode caçar coelhos e javalis. A caça pode falhar, e ele pode desistir.
- Encontrar uma matilha não significa ataque.
- Territórios, se vierem, são áreas aproximadas que mudam com o alimento e a presença humana, nunca barreiras.

### 3.3 Mata, água e estações
- Coleta e corte reduzem a cobertura, que volta com o tempo. Áreas degradadas sustentam menos bichos.
- A água influencia por onde os animais andam. Os peixes seguem `docs/FISHERIES_AND_AQUATIC_ECOSYSTEM.md`.
- Cada espécie sente as estações do seu jeito, dentro do clima descrito na seção 11.
- Começar por poucas medidas simples, sem um sistema complexo de solo ou de sementes.

### 3.4 Pessoas e animais
- Os bichos evitam lugares movimentados, e a caça demais em um lugar os afasta.
- Quando houver plantações, coelhos e javalis podem comer delas. O dano só acontece se o animal comer de fato, e cercas ou boa localização o evitam.
- Cães de guarda e moradores experientes em rastros são ideias para depois.

### 3.5 Javalis: importa quem resta
Javalis não formam casais fixos: um macho pode cruzar com mais de uma fêmea. O que decide o futuro do grupo é quem sobrou, e não só quantos.

**Primeiro passo, só no texto do aviso.** Com dois javalis, não dizer "sem um casal" nem prometer que eles voltam a se multiplicar. Dizer que restam dois, que tirar um acaba com a chance de filhotes na ilha e que deixá-los em paz permite a recuperação, sem garantia.

**Depois, com regra própria:**
- Cada javali tem sexo e fase da vida, ou a população guarda ao menos essas contagens.
- Ter filhotes pede macho e fêmea adultos e em boa condição, e mesmo assim não é certo. Alimento, espaço e estação pesam.
- Caçar tira um animal de verdade, e o efeito depende de qual foi.
- A pergunta antes da caça mostra o que se sabe: quantos restam, quais são e o que é incerto.
- Espécie que acaba não reaparece sozinha. Só volta se houver de onde vir.
- Idades, ninhadas e épocas só entram com fontes registradas, conforme a seção 10.

## 4. Da mata à criação

### 4.1 Centro de Domesticação
Uma construção só, para javalis e coelhos, em uma versão mais adiante. O nome é provisório.
- Recebe o animal pego vivo e cuida dele até se acostumar com as pessoas.
- O animal passa por três estados: selvagem, em adaptação e domesticado. Só então vai para o cercado da criação.
- A adaptação do coelho é mais simples que a do javali, mas não é imediata.
- Quando entrar, substitui a passagem direta de javali a porco. Partidas salvas mantêm os porcos que já têm.
- Duração, custo e capacidade ficam para testes.

### 4.2 Criação de coelhos
Os coelhos ganham cercado e regras próprias, sem copiar as do chiqueiro. Captura viva é diferente de caça: um coelho caçado nunca vira criação.

### 4.3 Carne, pele e comércio
A criação pode abastecer uma cadeia de produção: abate do excedente, preparo, conservação e venda na banca ou em negócios, como um açougue ou um curtume. Entra aos poucos, com a economia de `docs/ECONOMY.md`. Todo produto tem origem e destino anotados, e o casal de criação é sempre preservado.

### 4.4 Diferenças entre as espécies

| | Coelho | Javali | Porco |
| --- | --- | --- | --- |
| Hoje | Selvagem, pequeno, foge | Selvagem, fere quem erra a caça | Criado no chiqueiro |
| Caça | Faca ou lança | Lança | Abate do excedente |
| Captura viva | Futura | Sim | Só dos que fugiram |
| Domesticação | Futura, no Centro | Hoje direta; futura, no Centro | Já é doméstico |
| Papel | Presa, come brotos | Come de tudo, remexe o solo | Carne e pele |

## 5. Avisos, sinais e crônica
- Avisos importantes seguem as cinco perguntas de `docs/AI_CONTEXT.md`: o que aconteceu, a causa, quem é afetado, o que deve acontecer e o que fazer.
- Sinais futuros, como pegadas, uivos e brotos comidos, são indícios. O jogo separa o que foi visto do que é suposição.
- A crônica só conta fatos da simulação. Se o jogo não sabe por que o lobo veio, não diz que ele estava com fome.
- Enquanto não houver medida confiável, mostrar tendências, como "há poucos coelhos", em vez de números.

Exemplos que só valem se cada fato tiver acontecido:
- "Clara espantou um lobo com a lança."
- "Um lobo alcançou o cercado longe da fogueira e levou uma galinha."
- "Um javali foi pego vivo e levado para o chiqueiro."

## 6. Regras técnicas
- Ampliar o que existe: `Colony.Animals.cs`, `Colony.Night.cs`, `Colony.Livestock.cs` e os números em `data/rules/survival.json`.
- Regras no domínio em C# puro, com o mesmo resultado para a mesma semente e os mesmos comandos, e iguais no 2D e no 3D.
- Todo animal entra e sai da simulação com motivo registrado.
- Partidas salvas continuam abrindo.
- Animais distantes podem ter cálculo mais simples, desde que o resultado não mude com a posição da câmera.
- Medir o desempenho com populações crescentes, sem um Node por animal em grande número.

## 7. Etapas sugeridas
Sem datas; cada uma precisa de escopo próprio.
1. **Alimento e população:** comida e espaço passam a limitar coelhos e javalis.
2. **Lobos no ecossistema:** lobos que caçam, sozinhos ou em matilha.
3. **Centro de Domesticação:** javalis e, depois, coelhos.
4. **Ambiente:** mata, água, plantações e sinais no mapa.
5. **Tendências:** estações por espécie, indicadores e partidas longas.

## 8. Pronto quando
- Nenhuma população cresce sem limite nem some sem causa conhecida.
- Os moradores nunca acabam com uma espécie por conta própria, e o jogador é sempre perguntado antes.
- A caça dos lobos exige oportunidade real e pode falhar.
- Uma população sob pressão pode se recuperar, e isso é testado em partidas longas.
- O jogador consegue dizer por que perdeu um animal e o que podia ter feito.

## 9. Fora deste documento
Genética e hierarquia de lobos, doenças de animais, migração, combate elaborado, zoológicos e veterinários. As vacas ficam para uma versão própria, com o comércio.

## 10. Realismo biológico
A ilha é inventada, mas os bichos e as plantas devem se comportar como os do mundo real.
- As espécies atuais ficam. Quando fizer falta, o jogo explica de onde vieram, como as galinhas que escaparam de um naufrágio.
- Antes de incluir uma espécie nova, registrar com fontes confiáveis: onde vive, o que come, como se reproduz, como sente as estações, quem a caça e quem ela caça. Isso evita uma "gaivota genérica".
- Não juntar espécies só pela variedade. O conjunto precisa poder viver no mesmo lugar.
- Animais e plantas trazidos por pessoas são tratados como introduzidos, com efeito sobre os nativos.
- Simplificar é permitido, desde que não contradiga o essencial da biologia. O texto diz o que é fato, o que é suposição e o que é simplificação.

## 11. Clima da ilha
**Subtropical com influência do mar e inverno frio.** É uma direção, não um lugar real; latitude, tamanho e lista de espécies ficam em aberto.
- As quatro estações são perceptíveis. O verão é quente e úmido, e o inverno traz frio, geada e noites perigosas.
- A neve cai só nos dias mais frios do inverno e derrete depois. Hoje, toda chuva do inverno é neve, e o chão fica branco durante a estação inteira. A mudança aos poucos está em `docs/GDD.md`, seção 10.
- O inverno continua um desafio: lenha, comida guardada e roupa de pele seguem importando mesmo em dias sem neve. Os valores do frio não mudam por causa deste documento.
- Litoral, praias, lagos, campos e matas têm vida própria, de acordo com o relevo e a água.


## 12. Ciclo de água doce, potabilidade e uso comunitário

A água é um sistema natural e compartilhado, não um item infinito que surge diretamente no estoque. Disponibilidade, acesso, qualidade e potabilidade são propriedades diferentes e devem ser representadas separadamente.

### 12.1 Ciclo natural e fontes

A água doce da ilha pode estar presente como:
- precipitação, que infiltra no solo, escoa pela superfície ou abastece corpos d'água;
- nascentes, alimentadas por água subterrânea;
- riachos e rios, com fluxo relacionado a nascentes, precipitação, relevo e estação;
- lagoas e lagos, com armazenamento e dinâmica próprios;
- água subterrânea e aquíferos, acessíveis apenas com conhecimento e infraestrutura adequados.

O mar é uma fonte de água salgada. Não pode ser usado como água potável sem dessalinização, tecnologia, energia e manutenção compatíveis, portanto fica fora do MVP.

Fontes não devem ser criadas ou reabastecidas arbitrariamente. Chuva, infiltração, escoamento, evaporação, armazenamento e descarga devem formar um ciclo coerente, inicialmente agregado para preservar desempenho. Vazões, volumes e taxas específicos precisam de calibração e referência; não inventar precisão.

### 12.2 Quatro dimensões distintas

- **Disponibilidade:** água fisicamente presente na fonte ou reservatório.
- **Acesso:** quantidade que a comunidade consegue alcançar, captar e transportar com os meios existentes.
- **Qualidade:** condição física, química e microbiológica conhecida ou estimada da água.
- **Potabilidade:** condição de segurança para consumo humano, estabelecida por conhecimento e tratamento adequados; aparência limpa não comprova potabilidade.

A interface deve distinguir água bruta, água tratada e água cuja segurança ainda é desconhecida. Não declarar uma fonte potável apenas por ser nascente ou parecer limpa.

### 12.3 Consumo e prioridades iniciais

No MVP, a água atende primeiro a:
1. beber;
2. preparar alimentos, quando a mecânica de cozinha exigir água.

O consumo deve ser individual ou calculado por necessidades reais dos moradores e contabilizado no estoque. Distância, recipientes, capacidade, tempo de coleta, transporte e acesso afetam a quantidade efetivamente disponível. A falta de água deve ter causa observável e consequências proporcionais, sem criar penalidades ocultas.

### 12.4 Captação, transporte e armazenamento

A progressão começa com coleta manual em fontes acessíveis e recipientes de capacidade limitada. Depois pode incluir:
- recipientes e estoques comunitários protegidos;
- coleta de chuva em superfícies adequadas e cisternas;
- poços, quando geologia, conhecimento, escavação e proteção permitirem;
- canais, tubulações, bombas e distribuição por gravidade em fases tecnológicas posteriores.

Armazenamento precisa ter capacidade, perdas e risco de contaminação quando esses fatores forem simulados. Reservatórios abertos podem permitir acesso de animais e acumular matéria orgânica; recipientes protegidos reduzem alguns riscos, sem garantir potabilidade automaticamente.

### 12.5 Qualidade, tratamento e contaminação

A qualidade pode ser afetada por dejetos humanos e animais, carcaças, matéria orgânica, escoamento superficial, atividades próximas e armazenamento inadequado. A proximidade de uma fonte de contaminação só produz efeito se o mecanismo estiver representado no modelo.

Tratamentos são distintos:
- decantação reduz partículas sedimentáveis, mas não remove todos os contaminantes;
- filtração apropriada pode reduzir partículas e alguns agentes, mas não garante remoção microbiológica ou química;
- fervura adequada pode inativar muitos agentes patogênicos, mas não remove contaminantes químicos e exige combustível e tempo;
- tratamentos avançados dependem de conhecimento, materiais, energia, operação e manutenção.

Não usar um único botão genérico de “purificar” que resolva qualquer tipo de contaminação. O método precisa corresponder ao risco conhecido e às limitações do processo. A interface deve mostrar incerteza quando a comunidade não tiver meios para avaliar a água.

### 12.6 Pressão ecológica e regeneração

Captação tem limites. Retirada excessiva pode reduzir vazão, nível de lagoas ou água subterrânea, afetando habitats, fauna, vegetação e usos a jusante. A chuva não repõe instantaneamente qualquer volume retirado. Fontes podem variar sazonalmente e responder com atraso.

A simulação deve relacionar captação à recarga e ao fluxo em escala agregada adequada. Não aplicar secagem automática a qualquer retirada pequena nem permitir extração infinita. Os efeitos precisam ser proporcionais, rastreáveis e testáveis.

### 12.7 Evolução social: higiene e saneamento

Higiene não é uma obrigação detalhada da primeira semana. O sistema inicial prioriza beber e cozinhar. Necessidades de higiene podem surgir nos dias seguintes, por acontecimentos e condições reais: sujeira após trabalho na lama, roupa molhada ou suja, calor, ferimentos que precisam de limpeza e reclamações de desconforto ou odor.

Esses exemplos não são missões roteirizadas. A necessidade deve surgir de estados e eventos reais de pessoas, roupas, ambiente ou saúde. Um morador pode sugerir uma prática ou solução conforme sua experiência e conhecimento, mas não deve receber competência automaticamente por causa de um diálogo.

A evolução pode incluir, gradualmente:
- lavagem de mãos, utensílios e ferimentos, com água adequada ao uso;
- lavagem de roupas e locais de limpeza;
- banho e espaços comunitários;
- instalações sanitárias, drenagem, coleta e tratamento de resíduos.

Água para higiene compete com outros usos quando a disponibilidade é limitada, mas a prioridade de beber e preparar alimentos deve ser protegida. Água usada para limpeza não deve retornar automaticamente como potável. Saneamento deve evitar que dejetos contaminem fontes e áreas de captação. Não introduzir doença ou bônus de saúde sem mecanismo causal e implementação correspondentes.

### 12.8 Conhecimento, descoberta e observabilidade

Moradores podem conhecer fontes, métodos e riscos diferentes. O conhecimento deve vir de experiência, observação, ensino ou aprendizagem registrados. A comunidade pode descobrir uma nascente, notar alteração na água ou reconhecer uma fonte de contaminação; o evento e a informação precisam ter origem na simulação.

Separar:
- fato medido ou observado;
- avaliação feita com conhecimento disponível;
- suspeita ou relato de um morador;
- condição desconhecida.

A Crônica não deve afirmar que a água está contaminada ou segura sem evidência disponível ao personagem ou ao sistema.

### 12.9 Implementação incremental

**MVP de água:**
1. fontes naturais localizadas e diferenciadas;
2. disponibilidade variável de forma simples e coerente com chuva/estação;
3. consumo de água para beber;
4. coleta manual, transporte e recipientes;
5. estoque comunitário com capacidade;
6. distinção entre água bruta e água comprovadamente segura;
7. sinais básicos de risco e proteção das fontes.

**Etapas posteriores:**
- água para cozinhar, quando a cozinha estiver integrada;
- captação de chuva e cisternas;
- conhecimento e métodos de tratamento;
- poços e água subterrânea;
- distribuição por canais, gravidade e bombas;
- higiene, lavanderia, banho e saneamento;
- monitoramento e gestão comunitária da água.

### 12.10 Regras técnicas e critérios de aceite

- A simulação hídrica pertence ao domínio, não à câmera nem à apresentação.
- Mesma semente, estado e comandos devem produzir os mesmos resultados.
- Save/load preserva fontes, estoques, qualidade conhecida, infraestrutura e histórico relevante; partidas antigas exigem migração explícita.
- Cálculos podem ser agregados por fonte/região e atualizados em frequência compatível com desempenho.
- 2D e 3D representam o mesmo estado hídrico.
- Toda retirada, consumo, perda e transferência contabilizada deve ter origem e destino coerentes.
- O jogador consegue distinguir água disponível, acessível e segura para beber.
- Fontes não secam nem se recuperam sem causa simulada.
- Nenhuma mecânica futura de higiene ou saúde é considerada implementada apenas por estar documentada.
