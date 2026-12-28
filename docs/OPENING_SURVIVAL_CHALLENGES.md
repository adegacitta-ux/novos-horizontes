# Desafios da abertura — da perda à permanência

Status: direção de design proposta; não implementada. Complementa `docs/FIRST_HOUR.md` e `docs/OPENING_EXPERIENCE.md`. O roteiro de cinco capítulos de FIRST_HOUR continua sendo a referência temporal e narrativa.

## 1. Objetivo

A abertura deve fazer o jogador viver a transformação de um grupo de náufragos em uma comunidade. O jogador não recebe uma lista de tarefas desconectadas: percebe problemas, entende suas causas, escolhe como responder e vê as consequências no mundo e nas pessoas.

A primeira pergunta não é "como construir uma cidade?", mas "como vamos cuidar de quem conseguiu chegar à praia?".

## 2. Regras dos desafios

1. **Nascem do estado real da partida.** Não anunciar falta de comida quando o estoque está cheio, nem pedir lenha sem considerar o consumo e as reservas.
2. **Têm sinais antes da cobrança.** Pegadas, animais, céu, barracas vazias, moradores cansados, estoque e comentários devem antecipar o problema quando isso for possível.
3. **Oferecem uma decisão, não uma ordem.** O jogador pode resolver de maneiras diferentes, se os sistemas permitirem.
4. **Mostram a consequência.** A orientação some ou muda quando o problema deixa de existir; o resultado aparece nas pessoas, no ambiente e na Crônica.
5. **Não competem todos ao mesmo tempo.** Um desafio principal e, no máximo, um aviso secundário. Necessidades urgentes têm precedência.
6. **Não inventam mecânicas.** Ferimentos, tratamento, preparo de refeições e outros sistemas só podem ser apresentados como desafios jogáveis depois de implementados.
7. **Não prendem o jogador.** Sem cutscene longa, pausa obrigatória ou fracasso inevitável. A simulação continua e o jogador mantém o controle.
8. **Não confundem desafio com checklist.** A interface explica o que merece atenção; não exige que cada sistema seja clicado só para concluir o dia.

## 3. Arco de desafios

| Momento | O que o jogador percebe | Desafio principal | Decisão que dá significado |
|---|---|---|---|
| Naufrágio e praia | O barco se partiu; pessoas não chegaram | Reconhecer a perda e reunir os sobreviventes | Ficar um instante com o grupo ou começar imediatamente a organizar o acampamento |
| Dia 1 — Chegada | O dia está acabando; todos carregam pertences e suprimentos | Escolher um lugar viável, erguer abrigo e acender o fogo | Onde ficar, o que recuperar do casco e quem abrigar primeiro se o tempo não permitir tudo |
| Primeira noite | Nem todos têm teto; o fogo consome lenha | Reduzir exposição e manter o fogo | Priorizar abrigo, combustível e o uso dos recursos disponíveis |
| Dia 2 — Sobrevivência | Água e comida trazidas do barco diminuem | Garantir água e alimento acessíveis | Consumir agora ou poupar; coletar, pescar ou caçar conforme as condições |
| Dias 2–3 — Organização | Pessoas têm aptidões e necessidades diferentes | Distribuir trabalho sem microgerenciar cada movimento | Quem cuida de água, comida, madeira e construção |
| Dias 3–5 — Permanência | Estoques, cansaço e clima mostram o que está faltando | Equilibrar reservas, descanso e infraestrutura | Construir agora ou guardar madeira para a fogueira; produzir excedente ou explorar |
| Primeira ameaça animal | Há sinais de fauna perigosa e comportamento de alerta | Reconhecer distância, risco e reação do animal | Evitar, contornar, observar ou se aproximar com cautela, conforme o sistema disponível |
| Primeira chuva ou noite fria | O clima muda e o abrigo revela suas limitações | Proteger quem está exposto e manter o fogo | Completar abrigos, buscar cobertura e reservar combustível |
| Noite dos lobos | Sons e sinais anunciam predadores | Manter a segurança do acampamento | Manter a fogueira abastecida e evitar exposição desnecessária |
| Dias 6–8 — Ilha desconhecida | Reservas podem estar garantidas, mas há território oculto | Explorar quando a sobrevivência estiver estável | Continuar acumulando recursos ou conhecer a ilha |
| Dias 9–11 — Permanência | O acampamento começa a parecer provisório ou permanente | Escolher o que precisa durar até o inverno | Preservar mata, planejar lenha e preparar a expansão |
| Dias 12–17 — Comunidade | Conversas, humor, vínculos e novos náufragos alteram a vida coletiva | Acolher, confiar, organizar e lidar com diferenças | Quem recebe ajuda, como repartir recursos e que prioridades coletivas adotar |
| Dias 18–20 — Legado | O que foi feito já mudou o lugar | Escolher o que a comunidade quer preservar | Deixar uma promessa que tenha relação com o que realmente aconteceu |

