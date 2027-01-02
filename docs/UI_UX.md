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

A tela que existe hoje, com as cinco categorias escolhidas pelo Ronan, está na seção 19.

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

O clique em árvore, pedra, água, arbusto ou bicho não abre painel: manda o fundador trabalhar ali, como o jogo já faz. Na árvore, ele segue para outras até cumprir a meta de madeira (`docs/FOUNDER_CONTINUOUS_GATHERING.md`). O que se quer saber sobre esses lugares aparece ao passar o mouse. Quando a mata está com menos de 60% em pé, ou em descanso, o clique na árvore também abre o painel dela, com o botão do pousio. A obra em andamento faz as duas coisas: recebe o fundador e abre o painel dela.

O que o clique em uma construção pronta mandava fazer é agora um botão do painel dela: consertar, trabalhar na peça, vender ou comprar na banca, abrir o negócio, preparar a carga, tratar os bichos, guardar a carga, ir até lá. Quando a ação não é possível, o botão aparece apagado e diz por quê. Nada aparece no painel sem existir na simulação.

O que não tem trabalho a oferecer, como um toco, um arbusto vazio, um túmulo, um lobo ou o barco, mostra o que se sabe dele. O clique nas pegadas dos lobos faz as duas coisas: de dia, manda o fundador segui-las, e abre o painel da trilha.

### Habitante
O painel da pessoa abre pela lista de moradores e pelo clique nela, no 2D e no 3D, sem dar ordem ao fundador e sem pausar.

- É o mesmo painel da lista, que já mostra idade, humor e causas, relações, família, aptidões e lembranças. Não se cria outro.
- O clique acerta a pessoa que se vê, mesmo andando ou perto de uma construção. Com ferramenta ativa, ele continua sendo da ferramenta.
- O painel acompanha a simulação enquanto está aberto e segue a mesma pessoa até ser fechado ou trocado.
- O que o jogo não sabe fica de fora; nada é inventado.
- A vida da pessoa aparece como passado, presente e futuro, com uma história ou um desejo em destaque por vez e o resto para quem quiser abrir. O futuro é mostrado como possibilidade.
- O desejo mostra condição, andamento e efeito. Efeito só aparece como ativo depois de aplicado. Lembrança, fato e opinião se distinguem. Conteúdo em `docs/EMERGENT_BEHAVIOR.md`, seção 10.10.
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
Priorizar população, água, comida, madeira, abrigo, ferramentas, clima, alertas e próximos passos. A temperatura fica sempre visível em °C, com a tendência, ao lado do relógio, desde a 0.24, conforme `docs/GDD.md`, seção 10. Evitar mostrar categorias de economia avançada, governo ou ciência antes de existirem.

### Assentamento
Introduzir prioridades de trabalho, humor, relações, estoques, construções e informações comunitárias conforme os sistemas entram em jogo.

### Vila e economia
Adicionar produção especializada, empresas, mercados, dinheiro, comércio e indicadores econômicos quando estiverem disponíveis.

### Cidade e civilização
Apresentar governo, serviços, orçamento, educação, saúde, pesquisa, infraestrutura e relações externas conforme a progressão.

Adaptabilidade não significa esconder funções essenciais arbitrariamente. O jogador deve conseguir descobrir o que existe, entender o que ainda não está disponível e acessar informações importantes sem caça ao menu.

## 9. Comportamento, navegação e atalhos

- Clique em uma categoria abre ou alterna seu painel.
- **Clique fora do painel lateral, em uma área livre do mapa, fecha o painel automaticamente** e já manda o fundador andar até ali, desde que não exista uma ferramenta/modal que precise receber o clique.
- Clique dentro do painel não o fecha; controles, campos de texto, listas e rolagem continuam funcionando normalmente.
- Clique em outro habitante ou construção pronta no mapa substitui o painel contextual anterior e abre o painel do novo objeto.
- Clique em árvore, pedra, água, arbusto ou bicho dá a ordem de trabalho ao fundador, com ou sem painel aberto. Obra, roda, fogueira com serviço a fazer (carga a guardar, peça a fabricar, fogo a acender) e a barraca do fundador recebem a ordem e abrem o painel.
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
- Um clique em área vazia do mapa fecha o painel lateral e, no mesmo clique, manda o fundador andar até ali. Até a 0.39 ele só fechava, e parecia que o jogo não tinha respondido. Para fechar sem dar ordem, há o botão Fechar e o Esc.
- Todo clique que dá uma ordem responde na hora, mesmo em pausa: um anel dourado se fecha no lugar, com um som curto. Se a ordem não pode ser cumprida, o anel é vermelho e um aviso diz por quê.
- A ordem nova é atendida mesmo se o fundador estava descansando: ele vai até lá e, sem fôlego, descansa lá antes de começar, com um aviso. Clicar de novo no mesmo alvo não desfaz o trabalho nem encurta o descanso.
- Um clique que erra um bicho, uma árvore, uma pedra ou uma construção por poucos pixels ainda vale para eles.
- Um clique em um habitante ou construção pronta substitui o painel contextual e abre o painel do objeto clicado; não deve também emitir uma ordem ao fundador. Os lugares de trabalho seguem a regra da seção 9: árvore, pedra, água, arbusto e bicho só recebem a ordem; obra, roda, fogueira com serviço e a barraca do fundador recebem a ordem e abrem o painel.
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

