# Auditoria do comportamento atual das construções

## Escopo e método

Auditoria documental do código em `main`, com foco em como as construções são representadas, desgastadas, reparadas e utilizadas pela simulação. O objetivo é separar comportamento existente de oportunidades futuras para o ciclo de vida e reaproveitamento definido em `docs/BUILDING_LIFECYCLE_AND_REUSE.md`.

Esta auditoria não altera regras funcionais e não afirma que as propostas futuras já existam.

## Modelo atual

Cada construção é representada por `Building`, com:
- identificador, tipo e posição;
- proprietário opcional;
- progresso e conclusão da obra;
- condição de 0 a 100;
- campos específicos de criação de animais e melhorias de barracas;
- materiais ainda aguardando transporte para a obra.

Não existe no modelo atual um campo geral de função alternativa, estágio de vida, histórico de reformas, material estrutural recuperável ou estado de abandono/ruína. O valor de condição pode chegar a zero, mas isso não muda o tipo da construção nem cria automaticamente uma ruína.

## Desgaste e reparo atuais

O sistema de manutenção começa quando o assentamento existe e chega ao dia configurado (dia 15 nas regras atuais).

- Construções completas sujeitas a desgaste perdem condição diariamente.
- Chuva acrescenta desgaste por hora chuvosa.
- Barracas, armazéns, galinheiros e chiqueiros estão na lista atual de construções que se desgastam.
- Bancada, bancos, tochas, mercado e oficina estão explicitamente fora dessa lista e não recebem desgaste por esse sistema.
- Abaixo de 60 de condição, uma construção é elegível para reparo.
- Abaixo de 25, é considerada vazando/comprometida pelo método atual.
- O reparo automático exige madeira disponível, trabalhador, ferramenta de construção e tempo de trabalho; ao concluir, restaura a condição para 100.
- O código atual não transforma uma construção em ruína quando a condição chega a zero.

Os limiares e custos são regras de balanceamento, não propriedades universais de todas as construções.

## O que a condição afeta hoje

| Tipo | Efeito de condição baixa já implementado |
| --- | --- |
| Barraca | A condição abaixo do limiar de vazamento contribui para o fator de humor associado a barraca com goteira. |
| Armazém | Quando está vazando e chove, uma unidade de comida é retirada do estoque por hora chuvosa, se houver comida. |
| Galinheiro e chiqueiro | Um cercado vazando pode provocar fuga de animais na lógica de criação. |
| Bancada | Não recebe desgaste pelo sistema atual; não há efeito de condição baixa. |
| Bancos/roda de conversa | Não recebe desgaste pelo sistema atual; não há efeito de condição baixa. |
| Tocha | Não recebe desgaste pelo sistema atual; não há efeito de condição baixa. |
| Mercado | Não recebe desgaste pelo sistema atual; não há efeito de condição baixa. |
| Oficina | Não recebe desgaste pelo sistema atual; não há efeito de condição baixa. |

## Armazém: comportamento confirmado

O armazém atual é central para o estoque comunitário:

- Sua construção adiciona 80 unidades de capacidade por recurso ao limite base de 40, totalizando 120 enquanto estiver completo.
- A capacidade é calculada somando o bônus de todas as construções completas que o fornecem; condição não entra no cálculo.
- A posição de armazenamento é o primeiro armazém completo encontrado; a condição não é verificada.
- O armazém completo mais próximo é usado como ponto de entrega; condição não é verificada.
- A quantidade máxima de armazéns permitida cresce conforme a população.
- Se a condição cair abaixo de 25, chuva provoca perda de uma unidade de comida por hora chuvosa, se houver estoque.
- Mesmo com condição zero, o código atual não remove o bônus de capacidade, não desativa o ponto de armazenamento e não bloqueia entregas por causa da condição.

**Conclusão:** hoje o armazém pode estar em ruínas no sentido visual/numérico da condição, mas continua funcionando normalmente como armazenamento, exceto pela perda de comida durante chuva quando está abaixo do limiar de vazamento. Não há transição funcional para outro estado.

## Outros papéis funcionais já presentes

- **Barraca:** abrigo individual e local de descanso; condição baixa afeta o humor.
- **Galinheiro/chiqueiro:** abrigo dos animais de criação; a integridade do cercado interfere na contenção.
- **Bancada:** requisito físico para parte da fabricação e ferramenta de trabalho.
- **Bancos:** espaço de convivência e lazer, relacionado ao humor.
- **Tocha:** proteção noturna contra lobos, dentro das regras de alcance e combustível.
- **Mercado:** ponto de compra e venda de mercadorias.
- **Oficina:** espaço associado à operação de negócios e preparação de cargas.

Essas funções são determinadas pelo tipo da construção e por referências diretas no domínio. Não existe ainda um mecanismo geral de conversão de um tipo para outro.

## Lacunas identificadas para o sistema futuro

1. **Condição sem consequência operacional geral:** apenas alguns tipos têm consequências explícitas de vazamento. Para os demais, a condição não altera capacidade ou operação.
2. **Armazém sem degradação de capacidade:** o estoque continua aceitando e entregando recursos mesmo quando a condição chega a zero.
3. **Ausência de estados de vida:** não há estado explícito de manutenção, adaptação, reaproveitamento, abandono ou ruína.
4. **Ausência de conversão:** não há regra ou comando para mudar a função de uma construção.
5. **Sem histórico de transformação:** reformas e mudanças não são registradas como trajetória própria da estrutura.
6. **Desgaste desigual por tipo:** alguns edifícios nunca se desgastam no sistema atual. Isso deve ser avaliado por material, exposição, manutenção e função antes de generalizar.
7. **Sem gestão de transição de conteúdo:** não há processo geral para esvaziar estoques, realocar animais, interromper serviços ou reaproveitar materiais antes de reformar/demolir.

## Recomendações para a primeira implementação

Não começar pela conversão automática de armazém em celeiro ou depósito comercial. Antes disso:

1. Definir consequências graduais e testáveis da condição do armazém, incluindo proteção e perdas, sem retirar capacidade de forma arbitrária.
2. Definir o que acontece quando a estrutura chega ao fim da vida útil: reparo, interdição, esvaziamento, desmontagem ou ruína.
3. Garantir que estoque, transporte, trabalhadores e saves sejam tratados durante qualquer interdição ou conversão.
4. Só então implementar uma primeira transformação controlada, com requisitos claros e um caso de uso pequeno.
5. Manter o mesmo estado funcional no 2D e no 3D.

A decisão sobre valores, limiares e consequências deve ser feita após testes de sobrevivência e economia. Esta auditoria não propõe números novos.

## Fontes de código

- `src/Domain/Survival/Building.cs` — modelo de construção.
- `src/Domain/Survival/Colony.cs` — capacidade e localização do estoque, limite e acesso às construções.
- `src/Domain/Survival/Colony.Upkeep.cs` — desgaste, vazamentos e reparos.
- `src/Domain/Survival/Colony.Livestock.cs` — consequências para cercados.
- `src/Domain/Survival/Colony.Mood.cs` — consequência para barracas.
- `src/Domain/Survival/Colony.Ledger.cs` — entrada e saída do estoque.
- `data/rules/survival.json` — custos, disponibilidade e regras de desgaste.
- `tests/Domain.Tests/Survival/UpkeepTests.cs` — testes atuais de desgaste, reparo e vazamento.

## Relação com o design

Complementa `docs/BUILDING_LIFECYCLE_AND_REUSE.md`. A auditoria é uma fotografia do comportamento existente; o documento de ciclo de vida descreve a direção futura. Nenhuma lacuna listada deve ser interpretada como funcionalidade já implementada.
