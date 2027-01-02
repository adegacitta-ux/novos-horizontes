# Desafio progressivo e equilibrado — Novos Horizontes

**Estado:** direção aprovada pelo Ronan em 2026-12-27; parâmetros e implementação dependem de simulação e aprovação específica.
**Tipo:** design de sistemas e balanceamento.
**Relacionados:** `docs/GDD.md`, `docs/ISLAND_SURVIVAL_RISKS_AND_FAILURE_CHAINS.md`, `docs/ORGANIC_PROGRESSION.md`, `docs/EMERGENT_BEHAVIOR.md`, `docs/GROWTH_AND_EXPANSION.md`, `docs/AI_CONTEXT.md`.

## 1. Objetivo

Aumentar o desafio de Novos Horizontes sem recorrer a punições arbitrárias, eventos sem causa ou microgerenciamento obrigatório. O jogador deve sentir pressão crescente, precisar escolher prioridades e poder aprender com os resultados.

**Princípio central:** o desafio nasce do funcionamento do mundo. Cada crise deve ter causa identificável, sinais antecipados sempre que possível, consequências proporcionais e caminhos de prevenção, mitigação ou recuperação.

A dificuldade padrão continua equilibrada. Erros podem custar recursos, tempo, confiança e vidas, mas não devem tornar a recuperação impossível sem aviso e oportunidade razoável de resposta.

## 2. Cinco camadas de desafio

### 2.1 Natureza e clima
- Invernos variam de ano para ano, com sinais prévios e preparação relevante.
- Calor e frio dependem das condições reais, exposição, esforço, água, roupa e abrigo.
- Temporais, marés, ressacas e outros riscos costeiros só entram onde o mapa e a simulação sustentarem suas consequências.
- Pragas e mudanças ambientais afetam recursos de forma observável e coerente.

### 2.2 Sobrevivência em cadeia
- Falhas pequenas podem se combinar: falta de lenha, frio, descanso ruim, queda de produtividade e nova escassez.
- Cadeias não são roteiros fixos; a mesma situação pode terminar de formas diferentes conforme recursos, pessoas e resposta.
- Evitar contabilizar o mesmo dano duas vezes, especialmente sede/calor e frio/abrigo.
- Não introduzir doença ou contaminação sem mecanismo de exposição, observação e tratamento/mitigação.

### 2.3 Pressão sobre trabalho e capacidade
- Trabalho essencial, manutenção, produção e expansão disputam tempo e mão de obra.
- A comunidade deve priorizar tarefas urgentes com as regras autônomas existentes.
- Ausências, ferimentos, ferramentas indisponíveis, distâncias e sazonalidade podem reduzir capacidade quando esses fatores forem simulados.
- Não criar escassez artificial de trabalhadores nem exigir ordens individuais para manter a vila funcionando.

### 2.4 Dilemas sociais e econômicos
- Decisões podem beneficiar algumas pessoas e prejudicar outras.
- Confiança, promessas, relações, reputação e memória devem refletir fatos e consequências já existentes.
- Custos e efeitos precisam ser apresentados antes da escolha quando conhecidos; incertezas devem ser identificadas como tais.
- Não fabricar conflito apenas para produzir drama.

### 2.5 Território e recursos
- Localização de casas, estoques, lavouras, fontes de água e áreas de trabalho deve importar.
- Distância, acesso, terreno, clima e pressão sobre recursos podem criar oportunidades e riscos.
- Expansão territorial exige necessidade, conhecimento, material e pessoas; não é desbloqueio gratuito.
- Espécies decorativas sem simulação não podem ser usadas como fonte de dificuldade ou recurso.

## 3. Modos de dificuldade

O jogo deve oferecer três modos, mantendo o mesmo conjunto de sistemas e a mesma lógica causal:

| Modo | Intenção |
|---|---|
| Tranquilo | Mais margem de preparação e recuperação; menor severidade e menor pressão em situações equivalentes. |
| Equilibrado | Experiência padrão, com pressão significativa e recuperação possível. |
| Difícil | Menor margem de erro, maior pressão e consequências mais severas, sempre com causas e sinais legíveis. |

A diferença entre modos não deve ser apenas multiplicar consumo, reduzir produção ou aumentar dano. Pode ajustar severidade, frequência dentro de limites simulados, duração de recuperação e tolerância a falhas, desde que cada parâmetro seja justificável e testado.

Nenhum valor numérico é definido neste documento. Os parâmetros devem ser propostos depois de simulações comparativas, não escolhidos por intuição.

## 4. Ordem de implementação

