# Autonomia do fundador

Direção do Ronan, de 2026-12-25. No jogo desde a 0.27 (`Colony.Helping.cs`, testes em `HelpingTests`).

**Decidido.** O fundador ou herdeiro continua sob controle direto, como em 2026-12-24, e a ordem do jogador vale acima de tudo. A novidade é que, depois de um tempo parado sem ordem, ele passa a ajudar por conta própria.

## 1. Como é hoje (0.27, com a manhã da 0.49)

- **Espera:** parado de dia e sem ordem, ele conta 120 minutos de jogo, 20 segundos na velocidade normal, e passa a ajudar. O tempo não corre na pausa nem à noite. A lista mostra quanto falta.
- **Ajuda:** de dez em dez minutos, enquanto está livre, escolhe pelas mesmas contas dos moradores: água, comida, madeira, pedra, peles, obras, consertos, fabricação e bichos. De hora em hora confere se outra coisa ficou mais útil. À noite dorme.
- **Manhã (0.49):** sem ordem, levanta junto com os outros e ajuda na hora, sem a espera de 120 minutos. Quem está em "Ficar aqui" continua parado.
- **Ordem do jogador:** vale na hora, com a carga ainda nas mãos, e a espera recomeça quando ela termina.
- **Botões no painel dele:** "Ficar aqui" o deixa parado até a próxima ordem, também nos dias seguintes; à noite ele dorme na barraca. "Ajudar o grupo" começa sem esperar.
- **Motivo:** "Por conta própria: madeira abaixo da meta", ou "Esperando: não há trabalho útil agora", com a causa.

Antes disso, ele só trabalhava por ordem do jogador. À noite, sem ordem, vai dormir na própria barraca, se ela estiver pronta. Come e bebe sozinho, como os outros. O corte contínuo, no jogo desde a 0.25.1, está em `docs/FOUNDER_CONTINUOUS_GATHERING.md`.

## 2. Regras

- **A ordem do jogador vem primeiro.** Ela interrompe na hora o que ele fazia por conta própria e nunca é trocada por escolha dele.
- **Sem ordem há algum tempo,** ele procura algo útil: ajudar em uma obra, consertar, buscar o que falta. Só faz o que já existe no jogo e que alguém precisa.
- **Ao terminar,** olha de novo o que falta e escolhe outra coisa, sem ficar trocando a cada minuto.
- **Sem nada útil,** descansa ou espera.
- **Ele não vira um morador comum:** não ganha ofício fixo, não rende mais por isso e não toma o lugar de quem já está na tarefa.

## 3. Quando começa a agir

Só depois de um tempo parado sem ordem, para o jogador poder pensar. A duração, 120 minutos de jogo, é escolha do Claude e se acerta jogando (`founder`, em `data/rules/survival.json`). Com a partida pausada, esse tempo não corre.

"Ficar aqui" é uma ordem válida, para deixá-lo em um lugar de propósito. Na primeira missão e nas escolhas da partida, ele não decide pelo jogador: não escolhe o acampamento, não responde a dilemas, não caça os últimos de uma espécie, não abre negócio nem gasta moedas.

## 4. Como fazer

Usa as contas com que os moradores já escolhem trabalho, com as mesmas metas, ferramentas, limites de gente por obra e material guardado. Não há segundo sistema de tarefas. A simulação guarda se a atividade veio do jogador ou dele.

O painel diz de quem foi a ideia e o motivo verdadeiro: "Foi buscar madeira: o estoque está baixo", "Está esperando: não há trabalho útil agora".

**Ordem:** (1) o corte contínuo; (2) ajudar em obra ou conserto; (3) buscar e carregar o que falta; (4) fabricar e cuidar dos bichos.

## 5. Pronto quando

- A ordem do jogador sempre prevalece, e um teste cobre a troca no meio de cada atividade.
- Trocar ou cancelar não perde carga, ferramenta nem progresso.
- Ele não passa do limite de gente por tarefa nem junta o que não cabe no estoque.
- Sem trabalho útil, não fica tentando em círculos.
- Partidas antigas abrem, a mesma semente dá o mesmo resultado, e o 2D e o 3D mostram o mesmo.
