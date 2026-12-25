# Autonomia do fundador

Proposta do Ronan, de 2026-12-25. Ainda não está no jogo.

**Falta decidir.** Em 2026-12-24 ficou decidido que o fundador ou herdeiro continua sob controle direto do jogador. Esta proposta mantém a ordem do jogador acima de tudo, mas o fundador passa a agir também sem ordem. Nada entra no código antes de o Ronan escolher quando ele começa a agir sozinho (seção 3).

## 1. Como é hoje

Ele só trabalha por ordem do jogador. Quando a ordem termina, fica parado onde está. À noite, sem ordem, vai dormir na própria barraca, se ela estiver pronta. Come e bebe sozinho, como os outros. O corte contínuo, já decidido e ainda não feito, está em `docs/FOUNDER_CONTINUOUS_GATHERING.md`.

## 2. O que a proposta muda

- **A ordem do jogador vem primeiro.** Ela interrompe na hora o que ele fazia por conta própria e nunca é trocada por escolha dele.
- **Sem ordem,** ele procura algo útil: ajudar em uma obra, consertar, buscar o que falta. Só faz o que já existe no jogo e que alguém precisa.
- **Ao terminar,** olha de novo o que falta e escolhe outra coisa, sem ficar trocando a cada minuto.
- **Sem nada útil,** descansa ou espera.
- **Ele não vira um morador comum:** não ganha ofício fixo, não rende mais por isso e não toma o lugar de quem já está na tarefa.

## 3. Quando começa a agir

Escolha pendente:
- assim que fica sem ordem;
- só depois de um tempo parado, para o jogador poder pensar ou deixá-lo em um lugar de propósito;
- só quando o jogador liga essa opção.

Em qualquer caso, "ficar aqui" é uma ordem válida. Na primeira missão e nas escolhas da partida, ele não decide pelo jogador: não escolhe o acampamento, não responde a dilemas, não caça os últimos de uma espécie, não abre negócio nem gasta moedas.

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
