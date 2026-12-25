# Interface e menus — NOVOS HORIZONTES

> Especificação de produto aprovada para orientar a evolução da interface. Descreve o comportamento desejado; não afirma que todos os componentes já estejam implementados.

## 1. Decisões aprovadas

| Tema | Decisão |
|---|---|
| Organização dos menus | Híbrida: barra inferior para ações frequentes e painéis laterais para informações detalhadas |
| Pausa ao abrir menus | Os painéis da partida nunca pausam a simulação. A única exceção é o menu do Esc (salvar, carregar, opções e sair), que para o tempo |
| Densidade visual | Adaptável: interface simples no início e mais completa conforme a civilização evolui |

Estas decisões definem o padrão de produto. A implementação deve respeitar os controles e sistemas já existentes, sem criar atalhos conflitantes nem duplicar componentes.

**Distinção importante:** abrir, fechar ou alternar painéis da partida, como estoque, pessoas e construção, não pausa o tempo. O menu do Esc fica fora da partida: ele para o tempo ao abrir e devolve a velocidade anterior ao fechar. Neste documento, "menus" são os painéis da partida, salvo quando o menu do Esc é citado. Isso não revoga regras independentes já existentes para eventos específicos, como dilemas que pausam a simulação enquanto aguardam uma decisão do jogador.

## 2. Princípios de experiência

1. **O mapa continua sendo o centro do jogo.** A interface deve ocupar o espaço necessário, sem esconder desnecessariamente a comunidade.
2. **Ação frequente, acesso rápido.** Construção e comandos usados constantemente ficam na barra inferior.
3. **Informação profunda, painel lateral.** Detalhes de habitantes, construções, famílias, estoques e instituições abrem em painéis contextuais.
4. **Contexto preservado.** Abrir ou fechar um painel não deve perder seleção, posição da câmera, zoom ou estado da ferramenta ativa.
5. **Progressão adaptável.** Mostrar apenas o que é relevante no estágio atual, sem antecipar sistemas ainda indisponíveis.
6. **Transparência.** Exibir custos, requisitos, efeitos, causas de bloqueios e consequências relevantes.
7. **Consistência.** Mesmos padrões de botões, ícones, filtros, listas, alertas e atalhos em todo o jogo.
8. **Acessibilidade e legibilidade.** Textos, ícones, foco de teclado e contrastes precisam continuar utilizáveis em diferentes resoluções e escalas.

## 3. Estrutura da tela

A interface deve ser organizada em quatro regiões funcionais:

### 3.1 Barra superior — estado geral

Apresenta informações importantes e frequentemente consultadas:
- população e alertas;
- recursos prioritários do estágio atual;
- dinheiro, quando existir na progressão;
- dia, estação, clima e hora;
- controles de velocidade e pausa do tempo.

A barra não deve tentar mostrar todos os recursos do jogo ao mesmo tempo. A seleção de indicadores deve considerar estágio, contexto e espaço disponível. Deve ser possível abrir o painel detalhado do indicador para consultar origem, consumo, estoque e tendência.

### 3.2 Área central — mundo

O mapa permanece visível como área principal. Os painéis devem sobrepor ou reservar espaço sem causar reposicionamento inesperado da câmera.

### 3.3 Barra inferior — navegação e ações frequentes

A barra inferior oferece acesso às categorias principais e ações usadas repetidamente. Categorias previstas:
- Construção;
- Sociedade;
- Produção;
- Economia;
- Governo;
- Ciência;
- Mundo.

As categorias aparecem progressivamente conforme os sistemas correspondentes forem introduzidos. Não exibir categorias bloqueadas como se já fossem funcionais. Se houver uma prévia de progressão, ela deve estar claramente identificada como futura e não ocupar espaço de navegação cotidiana.

A barra inferior pode recolher ou reduzir sua ocupação em contextos específicos, mas o padrão deve permanecer previsível e fácil de descobrir.

