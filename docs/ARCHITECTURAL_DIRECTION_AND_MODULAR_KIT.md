# Direção arquitetônica e kit modular — Novos Horizontes

**Versão:** 1.0  
**Estado:** proposta consolidada para revisão  
**Escopo:** direção visual e regras de composição; não altera mecânicas, dimensões de colisão, capacidade ou formato de salvamento.

Este documento reúne a direção arquitetônica e o kit modular em uma única referência. Ele complementa, sem substituir, `docs/BUILDING_LIFECYCLE_AND_REUSE.md`, que continua sendo a fonte das regras de desgaste, reforma e reaproveitamento.

## 1. Intenção arquitetônica

A vila deve parecer construída por pessoas que chegaram com pouco, aprenderam com a ilha e, geração após geração, desenvolveram técnicas próprias. Não é uma coleção de edifícios colocados por um menu: é um lugar habitado, reparado, ampliado e transformado.

A arquitetura parte de quatro ideias:

1. **Origem humilde, evolução visível.** As primeiras estruturas são pequenas, simples e imperfeitas. Melhorias aparecem como respostas a necessidades reais, não como upgrades cosméticos instantâneos.
2. **Unidade sem uniformidade.** A vila compartilha materiais, técnicas e clima, mas cada casa revela decisões, recursos, terreno e história de seus moradores.
3. **Construção ligada ao lugar.** Vento, chuva, vegetação, inclinação, proximidade da água e disponibilidade de materiais influenciam implantação e forma.
4. **Uso antes de ornamento.** Cada detalhe deve sugerir função, técnica, manutenção ou adaptação. Evitar decoração genérica que não conte nada sobre quem vive ali.

A direção visual geral do projeto permanece **natural**, com atmosfera **balanced**. A linguagem cel-shaded aprovada para personagens não deve ser transferida automaticamente para arquitetura: edifícios devem manter materiais, proporções e desgaste legíveis, sem aparência de cenário de super-heróis ou fantasia.

## 2. Gramática visual

### Silhueta e proporção
- Volumes baixos, legíveis e acolhedores; a casa deve parecer construída por mãos humanas e possível de manter.
- Telhados, beirais, portas, janelas e anexos devem ter escala coerente entre si e com os moradores.
- Evitar repetir a mesma silhueta em toda a vila. Variar largura, altura, inclinação do telhado, posição da entrada e anexos, respeitando a função.
- A leitura à distância deve distinguir moradia, armazenamento, criação animal, oficina e espaços coletivos pela forma geral, não apenas por ícones.

### Materiais
- Madeira local como estrutura e fechamento inicial; palha, folhas ou cobertura simples nas fases mais precárias.
- Tábuas, encaixes e reforços aparecem conforme a comunidade aprende a preparar e trabalhar a madeira.
- Pedra, barro, fibras e telhas entram quando o ambiente, o conhecimento e a capacidade produtiva justificarem.
- Materiais não devem ser aplicados como uma paleta arbitrária: cada um precisa ter lógica construtiva e disponibilidade no mundo.
- Variação de cor deve nascer de espécie, idade, umidade, fumaça, sol, reparos e origem do material.

### Sinais de vida
- Pequenos reparos, remendos, lenha guardada, ferramentas, recipientes, roupa secando e marcas de uso tornam a construção habitada.
- Esses sinais não devem bloquear circulação nem esconder a leitura da construção.
- Não transformar toda casa em uma vitrine de objetos: poucos elementos, escolhidos pelo uso e pela história do lugar.

## 3. Kit modular

O kit é uma gramática de peças compatíveis, não um conjunto de casas idênticas. Os módulos devem permitir variação sem produzir combinações estruturalmente absurdas.

### Módulos-base
- **Fundação e piso:** chão batido, estrado elevado e base de pedra quando justificada.
- **Estrutura:** postes, vigas, travessas e reforços.
- **Fechamento:** trama/fibras, tábuas verticais, tábuas horizontais e fechamento misto.
- **Cobertura:** armação, palha/fibra, tábuas e telhas.
- **Aberturas:** porta simples, porta reforçada, janela pequena, abertura de ventilação.
- **Acessórios funcionais:** escada, varanda curta, toldo, banco, suporte de lenha e pequeno abrigo de trabalho.
- **Anexos:** telheiro, depósito lateral, cercado e área coberta de serviço.

