# GDD — NOVOS HORIZONTES

## 1. High concept
Um simulador, hoje em 2D isométrico e em passagem para 3D, de sobrevivência, colonização e civilização. O jogador lidera o início de uma comunidade numa ilha desconhecida e acompanha sua transformação em uma sociedade complexa, com famílias, empresas, ciência, governo, comércio e relações internacionais.

## 2. Fantasia do jogador
“Eu comecei com quase nada e ajudei uma sociedade a nascer, crescer, prosperar e deixar um legado.”

A pergunta que o jogo faz, e que todo sistema novo precisa ajudar a responder: “O que a sua família fez com o mundo que herdou?”

### Dificuldade
Equilibrada por padrão. Erros custam vidas, recursos e confiança, mas com esforço dá para se recuperar. Toda crise tem causa visível, aviso antes e uma saída.

### Público e tom
O público é maduro, de 30 anos ou mais. Visual, textos, música e dilemas evitam o infantil.

- **Visual:** construções detalhadas, figuras pequenas de proporções reais e terreno natural, no espírito de Age of Empires; luz e peso de Frostpunk, sobretudo à noite e no inverno. As referências são de estilo, e a arte é original. Tudo projeta sombra, que acompanha o sol e a fogueira.
- **Narrativa:** à maneira de Hideo Kojima. Momentos de cinema, com câmera, silêncio e a música entrando na hora certa; escolhas que voltam anos depois; detalhes que surpreendem, como alguém que visita o túmulo de um amigo. O tema de fundo é o que deixamos para quem vem depois.
- **Som:** o ambiente conta o lugar, a hora e o clima. A música marca os momentos importantes, em vez de tocar sem parar.

## 3. Ponto de partida
O jogador chega a um território novo com um pequeno grupo de sobreviventes. Não há cidade funcional nem infraestrutura estabelecida. Existem recursos naturais, terreno, clima, fauna e locais para exploração. Época, contexto narrativo e cenário exato permanecem decisões abertas.

### Controle do fundador e sucessão
O jogador controla diretamente o fundador: move-o pela ilha e, com ele, coleta, constrói e orienta o grupo. O fundador envelhece e morre; a família dá sequência à gestão da cidade, e o jogador passa a controlar um herdeiro. Sem filho adulto, alguém do grupo assume. Idade, família e troca de líder estão em `docs/SUCCESSION.md`. Cada pessoa envelhece um ano por ano do calendário, de 12 dias (`docs/LIFE_CYCLE_AND_FAMILIES.md`).

## 4. Progressão macro
### A — Sobrevivência
Encontrar água e alimento; construir abrigo e armazenagem; coletar recursos; gerir saúde, cansaço e riscos ambientais.

### B — Assentamento
Construir moradias e produção; definir prioridades, enquanto cada morador escolhe o próprio trabalho; organizar estoques; atrair habitantes; estabelecer regras comunitárias.

### C — Vila e economia
Agricultura, pesca, criação, artesanato, lojas, oficinas, empresas, cadeias produtivas, salários, preços, impostos e orçamento.

### D — Ciência e infraestrutura
Educação, escolas, bibliotecas, centros de pesquisa, financiamento, experimentação, desenvolvimento, produção de equipamentos, implementação e manutenção tecnológica.

### E — Cidade e governo
Instituições, leis, políticas públicas, saúde, educação, segurança, saneamento, transporte, orçamento e crises.

### F — Relações externas
Contato com outros assentamentos, importação/exportação, contratos, rotas, acordos científicos, diplomacia e competição.

### Tudo evolui
A cidade evolui por inteiro, não só nas construções: vestimentas, saúde e entretenimento também se modernizam com o tempo.

### Desafios graduais
Os desafios entram aos poucos na partida, nunca todos no início. O começo é rápido, com a primeira ferramenta já no primeiro dia, e o ritmo fica mais lento depois. O jogo avisa antes de cada um e só então apresenta as ferramentas para enfrentá-lo.

