# Coelho selvagem e criação de coelhos

> Documento de design para a função ecológica do coelho e uma possível evolução para criação doméstica. Distingue o comportamento já registrado no jogo de propostas futuras. Não afirma que captura, adaptação ou cunicultura já estejam implementadas.

## 1. Objetivo

O coelho deve ser um animal pequeno com papel próprio no ecossistema e uma possível porta de entrada para a criação de animais. Não deve ser apenas uma versão menor do javali.

A experiência deve ligar fauna, vegetação, alimentação, caça, captura, manejo e, em uma etapa econômica futura, produção e comércio. A comunidade deve operar essas atividades autonomamente quando os sistemas necessários existirem; o jogador orienta prioridades e acompanha consequências.

## 2. O que já existe no jogo

O histórico da versão 0.6 registra:
- coelhos e javalis circulam pela mata;
- fogem quando ameaçados;
- reproduzem-se fora do inverno;
- suas populações podem acabar;
- os moradores poupam o último casal de cada espécie;
- a caça de coelhos pode ser feita com a faca do barco ou com lança;
- a caça de coelhos é liberada a partir do dia 8.

Esses pontos descrevem o comportamento e as regras registradas na versão existente. Antes de qualquer alteração funcional, conferir a implementação atual e seus testes. Não inferir que já existem tocas, alimentação seletiva, danos a plantações, captura viva ou criação doméstica de coelhos.

## 3. Função ecológica

Como evolução de design, o coelho deve participar de uma cadeia ecológica simples e legível.

### 3.1 Alimentação e habitat

Considerar que o coelho:
- procura vegetação baixa, folhas, ervas e brotos;
- prefere áreas com alimento e cobertura para se esconder;
- evita áreas muito movimentadas ou perigosas quando houver ameaça;
- pode aproximar-se de plantações se houver alimento acessível;
- depende das condições do ambiente para sobreviver e reproduzir.

A lista descreve direções de design. Não introduzir consumo de culturas, preferência de habitat ou busca de alimento até que existam regras e testes próprios.

### 3.2 Relações com outros animais

- O coelho é presa de predadores compatíveis com a fauna do jogo.
- A presença de predadores deve influenciar sua distribuição e comportamento, sem transformar cada encontro em combate obrigatório.
- Não atribuir aos lobos uma taxa de caça ou uma animação específica sem implementação e balanceamento.
- A fauna não deve surgir apenas para servir ao jogador: animais também se movem, se alimentam e se reproduzem por condições da simulação.

### 3.3 População

A população selvagem deve responder às condições reais do ambiente:
- reprodução fora do inverno, conforme a regra já registrada;
- disponibilidade de alimento e abrigo, se esses fatores forem modelados;
- caça e captura, quando implementadas;
- riscos naturais e predadores, quando simulados.

Não inventar população mínima, número de filhotes, taxa de reprodução, alcance de território ou tempo de recuperação. A regra existente de preservar o último casal deve continuar válida para a caça comunitária. Qualquer exceção deve ser uma decisão explícita do jogador, conforme a regra geral já aprovada.

## 4. Interação com habitantes

O comportamento deve ser emergente e observável:
- um coelho pode fugir quando um habitante se aproxima;
- a fuga deve considerar ameaça e possibilidade real de rota;
- habitantes podem caçar coelhos com os meios já existentes;
- futuramente, habitantes treinados ou com tarefas adequadas poderão capturar animais vivos, se essa mecânica for aprovada e implementada;
- a comunidade não deve capturar ou abater a população até extinguir a espécie por decisão autônoma.

A crônica registra apenas avistamentos, caçadas, capturas e consequências efetivamente ocorridas. Não atribuir intenção ao animal ou ao habitante sem dados da simulação.

## 5. Evolução proposta: do selvagem à criação

A criação de coelhos é uma proposta de evolução, não uma mecânica existente confirmada.

### 5.1 Estados conceituais