**Como é (0.34), o som como informação.** Os avisos têm quatro famílias, que se reconhecem pelo ouvido e pela tela:

| Família | Som | Na tela |
|---|---|---|
| Novidade | Dois sinos que sobem | Aviso simples |
| Conquista | Quatro sinos | Aviso simples |
| Problema a resolver | Duas batidas de madeira que descem | "!" e borda amarela |
| Perigo agora | Tambor grave | "!!" e borda vermelha |

Uivo, ataque de lobo e bichos assustados soam do lado em que acontecem e ganham uma placa com uma seta para o lugar. **Nada importante existe só no som**, e nenhum aviso depende só da cor. De vários fatos no mesmo instante, aparece o mais grave.

**Como é (0.36), o fim da partida.** Não há janela de derrota. Os painéis de jogo somem, a câmera se afasta até caber a vila, o fogo se apaga e, uns sete segundos depois, a última página da Crônica abre à direita, sem cobrir a vila. Um clique ou uma tecla adianta. A página traz, nesta ordem: começar com outra família, ler a crônica inteira, voltar a um salvamento e menu inicial. O texto não julga o jogador e não inventa nada que a partida não tenha registrado.

A ajuda contextual deve explicar controles e sistemas no momento em que aparecem. Desde a 0.49.3, as dicas dos controles fazem isso, uma por vez (`docs/TUTORIAL_AND_KNOWLEDGE.md`, seção 3.2). O quadro de próximo passo pode orientar o jogador no começo, sem substituir a liberdade de explorar menus.

## 11. Diretrizes visuais e responsividade

- Usar um sistema visual consistente de tipografia, espaçamento, ícones, estados e hierarquia.
- Reservar cor forte para alertas e estados que realmente exigem atenção.
- Não depender apenas de cor para comunicar estado.
- Permitir escala de interface/texto nas opções.
- Adaptar painéis a diferentes resoluções e proporções, sem sobrepor controles críticos.
- Preferir layouts por containers e regras responsivas em vez de posicionamentos rígidos frágeis.
- Manter tamanho de clique confortável e foco perceptível.
- Testar em resoluções de referência do projeto e em escalas de interface distintas.

**Como é (0.32), para quem enxerga pouco, não distingue cores ou joga com uma mão.** O texto tem quatro tamanhos, até 150%, e os balões de fala crescem junto. Com o texto maior, a barra de cima encurta os botões de velocidade (1x, 3x, 10x), os avisos quebram a linha para caber entre as colunas, e nada sai da tela. A linha de ajuda nunca some. As cores de bom, atenção e grave (`Signals.cs`) diferem também no claro e escuro, e o ruim leva "!" escrito. Barras no nível crítico levam "!!". As teclas se trocam em Controles. Desde a 0.64 há também "Reduzir movimento" em Opções e o uso dos painéis só com o teclado (seção 19.9).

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
- Clicar em área livre do mapa fora de um painel lateral fecha esse painel e manda o fundador andar até ali.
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

**Como é (0.30).** À esquerda, os capítulos e as páginas dos anos; à direita, os marcos do capítulo, com a consequência embaixo quando a simulação a conhece. "Mostrar o dia a dia" traz o resto, e o filtro mostra só uma pessoa ou só as acompanhadas. Nomes e lugares levam até eles; quem morreu ou partiu leva à própria história.