### Famílias de composição
1. **Abrigo inicial:** volume pequeno, construção rápida, cobertura simples e proteção limitada. Deve comunicar urgência e improviso, não miséria caricata.
2. **Cabana:** estrutura mais firme, fechamento mais completo, melhor proteção contra chuva e frio.
3. **Casa simples:** volume consolidado, maior conforto e sinais de permanência; pode ter variações de planta e cobertura.
4. **Casa ampliada:** segundo volume, andar ou anexo apenas quando houver necessidade familiar, técnica e espaço. Não é uma evolução obrigatória.
5. **Moradia com telheiro de ofício:** área coberta de trabalho vinculada à atividade do morador, sem transformar toda casa em oficina.
6. **Edifícios de serviço:** armazém, oficina, criação animal e espaços coletivos usam a mesma gramática de materiais, mas têm proporções e aberturas ditadas pelo uso.

### Regras de combinação
- Fundação, estrutura e cobertura precisam formar uma solução construtiva plausível.
- Uma peça não pode aparecer flutuando, atravessar outra ou criar uma abertura sem suporte.
- Módulos de parede e telhado devem respeitar cantos, beirais, cumeeiras e encontro com anexos.
- Variações devem ser selecionadas por regras explícitas e determinísticas a partir de terreno, fase construtiva, materiais, uso e história; não por aleatoriedade visual sem contexto.
- A mesma construção precisa manter identidade entre 2D e 3D, ainda que a representação simplifique detalhes.

## 4. Variação das casas

A diversidade vem de combinações controladas de:
- planta compacta, alongada ou em L;
- entrada frontal ou lateral;
- telhado de uma ou duas águas, com inclinações compatíveis;
- posição e quantidade de janelas;
- varanda, telheiro ou depósito lateral;
- materiais e técnicas disponíveis;
- remendos e acréscimos feitos ao longo do tempo.

A variação deve refletir condições do mundo. Uma casa não ganha andar apenas para parecer diferente. Uma família maior pode precisar de espaço; um artesão pode construir telheiro; uma casa exposta ao vento pode receber reforço; uma moradia antiga pode preservar um remendo visível.

## 5. Evolução arquitetônica ao longo da partida

- **Chegada:** abrigos improvisados e ferramentas escassas. Prioridade é proteger pessoas e materiais.
- **Assentamento:** cabanas e estruturas de serviço simples. A vila começa a revelar caminhos, áreas de trabalho e diferenças entre moradias.
- **Permanência:** casas mais duráveis, anexos e especialização quando houver demanda, conhecimento e capacidade de manutenção.
- **Comunidade madura:** variedade de técnicas e edifícios, sem apagar as construções antigas. O crescimento deve preservar a memória do lugar.

A passagem entre fases não é acionada apenas pelo calendário. Ela deve acompanhar recursos, conhecimento, mão de obra, necessidades, relações com o território e capacidade de sustentar o que foi construído.

## 6. Integração com os sistemas existentes

- Desgaste, conserto, reforma, demolição e reaproveitamento seguem `docs/BUILDING_LIFECYCLE_AND_REUSE.md`.
- A evolução atual da barraca para cabana e casa deve preservar as regras já existentes; novas formas visuais não podem conceder capacidade ou conforto sem regra correspondente.
- A direção de escala e proporção já registrada no projeto deve ser respeitada.
- O desenho deve refletir ocupação, função, condição e história sem inventar estado que a simulação não possui.
- Não criar inventário pessoal, novos materiais, custos, capacidades ou profissões apenas para justificar uma peça visual.

## 7. Restrições técnicas e de produção

- Primeiro provar o kit em uma família pequena de moradias; depois ampliar para edifícios de serviço.
- Reutilizar módulos e materiais, mas evitar um sistema procedural genérico antes de demonstrar que ele reduz trabalho e mantém qualidade.
- Não criar um Node por peça modular se a composição puder ser feita na geração do modelo/cena.
- Preservar IDs e dados de construção; esta direção não exige migração de saves.
- Colisões, navegação, portas, telhados e oclusão precisam ser validados nos modos 2D e 3D.
- A prancha `docs/art/ARCHITECTURAL_MODULAR_KIT.svg` é referência de linguagem e composição, não blueprint com medidas finais nem promessa de assets prontos para produção.

## 8. Critérios de aprovação

- A vila parece ter crescido por necessidade, conhecimento e trabalho, não por troca automática de skins.
- Duas casas próximas podem ser reconhecidas como pertencentes à mesma comunidade sem parecer cópias.
- A silhueta comunica a função à distância.
- Materiais e detalhes têm justificativa construtiva.
- As combinações não geram interseções, peças flutuantes ou entradas inutilizáveis.
- A aparência nunca promete uma capacidade que a simulação não implementa.
- O resultado é coerente no 2D, no 3D e sob diferentes condições de iluminação e clima.

## 9. Fora de escopo desta entrega

Não implementa modelos finais, shaders, novas regras de construção, materiais coletáveis, custos, capacidade, reformas adicionais, geração procedural em runtime, migrações de save ou mudanças no cânone. Qualquer uma dessas frentes exige especificação e validação próprias.
