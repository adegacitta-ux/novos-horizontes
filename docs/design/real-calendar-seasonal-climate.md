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


## Impacto, decisões e bloqueios antes da implementação

### Decisão de idade e longevidade

A unidade de idade continua sendo **ano civil gregoriano completo**, não um bloco abstrato de dias. Portanto, com a nova regra:
- a idade atual de uma pessoa deve ser preservada na migração;
- depois da migração, um aniversário ocorre após um ano civil (365 ou 366 dias, conforme as datas);
- `MinLifespan: 62` e `MaxLifespan: 74` passam a significar 62–74 anos civis;
- um fundador de 32 anos continua com 32 anos no carregamento e, se não morrer por outra causa, terá aproximadamente 30–42 anos civis restantes. A longevidade total equivale a cerca de 22.630–27.010 dias, acrescida dos dias bissextos aplicáveis.

Isto alonga o ritmo de envelhecimento/sucessão em aproximadamente 30,4 vezes em dias de jogo em comparação com o calendário comprimido atual. É uma mudança deliberada de ritmo, não uma consequência técnica neutra. Não se deve reduzir `MinLifespan`/`MaxLifespan` automaticamente para compensar: isso destruiria o significado de idade em anos civis. O ritmo de sucessão deve ser reavaliado como balanceamento de produto antes do lançamento.

### Inverno e duração sazonal

O inverno passa de 3 dias abstratos para aproximadamente 92 dias no hemisfério sul (junho–agosto; a duração exata depende do ano e dos limites adotados). A reserva de comida, lenha e roupas não pode simplesmente conservar os alvos atuais: o consumo sazonal acumulado, a capacidade de armazenamento, a produção e o tempo de preparação precisam ser balanceados para uma estação de cerca de três meses. A janela de preparação deve ser medida em semanas/dias de calendário e não permanecer implicitamente em três dias.

### Recalibração de taxas e prazos

Antes de alterar `DaysPerYear`, cada regra expressa em dias/minutos deve ser inventariada e classificada, com proprietário, comportamento atual e comportamento-alvo:
1. **Tempo civil:** idade, longevidade, aniversários e marcos definidos em anos. Converter para calendário gregoriano.
2. **Sazonal/ecológico:** crescimento de frutos/peixes/árvores, regeneração, alimentação de animais no inverno, neve, desgaste climático e reservas. Recalibrar por estação/ano ou por unidade de tempo real; não multiplicar indiscriminadamente.
3. **Ritmo de gameplay:** missão inicial, chegada de visitantes, desbloqueios, prazos de tarefas, ciclos de decisão, consumo e produção. Preservar a cadência desejada em dias/minutos de jogo ou redesenhar explicitamente.
4. **Histórico/telemetria:** datas de eventos, ledger, aniversários, registros e prazos persistidos. Preservar a ordenação e o significado histórico com conversões explícitas.

Exemplo de risco: manter crescimento diário e ampliar a estação de 3 para ~90 dias produz até 30 vezes mais crescimento por estação. Manter consumo diário durante um inverno de ~90 dias também exige reservas muito maiores. A unidade de cada campo deve ser comprovada no código antes de qualquer ajuste.

### Migração de saves e versão

A versão atual do formato é 20. A ativação do novo significado civil exige **SaveFile.CurrentVersion 21** e uma migração explícita testada; não basta alterar a interpretação de `Minute` silenciosamente.

Política proposta:
- preservar `Minute` como minutos absolutos decorridos desde o início da partida; o novo calendário deriva a data civil a partir desse contador e da âncora 1º de janeiro;
- preservar a idade completa no instante da migração, convertendo os campos de referência de idade (`BirthDay`/`AgeFromDay`) para a nova escala civil; o fundador de 32 anos permanece com 32;
- manter os dias históricos absolutos dos eventos/ledger e converter individualmente apenas campos cuja semântica dependa de ano/estação; não multiplicar todos os campos `Day` por 365/12;
- classificar e migrar explicitamente cada prazo persistido afetado, inclusive visitantes, sucessão, inverno, agricultura, animais, construções, registros e avisos;
- testar que abrir e salvar novamente não converte duas vezes, e que a migração é determinística.

A conversão de idade não pode ser definida isoladamente: precisa de uma matriz de todos os campos persistidos que guardam dia/ano, pois a idade já tem uma migração histórica específica na versão 2 e não se pode sobrescrever esse comportamento.

### Impacto e plano de testes

