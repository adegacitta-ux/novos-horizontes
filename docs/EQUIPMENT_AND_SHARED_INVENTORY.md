# Equipamentos e estoque comunitário

## Objetivo

Ferramentas e equipamentos pertencem à comunidade e ficam disponíveis em um estoque compartilhado. O jogador administra a capacidade coletiva, em vez de fabricar e controlar um inventário individual para cada habitante.

Esta é uma regra de design para orientar a evolução da simulação. A documentação não afirma que todos os comportamentos descritos já estejam implementados.

## Princípios

1. **Propriedade comunitária:** ferramentas e equipamentos produzidos para uso coletivo entram no estoque da comunidade.
2. **Acesso compartilhado:** habitantes aptos podem retirar e utilizar os itens de que precisam, respeitando disponibilidade e requisitos da atividade.
3. **Uso exclusivo simultâneo:** cada unidade de um item só pode estar em uso por um habitante de cada vez.
4. **Quantidade limita a capacidade:** a quantidade disponível define quantos habitantes podem executar simultaneamente atividades que exigem aquele item.
5. **Devolução ao estoque:** ao terminar ou interromper uma atividade, o item utilizável retorna ao estoque comunitário, salvo se tiver sido consumido, perdido ou danificado de forma irrecuperável.
6. **Desgaste e manutenção:** equipamentos podem perder condição com o uso. Quando aplicável, podem ser reparados ou substituídos com os recursos e instalações adequados.
7. **Autonomia com alternativa:** se não houver unidade disponível, o habitante deve procurar outra atividade viável, aguardar ou escolher uma tarefa que não dependa daquele equipamento. A falta não deve paralisar toda a rotina sem explicação.

## Ciclo de uso

1. Uma atividade identifica o tipo de ferramenta ou equipamento necessário.
2. O sistema verifica se há uma unidade disponível e se o habitante atende aos requisitos.
3. Se houver, reserva uma unidade para aquele habitante e atividade, impedindo uso simultâneo por outra pessoa.
4. Durante o trabalho, o equipamento acompanha a atividade e sofre o desgaste correspondente, quando previsto.
5. Ao concluir, cancelar ou interromper a atividade, o sistema libera a unidade e atualiza sua condição.
6. Se estiver danificada, a unidade pode ficar indisponível até ser reparada ou substituída.

A reserva deve ser consistente: uma unidade não pode ser atribuída a duas atividades ao mesmo tempo, inclusive quando várias decisões de trabalho são processadas no mesmo ciclo da simulação.

## Disponibilidade e prioridades

- A disponibilidade deve considerar unidades no estoque, unidades em uso, unidades em manutenção e unidades perdidas ou inutilizadas.
- Uma ferramenta em uso não conta como disponível.
- Atividades essenciais podem ter prioridade de acesso conforme as regras gerais de trabalho e sobrevivência, mas a prioridade não cria unidades adicionais.
- Quando a ferramenta necessária estiver indisponível, o motivo deve ser legível para o jogador: todas em uso, em manutenção, desgastadas ou inexistentes.
- A comunidade pode precisar produzir mais unidades para ampliar a capacidade simultânea de trabalho.

## Durabilidade e manutenção

- A durabilidade é individual por unidade, mesmo quando os itens são armazenados coletivamente.
- O desgaste deve decorrer do uso e ser previsível o bastante para o jogador compreender a necessidade de manutenção.
- Reparos consomem os materiais e o tempo definidos para o equipamento.
- Equipamentos abaixo da condição mínima de segurança ou funcionamento ficam indisponíveis até o reparo.
- O sistema não deve descartar silenciosamente um item nem alterar sua condição sem uma causa registrada.

## Abrangência

A regra vale para os equipamentos comunitários presentes e futuros, incluindo:

- ferramentas de coleta, construção, fabricação e produção;
- armas e equipamentos de caça ou defesa;
- equipamentos de trabalho;
- utensílios de produção;
- equipamentos de pesca e sobrevivência.

Itens pessoais, vestimentas e objetos cuja natureza exija posse individual podem ter regras próprias. A classificação deve ser explícita; não se deve presumir que todo objeto do jogo é compartilhado.

## Interface e informação ao jogador

O estoque deve permitir entender, por tipo de item:

- quantidade total;
- quantidade disponível;
- quantidade em uso;
- quantidade em manutenção ou indisponível;
- condição/durabilidade, quando aplicável.

Ao explicar por que uma pessoa não iniciou uma tarefa, a interface deve indicar a falta ou indisponibilidade do equipamento e, quando possível, a alternativa escolhida. O jogador deve conseguir entender se precisa fabricar, reparar ou apenas esperar uma unidade ser liberada.

## Critérios de aceite para implementação

1. Duas pessoas não conseguem reservar a mesma unidade simultaneamente.
2. Com três unidades utilizáveis, até três pessoas podem usar o equipamento ao mesmo tempo.
3. A quarta pessoa não recebe uma unidade inexistente e procura outra ação viável ou aguarda.
4. Ao concluir ou cancelar uma atividade, a unidade é liberada corretamente.
5. Uma unidade em manutenção ou inutilizada não aparece como disponível.
6. O desgaste é aplicado à unidade efetivamente utilizada, sem afetar indevidamente as demais.
7. Salvamento e carregamento preservam a quantidade, a condição e o estado de uso/reserva, ou reconstroem reservas de forma segura e determinística.
8. A simulação permanece determinística: mesmo estado, comandos e semente produzem o mesmo resultado.
9. A interface apresenta quantidades coerentes e explica bloqueios por falta de equipamento.
10. Testes cobrem concorrência de reserva, liberação, desgaste, manutenção, salvamento e carregamento.

## Integração com a arquitetura

A propriedade, disponibilidade, reserva, desgaste e manutenção pertencem ao domínio da simulação em C#, não à camada visual. A apresentação 2D e a 3D devem exibir o mesmo estado e comportamento. A interface pode mostrar o equipamento carregado ou utilizado, mas não decide quem tem direito a ele.

A implementação deve respeitar o estoque e o histórico de entradas e saídas já existentes, registrando motivo para consumo, perda, reparo ou transferência. Não criar inventários individuais paralelos sem uma necessidade de design documentada.

## Fora do escopo desta regra

Esta decisão não define ainda receitas, custos, tempos de fabricação, taxas de desgaste, prioridades específicas entre atividades ou quais itens são pessoais. Esses valores e exceções devem ser decididos nos módulos correspondentes, sem contrariar os princípios de compartilhamento e reserva exclusiva.
