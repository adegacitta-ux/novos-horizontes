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


## 12. Apresentação visual e vida autônoma da fauna

Aprovado pelo Ronan em 2026-12-25 após avaliação visual dos animais na versão 0.23. Esta seção complementa as regras ecológicas anteriores. Melhorias visuais não substituem nem antecipam a implementação dos comportamentos simulados.

### 12.1 Aparência dos animais

- Modelos 3D devem representar anatomia, proporções, postura e silhueta compatíveis com cada espécie e fase de vida.
- Texturas e colorações devem respeitar variação natural documentada, evitando aparência genérica ou exagerada.
- A escala deve ser coerente com o ambiente e com os habitantes.
- Variações individuais podem ser adicionadas quando houver base visual e técnica, sem criar espécies ou diferenças biológicas fictícias.
- Modelos e animações devem permanecer legíveis à distância normal de jogo e em diferentes níveis de zoom.

### 12.2 Animações funcionais

Priorizar animações que expressem estados reais da simulação:
- deslocamento e corrida;
- alimentação e busca por alimento;
- descanso e abrigo;
- alerta, fuga e reação defensiva;
- interações entre indivíduos, quando simuladas.

A animação deve refletir o estado real do animal. Não mostrar alimentação quando não há consumo, fuga sem ameaça ou reprodução sem evento correspondente. Animações decorativas não podem criar a impressão de que uma ação ocorreu quando ela não ocorreu.

### 12.3 Autonomia ecológica

Os animais vivem independentemente da presença ou observação do jogador. A simulação deve manter suas necessidades e comportamentos de acordo com os sistemas existentes, mesmo quando estão fora da câmera. A otimização pode reduzir frequência de atualização ou detalhe de apresentação, mas não pode fazer a vida ecológica depender de o jogador olhar para o animal.

- Javalis procuram alimento, exploram o habitat, descansam e reagem a ameaças de forma compatível com a espécie e com as regras implementadas.
- Coelhos procuram alimento e abrigo, permanecem atentos e fogem de ameaças conforme comportamento plausível.
- Predadores e presas interagem somente quando a relação e o comportamento estiverem documentados e implementados.
- Água, vegetação, clima, abrigo, perturbação humana e disponibilidade de recursos influenciam o comportamento quando esses fatores fizerem parte da simulação.
- Reprodução, mortalidade e mudanças populacionais dependem de condições biológicas e ecológicas validadas; não usar reprodução automática para repor animais caçados.

### 12.4 Integração com o habitat

- A distribuição e o uso do espaço devem refletir habitat, alimento, abrigo, água, risco e perturbação, de acordo com dados simulados.
- Animais não devem aparecer como objetos decorativos distribuídos arbitrariamente.
- Sinais como pegadas, trilhas, vegetação consumida ou locais de descanso só devem aparecer quando corresponderem a eventos ou estados reais.
- A presença humana e a caça podem alterar o uso do espaço e o comportamento, com intensidade proporcional e justificada.
- Não misturar espécies de regiões biogeográficas incompatíveis. Toda espécie nova exige ficha ecológica e validação, conforme os princípios da seção 10.

### 12.5 Implementação incremental e critérios técnicos

A evolução deve ocorrer em etapas pequenas, sem abrir uma grande frente durante a estabilização da versão 0.23:
1. auditar os modelos e animações já existentes de javalis e coelhos;
2. corrigir primeiro proporções, escala, silhueta e animações essenciais;
3. verificar se os comportamentos atuais correspondem às ações realmente simuladas;
4. aprofundar gradualmente alimentação, abrigo, fuga e relações ecológicas, reaproveitando sistemas existentes;
5. ampliar para outras espécies somente após validar as anteriores.

Requisitos:
- determinismo: mesma semente, estado e comandos produzem os mesmos resultados;
- save/load preserva estados e consequências relevantes;
- simulação fora da câmera continua coerente;
- atualização agregada e escalonada mantém desempenho sem congelar a vida dos animais;
- apresentação 2D e 3D representa o mesmo estado simulado;
- testes direcionados cobrem comportamento, transições de estado, persistência e consistência entre simulação e animação.

### Princípio central

Os animais não existem para decorar o mapa nem apenas para servir ao jogador. São organismos do ecossistema, com necessidades, comportamento e continuidade próprios. O jogador pode observá-los, caçá-los ou manejá-los quando as regras permitirem, mas sua vida não depende de serem observados.