1. **Selvagem:** vive livre no ambiente, procura alimento, foge e se reproduz conforme as regras ecológicas.
2. **Capturado:** foi obtido vivo por uma ação de captura válida e está sob responsabilidade da comunidade.
3. **Em adaptação:** permanece em espaço protegido, com alimento, água e cuidados, mas ainda não integra a criação estável.
4. **Domesticado:** concluiu a adaptação e pode ser transferido para a estrutura de criação.
5. **Em criação:** vive em instalação adequada, com manejo, alimentação e reprodução controlada.

Não converter automaticamente um coelho caçado em animal de criação. Caça e captura viva são ações diferentes, com resultados e registros diferentes.

### 5.2 Captura viva

Como proposta futura, a captura deve:
- usar armadilha ou método próprio, distinto da caça;
- ter chance de falhar e permitir fuga sem garantir resultado;
- retirar o animal da população selvagem somente quando a captura for concluída;
- respeitar a regra de preservação do último casal;
- registrar origem, destino e motivo;
- não gerar animais adicionais sem reprodução real.

Não definir ferramenta, chance, custo, quantidade ou desbloqueio sem estudo e teste de equilíbrio.

### 5.3 Área de adaptação

Propor uma instalação pequena de adaptação, distinta do Centro de Domesticação de javalis. Ela deve:
- receber coelhos capturados vivos;
- oferecer proteção, água, alimento e espaço;
- permitir que habitantes cuidem dos animais;
- manter estado e histórico do animal;
- indicar quando a adaptação estiver concluída ou por que não progrediu.

A adaptação deve ser mais simples que a do javali, mas não instantânea nem automática. Duração, capacidade, custos, condições e nome final ainda não estão definidos.

### 5.4 Criação

A estrutura de criação deve considerar:
- espaço e capacidade;
- alimentação consumida do estoque comunitário;
- água e cuidados;
- reprodução e limite de população;
- prevenção de fugas e proteção contra predadores;
- limpeza e condições sanitárias, quando o sistema de higiene existir;
- possibilidade de recaptura de animais que escapem, se essa regra for aprovada.

Não copiar automaticamente as regras do chiqueiro. Coelhos precisam de instalação, alimentação, capacidade e manejo próprios.

## 6. Relação com vegetação e plantações

Uma interação ambiental interessante é o coelho consumir brotos e vegetais, mas isso precisa ser proporcional e legível.

Como proposta:
- coelhos selvagens podem procurar alimento em áreas cultivadas quando houver acesso;
- danos só ocorrem se o animal realmente consumir uma cultura;
- cercas, proteção ou localização podem reduzir o acesso;
- o jogador deve receber aviso com causa, plantação afetada e alternativas;
- a comunidade pode reagir autonomamente conforme prioridades e recursos.

Não criar prejuízo invisível nem transformar qualquer presença de coelho em dano. Não implementar dano a plantações antes de haver cultivo e proteção compatíveis.

## 7. Da criação à produção e ao comércio

A criação pode futuramente alimentar uma cadeia produtiva de pequena escala:

1. captura viva responsável;
2. adaptação;
3. criação e reprodução;
4. abate de excedentes, se houver regra aprovada;
5. aproveitamento de carne, pele e outros materiais efetivamente definidos;
6. processamento e conservação;
7. consumo, estoque ou comércio.

Possíveis produtos a estudar:
- carne de coelho;
- pele, se o recurso existir no sistema;
- produtos alimentícios processados, se houver receitas e instalações próprias.

Cada produto precisa de origem, quantidade, uso, conservação e destino rastreáveis. Não presumir que todos os subprodutos do javali também se aplicam ao coelho.

A comunidade e os negócios poderão avaliar demanda, capacidade de criação, estoque e necessidades alimentares antes de produzir ou vender. O jogador orienta prioridades; não precisa comandar cada animal ou cada etapa.

## 8. Diferença entre coelho e javali

