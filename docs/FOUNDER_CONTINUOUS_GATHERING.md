# Corte contínuo do fundador

Pedido do Ronan em 2026-12-25: ao clicar em uma árvore, o fundador segue cortando até cumprir a meta de madeira, sem precisar de um clique por árvore. Ainda não está no jogo.

## Como é hoje
O fundador corta a árvore clicada, leva a carga ao estoque e volta para a mesma árvore. Quando ela se esgota, ou quando o estoque enche, a ordem termina e ele fica parado.

## Como deve ser
1. O clique manda cortar aquela árvore, como hoje. Essa ordem vale mesmo com a meta cumprida, porque foi o jogador quem pediu.
2. Quando a árvore se esgota, o jogo confere a meta de madeira. Se ainda falta, o fundador vai para outra árvore ao alcance.
3. Ele termina de entregar a carga que tem nas mãos antes de parar.

A meta é a mesma que o grupo já usa, com estação, prioridade e material guardado para obra. Não há meta só do fundador. O modo de contar a meta no acampamento, antes do dia 13, fica para a implementação.

## Quando para
- Meta cumprida.
- Nenhuma árvore com madeira e caminho.
- Sem machado livre, enquanto o corte exigir ferramenta.
- Estoque cheio.
- Outra ordem do jogador, que substitui o corte na hora.
- Uma pausa que já existe, como a de cansaço, interrompe e depois ele continua.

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
