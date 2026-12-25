# Desempenho e escala

> Plano aproveitado do PR 23, de 2026-12-24. É direção de trabalho, não algo já implementado. Os números são hipóteses para medir, não promessas de população. Memória, empresas, jornal e bancos estão em `docs/SOCIETY.md`, `docs/ECONOMY.md`, `docs/GDD.md` e `docs/DECISIONS.md`.

## Objetivo
Deixar a simulação crescer de um pequeno assentamento até uma cidade sem recalcular todos com o mesmo detalhe e a mesma frequência, e sem perder pessoas, relações, contas ou acontecimentos.

## O que já existe
- `Colony.Tick()` avança um minuto de jogo por vez, sem depender dos quadros por segundo e sempre com o mesmo resultado.
- Cada morador reavalia o trabalho uma vez por hora de jogo, em minutos diferentes.
- O domínio não usa um Node por habitante. No 3D, só pessoas e bichos têm um Node, enquanto forem poucos.
- O que está fora da tela não é desenhado, e o detalhe do desenho acompanha o zoom.

O grupo de hoje é pequeno. Nada do que segue precisa ser feito antes de uma medição mostrar que faz falta.

## Agenda da simulação
Quando a população crescer, uma agenda distribui o trabalho:
- cada sistema e cada entidade têm a própria frequência, com reavaliações espalhadas entre os ticks para evitar picos;
- a ordem é sempre a mesma e pode ser repetida em teste;
- tarefas têm prioridade e prazo máximo, e nenhuma espera para sempre;
- os atrasos e o tamanho da fila são medidos.

Movimentos de dinheiro, acontecimentos, memórias marcantes e emergências nunca são descartados para economizar processamento. Só tarefas de rotina podem ser adiadas, e o adiamento é contado em ticks: ele não pode depender da velocidade do computador, senão a mesma partida daria resultados diferentes.

## Níveis de detalhe
| Nível | Para quem | O que se calcula |
| --- | --- | --- |
| Detalhado | Pessoas escolhidas para acompanhar ou envolvidas em algo importante | Tudo |
| Simplificado | Moradores ativos em rotina comum | Necessidades, trabalho e resultados essenciais |
| Agregado | Grupos que fazem a mesma coisa nas mesmas condições | Totais, sem apagar a identidade, as relações nem a história de cada um |

- O nível sai do estado da partida. Mover a câmera pode mudar o desenho, mas não o resultado da simulação.
- Mudar de nível não pode dar saltos: estoque, dinheiro, saúde e relações continuam iguais.
- Um acontecimento importante ou uma decisão individual devolve a pessoa ao nível detalhado.

## Trabalho em paralelo
Primeiro, a simulação correta em uma única linha de execução. Só vale dividir entre núcleos do processador um cálculo independente que a medição mostre ser caro. Nesse caso, cada parte lê uma cópia do estado e devolve o resultado, que é aplicado em ordem fixa. Nenhuma delas mexe na cena nem na interface.

## Salvamento
O salvamento precisa sair de um ponto em que a simulação está parada entre dois ticks. Se um dia a gravação passar para segundo plano, ela trabalha sobre uma cópia completa do estado, nunca sobre dados pela metade.

## Medição
Cenários de teste sempre iguais, com população crescente:

| Cenário | Habitantes |
| --- | --- |
| Vila | 100 e 500 |
| Cidade | 2.000 e 5.000 |
| Limite | 10.000 |
| Teste de esforço | 25.000 e 50.000 |

A meta de longo prazo continua em 5.000 habitantes, como proposto em `docs/DECISIONS.md`. Os cenários maiores servem para achar o ponto em que o jogo deixa de aguentar.

Em cada um, medir: tempo por sistema e por tick, tempo por quadro, memória e coleta de lixo do .NET, tamanho do salvamento, tempo para salvar e abrir, e se duas execuções dão o mesmo resultado. O medidor do Godot não basta para o C#; usar também as ferramentas do .NET.

Hipóteses iniciais, a confirmar no PC de referência: 60 quadros por segundo, ou 16,67 ms por quadro, com até 4 ms para a simulação. Se a simulação não couber, o tempo do jogo anda mais devagar, e nenhum tick é pulado.

## Quando
1. **Marco 3:** criar o primeiro cenário de medição, com 100 habitantes, e registrar os números.
2. **Antes de cada aumento do limite de moradores:** medir o tamanho seguinte.
3. **Quando a medição mostrar o limite:** agenda primeiro, níveis de detalhe depois e paralelismo por último.

## Pronto quando
- O mesmo estado com os mesmos comandos dá o mesmo resultado, com ou sem agenda e níveis de detalhe.
- Nenhum acontecimento, moeda ou memória marcante se perde.
- O PR traz os números medidos antes e depois, com o computador usado.