A partida começa pela primeira missão, "Um lugar para chamar de abrigo", que ocupa o dia 1 (0.22):

1. O grupo desembarca com a água e a comida nas mãos. O fundador anda pelas redondezas e reconhece água, mata, frutas e bichos.
2. O jogador escolhe o lugar do acampamento, uma vez só. Antes do clique, o jogo diz a que distância ficam a água, a mata, as frutas e os perigos. Sem escolha até as 15h, o grupo se instala sozinho perto da praia.
3. Todos levam os pertences até lá e juntam madeira.
4. A primeira barraca é erguida pelo grupo inteiro: o material vai nas mãos, da pilha até a obra, enquanto alguém prepara o chão.
5. A fogueira é montada com pedras e lenha e só então acesa.
6. À tarde, a primeira ferramenta e uma barraca para cada um, até onde o dia permitir.
7. De manhã, o jogo conta como foi a noite de verdade: quem dormiu sob um teto, quem ficou ao relento e o que ficou por fazer.

A fome só começa no dia 2, e a água do barco dura o primeiro dia. O que não ficou pronto não termina a partida.

Os dias 2 a 7 seguem com uma lista curta de objetivos por dia (0.23):

- **Dia 2:** o grupo escolhe entre comer bem os mantimentos do barco ou poupá-los, e os dois lados têm custo por três dias.
- **Dias 3 a 7:** ao fim da tarde, sem chuva e com a fogueira acesa, os companheiros se sentam em volta do fogo, e um deles conta de onde veio. Quem conta revela um desejo, que o jogador pode atender.
- **Dia 8:** um balanço diz quem está de pé, o que foi erguido, que desejos se cumpriram e quanto falta para o inverno.

O roteiro completo da primeira semana está em `docs/OPENING_EXPERIENCE.md`.

### Tempo
O jogador controla a velocidade do tempo: pode pausar, jogar na velocidade normal (1x) ou acelerar (3x e 30x).

#### Aceleração automática durante o descanso do fundador
No jogo desde a versão 0.23.

- A aceleração automática começa somente quando o fundador entra efetivamente no estado de sono, não quando recebe uma ordem para dormir.
- Se o tempo estiver em 1x ou 3x, passa para 10x ao começar o sono (desde a 0.49; antes, 3x).
- Se estiver em 10x, a automação não age: o tempo continua em 10x durante o sono e ao despertar.
- Ao despertar naturalmente, o tempo volta à velocidade de antes do sono.
- Um acontecimento importante, ou um lobo perto de alguém fora de casa, traz o tempo a 1x. Depois de uma hora calma, volta a 10x.
- Se o jogador alterar manualmente a velocidade enquanto o fundador dorme, essa intervenção cancela a automação pelo restante daquele ciclo de sono: o jogo respeita a velocidade escolhida e não a altera automaticamente ao despertar.
- A automação nunca muda o estado de pausa global. Se o jogo estiver pausado, permanece pausado; dilemas e eventos com pausa própria continuam obedecendo às suas regras.
- O sono ou despertar de outros habitantes não altera a velocidade do tempo.
- Uma ordem do jogador que interrompa o sono não deve ser tratada como despertar natural para fins de retorno automático a 1x.

### Quando a cidade não couber na ilha
A falta de espaço é um desafio do jogo. A expansão acontece em fases, cada uma dependendo do que a cidade já aprendeu:
1. **Aproveitar melhor a ilha:** derrubar mata, aterrar partes do mar e construir prédios mais altos.
2. **Ocupar ilhas vizinhas:** explorar de barco e fundar vilas, ligadas por balsas e depois por pontes.
3. **Chegar ao continente:** terras grandes, com outras cidades, comércio, divisas e disputas. É onde entram trens, diplomacia e exército.

A ilha do começo vira o centro histórico, e um membro da família pode fundar a cidade seguinte.

## 5. Sociedade viva
Os habitantes têm humor e precisam de entretenimento para reduzir o estresse.

