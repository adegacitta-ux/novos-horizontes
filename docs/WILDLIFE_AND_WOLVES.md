# Vida selvagem e dinâmica dos lobos

> Documento de design para a relação entre a comunidade e os lobos. As regras já decididas estão separadas das ideias de evolução. Este documento não afirma que toda a dinâmica descrita esteja implementada.

## 1. Objetivo

Os lobos fazem parte do ecossistema da ilha. Não são monstros criados exclusivamente para perseguir o fundador nem encontros de combate obrigatórios. São animais selvagens com necessidades e comportamento próprios; a comunidade precisa aprender a conviver com a presença deles, reduzir riscos e proteger pessoas e criações.

A ameaça deve gerar tensão e decisões de preparação, sem parecer arbitrária. O jogador precisa entender por que os lobos se aproximaram, o que está em risco e quais medidas podem reduzir o perigo.

## 2. Princípios de design

1. **Animal, não inimigo de videogame:** o lobo tem comportamento coerente com um animal selvagem.
2. **Causa antes da consequência:** aproximações e ataques devem decorrer de condições reais, e não de eventos aleatórios sem explicação.
3. **Prevenção é melhor que combate:** fogo, abrigo, cercas e organização reduzem a exposição.
4. **Risco legível:** o jogador deve receber sinais e explicações antes de perder recursos ou animais sempre que a situação permitir.
5. **Consequência recuperável:** um incidente pode ferir ou causar perdas, mas não deve encerrar a partida por surpresa.
6. **Autonomia da comunidade:** habitantes reagem de acordo com o perigo, suas condições e os sistemas de comportamento existentes.
7. **Determinismo:** a mesma simulação, semente e comandos devem produzir os mesmos resultados.
8. **Compatibilidade visual:** a dinâmica pertence ao domínio e deve ser representada de forma equivalente em 2D e 3D.

## 3. Comportamento e presença na ilha

Os lobos pertencem à vida selvagem da ilha e podem circular pelo território. A sua presença não deve ser orientada artificialmente para atacar o fundador.

Como direção de comportamento, devem ser considerados:
- deslocamento pelo ambiente e áreas de caça;
- aproximação ou afastamento conforme a presença humana, fogo e proteção;
- interesse por animais de criação vulneráveis;
- reação defensiva quando ameaçados;
- possibilidade de fugir em vez de atacar.

Esses comportamentos gerais são diretrizes de design. Não significam que todos já estejam simulados.

## 4. Primeiro encontro — noite do dia 6

A primeira ronda dos lobos deve introduzir o perigo de forma compreensível, sem exigir uma luta.

- Os lobos rondam a ilha/acampamento durante a noite.
- A fogueira acesa mantém os animais afastados.
- A fogueira também reúne os habitantes, ligando proteção e convivência.
- A cena deve deixar claro que a comunidade está exposta à natureza e que manter a fogueira acesa tem utilidade concreta.

A primeira experiência deve ensinar prevenção e leitura do ambiente, não apresentar um combate complexo.

## 5. Proteções e regras já decididas

As seguintes regras constam do registro de decisões do projeto:

### 5.1 Fogueira

- A fogueira acesa mantém os lobos longe.
- A proteção consome madeira do estoque; o custo precisa ser visível e rastreável.
- A fogueira protege a área iluminada, não toda a ilha.

### 5.2 Abrigo e lança

- Barracas e lanças também oferecem proteção.
- A mordida de um lobo pode ferir um habitante.
- Uma mordida, sozinha, não deve matar o habitante.

### 5.3 Cercados e animais de criação

- Animais de criação fora da área protegida pela fogueira ficam expostos aos lobos.
- A cerca inteira reduz o risco: segura seis em cada dez ataques, conforme a regra registrada.
- A proteção não é absoluta; o jogador precisa considerar localização e estrutura do cercado.
- O risco deve ser comunicado antes ou junto da ocorrência, com a causa identificável.

### 5.4 Tochas

