# Tutorial e sistema de conhecimento

## 1. Objetivo

Ensinar o jogador a entender o mundo e os sistemas de NOVOS HORIZONTES sem transformar o começo em uma sequência de aulas, caixas de texto ou menus obrigatórios.

O aprendizado acompanha a história da comunidade: o jogo apresenta uma necessidade real, explica o que importa naquele momento e convida o jogador a experimentar. A explicação deve ajudar a tomar uma decisão, não interromper a partida sem necessidade.

Este documento define a experiência desejada. Não afirma que os recursos descritos já estejam implementados.

**O que já existe e deve ser reaproveitado:** o quadro “Próximo passo”, com o andamento, a seta no mapa e o botão em destaque. O passo sai do estado da partida, em `Guide.Next`, e não de um roteiro à parte. **O que ainda não existe:** o registro, por partida, do que já foi apresentado e praticado de cada sistema.

## 2. Princípios

1. **Ensinar no contexto:** apresentar um conceito quando ele se torna relevante para a situação da comunidade.
2. **Uma coisa de cada vez:** não revelar sistemas avançados antes de estarem disponíveis ou serem necessários.
3. **Aprender fazendo:** sempre que possível, explicar brevemente e deixar o jogador executar a ação.
4. **Não obrigar a ler:** dicas podem ser dispensadas e consultadas novamente.
5. **Explicar causas e consequências:** deixar claro por que uma ação é necessária, o que exige e o que muda.
6. **Respeitar o ritmo:** não pausar a simulação para cada descoberta; usar avisos discretos e pausas apenas quando uma decisão importante exigir.
7. **Reensinar sem punir:** se o jogador demonstrar dificuldade ou voltar a um sistema depois de muito tempo, oferecer orientação novamente.
8. **Não prometer o que ainda não existe:** a interface só apresenta como disponível aquilo que a versão da partida realmente oferece.

## 3. Os quatro mecanismos de ensino

### 3.1 Quadro “Próximo passo”

É a orientação principal no começo da partida. Já existe; o trabalho é completar o que falta desta lista, sem criar um segundo quadro. Deve apresentar:

- o objetivo atual, em linguagem direta;
- por que isso importa agora;
- recursos ou condições necessários;
- progresso já realizado;
- uma ação sugerida para continuar.

O quadro pode apontar para o local, recurso ou objeto relevante no mapa. A indicação é uma ajuda, não uma ordem: o jogador continua livre para explorar e fazer outras coisas.

Quando o objetivo for concluído, o quadro reconhece o resultado e apresenta o próximo desafio de forma gradual.

### 3.2 Dicas contextuais

Aparecem quando o jogador passa o mouse sobre algo que ainda não conhece, ou quando uma situação pede uma explicação. Não dependem de clicar: o clique em árvore, água, bicho ou obra manda o fundador trabalhar ali (`docs/UI_UX.md`, seção 9).

Uma dica deve ser curta e responder, conforme o caso:

- **O que é?**
- **Para que serve?**
- **Como consigo ou produzo?**
- **Onde ou como uso?**
- **O que devo observar ou evitar?**

Não é necessário responder tudo em toda dica. Mostrar apenas o que ajuda naquela situação. A dica pode ser fechada e consultada depois no Conhecimento.

**Como é (0.49.3, com a tela da 0.52), os controles e a tela.** Dezesseis dicas, uma por vez, em um cartão acima da barra de baixo, com um respiro entre elas. Não param o tempo nem travam o jogo.

- Ana, Bento ou Clara dão o motivo em uma fala curta; o texto neutro diz a tecla ou o botão, com um desenho. Ninguém da ilha fala de mouse. Se a pessoa não está mais viva, a dica fica sem a fala.
- Uma moldura dourada marca a parte da tela de que a dica fala. Se o botão está dentro de um grupo fechado, ela marca o grupo.
- Na chegada: andar, próximo passo, zoom, mover a câmera, voltar ao fundador e, no 3D, girar. Com o acampamento: trabalhar, construir (quando a madeira dá), estoque, tempo, dia e clima, pessoas, Menu e Conhecimento. Ferramentas e Crônica esperam o botão delas aparecer.
- Fazer a ação cumpre a dica. O que o jogador já fez sozinho não vira dica.
- "Entendi" passa adiante, "Desligar as dicas" encerra todas, e o menu, em Controles, as traz de volta.
- O Conhecimento ganhou "Câmera e zoom" e "Onde fica cada informação".
- Código: `Hints.cs`, `Texts.Hints.cs`, `GameHud.Hints.cs` e `ControlGlyph.cs`. Uma dica nova é um valor de `HintKind`, com o texto, a hora de aparecer e o lugar da moldura.