Indivíduos podem ter ID persistente, nome, idade, ciclo de vida, necessidades, saúde, condição material, habilidades, educação, profissão, personalidade simplificada, relações, residência, emprego e histórico.

### Relacionamentos
Amizade, romance, parceria, parentesco, rivalidade e relações profissionais. Relações evoluem por convivência, compatibilidade, eventos e decisões.

### Famílias e gerações
Famílias crescem, mudam de residência, transmitem patrimônio e mantêm empresas. Crianças crescem, recebem educação e escolhem trajetórias. Herança e sucessão devem ter regras claras.

### Escala
Usar atualização por eventos, períodos e níveis de detalhe. Pessoas próximas ou relevantes podem ter maior detalhe; grupos distantes podem ser agregados.

## 6. Empresas e economia
Empresas surgem das necessidades da cidade: famílias se dedicam a atender uma demanda, como madeira, e desenvolvem seu comércio e sua indústria.

Empresas têm proprietários, sócios, trabalhadores, instalações, estoque, receitas, custos, dívidas e reputação. No jogo completo: fundação, investimento, sociedade, expansão, aquisição, fusão, falência, recuperação, sucessão e concorrência. Separar empresa de seus proprietários para permitir continuidade e mudança de controle.

As empresas são semiautônomas: cuidam da própria operação e ganham independência conforme a sociedade se desenvolve. O jogador influencia o ambiente e pode ver por que cada decisão importante foi tomada.

### Dinheiro e bancos
O dinheiro surge com a economia, no Marco 3, primeiro em moedas. Depois vêm os depósitos e, mais tarde, os pagamentos digitais. Bancos privados nascem da iniciativa de moradores, e o governo pode criar bancos públicos. Eles decidem suas operações; o jogador influencia por leis, impostos e políticas. O primeiro banco, de uma casa do assentamento, está no jogo desde a 0.26, a partir do dia 45. Os detalhes estão no [ECONOMY](ECONOMY.md).

## 7. Ciência e tecnologia
Tecnologia responde a necessidades ou oportunidades. O desenvolvimento exige:
1. Problema/oportunidade identificável.
2. Conhecimento e profissionais adequados.
3. Instituições e infraestrutura.
4. Recursos e financiamento.
5. Tempo de pesquisa e experimentação.
6. Descoberta ou melhoria.
7. Produção de equipamentos ou métodos.
8. Implementação e manutenção.

### Saneamento
Captação e armazenamento de água; distribuição; drenagem e coleta de efluentes; tratamento de água e esgoto; reuso e monitoramento. Cada etapa tem custo, requisitos, capacidade, cobertura, manutenção e efeitos. Falhas podem gerar contaminação e riscos sanitários; infraestrutura reduz riscos, mas exige investimento e operação.

Outras áreas: agricultura, energia, materiais, construção, medicina, transporte, comunicação, indústria e ambiente.

## 8. Governo e políticas
Os impostos surgem quando a sociedade cresce e precisa pagar educação, saneamento básico e saúde.

Políticas tributárias, comerciais, educacionais, sanitárias, habitacionais, trabalhistas, ambientais e de segurança terão custos, efeitos e reações. Não existe opção universalmente perfeita: resultados dependem do contexto.

### Dilemas
Escolhas em que toda opção tem um preço, sem resposta certa. As pessoas se lembram: quem foi acolhido pode salvar a cidade anos depois, e quem foi punido pode liderar uma revolta.

- **Sobrevivência (Marco 1B):** acolher náufragos famintos quando a comida mal dá; guardar comida para o inverno ou alimentar todos bem agora; punir ou perdoar quem roubou do armazém para dar à família, depois que houver famílias.
  - A pergunta sobre a comida aparece no primeiro inverno e volta nos seguintes quando o estoque tem menos de 60% do que o grupo precisa para comer bem até a primavera. Racionar vale só para aquele inverno. Quem escolhe comer bem ainda pode passar fome.
