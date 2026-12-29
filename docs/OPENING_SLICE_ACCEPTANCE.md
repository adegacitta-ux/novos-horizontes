# Fatia consolidada da abertura — critérios de aceitação

Status: especificação de escopo; ainda não implementada.
Issue de validação: #245.
Referências absorvidas: #243 (impacto do naufrágio), #254 (primeira hora), #221 (primeira barraca/fogueira) e #236 (auditoria da jornada).
Esta especificação substitui a execução paralela desses quatro rascunhos. Não autoriza alterar outros sistemas fora do escopo.

## Objetivo

Entregar uma abertura curta que passe do naufrágio ao controle do jogador sem transformar os primeiros minutos em trailer, tutorial modal ou checklist. A abertura preserva os quatro sobreviventes canônicos e termina entregando uma necessidade concreta: preparar o lugar para passar a primeira noite.

## Escopo único

### 0–15 segundos — impacto e orientação espacial

- Mostrar o impacto do Constância e a chegada à praia com linguagem audiovisual natural e contida.
- Encerrar a sequência visual com plano aberto que permita localizar a praia, o grupo e a ilha.
- Preservar exatamente quatro sobreviventes jogáveis: Fundador, Ana, Bento e Clara.
- Mostrar o botão **Pular** desde o primeiro frame/segundo zero. O atalho de teclado existente pode continuar como alternativa, mas não substitui o botão visível.
- Evitar close artificial, montagem longa, gore ou encenação de ferimentos não simulados.
- O tempo é um limite de ritmo desejado, não licença para cortar fatos canônicos nem acelerar texto além da leitura confortável.

### 15–30 segundos — transição para a primeira decisão

- Uma frase curta e factual informa que quatro pessoas chegaram à ilha e aponta a necessidade imediata de encontrar um lugar para passar a primeira noite.
- Não repetir biografias, nomes em lista, tutorial de menus ou explicações de sistemas.
- Não apresentar escolha de item, quinto passageiro, inventário pessoal, ferimento, luto individualizado ou consequência social que não exista no estado real da partida.
- Preservar o cânone aprovado da Constância e não atribuir autoria ao contrato/promessa sem evidência.

### Minuto 1 em diante — controle e ancoragem no jogo

- Entregar controle sem modal explicativo.
- O jogador deve poder observar a ilha e escolher onde organizar o acampamento, respeitando as regras atuais de colocação.
- A primeira fogueira e a primeira barraca funcionam como âncoras orgânicas do gameplay; não devem virar duas missões roteirizadas nem aparecer como concluídas antes de ocorrerem.
- A orientação contextual, se necessária, deve reagir ao estado real: recursos disponíveis, ações possíveis e progresso de construção.
- A simulação não deve ser pausada para narrar cada etapa.

## Checklist de aceitação (absorvido de #236)

- [ ] **Elenco:** abertura, cena e estado inicial apresentam exatamente quatro sobreviventes — Fundador, Ana, Bento e Clara — sem passageiros extras ou contagem contraditória.
- [ ] **Pular:** botão visível e acionável no primeiro frame, inclusive durante fade/transição; funciona por mouse/toque e mantém o atalho de teclado.
- [ ] **Sem close artificial:** nenhum close dramático obrigatório interrompe a leitura espacial; o plano aberto deixa claros praia, grupo e ilha.
- [ ] **Ritmo:** núcleo audiovisual de impacto e transição cabe aproximadamente nos primeiros 30 segundos, sem texto ilegível ou leitura apressada.
- [ ] **Controle:** o jogador recebe controle rapidamente, sem modal, checklist longo ou sequência de escolhas obrigatórias.
- [ ] **Primeira noite:** a necessidade de abrigo é compreensível por sinais do mundo e pelo estado real, não por uma ordem roteirizada desconectada.
- [ ] **Fogueira/barraca:** ambas são apresentadas como possibilidades/necessidades reais; nenhum marco é falsamente anunciado como concluído.
- [ ] **Causalidade:** qualquer item, recurso, ferimento, estado emocional ou reação mostrado corresponde a dados/sistemas realmente existentes.
- [ ] **Continuidade:** a abertura não contradiz `first_landing`, `FIRST_HOUR.md`, `CONSTANCIA_STORY.md` nem a simulação dos dias 1–2.
- [ ] **Persistência:** pular, concluir ou carregar a abertura não duplica sobreviventes, recursos, eventos ou progresso.
- [ ] **2D/3D:** transições, composição, botões e leitura do grupo são inspecionados nos modos suportados.
- [ ] **Playtest:** jogador inédito consegue identificar os quatro sobreviventes, entender a primeira necessidade e começar a agir sem explicação do observador.

## Fora do escopo / congelado

- **#240 — pertences pessoais:** congelada até haver modelo funcional de inventário pessoal, persistência, apresentação e equilíbrio demonstrados. Não criar mantas/casacos/cobertores fictícios nem itens cosméticos que pareçam funcionais.
- **#241 — luto inicial:** congelada. A abertura mantém o fato canônico das oito perdas, mas não inventa reações, parentescos, memórias ou estados persistentes sem sistema e evidência.
- **#242 — desafios roteirizados:** descartada como camada paralela. Desafios devem emergir das necessidades e regras existentes; não adicionar checklist adaptativo genérico.
- Nenhuma mudança de inventário, regras de frio, caça, relações, memória, save/schema ou população faz parte desta fatia.

## Plano de implementação e validação

1. Auditar o head atual de `OpeningStory.cs`, `Texts.Opening.cs`, cena de chegada e fluxo de `first_landing` antes de editar.
2. Implementar a abertura como uma única mudança coordenada, sem cherry-pick ou integração individual dos drafts históricos.
3. Adicionar/ajustar testes de cena para contagem de elenco, botão Pular no primeiro frame, avanço/skip, transição e ausência de duplicação.
4. Executar testes de domínio, cena, interface 2D/3D e export no SHA exato.
5. Fazer inspeção visual de composição e legibilidade; CI não substitui inspeção humana.
6. Realizar playtest cego com pessoas inéditas. Não declarar esse critério cumprido apenas por testes automatizados.

## Critério de conclusão

A fatia só pode ser considerada pronta quando todos os itens de aceitação aplicáveis tiverem evidência no mesmo commit, os testes e export estiverem verdes, a inspeção visual estiver registrada e o playtest humano tiver sido realizado. Até lá, este documento é especificação, não implementação.