### 3.4 Painéis laterais — informação detalhada

Os painéis laterais mostram conteúdo da categoria selecionada ou do objeto selecionado no mapa. Devem:
- ter hierarquia clara de título, resumo, abas e conteúdo;
- permitir rolagem sem mover o mapa;
- fechar com um comando consistente;
- preservar a seleção e o contexto ao trocar de aba;
- permitir alternar entre painel de categoria e painel contextual sem empilhar janelas desnecessárias.

Em telas estreitas, os painéis podem ocupar quase toda a largura, mantendo indicação clara de como voltar ao mapa.

## 4. Categorias e conteúdo

As categorias são uma organização conceitual. Cada tela só deve ser implementada quando o sistema correspondente existir.

| Categoria | Conteúdo esperado |
|---|---|
| Construção | Habitações, armazenamento, produção, infraestrutura, serviços e decoração |
| Sociedade | Habitantes, famílias, relações, profissões, educação e saúde |
| Produção | Coleta, agricultura, criação, fabricação, cadeias e capacidade produtiva |
| Economia | Estoques, mercados, empresas, comércio, salários, finanças e bancos |
| Governo | Instituições, leis, impostos, políticas públicas e orçamento |
| Ciência | Conhecimento, instituições, pesquisas, tecnologias e difusão |
| Mundo | Territórios, cidades externas, rotas, diplomacia e expansão |

Não duplicar o mesmo sistema em várias telas sem uma razão de uso clara. Quando uma informação aparecer em mais de um lugar, deve ser a mesma fonte de dados e manter consistência.

## 5. Fluxo de construção

Fluxo recomendado:
1. Abrir Construção na barra inferior.
2. Escolher uma categoria de construção.
3. Selecionar um item disponível.
4. Consultar custo, requisitos, função, capacidade e limitações.
5. Ver a prévia no mapa antes de confirmar.
6. Posicionar e confirmar a construção.
7. Acompanhar materiais reservados, entregues e consumidos, bem como o andamento da obra.

Requisitos:
- Mostrar claramente por que uma posição é válida ou inválida.
- Exibir materiais faltantes e quantidades.
- Distinguir recursos disponíveis, reservados, em transporte e consumidos, conforme os sistemas de logística existentes.
- Permitir cancelar antes da confirmação e cancelar/remover uma ordem conforme as regras do jogo.
- Não esconder a câmera nem impedir inspeção do local durante o posicionamento.
- Evitar que a abertura/fechamento do painel deixe uma ferramenta de construção ativa sem indicação visual.

## 6. Painel contextual de seleção

Selecionar um habitante, uma construção pronta ou um recurso da barra superior deve abrir um painel lateral apropriado, sem trocar de tela.

O clique em árvore, pedra, água, arbusto, bicho ou obra em andamento não abre painel: manda o fundador trabalhar ali, como o jogo já faz. Na árvore, ele passará a seguir para outras até cumprir a meta de madeira (`docs/FOUNDER_CONTINUOUS_GATHERING.md`). O que se quer saber sobre esses lugares aparece ao passar o mouse.

Hoje o clique em algumas construções prontas também dá ordens ao fundador, como consertar, fabricar na bancada, usar a banca e a oficina e tratar os bichos no cercado. Quando essas construções ganharem painel, a ação passa a ser um botão em destaque nele. Nenhuma delas pode se perder na troca.

### Habitante
**Hoje**, o painel da pessoa só abre pela lista de moradores. O clique nela, no mapa, manda o fundador andar até ali. **Deve** abrir o painel de quem foi clicado, no 2D e no 3D, sem dar ordem ao fundador e sem pausar.