| Aspecto | Coelho | Javali |
| --- | --- | --- |
| Papel ecológico | Pequeno herbívoro e presa | Animal selvagem de maior porte |
| Comportamento já registrado | Circula, foge e reproduz fora do inverno | Circula, foge e reproduz fora do inverno |
| Caça existente | Faca do barco ou lança | Lança |
| Captura viva | Proposta futura | Direção aprovada para origem dos porcos |
| Adaptação | Proposta simples, em instalação própria | Centro de Domesticação |
| Criação | Cunicultura, ainda proposta | Chiqueiro, com regras registradas |
| Impacto ambiental futuro | Possível consumo de brotos e vegetação | Possível impacto mais amplo no habitat |
| Cadeia econômica | Pequena escala, a definir | Carne e subprodutos em cadeia futura |

Não assumir que a diferença de porte determina automaticamente valores, tempos ou produtividade. Esses números exigem balanceamento.

## 9. Autonomia da comunidade

Quando as mecânicas forem implementadas, habitantes devem:
- observar condições dos animais e da instalação;
- garantir alimento e água;
- cuidar da adaptação;
- reparar ou melhorar proteção quando houver sistema compatível;
- reagir a fugas e riscos;
- respeitar limites de população e preservação;
- encaminhar produtos para consumo, estoque ou comércio conforme prioridades.

Antes de implementar, inspecionar os sistemas atuais de animais, tarefas, estoque e autonomia. Reutilizar o que existe e evitar um segundo sistema paralelo de manejo.

## 10. Crônica e informação ao jogador

A crônica pode registrar somente fatos simulados, como:
- coelhos avistados;
- coelho caçado;
- tentativa de captura que falhou;
- captura viva concluída;
- animal transferido para adaptação ou criação;
- fuga, recaptura ou perda;
- dano real a uma plantação, se essa mecânica existir.

Avisos importantes devem explicar o que aconteceu, a causa conhecida, quem ou o que foi afetado, o que tende a acontecer e o que pode ser feito. Não inventar causas quando a simulação não as conhece.

## 11. Requisitos técnicos e critérios de aceite

Antes de implementar:
1. Inspecionar as entidades e regras atuais de coelhos, javalis, caça, reprodução e preservação de espécies.
2. Confirmar o comportamento existente no código e nos testes.
3. Definir a captura viva separadamente da caça.
4. Reutilizar estoque, tarefas e autonomia sem duplicar sistemas.
5. Manter regras no domínio C# puro, separadas da apresentação.
6. Preservar determinismo, salvamento e carregamento versionado.
7. Registrar entradas, saídas, mortes, fugas e transferências com motivo.
8. Testar os dois modos de apresentação, 2D e 3D.

Critérios:
- O coelho selvagem continua distinto do coelho criado.
- A caça não é confundida com captura viva.
- A regra de preservação da espécie é respeitada.
- Nenhum animal aparece ou desaparece sem evento e origem rastreáveis.
- Alimentação, reprodução e perdas dependem de condições simuladas.
- A criação não funciona sem espaço, alimento e cuidado.
- A crônica relata apenas fatos reais.
- A apresentação é equivalente em 2D e 3D.

## 12. Fora do escopo desta documentação

Este documento não implementa:
- captura viva;
- centro ou área de adaptação;
- criação de coelhos;
- danos a plantações;
- novos predadores ou comportamento de caça;
- novos produtos, receitas, negócios ou estruturas comerciais.

Esses itens são propostas futuras e precisam de decisões, escopo, balanceamento e testes próprios.

## 13. Referências internas

- `docs/WILD_BOAR_AND_PIG_FARMING.md`: javali, adaptação e criação de porcos.
- `docs/EMERGENT_BEHAVIOR.md`: comportamento emergente.
- `docs/AUTONOMOUS_BEHAVIOR_SYSTEM.md`: autonomia dos habitantes.
- `docs/EQUIPMENT_AND_SHARED_INVENTORY.md`: ferramentas compartilhadas.
- `docs/DECISIONS.md`: decisões registradas sobre fauna, caça e preservação.
