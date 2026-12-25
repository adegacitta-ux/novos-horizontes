# Corte contínuo do fundador

Pedido do Ronan em 2026-12-25: ao clicar em uma árvore, o fundador segue cortando até cumprir a meta de madeira, sem precisar de um clique por árvore. No jogo desde a 0.25.1 (`Colony.Cutting.cs`, testes em `CuttingTests.cs`).

## Como era antes
O fundador cortava a árvore clicada, levava a carga ao estoque e voltava para a mesma árvore. Quando ela se esgotava, ou quando o estoque enchia, a ordem terminava e ele ficava parado.

## Como é
1. O clique manda cortar aquela árvore, como hoje. Essa ordem vale mesmo com a meta cumprida, porque foi o jogador quem pediu.
2. Quando a árvore se esgota, o jogo confere a meta de madeira. Se ainda falta, o fundador vai para outra árvore ao alcance.
3. Ele termina de entregar a carga que tem nas mãos antes de parar.

A meta é a mesma que o grupo já usa, com estação, prioridade e material guardado para obra. Não há meta só do fundador. No acampamento, antes do dia 13, a conta é a mesma, com a prioridade normal: 6 de madeira por pessoa, mais o que a estação e a obra guardada pedem, sem passar do que cabe no estoque.

## Quando para
- Meta cumprida.
- Nenhuma árvore com madeira e caminho.
- Sem machado livre, enquanto o corte exigir ferramenta. Hoje não exige: sem machado, corta-se à mão, mais devagar.
- Estoque cheio.
- Outra ordem do jogador, que substitui o corte na hora.
- Madeira em Parar, nas prioridades.
- Uma pausa que já existe, como a de cansaço, interrompe e depois ele continua. A noite também: ele termina a carga, dorme e volta de manhã. A árvore clicada pelo jogador é cortada mesmo de noite, como antes.

O painel diz que ele está cortando até a meta e, ao parar, diz o motivo verdadeiro.

## Limites
- Vale para madeira. Pedra, água e comida ficam para depois, se fizerem falta.
- Usa as ordens e a escolha de fonte que já existem, sem outro sistema de tarefas.
- O acordo de poupar a mata continua valendo: ele não a protege do fundador, mas reduz o que cada corte rende.

## Pronto quando
- Um clique basta para cumprir a meta, passando por mais de uma árvore.
- Ele para em cada um dos casos acima, e um teste cobre cada caso.
- Nenhuma madeira some nem conta duas vezes.
- Salvar e abrir no meio do corte dá o mesmo resultado, no 2D e no 3D.