### 15.4 Janelas de explicação
- Título curto, blocos pequenos e uma ação principal clara. "Abrir a Crônica" não disputa atenção com ela.
- Uma explicação já entendida não volta sozinha; fica disponível para rever, conforme `docs/TUTORIAL_AND_KNOWLEDGE.md`.
- Instrução, aviso, previsão e decisão são visualmente diferentes. Quando usar cada um está em `docs/EMERGENT_BEHAVIOR.md`, seção 10.2.

**Como é (0.30).** Novidade chega em uma faixa no alto, com título, "Ler" e "×", e o tempo segue. Várias esperam em fila, com a conta de quantas faltam. "Ler" abre o texto completo, e aí sim o tempo para. Decisão, casamento, sucessão, despedida e o último animal da espécie abrem a janela na hora.

### 15.5 Pronto quando
- Todo morador parado durante o dia mostra uma causa verdadeira, conferida por teste para cada caso da tabela.
- O jogador sabe o que mudar para a pessoa voltar a trabalhar, ou entende que ela está descansando.
- Tudo funciona no 2D e no 3D.

## 16. Menos coisa aberta ao mesmo tempo
O mundo é o foco. Informação disponível não precisa ficar sempre aberta. Vale igual no 2D e no 3D.

**Como é (0.52).** Vale a seção 19: a lista e o cartão do objetivo começam recolhidos. O parágrafo abaixo conta como era antes.

**Como era (0.25.1).** A lista de moradores e a coluna do andamento têm um cabeçalho que as recolhe, e a tecla Tab recolhe ou abre as duas. Recolhida, a da direita ainda mostra o objetivo e o que é urgente. A escolha fica guardada, e no primeiro dia o andamento vem aberto. Um painel largo, com texto grande, recolhe a lista enquanto está aberto, e os avisos esperam. Durante uma decisão, todos os painéis somem, menos a barra de cima. O código está em `GameHud.Columns.cs`, e os testes em `things_test.gd`. Conferido também na menor janela, 960 por 540, em que tudo encolhe junto.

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

## 17. Aparência da interface
Aprovado pelo Ronan em 2026-12-25, ao comparar o menu com a primeira tela da partida. Menu, topo da tela, painéis, explicações e decisões têm a mesma cara, no 2D e no 3D.

### 17.1 Direção
- Madeira escura, carvão, tons naturais, dourado envelhecido e luz quente. O dourado é detalhe, não fundo.
- Painéis um pouco transparentes, com contraste que mantém a leitura e deixa ver o mundo.
- Títulos em letra com serifa; textos de uso em letra simples, legível em tamanho pequeno.
- Ícones reconhecíveis, que não dependem só da cor.
- Bordas e texturas discretas, sem enfeite demais nem cara de jogo de celular.
- Normal, mouse em cima, foco, apertado, desligado e alerta são sempre visíveis e iguais em toda parte.

O menu principal em preparo já segue essa direção. Quando entrar, as cores, a letra e as molduras dele devem ser reaproveitadas, sem um segundo estilo.

### 17.2 Ordem
Desde 2026-12-27, a ordem do redesenho é a da seção 19.4. A lista abaixo é a anterior.

Uma parte por entrega, em uma única frente visual:
1. Topo da tela: data, hora, clima, recursos, velocidade e menu.
2. Moradores: menos ruído, sem esconder necessidade, ofício e motivo de estar parado.
3. Explicações: janelas menores, texto curto, uma ação principal, sem cobrir o que está sendo explicado.
4. Painéis dos lados, com as regras da seção 16.
5. Decisões e confirmações, bem diferentes de avisos.
6. Últimos ajustes para o menu e a partida combinarem.

### 17.3 Pronto quando
- Menu e partida parecem do mesmo jogo, e o mapa continua sendo o foco.
- Ações, atalhos e regras de pausa continuam iguais.
- Nada fica cortado ou sobreposto nos tamanhos de tela e de texto suportados. O contraste é bom, e o foco do teclado aparece onde o teclado é usado.
- Animações são curtas e não atrapalham. Efeitos do menu, como água e folhas, são leves e opcionais.
- Cada entrega tem imagem de antes e depois e testa só as telas alteradas.

## 18. O mundo mostra a sua história
Aprovado pelo Ronan em 2026-12-25, ao ver imagens da 0.23. Quem olha a ilha deve perceber o que a comunidade já viveu.