- **Assentamento (Marco 2):** derrubar a mata para crescer, perdendo caça e madeira no futuro; obrigar todos a trabalhar mais antes do inverno ou deixar que descansem.
- **Cidade (Marcos 3 a 5):** uma fábrica que traz empregos e polui o rio; fechar o porto durante uma doença ou arriscar mais doentes; pagar a escola ou o hospital.
- **Família e poder (Marcos 5 e 6):** o herdeiro mais velho incapaz ou a mais nova brilhante; a lei para o filho que cometeu um crime; aceitar eleições ou se agarrar ao poder.

### Segurança
A cidade precisa de segurança pública e de proteção das divisas com outros territórios, o que inclui a criação de um exército.

### Formas de governo
Se o fundador for ganancioso demais, a população começa a pedir uma nova política ou outra forma de governar, como monarquia, república, ditadura ou oligarquia.

## 9. Diplomacia
Outras cidades possuem recursos, necessidades, capacidade produtiva, população e interesses. Relações incluem comércio, intercâmbio científico, alianças, disputas e conflitos. Começar com poucas cidades abstratas antes de expandir.

## 10. Ambiente
Recursos renováveis e não renováveis, água, fertilidade, biodiversidade, clima, poluição e recuperação ambiental. Exploração excessiva tem consequências; tecnologias e políticas podem reduzir impactos.

### Clima, estações e noite
**Calendário (0.65).** O ano tem 12 dias, e cada dia vale um mês do hemisfério sul. O grupo chega em setembro, começo da primavera; o inverno vai de junho a agosto, dias 10 a 12. A chuva, as frutas e os peixes mudam um pouco a cada dia, como a temperatura já fazia, e o meio de cada estação tem o valor dela. Cada pessoa faz um ano por estação. Fome, frio, lenha e lobos ainda mudam com a estação, porque os avisos e as metas do inverno contam com isso.

O clima e o ciclo de dia e noite afetam a sobrevivência. O grupo precisa se proteger da chuva e do inverno. As estações mudam a oferta: em algumas há poucas frutas e menos peixes. À noite, animais podem ameaçar o grupo no início da partida. Com a sociedade formada eles já não atacam, mas a cidade precisa pensar em como controlar as ameaças. Em uma fase avançada, ligada à pesquisa, isso pode incluir veterinários, zoológicos e redirecionamento dos animais.

#### Mudança de estação aos poucos
**Como é hoje (0.24).** A estação muda à meia-noite, a cada três dias, mas a paisagem acompanha aos poucos. A simulação calcula a temperatura, com a madrugada mais fria que a tarde, dias diferentes entre si e um esfriamento quando chove. No inverno ela vai de cerca de -6 a 12 °C. A neve só cai com 1,5 °C ou menos, junta-se em manchas até cobrir o chão e derrete quando esquenta; no resto do inverno, chove. Em 240 invernos calculados, 3 em cada 4 tiveram neve, e pouco mais da metade chegou a ficar bem coberta. Cada árvore muda de cor ou perde as folhas no seu próprio tempo, em até um dia e meio.

O frio que as pessoas sentem ainda vem do peso de cada estação, e não da temperatura. A água não congela, e não há geada nem frente fria avisada.

**Como deve ser.**
- A temperatura muda aos poucos, ao longo dos dias, com noites mais frias que os dias.
- A neve só cai quando faz frio bastante. Ela se acumula enquanto neva e derrete quando esquenta. O mesmo vale para a geada e para o gelo, se a água vier a congelar.
- Árvores e chão mudam gradualmente, sem trocar todos de uma vez.
- O jogador percebe o frio chegando e tem tempo de se preparar.
- Mudanças bruscas são raras e têm causa, como uma frente fria avisada antes.
- O estado do tempo é um só, na simulação, e o 2D e o 3D mostram o mesmo.

**Etapas.** Feitas na 0.24: (1) a simulação tem temperatura e neve acumulada, calculadas da semente, da estação e da hora; (2) chão, árvores e som seguem esses valores; (3) a temperatura aparece na tela. Faltam a geada, o gelo, a frente fria avisada e o frio das pessoas ligado à temperatura. A dificuldade do inverno não muda sem novas simulações, e partidas salvas continuam abrindo.