- A partir do dia 22, podem existir até quatro tochas.
- Cada tocha consome uma madeira por noite.
- As tochas afastam os lobos dos cercados.

Essas regras devem ser verificadas no código e nos testes antes de qualquer alteração. A documentação não substitui a implementação real.

## 6. Resposta da comunidade

A reação dos habitantes deve respeitar a autonomia já existente e evitar comportamentos encenados sem causa.

Diretrizes:
- habitantes em perigo devem procurar proteção quando houver uma alternativa viável;
- pessoas feridas devem refletir a consequência no estado real da simulação;
- a comunidade deve priorizar proteção e recuperação quando houver risco concreto;
- tarefas interrompidas por perigo precisam poder ser retomadas ou substituídas;
- a interface deve explicar quem está em risco, qual proteção está disponível e o que falta.

Não criar um sistema paralelo de comportamento dos habitantes para lidar com lobos. Reutilizar necessidades, tarefas, reservas, relações e mecanismos de decisão existentes.

## 7. Comunicação ao jogador

Alertas e registros devem responder, sempre que aplicável:
- O que aconteceu ou foi observado?
- Qual foi a causa?
- Quem ou o que está em risco?
- Qual proteção está funcionando ou faltando?
- O que o jogador pode fazer?

Exemplos de mensagens de design:
- “Lobos foram vistos perto do acampamento. Mantenha a fogueira abastecida.”
- “O cercado está fora da área iluminada. Os animais podem ser atacados.”
- “Uma mordida feriu [habitante]. Ele precisa de tempo para se recuperar.”

Mensagens concretas só podem ser emitidas quando o estado da simulação sustentar o fato. Não anunciar ataque, ferimento ou avistamento fictício.

## 8. Evolução possível da vida selvagem

As ideias abaixo são possibilidades para etapas futuras, não compromissos de implementação:

- rastros, uivos e outros sinais ambientais que permitam antecipar a presença;
- áreas de território e rotas de circulação mais consistentes;
- comportamento de matilha e reação defensiva;
- variação de risco conforme alimento disponível e pressão humana;
- cães de guarda ou outras formas de proteção;
- especialização de habitantes em rastreamento e proteção;
- mudanças ecológicas de longo prazo conforme caça, expansão e disponibilidade de presas.

Cada novidade deve acrescentar decisões compreensíveis, e não apenas aumentar a frequência dos ataques.

## 9. Fora do escopo imediato

- combate tático complexo;
- controle direto de matilhas;
- sistema completo de ecologia e cadeia alimentar;
- reprodução e genética dos lobos;
- ataques roteirizados inevitáveis;
- eventos de perda sem aviso ou explicação.

Esses sistemas só devem ser considerados quando houver necessidade de produto e capacidade técnica para implementá-los.

## 10. Requisitos técnicos

Antes de implementar ou modificar a dinâmica:

1. Inspecionar o estado real dos sistemas de animais, fogueira, tochas, cercas, lanças, abrigo e ferimentos.
2. Reutilizar os sistemas existentes, sem duplicar regras.
3. Manter a lógica no domínio C# puro, separada da apresentação.
4. Preservar determinismo e registrar a semente quando aplicável.
5. Garantir salvamento e carregamento consistentes.
6. Registrar perdas, ferimentos e consumo de madeira com motivos rastreáveis.
7. Testar limites: fogo aceso/apagado, área iluminada/não iluminada, cerca íntegra, tocha disponível/sem combustível e proteção por abrigo/lança.
8. Medir desempenho com população e animais crescentes.
9. Garantir apresentação equivalente em 2D e 3D.

## 11. Critérios de aceite para futuras implementações