- **Só o que aconteceu.** Mata cortada, obra, caminho usado, área de trabalho e material guardado aparecem porque a simulação os registrou. Hoje já aparecem as trilhas, as obras por etapas, as árvores cortadas e a placa de ofício.
- **Natureza sem padrão.** Árvores, arbustos, pedras, capim e praia em distribuição irregular e coerente com o lugar, sem blocos repetidos nem bordas retas.
- **Assentamento usado.** Parece construído e vivido por aquelas pessoas, e não um conjunto de enfeites.
- **O tempo se acumula.** A mudança vem de fatos somados, e não só de trocar uma textura.

**Ordem:** (1) interface, seção 17; (2) natureza da ilha; (3) sinais de uso no assentamento; (4) pessoas e movimentos; (5) câmera e luz. Uma melhoria pequena por vez. Correções da versão atual vêm antes de qualquer expansão grande.

**Pronto quando** o jogador nota a evolução do assentamento, tudo continua legível em qualquer zoom e a mudança não piora controles nem desempenho, no 2D e no 3D.

## 19. O mundo primeiro
Direção aprovada pelo Ronan em 2026-12-27, depois de ver um protótipo clicável: o mundo sempre à vista, painéis que abrem e fecham, cada menu com a própria cara e nenhuma função removida. Substitui a lista de categorias da seção 3.3 enquanto não houver governo, ciência e mundo para mostrar.

### 19.1 A tela principal (0.52)
- **Faixa do alto:** dia, estação e hora, com um mostrador do ano; céu e temperatura; estoque com desenho, quantidade e, quando falta pouco, os dias que restam; quatro velocidades em desenho; som e menu. Tudo tem explicação ao passar o mouse.
- **Cinco grupos embaixo:** Construir; Moradores; Trabalho (Prioridades e Ferramentas); Armazém (estoque, moedas, negócios e banco); História (Crônica, Jornal e Caderno, o antigo Conhecimento). Um clique abre na última página usada, outro clique ou Esc fecha, e abrir um fecha o outro.
- **Construir** abre sozinho na chegada e no acampamento, enquanto o jogo ensina, e fecha uma vez depois. Com uma obra na mão, a bandeja fica, para dar como desistir.
- **Cartão do objetivo:** recolhido, diz a meta, quanto falta, o próximo passo e o que é urgente. Nos três primeiros dias também diz como fazer. Aberto, mostra o motivo, a situação e os acontecimentos. Com um painel aberto, vira só o anel.
- **Moradores:** a lista começa fechada e volta como o jogador a deixou. Espera enquanto um painel está aberto.
- **Cantos:** à esquerda, o que está sob o mouse; à direita, a câmera. A antiga linha de ajuda das teclas está no botão do menu e no Caderno.

### 19.2 Quanto a tela cobre
Medido em 1280 por 720, na vila de 41 pessoas: 16% sem painel aberto (eram 40%), até 44% com um grupo aberto e 43% com a ficha de uma pessoa (eram 84%). Com o texto em 150%, a galeria cobre 63% e a ficha, 66%. Construir cobre 29%; Prioridades, 44%; Ferramentas, 37%. Em 150%, elas cobrem 56%, 71% e 61%. Armazém cobre 46% nas quatro páginas, e 74% em 150%. O livro da História é para ler e fica no meio da tela: cobre 75%, como no protótipo aprovado (74%), e a folha do jornal, 64%. Em 150%, entre 80% e 83%. O mundo segue em movimento em volta.

### 19.3 Regras para quem mexer
- Página ou botão novo entra em um dos cinco grupos (`GameHud.Dock.cs`). Não há botão solto na barra.
- O grupo aberto é deduzido da página aberta, e não guardado à parte.
- Mudou um botão de lugar? Mude junto o alvo da dica (`GameHud.Hints.cs`) e os textos que ensinam o caminho.
- Uma marca ou cor nunca é o único sinal: há sempre desenho, texto ou explicação.
- O teste é `dock_test.gd`, no 2D e no 3D, com limite de quanto da tela a interface pode cobrir.

### 19.4 Etapas
Uma versão por etapa, cada uma com o sim do Ronan:
1. Base e tela principal (0.52).
2. Moradores: retratos, galeria com filtros, ficha da pessoa e casas.
3. Construir e Trabalho (0.56).
4. Armazém (0.60).
5. História: a Crônica como livro ilustrado, o jornal e o caderno (0.61).
6. Acabamento e acessibilidade: decisões, narração, texto grande, teclado e menos movimento (0.64).