### 3.3 Experiência prática

Depois da explicação, o jogo oferece uma oportunidade clara de experimentar. Por exemplo, ao aprender a construir uma barraca, o jogador observa os materiais necessários, escolhe um local, posiciona a construção e acompanha a obra.

O jogo deve distinguir entre:
- informação apresentada;
- ação iniciada;
- ação concluída.

Não marcar um conhecimento como dominado apenas porque uma janela foi aberta. Quando fizer sentido, registrar que o jogador já executou a ação.

### 3.4 Conhecimento

Criar uma área permanente chamada **Conhecimento**, acessível durante a partida, para rever o que já foi descoberto.

Categorias iniciais sugeridas:
- Recursos;
- Construções;
- Sobrevivência;
- Ferramentas e produção;
- Sociedade.

Categorias adicionais só aparecem quando seus sistemas forem introduzidos na partida. Cada entrada reúne explicação, finalidade, requisitos conhecidos e relação com outros sistemas. Conteúdo ainda indisponível não deve aparecer como se já pudesse ser usado.

**Como é.** Desde a 0.61 o nome na tela é **Caderno**, no grupo História, na forma de um livro aberto (`docs/UI_UX.md`, seção 19.8). Ele abre os assuntos por grupo à esquerda e a explicação à direita, sem parar o tempo. Um assunto aparece quando a partida o apresenta. Os números saem das regras, e as teclas são as que o jogador escolheu. As explicações das novidades usam o mesmo texto das janelas que as anunciam. Ainda não existe: registrar o que o jogador já praticou, e requisitos e relações como campos próprios.

## 4. Aprendizado por descoberta

O conhecimento deve ser registrado por partida e associado ao progresso do jogador. Para cada assunto, considerar estados como:

- **Não descoberto:** ainda não foi apresentado.
- **Apresentado:** o jogador recebeu a explicação.
- **Experimentado:** o jogador iniciou a ação relacionada.
- **Praticado:** o jogador concluiu a ação ou demonstrou uso, quando isso puder ser verificado.

Se o jogador passar o mouse sobre um recurso ou objeto desconhecido, o jogo pode apresentar uma explicação mesmo que aquilo não seja o objetivo atual, desde que não revele sistemas futuros nem sobrecarregue a tela. O jogador pode dispensar a dica.

A descoberta de um objeto não deve, por si só, obrigar o jogador a utilizá-lo imediatamente.

## 5. Progressão de ensino

A sequência abaixo é uma orientação de experiência e deve acompanhar os desafios e sistemas realmente disponíveis no jogo. O roteiro de cada dia está em `docs/OPENING_EXPERIENCE.md`, e o dia em que cada sistema entra, em `data/rules/survival.json`; se divergirem deste texto, valem eles.

### Chegada e primeiros minutos

**Contexto:** o barco chega à ilha e o grupo desembarca.

Ensinar gradualmente:
- movimentar o fundador;
- observar o terreno e os arredores;
- reconhecer objetos e recursos ao passar o mouse e clicar para trabalhar neles;
- entender o quadro “Próximo passo”;
- reconhecer os primeiros recursos e sua utilidade.

A primeira orientação deve ser simples e ligada à situação: a comunidade precisa encontrar um lugar e preparar abrigo.

### Primeiro dia — abrigo e acampamento

Ensinar:
- por que o abrigo é necessário;
- quais materiais são exigidos;
- como escolher o local;
- como posicionar e confirmar uma construção;
- como acompanhar o trabalho até a conclusão;
- para que serve a fogueira, quando os recursos permitirem construí-la;
- como fazer a primeira ferramenta, à tarde, para o começo ser rápido.

A explicação deve acompanhar a ação, em vez de despejar todas as regras de construção de uma vez.

### Dias seguintes — necessidades e sobrevivência

