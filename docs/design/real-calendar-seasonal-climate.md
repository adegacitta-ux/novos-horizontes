# Calendário gregoriano e clima sazonal gradual

## Decisão de produto

- Calendário gregoriano completo, com 12 meses, duração real dos meses e regra de ano bissexto.
- A partida começa em 1º de janeiro do ano 1 do calendário da partida.
- Clima subtropical no hemisfério sul.
- Estações meteorológicas de referência:
  - verão: dezembro a fevereiro;
  - outono: março a maio;
  - inverno: junho a agosto;
  - primavera: setembro a novembro.
- A estação é uma referência ecológica/climática, não um interruptor visual. Temperatura, chuva, vegetação, iluminação e neve devem evoluir continuamente.

## Diagnóstico do baseline

- `GameTime` guarda minutos desde o início da partida e expõe apenas dia/hora/minuto: `src/Domain/Survival/GameTime.cs`.
- `GameRules.DaysPerYear` e `DaysPerSeason` derivam ano e estação de um calendário abstrato: `src/Domain/Rules/GameRules.cs`.
- `data/rules/survival.json` define atualmente `daysPerYear: 12`; os comentários e regras de sucessão usam 12 dias por ano de vida.
- `Colony.Climate.cs` já usa interpolação suave (`Smooth`) entre temperaturas sazonais, mas a duração é calculada como quatro blocos iguais de `DaysPerSeason`.
- `Colony.Weather.cs` usa a estação diária para probabilidades de chuva e anuncia a mudança às 09:00. A chuva é determinística por seed e dia.
- O save guarda `Minute` como minutos absolutos; a conversão da data pode ser derivada sem adicionar estado redundante.

## Arquitetura proposta

### 1. Data civil

Adicionar à abstração de tempo propriedades derivadas:
- `Year`, `Month`, `DayOfMonth`, `DayOfYear`;
- `IsLeapYear` e duração do mês;
- formatação localizada da data para a interface.

Usar calendário gregoriano proléptico, sem ano zero, e tratar 29 de fevereiro. Manter `TotalMinutes` como representação persistida para não duplicar estado no save.

### 2. Separar calendário civil de regras ecológicas

Não usar `DaysPerYear / 4` para determinar as estações. Definir limites sazonais por mês/dia e um cálculo de posição anual contínua que considere 365/366 dias. A estação pública será obtida pela data; as curvas climáticas usarão posição contínua e interpolação suave ao redor dos limites.

A ilha começa em verão em 1º de janeiro. O ciclo sazonal atravessa dezembro/janeiro sem salto e sem reiniciar a temperatura no Ano Novo.

### 3. Transições climáticas

- Temperatura média: interpolação contínua entre pontos sazonais, mantendo o ciclo diário e variação determinística por seed.
- Chuva: probabilidade diária interpolada entre valores sazonais, em vez de trocar abruptamente no primeiro dia da estação.
- Vegetação e crescimento: migrar multiplicadores sazonais para fatores contínuos ou janelas de transição; evitar troca visual em um único dia.
- Iluminação: duração do dia e horários de nascer/pôr do sol calculados gradualmente pela latitude/clima escolhido, com parâmetros ajustáveis.
- Neve: continuar acumulando/derretendo por temperatura e precipitação, mas validar com o ciclo anual completo de 365/366 dias.
- UI: mostrar data civil completa; efeitos de ambiente devem refletir transições graduais, não apenas rótulos de estação.

### 4. Migração de regras de sobrevivência e idade

Aumentar o ano de jogo de 12 para 365/366 dias muda radicalmente o significado de prazos atualmente expressos em dias. Antes de alterar os dados, classificar cada prazo:
- duração civil (ex.: idade, expectativa de vida, anos até sucessão): converter para ano gregoriano de 365/366 dias;
- duração de gameplay (ex.: desafio inicial, chegada de visitantes, ritmo de consumo): manter em dias de jogo;
- duração sazonal (ex.: metas de inverno, crescimento): calcular pela duração real da estação/data.

`SuccessionRule.DaysPerYearOfLife` precisa deixar de duplicar uma constante divergente ou acompanhar o calendário civil. Não aplicar uma multiplicação global de 365 em todos os campos.

### 5. Compatibilidade de saves

Como o save atual guarda minutos absolutos e os saves antigos foram produzidos sob o calendário comprimido de 12 dias/ano, a interpretação da data mudará se apenas a regra for alterada. Definir versão explícita de calendário no save ou uma migração determinística antes de ativar o calendário novo. Preservar idade, eventos e prazos históricos; não reinterpretar silenciosamente partidas existentes.

## Critérios de aceite

1. Datas cobrem corretamente todos os meses e dias.
2. Fevereiro tem 29 dias nos anos divisíveis por 4, exceto séculos não divisíveis por 400.
3. 31 de dezembro avança para 1º de janeiro do ano seguinte; 28/29 de fevereiro avança corretamente.
4. 1º de janeiro está no verão; março no outono; junho no inverno; setembro na primavera; dezembro no verão.
5. Temperatura média e probabilidade de chuva não apresentam degraus artificiais nos limites sazonais nem no Ano Novo.
6. A curva sazonal permanece contínua ao longo de um ano comum e bissexto e é determinística para a mesma seed.
7. Neve acumula e derrete gradualmente e o estado após save/load equivale ao estado da simulação contínua.
8. Idade, sucessão e regras de gameplay mantêm seus significados após migração.
9. Saves existentes têm migração explícita e testes de compatibilidade.
10. Testes de domínio, interface e exportação passam no head exato.

## Sequência de implementação

1. Implementar e testar calendário gregoriano em `GameTime`, sem mudar ainda a interpretação dos saves.
2. Implementar `SeasonOf` por datas do hemisfério sul e uma curva anual contínua.
3. Atualizar clima e chuva para transições graduais e validar o ciclo anual.
4. Migrar crescimento/vegetação e iluminação.
5. Implementar migração versionada de saves e revisar regras de idade/sucessão.
6. Atualizar UI e executar a matriz completa de CI/exportação.

## Limite deste documento

Este PR registra a especificação e a ordem segura de implementação. Não altera ainda o calendário executável, as regras de sobrevivência nem a interpretação dos saves.
