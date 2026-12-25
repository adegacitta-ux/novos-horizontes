# Ciclo de vida, transformação e reaproveitamento das construções

## Objetivo

As construções fazem parte do ecossistema da sociedade. Elas não devem ser tratadas como objetos estáticos que permanecem iguais para sempre, nem como desbloqueios que substituem automaticamente a estrutura anterior. Sua forma, função, conservação e relevância mudam conforme o ambiente, o conhecimento, a população, a economia e as necessidades coletivas.

Esta especificação define a direção de design. **Não afirma que o sistema completo já esteja implementado.** Cada etapa deve ser desenvolvida e testada separadamente.

## Princípios

1. **Causalidade:** uma construção muda porque há uma causa observável: desgaste, mudança de uso, nova técnica, demanda, risco, excesso ou falta de capacidade.
2. **Continuidade:** a história e os materiais da estrutura anterior devem ser considerados na reforma, adaptação ou reaproveitamento.
3. **Não automatismo:** o calendário, por si só, não transforma construções. Tempo pode permitir maturação, mas não substitui necessidade, conhecimento, recursos ou decisão.
4. **Autonomia com limites:** moradores, famílias, empresas ou instituições podem identificar necessidades e propor soluções compatíveis com suas capacidades. Não devem criar obras sem materiais, conhecimento, mão de obra ou legitimidade.
5. **Diversidade funcional:** uma estrutura antiga pode continuar útil, receber outra função, ser ampliada, dividida, especializada, parcialmente desmontada ou virar ruína.
6. **Ecossistema:** toda mudança deve considerar efeitos sobre logística, estoque, produção, economia, ambiente, relações sociais e memória.
7. **Legibilidade:** o jogador deve entender por que a estrutura está mudando, o que será preservado, o que será perdido e quais custos e consequências são esperados.
8. **Determinismo e persistência:** decisões, progresso, materiais, condição e função precisam sobreviver a save/load e respeitar a simulação determinística.
9. **Paridade visual:** enquanto 2D e 3D coexistirem, o estado e as possibilidades funcionais devem ser os mesmos nos dois modos.

## Ciclo de vida de uma construção

Uma construção pode passar por estados distintos, sem que todos sejam obrigatórios ou lineares:

- **Planejada:** necessidade identificada e solução considerada, ainda sem obra iniciada.
- **Em construção:** materiais e trabalho estão sendo aplicados.
- **Operacional:** cumpre sua função atual.
- **Em manutenção:** precisa de reparos ou cuidados para continuar segura e funcional.
- **Adaptada:** foi modificada para atender melhor à mesma função ou a uma função complementar.
- **Reaproveitada:** recebeu uma função diferente, preservando parte da estrutura ou dos materiais.
- **Especializada:** tornou-se parte de uma rede de estruturas com funções específicas.
- **Abandonada:** deixou de ser mantida ou utilizada, por uma causa identificável.
- **Ruína:** a deterioração ou desmontagem tornou a estrutura imprópria para uso; seus materiais e vestígios permanecem no mundo conforme regras próprias.

Esses estados são uma linguagem de design. A implementação poderá usar estados internos diferentes, desde que preserve os comportamentos e a explicação ao jogador.

## O que pode provocar uma mudança

A evolução deve resultar da combinação coerente de fatores, não de um único contador:

- **Necessidade:** a capacidade atual é insuficiente, há perdas, riscos ou uma nova atividade que exige outro espaço.
- **Conhecimento:** a comunidade conhece técnicas e usos necessários; observar uma estrutura não significa automaticamente saber construí-la.
- **Materiais e ferramentas:** existem recursos adequados, considerando qualidade, transporte, processamento e reserva para outras prioridades.
- **Capacidade operacional:** há trabalhadores, habilidades, tempo e logística para executar e manter a mudança.
- **Economia e instituições:** comércio, empresas, propriedade, acordos, regras e orçamento podem viabilizar ou impedir a transformação.
- **Ambiente:** clima, umidade, solo, água, vegetação, fauna, riscos e disponibilidade local influenciam localização, materiais e conservação.
- **Memória e cultura:** a estrutura pode ter valor histórico, familiar, comunitário, religioso, político ou afetivo. Esse valor pode motivar preservação, mas não deve conceder efeitos mecânicos sem regra implementada.

## Formas de evolução

### 1. Manutenção e recuperação

Reparar a estrutura existente, substituir partes danificadas, reforçar cobertura, piso ou paredes e recuperar sua condição. O custo e a viabilidade dependem dos materiais, técnicas e danos reais.

### 2. Ampliação ou redução

Aumentar ou diminuir capacidade e área quando a demanda e o terreno justificarem. A ampliação exige materiais, trabalho, acesso e compatibilidade estrutural; não deve ocorrer por simples aumento da população.

### 3. Adaptação de uso

Modificar partes da construção para atender uma função relacionada ou complementar, desde que espaço, segurança, higiene, materiais e conhecimento permitam.

### 4. Mudança de função

Converter uma estrutura para outra atividade. A conversão deve explicitar quais partes podem ser mantidas, quais precisam ser removidas ou reconstruídas e quais funções deixam de estar disponíveis durante a obra.

### 5. Especialização e rede de edifícios

Quando a sociedade cresce, uma estrutura genérica pode ser complementada ou substituída por várias estruturas especializadas. Isso não significa que todo edifício precise evoluir para uma versão maior: a especialização pode melhorar logística, segurança e controle, mas também aumenta custos de manutenção e transporte.