- É o mesmo painel da lista, que já mostra idade, humor e causas, relações, família, aptidões e lembranças. Não se cria outro.
- O clique acerta a pessoa que se vê, mesmo andando ou perto de uma construção. Com ferramenta ativa, ele continua sendo da ferramenta.
- O painel acompanha a simulação enquanto está aberto e segue a mesma pessoa até ser fechado ou trocado.
- O que o jogo não sabe fica de fora; nada é inventado.
- Testes: abrir pelo mapa e pela lista, trocar de pessoa, fechar, e clicar em botões do painel sem dar ordem no mundo.

Quando os sistemas correspondentes existirem, apresentar:
- nome, idade e condição;
- habilidades, profissão e atividade atual;
- necessidades e humor, com causas;
- família e relações;
- histórico e acontecimentos marcantes;
- ações válidas para o estágio atual.

Ações como seguir personagem devem também poder centralizar a câmera, sem perder o painel.

### Construção
Apresentar:
- nome, tipo e estado;
- capacidade e ocupação;
- produção, consumo e armazenamento, quando aplicáveis;
- trabalhadores ou responsáveis;
- materiais e manutenção;
- ações disponíveis.

### Recurso ou estoque
Apresentar:
- quantidade disponível;
- quantidade reservada;
- entradas, saídas, consumo e perdas;
- locais de produção e armazenamento;
- transporte ou gargalos, quando o sistema fornecer esses dados.

Os painéis não devem inventar valores nem sugerir causas que o domínio não confirma.

## 7. Menus e tempo de simulação

- Abrir, fechar, alternar, pesquisar ou rolar painéis da partida não altera a velocidade do tempo.
- O menu do Esc para o tempo enquanto está aberto e, ao fechar, devolve a velocidade anterior.
- O jogador continua podendo observar a simulação enquanto consulta informações.
- A pausa e as velocidades continuam sob controle explícito do jogador pelos controles próprios do jogo.
- Eventos que já tenham uma regra independente de pausa — por exemplo, um dilema pendente — continuam obedecendo a essa regra. A pausa é causada pelo evento, não pelo simples fato de o painel estar aberto.
- Não criar pausas invisíveis ou automáticas ao trocar de categoria.

## 8. Densidade adaptável e progressão

A densidade deve evoluir junto com a complexidade real da partida:

### Início — sobrevivência
Priorizar população, água, comida, madeira, abrigo, ferramentas, clima, alertas e próximos passos. Quando a simulação calcular temperatura, ela fica sempre visível em °C, com a tendência, conforme `docs/GDD.md`, seção 10. Evitar mostrar categorias de economia avançada, governo ou ciência antes de existirem.

### Assentamento
Introduzir prioridades de trabalho, humor, relações, estoques, construções e informações comunitárias conforme os sistemas entram em jogo.

### Vila e economia
Adicionar produção especializada, empresas, mercados, dinheiro, comércio e indicadores econômicos quando estiverem disponíveis.

### Cidade e civilização
Apresentar governo, serviços, orçamento, educação, saúde, pesquisa, infraestrutura e relações externas conforme a progressão.

Adaptabilidade não significa esconder funções essenciais arbitrariamente. O jogador deve conseguir descobrir o que existe, entender o que ainda não está disponível e acessar informações importantes sem caça ao menu.

## 9. Comportamento, navegação e atalhos