### 19.5 Moradores (0.53)
Tudo sobre as pessoas fica em uma gaveta à esquerda, da mesma largura; o cartão do objetivo continua à vista, à direita.
- **Retratos:** saem dos mesmos modelos do mundo em 3D (`tools/art/render_portraits.gd`), com rosto de criança até os 16 anos. São 14 aparências; a cor do fundo ajuda a distinguir quem se parece.
- **Galeria:** até seis pessoas, e antes do assentamento, uma linha larga para cada uma, com as necessidades e a tarefa. Depois, três cartões por linha: rosto, humor, nome, idade, ofício e o que faz. A explicação ao passar o mouse traz o texto inteiro.
- **Filtros:** Todos, Precisam de você, No trabalho, De folga, Crianças e jovens, cada um com a quantidade. "Precisam de você" diz o motivo no cartão: saúde ou necessidade baixa, pedido, promessa, ideia ou humor no limite (`Texts.NeedOf`).
- **Busca pelo nome:** acento e maiúscula não importam. Enquanto se escreve, as teclas não mexem na câmera; Esc limpa e sai.
- **Casas:** o desenho da moradia, o clima da casa e o rosto de cada um que mora ali. Um rosto abre a ficha.
- **Ficha:** toma o lugar da galeria. "‹ Todos" volta a ela. Duas páginas: **Agora** (o perigo do serviço, com a causa e o que fazer, ou o ferimento e a recuperação (0.59), o serviço ruim que pesa e como resolver (0.62), o que está aprendendo e com quem (0.57), ofício, moedas, confiança, como acordou hoje (0.55), o que pesa no humor, relações e família) e **Vida** (de onde veio, o que não esquece, aptidões, com o que aprende e o que pode ensinar, e lugares). O rosto de alguém nas relações leva à ficha dessa pessoa. As ações ficam sempre embaixo. Com pouca altura, o retrato rola junto com a página.
- O teste é `people_test.gd`, no 2D e no 3D.

### 19.6 Construir e Trabalho (0.56)
- **Cartões com desenho:** obras e ferramentas têm a foto do modelo do mundo (`tools/art/render_pictures.gd`), o nome e o custo em desenhos e números. O que falta leva "!" além da cor. O cartão apagado ainda se reconhece.
- **Construir** é uma bandeja baixa, para o lugar da obra continuar à vista. A linha de cima diz para que serve a obra apontada, o custo e o que falta; sem nenhuma apontada, o que a vila já tem. Só aparecem as obras que dá para fazer nesta fase.
- **Trabalho** é uma gaveta à direita, com as duas páginas e Fechar no alto (`Drawer.cs`). Quando não cabe, o conteúdo rola e o alto fica.
- **Prioridades:** uma faixa por meta, com estoque e meta, até três rostos de quem está nela e um trilho de quatro pontos, com o nome escrito em cada um. O serviço que ninguém quer (0.62) vem logo depois das faixas: três botões para dividir, a vigia à noite, o que cada escolha custa e quem se queixa. Ofícios, confiança e festa ficam embaixo.
- **Ferramentas:** quantas o grupo tem, com quem estão e uma barra para cada uma, das mais gastas para as mais novas. O painel da bancada usa os mesmos cartões.
- **Dicas dos controles:** com a bandeja aberta, a dica fica à esquerda, e não em cima dela, para o meio da tela continuar livre. Com a lista de moradores aberta ao mesmo tempo, ela volta ao centro.
- O teste é `work_test.gd`, no 2D e no 3D.

### 19.7 Armazém (0.60)
- **Uma gaveta à direita com quatro páginas:** Estoque, Moedas, Negócios e Banco. Cada uma aparece quando a vila chega a ela. Com mais de uma, a gaveta mantém a altura, para os botões não saírem de baixo do mouse; o que não cabe rola.
- **Prateleiras:** um recurso em cada uma, com uma pilha de até 12 peças, conforme a parte cheia do armazém. O que está acabando leva "!" além da cor. Um clique abre as contas dele; clicar no recurso da faixa do alto faz o mesmo.
- **Contas:** o ritmo em uma frase, de onde veio e para onde foi, com desenho e barra, o dia a dia e o que guardar para uma obra.
- **Moedas:** as das casas, as suas e as da caixa em números grandes; preço e movimento de cada mercadoria; e só as casas que têm moedas, com o rosto. As de bolso vazio viram uma frase, com os nomes na explicação.
- **Negócios:** a oficina, o rosto de quem manda e de quem trabalha, as contas e o motivo. No seu, o pagamento e a mercadoria ficam no próprio cartão.
- **Banco:** os quatro números do cofre, o que você pode fazer, as respostas com o rosto de quem pediu, os empréstimos e quem guardou.
- **Cartão da meta:** quando a gaveta chega ao alto, o anel passa para o lado dela em vez de sumir. Vale para qualquer painel.
- As peças repetidas estão em `StorageParts.cs`. O teste é `storage_test.gd`, no 2D e no 3D.