#### Temperatura na tela
A temperatura atual, em °C, fica sempre visível durante a partida, com uma seta para subindo, caindo ou estável. O número vem da simulação; a tela não o inventa nem o calcula. Alertas de geada, frio intenso ou neve só aparecem quando o risco é real, e uma previsão é sempre apresentada como estimativa.

## 11. O jogo registra a própria história
Direção proposta pelo Ronan: os acontecimentos históricos, a memória das famílias e, mais tarde, um jornal da cidade fazem parte central da experiência, para o jogador acompanhar a civilização ao longo de gerações. Tudo o que se conta vem de fatos da simulação, nunca de textos aleatórios. Começa pequeno, com uma crônica do assentamento; o jornal chega com a economia, no Marco 3.

### Memória dos moradores
Cada morador guarda só o que foi importante para ele, e isso pesa na biografia, nas relações e nas decisões. O mesmo acontecimento pode deixar lembranças diferentes: na mesma enchente, um perde a casa e outro, um parente. As regras estão no [SOCIETY](SOCIETY.md).

### Crônica, confiança e promessas (Marco 2)
O botão Crônica conta a história do assentamento em capítulos, com uma página por ano, e mostra sete metas longas. O jogador pode acompanhar moradores: o nome aparece no mapa, e o que acontece com eles fica em destaque. O painel de cada um mostra o que a pessoa não esquece.

Cada morador tem uma confiança no fundador, que vem do bem-estar, das escolhas e da palavra cumprida. De tempos em tempos alguém pede uma promessa com prazo: comida guardada, consertos, roupas, roda de conversa, tochas ou uma festa. Quem desconfia deixa de seguir as prioridades, e quem está tenso e desconfiado pode roubar comida.

### Jornal
Sai em edições periódicas, com os acontecimentos mais importantes do período. Cada notícia corresponde a um fato, não se repete e leva à pessoa, à empresa ou ao lugar de que fala. Previsão nunca aparece como fato, e as edições antigas continuam disponíveis.

**Como é hoje (0.25).** A partir do dia 39, o grupo pode erguer um mural. Quem tem mais amigos passa a escrever O Horizonte, uma folha por estação, com até cinco fatos da crônica, do mais importante ao menos, e os números de preços, estoque e negócios do período. Os moradores param diante do mural para ler no tempo livre: uma promessa cumprida aumenta a confiança em quem lidera, e uma quebrada diminui. Se a folha traz uma promessa quebrada ou conta que a casa do fundador junta moedas demais, o jogador escolhe entre deixar sair e pedir para tirar. A folha censurada sai com um espaço em branco, quem escreveu não esquece, e a notícia pode correr mesmo assim. Cada notícia leva à pessoa, ao negócio ou ao lugar. Ainda não há previsões nem opinião.

A explorar: seções de sociedade, economia, ciência, governo e ambiente; edições de retrospectiva; um arquivo histórico da cidade, com as primeiras empresas, as famílias fundadoras e as crises; imprensa independente, com interesses próprios.

## 12. Interface
Painéis de população/famílias, produção/estoques, economia/empresas, saúde/saneamento, educação/pesquisa, infraestrutura/serviços, políticas/orçamento e comércio/diplomacia. Métricas devem explicar origem e tendência; alertas indicam causa, gravidade e respostas possíveis.

O jogo ensina aos poucos, com o quadro Próximo passo, dicas ao passar o mouse e a área Conhecimento, para rever o que já foi apresentado. Esta última ainda não existe. As regras estão em [TUTORIAL_AND_KNOWLEDGE](TUTORIAL_AND_KNOWLEDGE.md).

## 13. Questões abertas
Época inicial; regras da sucessão (escolha do herdeiro, falta de herdeiro, morte precoce do fundador); mapas procedurais ou manuais; combate; modo campanha ou sandbox; classificação etária.