- Clique em uma categoria abre ou alterna seu painel.
- **Clique fora do painel lateral, em uma área livre do mapa, fecha o painel automaticamente**, desde que não exista uma ferramenta/modal que precise receber o clique.
- Clique dentro do painel não o fecha; controles, campos de texto, listas e rolagem continuam funcionando normalmente.
- Clique em outro habitante ou construção pronta no mapa substitui o painel contextual anterior e abre o painel do novo objeto.
- Clique em árvore, pedra, água, arbusto, bicho ou obra em andamento dá a ordem de trabalho ao fundador, com ou sem painel aberto. Clique na barraca do fundador continua mandando-o dormir; o painel dela precisa de outro acesso, a definir.
- Clique em outra categoria na barra inferior troca diretamente para o novo painel, sem fechar a interface por um instante nem empilhar painéis.
- Durante o posicionamento de uma construção ou outra ferramenta ativa, o clique no mapa continua pertencendo à ferramenta; não deve ser interpretado como clique fora para fechar o painel.
- Enquanto um campo de texto estiver em edição, interações com o teclado e os controles do painel não devem disparar ações do mundo.
- Fechar um painel retorna ao mapa mantendo câmera e seleção.
- Trocar de categoria não deve abrir pilhas de painéis.
- Esc deve respeitar a hierarquia de contexto: fechar primeiro o pop-up ou painel/modal ativo antes de executar uma ação global, sem conflitar com cancelar ferramentas.
- Atalhos adicionais só devem ser definidos após conferir os atalhos atuais do README e da implementação. Não substituir controles existentes sem decisão explícita.
- Campos de texto e controles de interface devem receber teclado sem disparar movimentação da câmera ou ações do mundo.
- Navegação por teclado e foco visível devem ser suportados nos controles principais.

### 9.1 Regras complementares de interação

**Clique fora e propagação de entrada**
- Um clique em área vazia do mapa fecha o painel lateral, mas não executa uma ordem de movimento, coleta ou interação no mundo no mesmo clique. O jogador precisa clicar novamente para emitir a ordem.
- Um clique em um habitante ou construção pronta substitui o painel contextual e abre o painel do objeto clicado; não deve também emitir uma ordem ao fundador. Lugares de trabalho e a barraca do fundador seguem a regra da seção 9: o clique dá a ordem e não abre painel. A roda de conversa faz as duas coisas: o clique senta o fundador e abre o painel dela.
- A entrada é roteada para uma única finalidade por interação: controle da interface, ferramenta ativa ou mundo. Não propagar o mesmo clique para duas camadas.
- Ferramentas ativas, como posicionamento de construção, têm prioridade sobre o fechamento por clique externo e recebem o clique conforme seu fluxo. A interface deve indicar claramente qual ferramenta está ativa.

**Quantidade e hierarquia de painéis**
- Manter no máximo um painel principal aberto. Trocar de categoria ou selecionar outro objeto reutiliza/substitui esse painel, sem empilhar painéis principais.
- Pop-ups, menus suspensos, dicas e diálogos de confirmação são camadas transitórias sobre o painel principal; no máximo um diálogo modal de confirmação deve estar ativo.
- Notificações não devem bloquear a interação com o mapa nem abrir automaticamente uma sequência de janelas.

**Alterações não confirmadas**
- Preferir aplicação imediata para opções reversíveis e de baixo risco, com retorno visual claro.
- Ações irreversíveis, destrutivas ou com custo relevante exigem confirmação antes de executar.
- Se um formulário tiver alterações ainda não aplicadas, tentar fechar, trocar de painel ou selecionar outro objeto deve apresentar opções claras para continuar editando, descartar ou confirmar/salvar, conforme a natureza da ação.
- Não descartar silenciosamente dados digitados. A confirmação deve identificar o que será perdido, sem mensagens genéricas.

**Tecla Esc**
- Esc atua sobre a camada de maior prioridade visível: primeiro fecha pop-up/lista suspensa ou diálogo transitório; depois cancela a ferramenta ativa; em seguida fecha o painel principal; por último, se não houver contexto de interface ou ferramenta, segue o comportamento global já definido pelo jogo.
- Uma confirmação de alteração não salva não pode ser contornada por Esc.
- A hierarquia deve respeitar e preservar os atalhos existentes; não redefinir controles globais sem auditar a implementação.

