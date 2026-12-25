# Javali selvagem e criação de porcos

> Documento de design para a relação entre javalis selvagens, captura e criação doméstica. Distingue decisões já registradas de propostas de evolução. Não afirma que todas as regras descritas estejam implementadas.

## 1. Objetivo

O javali começa como parte da vida selvagem da ilha e pode ser capturado vivo para dar origem à criação doméstica de porcos. A transição não deve apagar a diferença entre animal selvagem e animal criado pela comunidade.

A dinâmica deve ligar ecologia, alimentação, manejo e economia sem transformar os javalis em recursos infinitos nem exigir microgerenciamento constante.

## 2. Princípios

1. **Vida selvagem antes da criação:** javalis livres pertencem ao ecossistema e não são propriedade da comunidade.
2. **Captura responsável:** não capturar quando a espécie estiver ameaçada.
3. **Distinção clara:** javali selvagem e porco domesticado têm condições, riscos e necessidades diferentes.
4. **Criação é responsabilidade:** porcos dependem de alimento, abrigo e manejo.
5. **Autonomia com limites:** a comunidade cuida da criação e decide o abate excedente conforme as regras aprovadas.
6. **Preservação do casal reprodutor:** não eliminar a capacidade de continuidade da criação.
7. **Causas legíveis:** fugas, perdas e mudanças na população precisam ter motivos compreensíveis.
8. **Determinismo e coerência:** os resultados pertencem à simulação e devem ser reproduzíveis.

## 3. Javali selvagem

O javali vive livre na ilha. A sua população não deve ser tratada como estoque doméstico.

### Diretrizes de comportamento

Como evolução de design, considerar:
- circulação em áreas naturais;
- procura de alimento no ambiente;
- fuga diante de presença humana ou ameaça, quando possível;
- reação defensiva se acuado;
- deslocamento que não seja orientado artificialmente para o jogador;
- possibilidade de sinais observáveis, como presença, rastros ou áreas remexidas, somente se esses sinais forem implementados.

Esses comportamentos são propostas, não confirmação de mecânicas existentes.

### Captura

A decisão já registrada é que os porcos domésticos vêm de javalis capturados vivos e que a captura só ocorre se a espécie não estiver ameaçada.

A captura deve:
- retirar o animal da população selvagem;
- criar um registro real do evento;
- não produzir automaticamente um porco adicional sem custo ou origem;
- respeitar a condição de conservação da espécie;
- deixar claro ao jogador por que a captura foi permitida ou impedida.

Não definir uma taxa, limite ou fórmula de população sem estudo e teste de equilíbrio.

## 4. Porco domesticado

O porco domesticado vive sob responsabilidade da comunidade, em chiqueiro/cercado.

### Regras já registradas

- O chiqueiro é liberado no dia 21.
- Os animais de criação consomem alimento do estoque comum e precisam de trato diário.
- Depois de dois dias sem trato, um animal foge por dia; é possível capturá-lo novamente.
- A comunidade preserva o casal reprodutor.
- O grupo abate excedentes quando o cercado enche; com o cercado pela metade, também pode abater excedentes quando falta comida ou pele.

Essas regras devem ser conferidas no código antes de qualquer mudança. Os documentos de decisão são referência de produto, não prova de que cada detalhe esteja implementado corretamente.


## 5. Centro de domesticação

Como proposta aprovada de direção de design, a captura do javali deve ser seguida por uma etapa intermediária de adaptação, antes de o animal integrar a criação doméstica.

O **Centro de Domesticação** (nome provisório) é uma instalação de recepção e cuidado temporário:
- recebe javalis capturados vivos;
- oferece alimentação, água e abrigo;
- permite que habitantes acompanhem o processo de adaptação;
- mantém o animal em estado distinto de selvagem e domesticado;
- ao concluir a adaptação, permite transferi-lo para o chiqueiro.

Estados conceituais do animal:
1. **Selvagem:** vive livre na ilha.
2. **Em adaptação:** foi capturado e está sob cuidado, mas ainda não integra a criação.
3. **Domesticado:** está apto a integrar o chiqueiro e as rotinas de criação.

A duração, os custos, a capacidade e as condições para concluir a adaptação ainda precisam de definição e testes. Não inventar valores nem assumir que o processo já existe no código.

## 6. Da criação à cadeia de produção

