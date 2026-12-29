# Progressão orgânica e descoberta de construções

## Objetivo

Fazer a comunidade ganhar novas possibilidades em um ritmo compreensível e responsivo, sem transformar a progressão em uma lista de desbloqueios puramente calendáricos nem liberar tudo cedo demais.

O calendário continua representando passagem de tempo e maturação da comunidade. Ele não deve ser, sozinho, a explicação de por que uma construção se tornou possível.

## Diagnóstico do comportamento atual

Em `data/rules/survival.json`, cada construção tem um `availableDay`. O método `Colony.IsAvailable(BuildingKind)` combina esse dia com algumas condições de conhecimento já existentes: criação de animais para galinheiro/chiqueiro, comércio para mercado e conhecimento de negócios para oficina. Há também exceções pontuais para a barraca e o armazém. Portanto, o calendário é a condição temporal geral, mas não é o único requisito atual.

Valores atuais:

| Construção | Dia mínimo atual |
| --- | ---: |
| Barraca | 2 |
| Armazém | 2 |
| Bancada | 3 |
| Bancos | 14 |
| Galinheiro | 18 |
| Chiqueiro | 21 |
| Tocha | 18 |
| Mercado | 31 |
| Oficina | 36 |
| Mural do jornal | 39 |
| Banco, aberto por um morador | 45 |

Isso comprova que o desbloqueio atual combina calendário com alguns marcos de conhecimento específicos. Custos, materiais, limite de construções e terreno são verificados separadamente na colocação. Ainda não há um sistema geral de descoberta fundamentado em necessidades, oportunidades e capacidade comunitária. O guia consulta a disponibilidade existente; não substitui a regra de disponibilidade.

## Princípio aprovado

A progressão deve evoluir como parte do ecossistema. Uma construção passa a ser possível quando há uma combinação coerente de:

1. **Maturação temporal:** um limite mínimo que evita saltos incompatíveis com a etapa da comunidade.
2. **Necessidade ou oportunidade real:** uma situação observável que dê sentido à novidade.
3. **Conhecimento:** experiência, observação, prática ou transmissão entre moradores compatível com a construção.
4. **Capacidade material:** materiais, ferramentas e espaço necessários.
5. **Capacidade social e operacional:** moradores capazes de executar, manter e utilizar a estrutura.

Nem toda construção precisa usar os cinco critérios com o mesmo peso. Os requisitos devem refletir sua função e complexidade, e não virar uma árvore genérica artificial.

## A regra da necessidade

Dada pelo Ronan em 2026-12-26. **Ainda não está no jogo.**

> Nenhuma instituição antes da dor que ela resolve, nenhuma dor sem caminho de resolução.

- A instituição nasce quando o problema que ela resolve já existe e a comunidade o sente, não em uma data.
- Antes dela, as pessoas resolvem como podem: a criança aprende observando, a família cuida do doente na barraca, os mais velhos lembram.
- Quando a dor aparece, as condições materiais e humanas para resolvê-la precisam estar ao alcance.
- O jogador nunca espera uma data diante de um botão apagado.
- A dor é percebida a tempo por dois sinais, antes de a solução aparecer: um morador comenta o problema, e o painel mostra a dor crescendo em números reais, como "dois feridos sem cuidado".
- Um gatilho só vale se a simulação consegue medi-lo. Sem o dado, ele não entra.

A regra anda junto do critério do legado (`docs/ECOSYSTEM_PRINCIPLES.md`, seção 7).

### Três instituições, como direção futura

| Instituição | A dor que a faz nascer | Antes dela |
| --- | --- | --- |
| Escola | Crianças em idade de ajudar que não aprendem tudo só ajudando, e pais sem tempo de passar o que sabem | A criança aprende observando |
| Casa de cuidado, depois hospital | Ferimento e doença deixam de ser exceção, há idosos que precisam de cuidado contínuo e a família já não dá conta | A família cuida, na barraca |
| Biblioteca | A Crônica fica longa demais para a memória oral | Os mais velhos lembram e contam |

A escola não ensina do zero: organiza o que a comunidade já sabe e pode perder quando alguém morre. A biblioteca é a instituição do legado, não um bônus de pesquisa: é quando a comunidade decide não esquecer. A biblioteca é a última das três.

A escola e a casa de cuidado dependem do Marco 4, que traz educação, saúde e doenças. Os números de cada gatilho saem de simulação.

### Oito gatilhos aprovados

Aprovados pelo Ronan em 2026-12-26. **Ainda não estão no jogo:** até a versão que os trouxer, valem os dias de `survival.json`. A simulação já mede todos.