**Seleção e contexto**
- O objeto selecionado permanece visualmente destacado no mundo enquanto seu painel estiver aberto.
- Fechar o painel não apaga a seleção. A seleção só muda quando o jogador selecionar outro objeto ou executar uma ação explícita de limpar seleção.
- Abrir ou fechar painel não centraliza a câmera automaticamente. Ações explícitas como “seguir” ou “centralizar” podem fazê-lo, preservando o painel aberto.
- Ao reabrir um painel da mesma categoria durante a sessão, preservar a posição de rolagem quando isso não causar confusão; ao mudar para outro objeto, iniciar na posição superior.
- Se o objeto selecionado deixar de existir ou ficar indisponível, fechar/atualizar o painel com uma explicação curta e remover o destaque obsoleto.

**Animação e responsividade**
- Transições de abertura e fechamento devem ser curtas, suaves e não bloquear entrada; nenhuma animação pode atrasar comandos essenciais do jogador.
- Respeitar a opção de reduzir movimento, caso exista nas opções de acessibilidade.
- Em telas estreitas ou interação por toque, o painel pode ocupar quase toda a tela e deve ter botão de fechar sempre visível. Não depender exclusivamente do clique fora ou de gestos pouco descobríveis.
- Rolagem dentro do painel nunca deve ser interpretada como gesto para fechar ou mover a câmera. Arrastar o painel, se futuramente permitido, também não deve mover o mundo.
- Alvos de toque, textos e controles devem permanecer legíveis e utilizáveis sem exigir precisão excessiva.

## 10. Alertas, ajuda e explicabilidade

Alertas devem ser priorizados por urgência e permitir abrir diretamente o painel relevante. Alertas climáticos de geada, frio intenso ou neve devem ser disparados apenas quando os dados da simulação sustentarem o risco; não substituir o indicador contínuo de temperatura. Um aviso importante deve responder, quando aplicável:
1. O que aconteceu?
2. Qual é a causa?
3. Quem ou o que foi afetado?
4. O que deve acontecer se nada mudar?
5. O que o jogador pode fazer?

A ajuda contextual deve explicar controles e sistemas no momento em que aparecem. O quadro de próximo passo pode orientar o jogador no começo, sem substituir a liberdade de explorar menus.

## 11. Diretrizes visuais e responsividade

- Usar um sistema visual consistente de tipografia, espaçamento, ícones, estados e hierarquia.
- Reservar cor forte para alertas e estados que realmente exigem atenção.
- Não depender apenas de cor para comunicar estado.
- Permitir escala de interface/texto nas opções.
- Adaptar painéis a diferentes resoluções e proporções, sem sobrepor controles críticos.
- Preferir layouts por containers e regras responsivas em vez de posicionamentos rígidos frágeis.
- Manter tamanho de clique confortável e foco perceptível.
- Testar em resoluções de referência do projeto e em escalas de interface distintas.

## 12. Requisitos técnicos e limites de arquitetura

A UI pertence à camada Presentation. Ela lê o estado do domínio e envia comandos existentes; não deve duplicar regras de simulação nem armazenar uma segunda versão de recursos, habitantes ou construção.

Antes de implementar:
1. Inspecionar a interface, menus, atalhos e cenas atuais.
2. Mapear componentes existentes que possam ser reutilizados.
3. Identificar quais categorias têm dados reais disponíveis.
4. Propor a menor alteração compatível com a arquitetura atual.
5. Evitar reescrever a UI inteira para introduzir a navegação híbrida.

Usar os recursos de interface do Godot adequados a layouts adaptáveis e temas compartilhados. A escolha concreta de nós, containers e cenas deve seguir a estrutura existente do projeto.

## 13. Testes e critérios de aceite