Os dias são referências, não gatilhos rígidos. O desafio deve surgir quando a condição do mundo o justifica.

## 4. O luto como parte da abertura

O luto pelos oito ausentes do Constância é um acontecimento humano, não uma missão de produtividade.

- Na praia, mostrar desorientação e procura por quem não chegou.
- Quando houver uma pausa segura, permitir reações individuais: choro, silêncio, olhar para o mar, cuidado com outra pessoa ou tentativa de recuperar pertences.
- Não fazer todos chorarem nem atribuir parentescos ou nomes não estabelecidos.
- O fundador pode demonstrar sentimentos contraditórios por ter sobrevivido; não impor culpa como fato.
- A Crônica deve preservar a perda sem criar oito habitantes fictícios.
- O luto não interrompe a sobrevivência nem vira penalidade de produtividade.

A proposta detalhada está em `docs/MOURNING_THE_CONSTANCIA_DEAD.md`.

## 5. Desafios pessoais e sociais

O jogador deve reconhecer que cada morador vive a mesma crise de maneira diferente. As histórias existentes orientam a apresentação, sem determinar toda reação:

- **Ana:** a memória do pomar torna os primeiros tocos significativos. Ela pode expressar preocupação com o que se perde quando a mata vira recurso.
- **Bento:** a perda do irmão para o frio explica por que confere as barracas e se preocupa com quem dorme ao relento.
- **Clara:** a perda das ferramentas que fabricou dá significado a recuperar e guardar ferramentas do grupo.
- **Fundador:** lidera sob pressão e pode sentir o peso de decidir quem recebe abrigo, tempo e recursos.

Essas reações não devem ser repetidas como animações diárias nem transformar personagens em estereótipos. Novas falas e gestos precisam corresponder ao estado real e às histórias já aprovadas.

## 6. Perigos naturais: tensão legível, não combate arbitrário

- **Javali:** sinais prévios devem permitir perceber presença e comportamento defensivo. O animal deve evitar pessoas quando possível, alertar quando ameaçado, investir em situações justificadas e procurar se afastar quando houver espaço. Não perseguir indefinidamente nem atacar repetidamente alguém indefeso sem lógica.
- **Lobos:** a presença noturna deve ser anunciada por sinais e som. A fogueira deve ter função legível de proteção, sem transformar cada noite em combate.
- **Chuva e frio:** mostrar o clima e quem está exposto antes de cobrar consequências. Abrigo e fogo precisam responder a condições reais.
- **Ferimentos:** só apresentar como desafio mecânico depois que houver sistema real de lesão, cuidado e recuperação. Até lá, não prometer tratamento ou penalidades que o jogo não consegue sustentar.

## 7. Estoques e objetivos adaptativos

O objetivo da abertura deve considerar o que existe de verdade.