| Novidade | Dia de hoje | Gatilho que o substitui | Dado no código |
| --- | ---: | --- | --- |
| Assentamento e tempo livre | 13 | O primeiro inverno passou e todos têm barraca | `Season`, `TentOf` |
| Contas do estoque | 17 | No ritmo atual, algo acaba em dois dias | `DaysUntilEmpty` |
| Variedade da comida | 20 | Três dias comendo a mesma coisa | `RecentFoods` |
| Casamento e filhos | 24 | Casal com vínculo, casa e comida | `CoupleOf` |
| Dilemas da vila | 25 | Furto: alguém em aperto e comida no estoque. Mata: 35% cortada. Ritmo: outono | `FindThief`, `CutForestPercent`, `Season` |
| Calçamento | 26 | Já é assentamento, há trilha gasta e sobra pedra | `Wear`, `CanPayPaving` |
| Oficina e negócios | 36 | Três compras que ninguém conseguiu atender, e alguém com ofício e moedas | `MarketDay.Missed`, `IsReadyToOpen` |
| Banco | 45 | Um negócio aberto, e alguém com moedas paradas e um amigo | `OpenBankByInitiative` |

Cuidados para a implementação:

- **Variedade da comida** não apareceu em nenhuma das seis partidas simuladas. Se continuar assim, pode só contar no humor, sem ser anunciada.
- As medidas são da versão anterior à 0.28. Repetir em partidas longas antes e depois da troca.

### Três gatilhos que ainda pedem uma medida

Aprovados pelo Ronan em 2026-12-26, no mesmo dia. Entram na mesma versão da oficina, do banco e dos dilemas, que dependem deles. **Ainda não estão no jogo.** Cada um só vale quando a medida que falta existir e passar pelas partidas simuladas.

| Novidade | Dia de hoje | Gatilho que o substitui | Já mede | Falta medir |
| --- | ---: | --- | --- | --- |
| Confiança e promessas | 23 | Um morador tem algo real a pedir | `NextRequest` | O pedido antes do dia 23 |
| Ofícios das casas | 28 | A mesma falta se repete por dias, e alguém já trabalha nisso | `TradeNeedPercent`, `MinutesOn` | A falta antes do dia 28, quando a conta começa |
| Mercado e moedas | 31 | Uma casa tem ofício, e a vila produz comida acima da meta | `Trade`, `TargetOf` | Há quantos dias sobra comida |

### Uma novidade por vez

Aprovado pelo Ronan em 2026-12-26. Sem datas, quase tudo coube entre os dias 13 e 20 nas partidas simuladas. Por isso abre uma novidade por vez, com pelo menos dois dias entre elas e a necessidade mais urgente na frente. Os números finais saem de partidas longas.

### Continuam por data

Humor (14), roda de conversa (8 desde a 0.37; antes, 14), galinheiro (18) e chiqueiro (21) têm gatilho medido só em parte. Conserto (15) e jornal (39) ainda não têm medida. Nenhum deles trava os gatilhos aprovados, e cada um volta ao Ronan quando a simulação medir. A tocha fica no dia 18, por escolha dele.

Lista completa, com as medidas: https://claude.ai/artifact/28rTjFpBjnWTwPZqCGqYQS

## Como deve funcionar

- Onde ainda há data, o dia configurado é o **primeiro dia possível**, não uma promessa de desbloqueio automático. Os gatilhos aprovados acima dispensam a data.
- Uma construção pode ser descoberta depois do dia mínimo quando seus requisitos forem satisfeitos.
- A descoberta deve ser causada por fatos da simulação, não por um contador oculto sem explicação.
- O jogador deve conseguir entender o que já foi alcançado e o que falta.
- Materiais e custos continuam sendo verificados separadamente: descobrir não constrói, não financia e não conclui uma obra.
- Uma construção não deve aparecer como disponível se faltarem condições fundamentais para utilizá-la.
- Necessidades urgentes de sobrevivência não devem ser ignoradas para acelerar conteúdo opcional.
- A progressão não deve exigir que o jogador execute uma sequência única se a comunidade já alcançou os mesmos requisitos por outro caminho válido.

## Exemplos de critérios a validar

Estes exemplos orientam o desenho e **não são requisitos já implementados nem parâmetros finais**.

### Bancos e espaços de convivência
Podem depender de comunidade estabelecida e de necessidades de convivência/lazer observáveis. Não devem surgir apenas porque o calendário virou.

### Galinheiro e chiqueiro
Além do limite temporal, devem depender de conhecimento sobre os animais, capacidade de construir e manter cercados, espaço e condições de alimentação. A existência de animais selvagens, por si só, não deve conceder domínio automático de criação.

### Tochas
Devem se relacionar a risco noturno, conhecimento de fogo e capacidade de manter combustível. A disponibilidade deve fazer sentido para a proteção do assentamento.

### Mercado
Deve considerar excedente ou demanda de troca observável, circulação de moedas e capacidade de oferecer bens. Não deve exigir que a comunidade espere um dia fixo se já desenvolveu essas condições; tampouco deve surgir sem base econômica.