Os testes atuais contêm dependências explícitas do calendário de 12 dias. Evidência já localizada:
- `tests/Domain.Tests/Survival/WeatherTests.cs`: estações nos dias 1, 4, 9, 12 e 13 e anos nos dias 1, 12, 13, 24 e 25;
- `tests/Domain.Tests/Survival/ClimateTests.cs`: `HoursPerYear = 12 * 24`, ciclos anuais e neve;
- `tests/Domain.Tests/Survival/WinterTests.cs`: inverno começa no dia 10 e primavera no dia 13;
- `tests/Domain.Tests/Survival/AgingTests.cs` e `tests/Domain.Tests/Succession/LifeCourseTests.cs`: idade, fases e longevidade em 12 dias por ano;
- `src/Infrastructure/SaveFile.cs`: formato 20 e migração de idade existente de saves versão 2 (3 dias/ano) para 12 dias/ano.

Esta lista é evidência de dependências, **não uma contagem completa** dos testes afetados. Antes da implementação, executar uma busca automatizada por `DaysPerYear`, `DaysPerSeason`, `DaysPerYearOfLife`, limites de dia, expectativas de estação e constantes de 12/3/9/10/13 em todos os projetos de teste; classificar os resultados e registrar contagens por categoria. Não presumir que todos os 756 testes quebrarão, nem que só os testes listados serão afetados.

### Ordem revisada e gates

A sequência anterior era prematura ao deixar a migração de save para depois da curva climática. A ordem segura passa a ser:
1. inventariar todos os consumidores de calendário, prazos e taxas, e estabelecer a linha de base de testes;
2. fechar as decisões de balanceamento (vida/sucessão, duração e preparação do inverno, taxas ecológicas e ritmo de gameplay);
3. implementar o calendário gregoriano puro em `GameTime`, com testes de meses, bissextos e limites, sem mudar ainda a interpretação de saves;
4. implementar e testar a migração versionada 20→21, incluindo idade e todos os campos persistidos classificados, antes de ligar o novo calendário às regras de simulação;
5. adaptar estações e curva contínua de clima/chuva;
6. recalibrar vegetação, animais, consumo, construção, armazenamento, iluminação e demais taxas afetadas;
7. atualizar UI, revisar testes e executar CI completa no head exato.

**Gate de implementação:** nenhum PR que altere o calendário de produção deve ser aberto/mergeado enquanto a matriz de impacto, a política de migração e a linha de base de testes não estiverem completas. A mudança é uma migração de domínio e balanceamento, não uma alteração isolada em `GameTime`.


### Decisão de produto: idade civil e remoção de DaysPerYearOfLife

**Decisão aprovada para o desenho do calendário:** `SuccessionRule.DaysPerYearOfLife` não será fixado em 365. Um ano civil gregoriano tem 365 ou 366 dias, portanto um contador fixo criaria divergência de aniversários, longevidade e sucessão nos anos bissextos. O campo, como contador fixo de dias por ano, será removido/substituído por operações do calendário civil: calcular idade por datas e somar/subtrair anos civis com regra explícita para 29 de fevereiro. `MinLifespan`, `MaxLifespan`, `YouthFrom`, `AdultFrom` e `ElderFrom` continuam expressos em anos completos, não em dias.

A justificativa é preservar o significado de produto de idade e longevidade: uma pessoa envelhece por aniversário civil, e não por uma aproximação de 365 dias; sucessão e fases da vida precisam concordar com a data apresentada ao jogador. Isso também evita acumular erro ao longo de décadas simuladas. A decisão implica que a migração 20→21 reconstrua referências de nascimento usando operações de calendário, preserve a idade completa na data da migração e trate explicitamente nascidos em 29 de fevereiro e pessoas falecidas.

Na migração 20→21, BirthDay/AgeFromDay não serão multiplicados por 365/12. Para cada pessoa, calcular a idade completa na data antiga de migração, construir a data de nascimento equivalente subtraindo essa idade civil da nova data atual (incluindo regra para nascidos em 29/02), e gravar a referência na escala/data civil nova. Preservar também o dia de falecimento para pessoas que já morreram. A migração antiga v2→v20 permanece responsável por converter saves históricos de 3 para 12 dias/ano antes da nova conversão; o pipeline de parse precisa garantir que cada etapa rode uma única vez.

### Contagem de dependências de teste já verificadas

Foi feita leitura direta de oito arquivos de teste que contêm referências ao calendário/estações. Eles somam **50 métodos de teste** no total:
- WeatherTests: 6
- ClimateTests: 5
- WinterTests: 4
- AgingTests: 8
- LifeCourseTests: 5
- ColdNightTests: 11
- NeedsTests: 6
- ConsumptionTests: 9

**50 é a quantidade de métodos nos oito arquivos, não a quantidade comprovada de testes que serão alterados.** Há referências explícitas a DaysPerYear, DaysPerSeason, DaysPerYearOfLife, ano de 12 dias, limites sazonais e datas de inverno. Uma contagem exata dos casos afetados exige classificar individualmente os métodos e ampliar a busca para todos os arquivos de teste; não se deve usar 50 como estimativa de quebra.