A criação de porcos pode ser a origem de uma cadeia econômica futura. O chiqueiro não deve ser tratado apenas como uma fonte direta de carne: o abate pode gerar diferentes produtos, que podem ser consumidos, armazenados, processados ou comercializados.

### 6.1 Etapas possíveis

1. **Captura:** obtenção responsável de javalis vivos, respeitando a condição de conservação.
2. **Adaptação:** cuidado temporário no Centro de Domesticação.
3. **Criação:** manejo dos porcos no chiqueiro, alimentação e preservação do casal reprodutor.
4. **Abate:** decisão comunitária dentro das regras de excedente e necessidade.
5. **Aproveitamento:** separação e registro dos produtos e subprodutos efetivamente definidos no sistema.
6. **Processamento:** transformação de matérias-primas em produtos de maior conservação ou valor.
7. **Comércio:** venda pela banca, por negócios ou por estruturas comerciais futuras, conforme os marcos econômicos.

### 6.2 Produtos e aproveitamento

Como possibilidades a estudar, o abate pode gerar:
- carne fresca;
- pele/couro, se o sistema de recursos definir esse material;
- gordura e outros subprodutos, se forem incluídos no modelo de produção;
- materiais destinados a receitas de processamento, como carne conservada ou produtos curados.

A lista é uma proposta de design, não uma afirmação de que todos esses itens existem no inventário atual. Cada produto precisa ter regra clara de obtenção, quantidade, conservação, uso e destino.

### 6.3 Futuras estruturas econômicas

A progressão poderá incluir:
- área de abate e preparação, com regras próprias de higiene e capacidade;
- oficina ou instalação de processamento e conservação;
- açougue ou banca especializada para comércio de carne;
- negócios que comprem matéria-prima e vendam produtos processados;
- rotas de fornecimento entre criação, processamento, estoque e mercado.

Essas estruturas não precisam ser liberadas juntas. Devem entrar gradualmente conforme a economia e a tecnologia da comunidade evoluírem.

### 6.4 Autonomia e economia

No futuro, habitantes e negócios poderão:
- identificar demanda por carne e produtos derivados;
- avaliar disponibilidade de animais sem comprometer o casal reprodutor;
- decidir quanto abater dentro das regras aprovadas;
- encaminhar produtos para consumo, estoque ou processamento;
- definir produção e contratação conforme demanda e capacidade;
- vender excedentes quando as necessidades comunitárias estiverem atendidas.

A cadeia deve respeitar as regras econômicas existentes: produtos e moedas precisam ter origem e destino rastreáveis, e nenhum processo pode criar ou eliminar recursos sem registro.

### 6.5 Princípios de sustentabilidade

- Não abater o casal reprodutor protegido pelas regras atuais.
- Não estimular captura de javalis selvagens quando a espécie estiver ameaçada.
- Evitar produção que exceda indefinidamente a capacidade de consumo, armazenamento e comércio.
- Considerar conservação e deterioração dos alimentos quando esses sistemas existirem.
- Dar ao jogador informações sobre estoque, demanda, perdas e destino dos produtos.

## 7. Diferenças entre javali e porco

| Aspecto | Javali selvagem | Porco domesticado |
| --- | --- | --- |
| Estado | Vive livre na natureza | Pertence à criação comunitária |
| Alimentação | Obtém alimento no ambiente | Consome alimento do estoque |
| Relação com pessoas | Evita ou reage à presença humana, conforme comportamento implementado | É manejado pela comunidade |
| Captura | Pode ser capturado vivo se a espécie não estiver ameaçada | Pode fugir e ser recapturado conforme as regras de criação |
| Proteção | Está exposto aos riscos do ambiente | Depende de chiqueiro, cerca e localização |
| Finalidade | Parte do ecossistema e possível origem da criação | Produção sustentável de recursos para a comunidade |

A tabela define a intenção de design. Não deve ser usada para inferir comportamentos que ainda não existem no código.

## 8. Preservação da população selvagem

A preservação é uma direção aprovada: não capturar javalis se a espécie estiver ameaçada.

Como evolução futura, a simulação poderá acompanhar a população selvagem e os efeitos acumulados de captura, caça, disponibilidade de alimento e mudanças no habitat.

Diretrizes para esse futuro sistema:
- capturas sucessivas devem poder reduzir a população selvagem;
- o jogo deve sinalizar risco de conservação antes de permitir uma decisão com consequências graves;
- quando a população estiver ameaçada, a captura deve ser bloqueada;
- recuperação populacional deve depender de condições ecológicas simuladas, não de reposição arbitrária;
- a comunidade pode precisar esperar, buscar outra fonte de alimento ou cuidar melhor da criação existente.

