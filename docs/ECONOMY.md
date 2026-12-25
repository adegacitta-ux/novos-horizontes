# Economia e empresas

## Objetivo
Evoluir de coleta e produção de subsistência para comércio, empresas e relações entre cidades.

## Recursos e cadeias
Cada recurso define unidade, armazenamento, origem, usos, perecibilidade e requisitos de transporte. Cadeias ligam insumos, trabalhadores, instalações, tempo e produtos.

## Entidades
- Household: consumo e orçamento doméstico.
- Business: empresa, instalações, trabalhadores, estoque, receitas e custos.
- Market: oferta, procura e formação de preços.
- Government: impostos, gastos, dívida e serviços.
- TradeRoute: transporte e comércio externo.

## Empresas
Fundação, investimento, contratação, produção, venda, expansão, dívida, falência, fusão e aquisição. Sócios possuem participações explícitas. Propriedade é separada da gestão diária.

### Origem das empresas: demanda e famílias
A economia nasce das necessidades da cidade. Quando falta algo, por exemplo madeira, algumas famílias passam a se dedicar a atender essa demanda. Com o tempo, a atividade pode virar comércio e depois indústria.

### Origem orgânica e continuidade dos ofícios

Os ofícios surgem de necessidades recorrentes e oportunidades reais percebidas pelos moradores, não de uma profissão escolhida diretamente pelo jogador. A simulação considera a demanda observada, a aptidão, a experiência, as condições materiais e a viabilidade da atividade. Um morador pode decidir dedicar-se a ela quando os critérios do sistema forem atendidos; não se deve criar um ofício apenas porque uma atividade apareceu uma vez ou porque a interface precisa preencher uma categoria.

Quem assume um ofício prioriza esse trabalho antes das demais atividades, respeitando necessidades críticas, urgências e as regras de exceção existentes. A prática desenvolve a capacidade profissional. A casa pode adquirir identidade associada ao ofício, e o conhecimento pode ser transmitido aos filhos quando houver aptidão, oportunidade e idade apropriada. A continuidade familiar é uma possibilidade, não uma obrigação: filhos podem seguir outro caminho, e o ofício pode desaparecer se não houver demanda, capacidade ou sucessor.

O jogador influencia o ambiente por prioridades, infraestrutura, políticas e condições econômicas, mas não designa individualmente a profissão de cada morador. A interface deve explicar a causa observável que levou alguém a iniciar, manter, mudar ou abandonar uma atividade.

Essa regra vale para agricultura, pastoreio, pesca, coleta, construção, artesanato, comércio e atividades futuras. Por exemplo, a agricultura pode surgir quando moradores identificam condições adequadas de terreno, sementes e demanda alimentar, experimentam o cultivo e conseguem sustentá-lo. Não presumir conhecimento agrícola nem criar plantações sem terreno, insumos, trabalho e experiência compatíveis. Ver também `docs/GRASSLAND_AND_AGRICULTURE.md`.

A especialização não pode bloquear a comunidade: necessidades essenciais e urgências continuam podendo chamar outros moradores, conforme as regras do ofício. Mudanças de demanda, falta de insumos, inviabilidade prolongada ou ausência de trabalho podem levar a reavaliação, diversificação ou abandono do ofício. Toda transição deve ter causa simulada e preservar o histórico relevante da pessoa e da família.

### Ofícios (0.18)
O primeiro passo, ainda sem dinheiro. A partir do dia 28, cada hora do dia com uma meta em aberto soma falta; prioridade alta conta em dobro, e parte da falta se esquece de um dia para o outro. Com falta bastante, quem mais trabalhou naquilo e tem casa própria decide viver disso, e o par vai junto se ainda não tiver ofício. Surge no máximo um ofício a cada três dias, e uma parte dos moradores continua fazendo de tudo.

Quem tem ofício cuida dele antes do resto, e os outros deixam esse serviço para ele, menos quando falta para o dia. Com o tempo, passa de iniciante a mestre e rende até 20% a mais. O filho que leva jeito segue o ofício ao fazer 12 anos. Depois de cinco dias sem serviço, a pessoa volta a fazer de tudo. A placa na entrada da barraca (no 2D e no 3D), o painel da pessoa, as Prioridades e a Crônica mostram quem vive de quê.

Regras em `Colony.Trades.cs`, números no bloco `trades` de `data/rules/survival.json`.

