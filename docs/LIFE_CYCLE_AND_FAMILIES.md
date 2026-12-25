# Ciclo de vida, envelhecimento e famílias

## Objetivo

A passagem do tempo deve produzir envelhecimento, relações e gerações de forma coerente. Estações são ciclos ambientais, não anos de vida. Esta especificação registra a direção de design e não afirma que todas as mecânicas já existam.

## 1. Unidade de tempo e envelhecimento

- Cada personagem envelhece um ano por ano completo do calendário do jogo, não um ano a cada estação.
- A idade deve avançar individualmente, de acordo com a data de nascimento/aniversário simulada. Se a implementação atual não tiver datas individuais, usar uma regra determinística de aniversário equivalente, sem aplicar quatro anos por ano.
- A passagem de estação continua afetando clima, alimento, saúde, trabalho, humor e reprodução conforme os sistemas existentes, mas não concede automaticamente um ano de idade.
- O calendário atual tem quatro estações e doze dias de jogo por ano; qualquer ajuste da unidade de idade precisa respeitar essa escala e ser explícito no código e na interface.
- Não envelhecer personagens várias vezes por recarregar, pausar, mudar velocidade ou processar o mesmo marco sazonal. Save/load deve preservar aniversário e idade.

## 2. Ciclo de vida

A sociedade deve poder representar fases de vida coerentes — infância, adolescência, vida adulta e velhice — quando as mecânicas correspondentes forem implementadas.

Cada fase pode afetar necessidades, dependência de cuidadores, educação/aprendizado, capacidade de trabalho, autonomia, relações e saúde. Idades-limite, fertilidade, expectativa de vida e taxas não devem ser inventadas: precisam de decisão de design e validação de balanceamento antes de implementação.

Crianças não são trabalhadores adultos em miniatura. A participação delas na comunidade deve ser compatível com idade, segurança e regras futuras de educação e cuidado.

## 3. Relacionamentos e formação de famílias

- Amizade não implica automaticamente atração ou compatibilidade romântica.
- Um relacionamento depende de reciprocidade e de experiências/interações registradas; o jogador não deve formar casal simplesmente clicando em um rosto.
- Preferências, personalidade, contexto, proximidade e história podem influenciar relações, sem determinar resultados inevitáveis.
- Casais podem ter vínculos, conflitos, afastamentos e reconciliações quando houver mecânicas que sustentem esses estados.
- Casamento, quando existir, é uma possibilidade social/cultural e não um requisito universal para formar família.
- Parentalidade envolve cuidado, tempo, abrigo, alimentação, vínculos e custos reais para a família e a comunidade.
- Filhos herdam identidade própria; aptidões e relações não devem ser cópias automáticas dos pais.

## 4. Gerações e continuidade

Nascimento, crescimento, envelhecimento e morte devem afetar população, famílias, trabalho, conhecimento, relações, herança e sucessão de forma causal. A morte de um personagem não apaga sua história: memórias e vínculos podem permanecer na Crônica e influenciar os vivos quando houver estado correspondente.

A sucessão do fundador continua seguindo as regras de `SUCCESSION_AND_LEGACY.md`; a existência de filhos não deve garantir automaticamente que sejam adultos, elegíveis ou adequados para assumir.

## 5. Interface e explicação

A interface deve comunicar claramente:
- idade atual e, quando útil, fase de vida;
- aniversário ou passagem de idade, sem confundir estação com ano;
- vínculos familiares confirmados e relações recíprocas;
- necessidades de cuidado e dependência, quando simuladas;
- acontecimentos de nascimento, crescimento, união, separação e morte apenas quando ocorrerem.

Não inventar parentesco, sentimentos, atração, gravidez ou consequências futuras. Distinguir estado confirmado de possibilidade.

## 6. Implementação e testes

Antes de alterar código, auditar a regra atual que aumenta a idade e identificar se ela é disparada por estação, ano, dia ou outro evento. Confirmar como o calendário representa o ano e como saves guardam datas e idades.

Testes mínimos:
- um personagem ganha exatamente um ano por ano completo;
- atravessar quatro mudanças de estação não adiciona quatro anos;
- pausar, acelerar, salvar/carregar ou reiniciar não duplica envelhecimento;
- personagens criados em datas diferentes fazem aniversário em momentos coerentes;
- o estado de idade permanece determinístico;
- a UI apresenta a mesma idade que o domínio;
- migração de saves antigos preserva idade e calendário sem saltos indevidos.

Não alterar parâmetros de fertilidade, expectativa de vida ou idades de transição sem decisão explícita separada.