Não assumir reprodução, tamanho mínimo de população, tempo de recuperação ou números de captura até que sejam definidos e testados.

## 9. Relação com lobos e outros perigos

- Porcos domésticos em cercados fora da área iluminada pela fogueira ficam expostos aos lobos.
- Uma cerca inteira reduz o risco conforme a regra já registrada para cercados.
- A localização do chiqueiro deve ser uma decisão relevante.
- Cercas desgastadas podem deixar animais fugirem, conforme o sistema de desgaste existente.
- Não atribuir aos javalis selvagens os mesmos riscos e regras dos porcos domésticos sem uma mecânica específica.

A dinâmica dos lobos deve seguir o documento de vida selvagem correspondente, quando integrado ao ramo principal.

## 10. Autonomia da comunidade

A comunidade deve cuidar da criação usando os sistemas existentes:
- verificar a necessidade de trato;
- consumir recursos do estoque de forma rastreável;
- reagir a fugas e riscos;
- preservar o casal reprodutor;
- decidir o abate apenas dentro das regras aprovadas.

Não criar um segundo sistema de manejo animal. Antes de implementar, inspecionar as tarefas de criação já existentes e ampliar o que houver, em vez de duplicar lógica.

## 11. Crônica e histórias emergentes

A crônica pode registrar, quando esses fatos existirem:
- javali avistado ou capturado;
- captura impedida por condição de conservação;
- animal levado para o chiqueiro;
- falta de trato e fuga;
- recaptura;
- abate de excedentes;
- perda de animal por ataque ou fuga.

Cada registro deve conter apenas fatos conhecidos pela simulação. Não inventar motivo, intenção ou consequência. Se o sistema não souber por que o javali estava em uma área, a crônica deve registrar apenas o avistamento.

Exemplos ilustrativos, não eventos garantidos:
- “Um javali foi capturado vivo e levado para o chiqueiro.”
- “A captura foi impedida: a população de javalis está ameaçada.”
- “Um porco fugiu depois de ficar sem trato.”
- “A comunidade recapturou um porco que havia fugido.”

## 12. Evoluções possíveis

Propostas futuras, sujeitas a escopo, balanceamento e aprovação:
- população selvagem dinâmica e monitoramento de conservação;
- sinais de presença e rastros;
- comportamento de fuga e defesa mais elaborado;
- reprodução de animais selvagens, se necessária à ecologia;
- melhoria gradual de cercados e chiqueiros;
- especialização de moradores em manejo;
- qualidade e variedade de produtos derivados da criação.

Não incluir essas evoluções automaticamente no escopo atual.

## 13. Requisitos técnicos e critérios de aceite

Antes de implementar:
1. Inspecionar os sistemas reais de animais, captura, criação, cercados, estoque e crônica.
2. Reutilizar tarefas e entidades existentes.
3. Manter regras no domínio C# puro, separadas da apresentação.
4. Preservar determinismo, salvamento e carregamento.
5. Registrar toda entrada e saída de animais com motivo.
6. Testar captura permitida e bloqueada, trato, fuga, recaptura, casal reprodutor e abate de excedentes.
7. Testar a interação entre cercados, desgaste, fogueira e ataques de lobos.
8. Garantir apresentação equivalente em 2D e 3D.

Critérios:
- A captura de javalis é viva e respeita a condição de espécie não ameaçada.
- A captura altera a população selvagem apenas quando essa população estiver simulada.
- Porcos domésticos dependem de trato e podem fugir segundo as regras existentes.
- A comunidade não abate o casal reprodutor.
- O jogador entende a diferença entre animal selvagem e animal doméstico.
- A crônica não inventa causas ou resultados.
- Os sistemas existentes são reutilizados, sem duplicação.

## 14. Referências internas

- `docs/DECISIONS.md`: decisões sobre galinhas, javalis, porcos, trato, fuga, abate e cercados.
- `docs/EMERGENT_BEHAVIOR.md`: princípios de comportamento emergente.
- `docs/AUTONOMOUS_BEHAVIOR_SYSTEM.md`: autonomia e execução de tarefas.
- `docs/ARCHITECTURE.md`: domínio, determinismo e salvamento.