### Contas do estoque (0.19)
A partir do dia 17, o botão Estoque mostra, para cada recurso, por onde entrou e para onde foi hoje, em 3 dias ou em 12, um gráfico dia a dia e em quantos dias ele acaba no ritmo dos últimos dias completos. Entram na conta as perdas: goteira, lobos, furto e carne sem lugar para guardar. Quando algo está acabando, o aviso diz também o gasto que mais pesa fora comer e beber.

No mesmo painel, o jogador escolhe uma obra para guardar material. O grupo busca a mais, e melhorias nas barracas e calçamento param de usar o que está guardado. Fogueira, tochas, consertos, ferramentas e barracas de quem não tem casa ainda podem usar, porque vêm antes de qualquer obra.

Regras em `Colony.Ledger.cs`, números no bloco `ledger` de `data/rules/survival.json`.

### Moedas e banca (0.20)
A partir do dia 31, depois do primeiro ofício, o grupo pode construir a banca de trocas. Quando ela fica pronta, as moedas que vieram no barco são divididas uma única vez: uma parte por pessoa e outra para a caixa comum. Depois disso, moedas só mudam de bolso. Quem vem morar traz algumas, e quem parte leva as suas.

- **Casa:** uma pessoa ou um casal, com os filhos menores. Gasta junto.
- **Vender:** com as metas de comida e madeira do grupo cumpridas, quem vive de um desses ofícios, ou tem pouco dinheiro, busca uma carga por conta própria e a põe à venda. Cada casa tem uma carga por vez, para todas poderem ganhar.
- **Comprar:** cada adulto compra uma refeição por dia, que melhora o humor. A casa compra madeira para consertar e melhorar a própria barraca, e com a banca aberta as melhorias saem só dessa madeira.
- **Preço:** às 18h, sobe uma moeda se alguém quis comprar e não achou, e cai uma se sobrou mais do que se vendeu, entre 1 e 6.
- **Caixa comum:** compra para o estoque quando ele não chega ao fim do dia.
- **Quem lidera:** clica na banca para vender o que carrega ou comprar uma refeição.
- **Herança:** moedas e mercadorias ficam com o par, com o filho mais velho ou com a caixa comum.

Ninguém depende de dinheiro para viver: o estoque comum continua alimentando todos. A aba Moedas do botão Estoque mostra o que cada casa tem, a caixa comum e o preço dia a dia.

Regras em `Colony.Market.cs`, números no bloco `market` de `data/rules/survival.json`.

### Primeiros negócios (0.21)
A partir do dia 36, quem já tem boa prática em um ofício de comida ou de madeira e juntou 18 moedas pode abrir um negócio por conta própria.

- **Abertura:** 8 moedas pagam o material da oficina à caixa comum, e 10 viram o caixa do negócio. O grupo ajuda na obra. Uma oficina vazia pode ser ocupada por outra casa, e então as 18 ficam no caixa.
- **Oficina:** uma carga de 5 é preparada em um cepo na frente dela e rende 7. O que o negócio faz sai primeiro da banca.
- **Gente:** de quatro em quatro dias, no máximo, um negócio novo; há um para cada cinco moradores, sem contar o de quem lidera. Ele contrata até três pessoas quando a banca vende bem. Ninguém trabalha para um rival, e quem recebe mais aceita mais fácil.
- **Pagamento:** por carga entregue, às 18h, do caixa e, se faltar, do bolso de quem é dono. O valor acompanha o preço. Uma casa que já tem bastante deixa quase todo o ganho com quem faz o serviço, para as moedas voltarem a circular.
- **Preço:** continua sendo o da banca, igual para todos. O negócio reage a ele pagando menos, dispensando gente ou parando.
- **O grupo vem antes:** se falta água, comida ou lenha para todos, o negócio para.
- **Fim:** fecha depois de dias sem trabalho, se quem é dono parte ou morre sem herdeiro, ou se a oficina é desmontada. Com herdeiro, o par ou o filho adulto mais velho assume.
- **Quem lidera:** constrói a própria oficina, escolhe entre comida e madeira e decide o pagamento por carga. Se a casa dele junta 45% ou mais das moedas, os outros se ressentem; ele pode dividir moedas da casa ou da caixa comum.

A aba Negócios do botão Estoque mostra cada um: quem manda, quem trabalha, o caixa, as vendas, o pagamento e o motivo de estar parado.