- Abrir qualquer painel da partida não pausa nem altera a velocidade da simulação. O menu do Esc pausa e, ao fechar, devolve a velocidade anterior.
- Clicar em área livre do mapa fora de um painel lateral fecha esse painel sem executar uma ordem no mundo no mesmo clique.
- Clicar em um habitante ou construção pronta substitui o painel contextual e não emite simultaneamente uma ordem.
- Clicar em árvore, pedra, água, arbusto, bicho ou obra em andamento continua mandando o fundador trabalhar ali.
- Existe no máximo um painel principal; pop-ups e confirmações transitórias seguem hierarquia própria.
- Alterações não aplicadas nunca são descartadas silenciosamente; ações irreversíveis ou de custo relevante pedem confirmação.
- Esc respeita a ordem: pop-up/diálogo transitório, ferramenta ativa, painel principal e então comportamento global.
- O objeto selecionado permanece destacado enquanto o painel está aberto; fechar o painel preserva a seleção.
- Animações são curtas e não bloqueantes; em telas estreitas há botão de fechar visível e gestos internos não fecham o painel.
- Cliques dentro do painel não o fecham; selecionar outro objeto substitui o painel contextual; trocar de categoria alterna o painel.
- Abrir, fechar e alternar painéis preserva câmera, zoom, seleção e estado da ferramenta.
- A barra inferior e os painéis laterais funcionam nas resoluções e escalas testadas.
- Categorias futuras não aparecem como funcionalidades já disponíveis.
- Painéis mostram dados do domínio, sem cópias divergentes.
- A temperatura atual em °C permanece visível no HUD durante a partida; tendência e alertas correspondem ao estado climático real, sem valores inventados ou cálculos duplicados na UI.
- Custos, requisitos e bloqueios de construção são compreensíveis.
- Campos de texto não acionam controles do mundo.
- Esc fecha primeiro o contexto de interface apropriado sem quebrar cancelamento de ferramentas.
- A interface mantém leitura clara com diferentes quantidades de recursos e habitantes.
- A abertura de painéis da partida não interrompe tarefas ou animações dos habitantes.
- Testes automatizados ou de cena cobrem navegação, entrada, preservação de contexto e continuidade do tempo.

## 14. Fora do escopo imediato

- Implementar de uma vez todas as categorias futuras.
- Redesenhar integralmente todas as telas existentes.
- Criar novos sistemas de domínio só para preencher painéis.
- Definir atalhos que conflitem com os controles já documentados.
- Introduzir uma pausa automática por conveniência da interface.

A evolução deve ocorrer em etapas, acompanhando o roadmap e validando cada painel com os dados e sistemas realmente existentes.

## 15. Entender a comunidade
Aprovado pelo Ronan em 2026-12-25 para aproveitar desde já. A interface atual fica como está e melhora aos poucos. Na ordem de prioridade:

### 15.1 Por que alguém está parado ou travado
No jogo desde a versão 0.23, no painel do grupo, antes e depois do assentamento. A linha da pessoa diz a causa que o sistema de tarefas confirmou e, quando há solução, o que fazer:

| Causa | Exemplo de texto |
| --- | --- |
| Falta ferramenta | "Não pesca: as duas varas estão em uso" |
| Falta material | "A obra espera 6 de madeira" |
| Já há gente bastante | "Três pessoas já buscam água" |
| Prioridade em Parar | "Há árvores para cortar, mas Madeira está em Parar" |
| Fonte esgotada | "As frutas ainda não cresceram" |
| Lugar inacessível | "Não há caminho até a obra" |
| Descanso ou lazer | "Foi passear na praia" |

- O texto vem junto com o que fazer, quando houver solução.
- Se a causa não for conhecida, o jogo não inventa uma. Mostra o texto genérico, e isso é tratado como falha a corrigir.
- A interface não esconde problema da simulação nem cria tarefa só para ocupar alguém.

### 15.2 Quem precisa de atenção
A lista de moradores destaca necessidade urgente, tarefa travada e acontecimento recente, com a causa. Estados normais não viram alerta. Um clique abre o painel da pessoa.

### 15.3 Crônica que leva aos fatos
- Cada registro diz o que aconteceu, quando e com quem e, se a simulação souber, onde e por quê.
- Clicar em uma pessoa ou lugar citado leva até ele.
- Uma consequência posterior é um registro novo, ligado ao primeiro; o passado não é reescrito.
- Não repetir registro sem mudança real.