### 19.8 História (0.61)
- **Três páginas no meio da tela:** Crônica, Jornal e Caderno, uma por vez, com os mesmos botões no alto e um Fechar. Os botões não saem do lugar ao trocar de página. O tempo não para.
- **Crônica:** um livro aberto. À esquerda, o capítulo, uma gravura, a pergunta dele e o resumo do ano; à direita, o que aconteceu, dia a dia, com o rosto de quem estava lá. Os marcadores do lado levam aos capítulos; os números embaixo, aos anos; virar a página percorre o livro inteiro. Um capítulo longo tem uma página por ano: o Legado tinha 246 acontecimentos em uma página só.
- **Marcos e dia a dia:** a página abre só com os marcos e diz quantas linhas do dia a dia ficaram de fora. Um clique mostra todas.
- **Pessoas:** um rosto ou um nome abre a ficha; quem morreu ou partiu abre a própria história no livro. A lista embaixo filtra por pessoa ou por quem o jogador acompanha.
- **Última página (★):** as metas longas, a promessa, a história contada às crianças e o que a vila repete.
- **Jornal:** uma folha impressa, com a manchete, as notícias com rosto, os preços, o estoque e os negócios. Clicar em uma notícia leva a quem ou ao que ela conta. As folhas antigas ficam a um clique.
- **Caderno:** os assuntos por grupo à esquerda e a explicação à direita, com os desenhos do que ela ensina.
- **Gravuras:** fotos do próprio jogo passadas a tinta por `tools/art/book_pictures.py`. Elas acompanham o assunto da página; sem um fato forte, os lugares da vila se revezam.
- As peças repetidas estão em `BookParts.cs` e `BookPages.cs`. O teste é `story_test.gd`, no 2D e no 3D.

### 19.9 Acabamento e acessibilidade (0.64)
- **Janelas de decisão:** uma primeira linha curta vira título; o que alguém disse, ou gravou na tábua, tem a letra dos livros; a pergunta fica em destaque. Quem herda aparece com o rosto em cada resposta. A letra diminui só o bastante para a janela caber; se nem assim couber, o texto rola e as respostas continuam à vista (`GameHud.Dialog.cs`).
- **Noite mais fria, narração e última página:** as mesmas placas e letras. A última página é uma folha do próprio livro, e a narração usa a letra dele. Quem está sem roupa de pele leva "!" além da cor.
- **Painéis sem mouse:** Enter contorna um botão em dourado; setas e Tab passam aos outros; Enter usa; Esc fecha o que está aberto e depois apaga o contorno. Um painel que se abre recebe o contorno, e a explicação do botão aparece ao lado. Nas barras de som, os lados mudam o volume. Nas perguntas, qualquer seta ou Tab já acende a primeira resposta. Um clique do mouse apaga o contorno.
- **O que as teclas não mudam:** com o contorno apagado, as setas levam a câmera e Tab abre as colunas, como antes. O Espaço é sempre a pausa: por isso o contorno é próprio (`GameHud.Keyboard.cs`), e não o foco do Godot, em que o Espaço aperta o botão.
- **Ainda só com o mouse:** ordens no mapa, como andar, coletar e escolher o lugar de uma obra, e as ligações dentro de um texto. Os botões da câmera ficam de fora do contorno, porque têm teclas.
- **Movimento:** as gavetas entram pelo lado delas, e a bandeja, o livro e as janelas sobem, em 0,28 segundo. Só o desenho anda: o clique vale desde o começo. Trocar de página não repete a entrada.
- **Reduzir movimento**, em Opções: painéis, avisos e câmera vão direto ao lugar, sem deslizar, acender nem pulsar. O mundo continua vivo: vento, fogo, chuva e gente não mudam, nem a abertura contada.
- **Diferença do protótipo:** abrir uma gaveta não desloca a câmera. A seção 9.1 diz que painel nenhum move a câmera sozinho, e a regra ficou.
- Painel novo: acrescente-o em `Entrances`, com o lado de onde entra. Movimento novo na interface passa por `Motion.cs`.
- O teste é `access_test.gd`, no 2D e no 3D.