### 6. Desmontagem, abandono e ruína

Quando a estrutura deixa de ser útil, a comunidade pode desmontá-la, reaproveitar materiais, abandoná-la ou preservá-la como vestígio. Materiais recuperados não devem ser automaticamente equivalentes a materiais novos: estado, perdas e processamento precisam ser considerados.

## Exemplo de evolução: armazém

O armazém inicial é uma estrutura comunitária simples para guardar recursos variados. Sua evolução deve acompanhar a economia e as necessidades reais:

1. **Armazém primitivo:** guarda coletiva de alimentos, madeira, pedras e ferramentas, com proteção limitada.
2. **Celeiro ou depósito de alimentos:** pode surgir quando agricultura, colheita e conservação de grãos forem conhecidas e relevantes. Exige técnicas, materiais e capacidade apropriados.
3. **Depósito comercial:** pode atender ao mercado e às empresas quando houver circulação regular de mercadorias, demanda logística e organização econômica.
4. **Depósitos especializados:** a comunidade pode separar alimentos, matérias-primas, ferramentas ou mercadorias quando os custos e benefícios justificarem essa divisão.

Essas formas são possibilidades de design, não uma sequência obrigatória nem desbloqueios já implementados. Um armazém pode continuar em uso, ser reformado, receber outra função ou ser substituído. A transformação não deve acontecer apenas porque uma tecnologia foi descoberta ou porque passou determinado número de dias.

## Regras de conservação, capacidade e função

- Desgaste deve afetar a condição e, quando a simulação suportar, a capacidade de proteção, armazenamento ou operação de maneira gradual e explicável.
- Uma estrutura com condição baixa não deve ser declarada inutilizável sem uma regra explícita e testada.
- Vazamentos, contaminação, perdas, risco de colapso ou restrições de acesso só devem produzir efeitos quando esses mecanismos existirem no domínio.
- A capacidade não pode aumentar apenas por mudança de nome ou aparência.
- Uma conversão pode exigir esvaziar a estrutura, transferir estoque, interromper temporariamente serviços e garantir destino seguro aos moradores ou trabalhadores.
- A demolição não deve apagar silenciosamente recursos, objetos, memórias ou eventos associados.
- Estruturas históricas podem permanecer como ruínas ou marcos, mas qualquer efeito sobre turismo, identidade ou felicidade precisa de uma regra própria antes de ser apresentado como funcionalidade.

## Interface e explicação

Ao selecionar uma construção, a interface deve mostrar, conforme os dados existentes:

- função atual e estado de conservação;
- capacidade e ocupação/estoque;
- necessidades que justificam manutenção, adaptação ou mudança;
- alternativas conhecidas pela comunidade;
- conhecimento, materiais, ferramentas, mão de obra e tempo necessários;
- consequências previstas, incluindo interrupções e perda de capacidade;
- progresso da obra e motivo de impedimentos;
- histórico de reformas, mudanças de função e acontecimentos relevantes.

A interface deve distinguir claramente:
- opção conhecida pela comunidade;
- opção tecnicamente possível;
- opção viável com os recursos atuais;
- proposta aguardando decisão;
- obra em andamento;
- transformação concluída.

Não apresentar uma alternativa como disponível quando faltar requisito. Não inventar causas ou previsões que a simulação não consiga sustentar.

## Implementação incremental sugerida

1. **Auditoria do sistema atual:** mapear tipos de construção, condição, capacidade, estoque, manutenção, seleção, demolição e saves. Identificar o que já existe antes de propor novas abstrações.
2. **Explicação do ciclo atual:** exibir função, condição e necessidades confirmadas sem alterar regras.
3. **Manutenção funcional:** testar efeitos graduais de condição apenas onde já existirem dados e mecanismos suficientes.
4. **Primeira adaptação controlada:** escolher uma estrutura e um caso de conversão pequeno, com requisitos e migração de conteúdo explícitos.
5. **Reaproveitamento de materiais e memória:** introduzir desmontagem e registro histórico com testes de perdas, persistência e determinismo.
6. **Especialização econômica:** adicionar depósitos especializados apenas quando produção, comércio e logística criarem demanda observável.
7. **Autonomia:** permitir propostas e execução pelos agentes somente depois de a escolha de trabalho, planejamento, transporte e capacidade operacional serem confiáveis.

Cada etapa deve ter testes de domínio, save/load, determinismo, explicação de impedimentos e compatibilidade 2D/3D. Não implementar todo o sistema de uma vez.

## Fora do escopo desta especificação

- Transformação automática de todas as construções por idade.
- Upgrade gratuito ou instantâneo.
- Desbloqueio de edifícios apenas pelo calendário.
- Efeitos históricos, culturais, turísticos ou econômicos sem mecanismos simulados.
- Cadeias de produção e materiais avançados sem conhecimento, infraestrutura e tecnologia correspondentes.

## Relação com outros documentos

Esta especificação complementa:
- `docs/ECOSYSTEM_PRINCIPLES.md` — interdependência e causalidade entre sistemas;
- `docs/ORGANIC_PROGRESSION.md` — maturação, conhecimento, necessidade e disponibilidade;
- `docs/AUTONOMOUS_BEHAVIOR_SYSTEM.md` — autonomia e limites dos habitantes;
- `docs/ISLAND_ECOSYSTEM.md` — ambiente e recursos;
- `docs/ECONOMY.md` — produção, comércio e logística;
- `docs/UI_UX.md` — seleção e explicação das construções.