### 15.4 Janelas de explicação
- Título curto, blocos pequenos e uma ação principal clara. "Abrir a Crônica" não disputa atenção com ela.
- Uma explicação já entendida não volta sozinha; fica disponível para rever, conforme `docs/TUTORIAL_AND_KNOWLEDGE.md`.
- Instrução, aviso, previsão e decisão são visualmente diferentes. Quando usar cada um está em `docs/EMERGENT_BEHAVIOR.md`, seção 10.2.

### 15.5 Pronto quando
- Todo morador parado durante o dia mostra uma causa verdadeira, conferida por teste para cada caso da tabela.
- O jogador sabe o que mudar para a pessoa voltar a trabalhar, ou entende que ela está descansando.
- Tudo funciona no 2D e no 3D.

## 16. Menos coisa aberta ao mesmo tempo
O mundo é o foco. Informação disponível não precisa ficar sempre aberta. Vale igual no 2D e no 3D.

**Hoje.** A lista de moradores, à esquerda, e a coluna com próximo passo, situação e acontecimentos, à direita, ficam abertas o tempo todo e não recolhem. Prioridades, estoque, crônica, ferramentas e o painel da pessoa abrem um por vez, à direita, e com texto grande passam por cima da coluna. Nas janelas de decisão, o fundo só escurece um pouco, e os painéis de trás continuam legíveis.

### 16.1 Camadas
1. **Sempre à vista, e compacto:** data, hora, clima, recursos essenciais, velocidade e menu.
2. **Colunas dos lados, que recolhem:** moradores, próximo passo, situação e acontecimentos. Recolhido, o próximo passo ainda mostra a linha do objetivo, porque é ele que ensina o jogo. No começo da partida, ele vem aberto.
3. **Um painel principal por vez:** categoria ou pessoa, construção e lugar escolhidos, pelas regras da seção 9.
4. **Decisões e confirmações:** por cima de tudo, uma de cada vez. Os painéis de trás somem ou ficam ilegíveis e voltam como estavam.

### 16.2 Regras
- Abrir um painel não abre outro, a não ser que o botão diga que leva até lá.
- Recolher ou fechar não cancela ordem, promessa ou decisão e não apaga nada.
- Com uma decisão aberta, os novos avisos esperam a vez.
- Só o urgente ganha destaque que permanece. O resto fica em acontecimentos, sem janela.
- O painel não cobre o que está selecionado nem os controles principais. Em tela pequena ou com texto grande, vira gaveta ou aba, sem sobreposição.
- O jogo pode lembrar o que cada jogador deixa recolhido. Um comando recolhe tudo, e outro volta ao arranjo padrão.
- Ordem de atenção: decisão, alerta urgente, painel escolhido, informação de rotina.

### 16.3 Pronto quando
- Nenhum texto ou botão fica por cima de outro, no tamanho de texto maior e na menor tela suportada.
- Toda informação de hoje continua ao alcance com as colunas recolhidas.
- Recolher, abrir e fechar não muda a simulação nem a velocidade.
- Testes cobrem recolher, trocar de painel, decisão por cima de painel e tela pequena, no 2D e no 3D.


## 17. Identidade visual cinematográfica da interface

Aprovado pelo Ronan em 2026-12-25. A interface deve compartilhar uma identidade visual adulta, cinematográfica e coerente com o mundo natural de Novos Horizontes. A direção se aplica ao menu principal, HUD, painéis de moradores, tutorial, painéis laterais, diálogos e dilemas, tanto na apresentação 2D quanto na 3D.

### 17.1 Direção de arte