Apresentar conforme as necessidades reais:
- fome e sede;
- obtenção e armazenamento de alimento e água;
- cansaço e sono;
- frio, chuva, noite e proteção;
- relação entre recursos disponíveis e consumo do grupo.

O jogo explica o problema observado e mostra alternativas possíveis. Não apresentar uma lista completa de perigos antes de eles fazerem sentido.

### Primeira semana — ferramentas e organização

Quando cada sistema entrar em cena, ensinar:
- as ferramentas seguintes, a bancada e o que ela libera;
- desgaste: a ferramenta quebra com o uso e o grupo faz outra;
- pesca, caça e outras formas de obtenção de recursos;
- como dar uma tarefa a cada pessoa, conforme a aptidão dela;
- como estoque, produção e consumo se relacionam;
- como acompanhar as necessidades do grupo.

### Primeiro assentamento — autonomia e planejamento

O acampamento vira assentamento no dia 13, depois do primeiro inverno. Com a comunidade mais estável, introduzir:
- prioridades e organização coletiva, em que cada morador escolhe o próprio trabalho;
- humor, amizades e rivalidades, a partir do dia 14;
- capacidade de estoque e planejamento;
- novas construções e ocupações;
- relações entre famílias e moradores;
- efeitos de decisões e políticas, somente quando esses sistemas estiverem disponíveis.

A orientação passa de “faça esta ação” para “entenda este sistema e escolha como conduzi-lo”.

## 6. Exemplo de uma explicação contextual

**Situação:** o jogador passa o mouse sobre uma árvore ainda não conhecida.

A interface pode explicar:

- **O que é:** uma fonte de madeira.
- **Para que serve:** madeira pode ser usada em construções e outros usos que a partida já disponibilize.
- **Como conseguir:** coletando ou derrubando a árvore, conforme as ações existentes.
- **Onde usar:** consultar as construções e receitas atualmente disponíveis.

Em seguida, a dica diz a ação possível: clicar manda o fundador cortar madeira ali. Não deve listar receitas futuras como se já estivessem liberadas.

## 7. Regras de interface e ritmo

- Dicas não devem cobrir permanentemente o mapa nem esconder o objeto explicado.
- Usar textos curtos, linguagem cotidiana e ícones coerentes com a ação.
- Permitir fechar uma dica sem perder o acesso posterior à explicação.
- Evitar várias dicas simultâneas; priorizar a mais relevante.
- Não abrir automaticamente uma sequência de janelas a cada descoberta.
- Não mover a câmera ou mudar a seleção sem motivo claro.
- O quadro “Próximo passo” deve continuar acessível, mas não bloquear outras ações.
- Os painéis da partida, inclusive o Conhecimento, não pausam a simulação; só o menu do Esc pausa. Dilemas e eventos seguem suas próprias regras de pausa.
- As orientações devem funcionar tanto na apresentação 2D quanto na 3D.

## 8. Critérios de aceite

A experiência estará adequada quando:

1. Um jogador novo conseguir entender o primeiro objetivo sem consultar um manual externo.
2. O jogador aprender a executar as primeiras ações por explicação contextual e prática.
3. Recursos e objetos desconhecidos tiverem explicações úteis e consultáveis.
4. O jogador conseguir rever os conhecimentos apresentados durante a partida.
5. O tutorial não exigir leitura longa nem interromper repetidamente a simulação.
6. Sistemas futuros não forem apresentados como funcionalidades já disponíveis.
7. O jogo diferenciar assunto apresentado de ação realmente praticada.
8. O jogador puder ignorar uma orientação e continuar jogando.
9. As orientações forem compatíveis com os modos de apresentação 2D e 3D.

## 9. Relação com os documentos existentes

Este documento complementa:
- `docs/GDD.md`, especialmente a progressão e os desafios graduais;
- `docs/ROADMAP.md`, que determina a entrada gradual dos sistemas;
- `docs/OPENING_EXPERIENCE.md`, que descreve o prólogo e a primeira semana;
- `docs/UI_UX.md`, que define a organização e o comportamento da interface.

A sequência de ensino deve ser ajustada quando o roteiro de abertura, o roadmap ou os sistemas implementados mudarem. Em caso de diferença entre esta proposta e o comportamento real do jogo, não presumir implementação: registrar a diferença e atualizar o documento correspondente.