- A primeira ronda do dia 6 comunica a presença dos lobos sem forçar combate.
- A fogueira oferece proteção coerente e seu consumo de madeira é rastreável.
- O alcance da proteção é legível.
- Cercados fora da área protegida apresentam risco explicado.
- A cerca reduz, mas não elimina, o risco conforme a regra definida.
- Ferimentos têm consequência real e não causam morte por uma única mordida.
- Tochas respeitam o limite, o custo e o marco temporal definidos.
- A comunidade reage por meio dos sistemas existentes.
- O jogador consegue compreender a causa e as opções diante de cada incidente.
- A mesma simulação apresenta os mesmos resultados em 2D e 3D.


## 12. Encontros emergentes e crônica

Encontros com lobos devem poder gerar pequenas histórias emergentes. A crônica não deve registrar apenas que houve um ataque ou que alguém espantou um animal: quando os dados existirem, deve ajudar o jogador a entender o contexto e o desfecho daquele encontro.

### 12.1 Fatos que podem compor um registro

Conforme os sistemas disponíveis e os fatos efetivamente observados, um acontecimento pode registrar:
- onde o lobo foi visto ou onde ocorreu o encontro;
- o que motivou a aproximação, somente quando a simulação conhecer essa causa;
- quem percebeu, enfrentou, espantou ou sofreu consequência;
- se havia pessoas ou animais de criação em risco;
- qual proteção estava ativa (fogueira, tocha, cerca, abrigo ou lança);
- o resultado confirmado: afastamento, fuga, ferimento, perda de animal ou outro estado existente no domínio.

Nem todo registro precisa conter todos esses dados. Informação desconhecida deve ser omitida, nunca preenchida por suposição.

### 12.2 Narrativa fiel à simulação

- Cada entrada deve derivar de um evento real do domínio.
- Não afirmar que o lobo estava faminto, defendendo território ou caçando uma presa se essa causa não tiver sido simulada ou registrada.
- Distinguir observação de explicação: “um lobo foi visto perto do cercado” não prova que ele pretendia atacar.
- Não transformar uma única ação em uma sequência inventada.
- Evitar repetir mensagens idênticas; agrupar acontecimentos relacionados quando isso melhorar a leitura, sem apagar fatos importantes.
- Preservar identificador, minuto e participantes conforme o sistema de crônica existente.
- A mesma sequência de eventos deve produzir os mesmos registros e textos para a mesma partida.

### 12.3 Exemplos ilustrativos

Os exemplos abaixo são modelos de apresentação, não acontecimentos garantidos:
- “Ao anoitecer, um lobo foi visto perto do acampamento. A fogueira permaneceu acesa e ele não se aproximou.”
- “Ronan espantou um lobo com a lança. O animal recuou para a mata.”
- “Um lobo alcançou o cercado afastado da fogueira e levou um animal.”
- “Clara percebeu os lobos perto do cercado e avisou o grupo.”

Cada frase só pode ser usada se todos os fatos nela descritos estiverem confirmados pela simulação. Se o sistema só souber que o fundador espantou um lobo, o registro deve limitar-se a isso, como já acontece na crônica atual.

### 12.4 Critérios de aceite

- A crônica registra encontros e consequências reais, sem criar causas ou desfechos.
- O texto inclui contexto adicional apenas quando os dados existem.
- O jogador consegue distinguir avistamento, aproximação, ameaça, confronto e consequência.
- Registros relacionados podem formar uma pequena narrativa sem duplicar ou contradizer eventos.
- Salvamento e carregamento preservam a identidade e a ordem dos acontecimentos.
- Os testes cobrem eventos com informação completa e parcial, garantindo que dados ausentes não sejam inventados.

## 13. Referências internas

- `docs/OPENING_EXPERIENCE.md`: primeira semana e ronda dos lobos na noite do dia 6.
- `docs/DECISIONS.md`: decisões sobre animais perigosos, fogueira, barracas, lanças, cercados e tochas.
- `docs/EMERGENT_BEHAVIOR.md`: princípios de comportamento emergente.
- `docs/AUTONOMOUS_BEHAVIOR_SYSTEM.md`: evolução da autonomia dos habitantes.
- `docs/ARCHITECTURE.md`: separação entre domínio e apresentação, determinismo e salvamento.