- Paleta baseada em madeira escura, carvão, tons naturais, dourado envelhecido e luz quente. Dourado é acento, não preenchimento dominante.
- Painéis com transparência e contraste suficientes para preservar a leitura e deixar o cenário visível.
- Títulos podem usar tipografia serifada de caráter editorial; textos operacionais devem priorizar legibilidade em tamanhos pequenos.
- Ícones devem ser consistentes, reconhecíveis e adequados ao universo, sem depender apenas da cor.
- Bordas, ornamentos e texturas devem ser discretos. Evitar excesso decorativo, aparência de jogo mobile genérico ou elementos que disputem atenção com o mapa.
- Estados interativos (normal, hover, foco, pressionado, desabilitado, alerta) precisam de tratamento visual consistente e acessível.

### 17.2 Hierarquia e aplicação

A reformulação deve começar pelas áreas de maior uso e impacto:
1. **HUD:** compactar e organizar data, hora, clima, recursos essenciais, velocidade, pausa e menu. Indicadores devem ter hierarquia clara e abrir detalhes quando apropriado.
2. **Painel de moradores:** reduzir ruído, facilitar comparação e identificação de necessidades, causas de inatividade, profissão e estado, sem esconder informações importantes já disponíveis.
3. **Tutorial e explicações:** janelas menores e bem hierarquizadas, título, texto em blocos curtos e ação principal evidente. Evitar cobrir desnecessariamente o personagem, o objetivo ou o ponto relevante do mapa.
4. **Painéis laterais:** objetivos, situação, acontecimentos, estoque e informações contextuais devem compartilhar os mesmos padrões de tipografia, espaçamento, ícones e estados.
5. **Dilemas e decisões:** apresentação destacada, legível e claramente distinta de avisos e instruções, mantendo a regra de uma decisão principal por vez.

A paisagem e a simulação permanecem protagonistas. A interface deve ocupar apenas o espaço necessário e não pode ocultar informação espacial importante.

### 17.3 Comportamento e acessibilidade

- Preservar integralmente as ações, comandos, atalhos, regras de pausa e fluxos existentes.
- Não alterar regras de domínio nem duplicar dados para fins de apresentação.
- Manter alvos de clique confortáveis, foco de teclado visível, contraste adequado e escala de texto configurável.
- Em resoluções estreitas, painéis devem recolher, adaptar-se ou virar gavetas sem cobrir controles críticos.
- Animações devem ser curtas, sutis e não bloquear a interação.
- Efeitos ambientais do menu (água, folhas, nuvens, luz ou partículas) são opcionais e devem ser leves; não podem prejudicar desempenho nem competir com o conteúdo.
- O mesmo estado e os mesmos componentes devem manter coerência visual e funcional no 2D e no 3D.

### 17.4 Implementação incremental

Não redesenhar todas as telas de uma vez. Auditar primeiro cenas, scripts, temas, fontes, ícones e componentes existentes; reutilizar o que funciona e introduzir tokens/estilos compartilhados quando isso reduzir duplicação.

Ordem inicial:
1. HUD;
2. painel de moradores;
3. tutorial e janelas explicativas;
4. painéis laterais;
5. dilemas e confirmações;
6. menu principal e refinamentos de consistência, alinhados à mesma identidade.

Cada etapa deve produzir capturas de antes/depois e validar os fluxos existentes. A implementação deve ocorrer em uma única frente visual coordenada, com escopo pequeno por entrega, evitando trabalho simultâneo duplicado.

### 17.5 Critérios de aceite

- O jogador reconhece uma identidade visual única no menu e durante a partida.
- O mapa continua sendo o foco e os painéis não escondem desnecessariamente a ação.
- Texto e controles permanecem legíveis em resoluções, escalas e tamanhos de texto suportados.
- Não há sobreposição, corte de conteúdo ou perda de foco/entrada.
- HUD, moradores, tutorial, painéis e dilemas mantêm hierarquia e estados visuais consistentes.
- Todos os fluxos e ações anteriores continuam funcionando.
- A aparência e o comportamento são equivalentes no 2D e no 3D.
- Testes visuais e funcionais cobrem as telas alteradas; a bateria de simulação completa só é executada se uma alteração de domínio ou risco técnico justificar.