### Oficina
Deve depender de prática produtiva, ferramentas/conhecimento de processamento e uma oportunidade econômica sustentável. A construção da oficina e a abertura de um negócio continuam sendo decisões/ações distintas.

## Descoberta e comunicação ao jogador

A interface deve distinguir claramente:

- **Ainda não descoberta:** explicar, em linguagem simples, o que a comunidade ainda precisa aprender ou vivenciar.
- **Descoberta:** registrar o acontecimento na crônica e disponibilizar a construção.
- **Disponível, mas sem recursos:** mostrar os materiais ou condições de obra que faltam.
- **Em construção:** mostrar progresso, materiais e trabalhadores conforme os dados reais.
- **Concluída:** mostrar sua função e estado operacional.

Não inventar conhecimento, descobertas, efeitos ou pré-requisitos que não existam no estado da simulação. A explicação deve citar fatos verificáveis.

## Ritmo e equilíbrio

A progressão deve ser avaliada em partidas completas, não só por um cenário ideal:

- partida eficiente, com foco em recursos e construção;
- partida com dificuldades de clima, escassez ou perdas;
- partida com crescimento populacional e demandas diferentes;
- partida em que o jogador prioriza relações, exploração ou outras atividades.

O sistema não deve punir um estilo válido de jogo com bloqueios arbitrários, nem permitir que uma estratégia explore requisitos triviais para antecipar toda a infraestrutura.

Os limites temporais e requisitos de cada construção devem ser calibrados após observar essas partidas. Não reduzir todos os dias de desbloqueio em bloco.

### Como medir

A comunidade não precisa estar sempre em perigo; precisa ter algo que valha a pena desenvolver, proteger ou conquistar.

**Sinais de problema**
- Dias seguidos sem uma decisão que importe nem mudança visível.
- Estoque cheio sem uso à vista e gente parada ao mesmo tempo. Estoque cheio sozinho pode ser só preparo.
- Falta que se repete e só pede a mesma coleta.
- Obra que muda um número e mais nada que o jogador perceba.

**O que anotar em cada partida:** dia e estação, estoque, produção, consumo e perdas, tempo parado, obras, avisos e as decisões: o que o jogador sabia, que opções tinha, o que escolheu e o que mudou. Boa parte já sai das contas do estoque. Repetir a partida nas mesmas condições e separar simulação de gente jogando.

**Ano mais longo.** O ano tem 12 dias. Anos de 24 ou 48 dias são só hipóteses de comparação. Mudar o calendário mexe também na idade, nos ofícios, na economia e em tudo o que tem dia marcado, então vem depois de corrigir o que as medições mostrarem e pede decisão própria. Mais tempo só é melhor se trouxer decisões e histórias, e não espera.

## Arquitetura e determinismo

- Requisitos e resultados pertencem ao domínio da simulação, não à interface.
- A mesma sequência de estado, comandos e semente deve produzir as mesmas descobertas.
- Salvar/carregar deve preservar descobertas e seus fundamentos.
- A descoberta deve gerar evento/crônica apenas uma vez.
- A apresentação 2D e 3D deve consumir o mesmo estado de disponibilidade.
- Não criar dependência de relógio real, aleatoriedade não semeada ou observação da câmera.

## Plano de implementação incremental

1. Auditar cada construção e registrar os requisitos reais já existentes, os eventos que podem fundamentá-la e os sistemas necessários.
2. Definir critérios mínimos por construção, sem inventar mecânicas que ainda não existem.
3. Introduzir no domínio um estado explícito de descoberta, mantendo compatibilidade com saves antigos.
4. Fazer `IsAvailable`, guia, construção e interface consultarem a mesma fonte de verdade.
5. Adicionar testes unitários de requisitos, descoberta tardia, antecipação válida, bloqueios, evento único e save/load determinístico.
6. Validar o ritmo em partidas curtas e longas antes de alterar os valores finais.

## Critérios de aceite

- O calendário sozinho não libera automaticamente toda construção depois de seu dia mínimo.
- Cada descoberta possui uma causa verificável no estado da comunidade.
- Requisitos e impedimentos são compreensíveis ao jogador.
- Descoberta, disponibilidade, construção e operação são estados distintos.
- Não há regressão na primeira semana nem na autonomia dos moradores.
- Saves antigos continuam carregando de forma previsível.
- A simulação permanece determinística.
- Os mesmos desbloqueios e explicações funcionam em 2D e 3D.

## Escopo desta documentação

Este documento estabelece a direção de produto e o plano. Ele **não afirma que o sistema de descoberta já foi implementado** e não altera os dias atuais de `survival.json`. A implementação deve ocorrer em mudanças pequenas, acompanhadas de testes e avaliação de equilíbrio.