Regras em `Colony.Business.cs`, números no bloco `businesses` de `data/rules/survival.json`.

### Etapas do Marco 3 (proposta)
Uma versão pequena por vez, na ordem em que cada uma depende da anterior:
1. **Ofícios (0.18):** feito, como acima.
2. **De onde veio e para onde foi (0.19):** feito, como acima.
3. **Moedas e trocas (0.20):** feito, como acima.
4. **Primeiros negócios (0.21):** feito, como acima. As vacas pelo comércio ficaram para uma versão própria.
5. **Jornal e primeiro banco,** quando o ciclo funcionar.

### Quem cria negócios
Os cidadãos são livres para criar o comércio ou a indústria que quiserem. O fundador e membros de sua família também podem ter negócios próprios. Quando a cidade precisa de uma atividade, políticas podem incentivar sua criação, sem obrigar ninguém.

As empresas são semiautônomas e ganham independência conforme a sociedade se desenvolve:

1. **Economia inicial (Marco 3):** decidem produção, estoque, contratações e preços, dentro de limites. Grandes dívidas ainda não são permitidas.
2. **Economia desenvolvida:** também fazem investimentos limitados.
3. **Sociedade avançada:** expandem, abrem filiais, competem, fundem-se e passam por sucessão.

Uma empresa pode falir em qualquer etapa. O jogador influencia o ambiente econômico, e a interface explica as decisões importantes. Uma empresa mantém identidade, bens, dívidas e histórico quando muda de dono; o save não pode supor que o fundador será dono para sempre.

### Ideias a explorar
Exemplos de direção, não requisitos fechados: grupos econômicos familiares que integram produção, indústria e comércio; franquias; monopólios; disputas de herança e separação de sócios; o jogador como dono, investidor ou concorrente das famílias empresariais.

## Dinheiro e bancos
**Decidido:**
- O dinheiro começa no Marco 3, em moedas. Depósitos e pagamentos digitais vêm com a evolução da cidade. O saldo digital representa o mesmo dinheiro, não uma segunda moeda.
- Há bancos privados, criados por moradores, e bancos públicos, criados pelo governo.
- Os bancos decidem suas operações. O jogador influencia por leis, impostos e políticas, sem aprovar cada empréstimo.

**Proposta para o primeiro banco, no Marco 3:** receber depósitos e emprestar a empresas. Ele avalia capital, capacidade de pagamento e risco, justifica o sim ou o não, cobra juros simples e registra atrasos. Seu dinheiro é limitado, e nenhuma operação cria ou some com dinheiro por engano.

**Propostas para depois:**
- Marco 4: pagamentos digitais e crédito para equipamentos e projetos.
- Marco 5: bancos públicos, regras para os privados e dívida do governo.
- Marco 6: herança de patrimônio e dívidas.
- Marco 7: bancos de fora, câmbio, cooperativas e autoridade monetária.
- Sem marco definido: empréstimos pessoais, falência de bancos, mercado imobiliário, seguros e investimentos.

## De onde veio e para onde foi
A primeira parte está pronta (0.19): totais por recurso, dia e motivo, no estoque comum. Proposta para o resto: cada recurso mostra o que foi produzido, guardado, reservado, transportado, entregue e consumido, e quanto se perdeu. Começar com totais por recurso e lugar; acompanhar lotes só quando validade, qualidade ou dono exigirem. Quando uma produção para, o jogo mostra a cadeia de causas: a padaria parou por falta de farinha, e o moinho está sem trabalhadores.

## Impostos e serviços públicos
A cidade começa sem impostos. Em determinado momento do crescimento, a sociedade precisa recolhê-los para pagar educação, saneamento básico e saúde.

## Comércio externo
Outras cidades possuem oferta, procura, preços, capacidade produtiva e necessidades. Começar com contratos abstratos e rotas simples; depois adicionar risco logístico, tarifas, acordos e concorrência.

## Indicadores
Produção, consumo, estoques, emprego, desemprego, salários, preços, receita tributária, gastos, dívida, balança comercial e concentração econômica.

## MVP
Recursos, produção, consumo, estoque e trabalhadores. Dinheiro, orçamento simples, receitas e custos entram no Marco 3 do roadmap, fora da primeira versão jogável. Adiar mercado financeiro e cadeias internacionais complexas.