A sequência aprovada segue `docs/ISLAND_SURVIVAL_RISKS_AND_FAILURE_CHAINS.md`, um risco por vez:

1. Calor gradual e ligação do frio às condições reais, com sinais e retorno.
2. Água segura e consequência simulada do consumo de água inadequada.
3. Ferimentos e cuidados básicos.
4. Infecção e doenças, no Marco 4, com base biológica e tratamento coerentes.
5. Riscos costeiros, terreno e comida, apenas quando os dados e o mapa suportarem a regra.

A ordem não autoriza implementar todos os riscos em um único pacote. Cada entrega precisa de escopo pequeno, testes direcionados e revisão própria.

## 5. Começo protegido, pressão crescente

- Os primeiros dias permanecem acolhedores e ensinam os sistemas essenciais.
- Novos riscos entram gradualmente, depois que o jogador tem meios razoáveis de reconhecê-los e responder.
- Não introduzir simultaneamente várias ameaças novas.
- A comunidade pode recuperar-se de erros; recuperação pode exigir tempo, trabalho e escolhas difíceis.
- A progressão de desafio deve acompanhar o crescimento da comunidade e as capacidades que ela desenvolve, sem depender apenas do calendário.

## 6. Avisos e justiça

Todo aviso importante deve responder, conforme os dados disponíveis:
1. O que aconteceu ou está prestes a acontecer?
2. Qual é a causa conhecida?
3. Quem ou o que será afetado?
4. O que tende a acontecer se nada mudar?
5. O que pode ser feito agora?

Separar observação, suspeita e fato confirmado. Não apresentar percentuais de risco sem base. Não revelar certezas que os moradores ainda não poderiam conhecer.

Uma crise pode surpreender pelo resultado, mas não deve depender de informação oculta que o jogador não tinha como obter. Quando o aviso antecipado não for possível, explicar depois a causa real.

## 7. Balanceamento e validação

Cada risco ou ajuste de dificuldade deve ser testado em partidas longas e cenários distintos:
- partida eficiente, com foco em estoque, produção e construção;
- partida sob pressão climática ou escassez;
- partida com crescimento populacional e famílias diferentes;
- partida em que o jogador prioriza exploração, relações ou expansão;
- os três modos de dificuldade com sementes comparáveis.

Medir, no mínimo:
- mortes e suas causas;
- dias de estoque crítico e necessidades não atendidas;
- produtividade, trabalho perdido e tempo de recuperação;
- frequência e duração de crises;
- recursos gastos para prevenir e reparar danos;
- capacidade de recuperação após decisões ruins;
- diferenças reais entre modos;
- estabilidade e determinismo da simulação.

Não calibrar por uma única partida bem-sucedida. Não aumentar a dificuldade se isso apenas tornar a vila inviável ou exigir microgerenciamento. Repetir testes com sementes e perfis diferentes.

## 8. Critérios de aceite

1. Toda ameaça implementada tem causa simulada e consequência rastreável.
2. Há sinais prévios proporcionais àquilo que a comunidade consegue observar.
3. O jogador dispõe de prevenção, resposta ou recuperação coerente.
4. Nenhuma necessidade ou dano é contado duas vezes.
5. Os três modos produzem diferenças mensuráveis sem alterar a lógica causal.
6. O início continua ensinável e não recebe todos os riscos de uma vez.
7. Partidas longas mostram desafio sem colapso inevitável.
8. Moradores continuam autônomos e não exigem microgerenciamento individual.
9. 2D e 3D representam o mesmo estado de simulação.
10. Saves antigos continuam abrindo; mudanças de schema, se necessárias, são documentadas e testadas.
11. Avisos explicam causa, afetados, consequência e resposta possível.
12. A Crônica registra fatos reais, não suspeitas como certezas.

## 9. Fora do escopo desta direção

Este documento não implementa calor, água insegura, doenças, infecções, marés, tempestades ou novos dilemas. Também não define números, probabilidades, calendário de eventos ou penalidades finais. Cada sistema será proposto, simulado e aprovado em sua própria entrega.

## 10. Documentos relacionados

- `docs/ISLAND_SURVIVAL_RISKS_AND_FAILURE_CHAINS.md`: riscos específicos e ordem.
- `docs/ORGANIC_PROGRESSION.md`: novidades motivadas por necessidades reais.
- `docs/EMERGENT_BEHAVIOR.md`: autonomia, prioridades e explicabilidade.
- `docs/GROWTH_AND_EXPANSION.md`: pressão da vila em crescimento.
- `docs/GDD.md`: fantasia e dificuldade equilibrada.