- Se comida e água estão abaixo do consumo previsto, orientar abastecimento.
- Se a comida está acima da reserva necessária, não mandar coletar mais comida sem motivo; sugerir outra necessidade real.
- Se a lenha está abaixo da reserva de noites previstas, explicar o consumo e a urgência.
- Se comida e lenha atingem as metas sazonais, abrir espaço para exploração, reconhecimento da mata e planejamento do assentamento.
- Se há pessoas sem abrigo, isso tem prioridade sobre acumular excedentes.
- Se há tarefas paradas, explicar o bloqueio concreto: distância, falta de ferramenta, recurso, acesso ou mão de obra.

Os números de reserva devem vir das regras e do consumo simulado, não de metas fixas copiadas para todas as partidas.

## 8. Apresentação dos desafios

A interface deve parecer parte do mundo, não um painel de tarefas:

- Um objetivo principal, curto e contextual.
- O comentário de um morador pode ser o primeiro aviso; a interface confirma a causa e oferece contexto.
- Mostrar a localização no mundo quando isso ajudar a agir.
- A orientação de controle aparece junto da primeira situação em que o comando é útil.
- Explicar distribuição de tarefas quando o jogador já conhece as pessoas e tem trabalho para delegar.
- Ensinar velocidade e pausa quando o jogador precisa administrar o primeiro dia, sem despejar todos os controles de uma vez.
- Ao resolver um problema, reconhecer a mudança e deixar espaço para o próximo acontecimento.
- O Conhecimento guarda explicações consultáveis sem ocupar a tela o tempo todo.

## 9. Ritmo: desafio, resposta e respiro

A abertura alterna três ritmos:

1. **Pressão:** uma necessidade concreta exige atenção.
2. **Resposta:** o jogador escolhe; moradores trabalham e a simulação mostra o resultado.
3. **Respiro:** uma conversa, gesto, descoberta ou silêncio permite conhecer o grupo.

Não colocar uma ameaça grave imediatamente após outra sem intervalo para o jogador compreender e responder. Nem todo dia precisa ter uma crise. Dias tranquilos podem trazer exploração, pequenas descobertas, convivência ou preparação.

## 10. Critérios de aceitação

- O jogador entende que os sobreviventes perderam pessoas no naufrágio e percebe reações humanas distintas.
- O primeiro objetivo é claro sem virar tutorial longo.
- O jogador aprende movimento, câmera, seleção, construção, tarefas e velocidade no momento em que precisa desses comandos.
- O grupo trabalha com iniciativa visível; o jogador entende como orientar e por que uma tarefa não começou.
- Os desafios de água, comida, abrigo e fogo respondem a estoques e consumo reais.
- O jogo não pede para acumular recursos quando as reservas já estão garantidas.
- A exploração passa a ser uma opção significativa quando a sobrevivência está estável.
- Os animais dão sinais e reagem de modo coerente, sem ataques repetitivos arbitrários.
- Conversas, gestos e Crônica refletem acontecimentos reais, sem inventar relações ou fatos.
- O jogador pode ignorar uma orientação e seguir outro caminho possível.
- Nenhuma mecânica ainda não implementada é apresentada como se já existisse.

## 11. Plano de validação

Testar com jogadores novos, sem explicação externa, em pelo menos três estilos:

1. **Apressado:** começa a construir imediatamente e ignora cenas opcionais.
2. **Cuidadoso:** observa moradores, estoques, clima e sinais antes de agir.
3. **Explorador:** tenta conhecer a ilha cedo e aceita algum risco.

Observar:
- O que o jogador acredita que aconteceu no naufrágio.
- Se sabe o que fazer depois da primeira barraca e fogueira.
- Se consegue descobrir como delegar tarefas e controlar o tempo.
- Se percebe o consumo da fogueira e as necessidades antes de faltar recurso.
- Se entende por que o objetivo muda quando o estoque está cheio.
- Se identifica perigos animais sem depender de dano surpresa.
- Se sente que os moradores são pessoas e não trabalhadores intercambiáveis.
- Em que momentos fica sem saber o que fazer ou recebe informação demais.

Não considerar a entrega validada apenas porque compilou ou passou testes automatizados. Playtest humano é obrigatório.
