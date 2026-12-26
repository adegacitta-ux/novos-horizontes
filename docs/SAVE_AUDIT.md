# Auditoria do sistema de salvamento

## Escopo e método

Auditoria documental do sistema de persistência na branch `chore/versioning`. Foram lidos:

- `src/Infrastructure/SaveFile.cs`
- `src/Infrastructure/SaveStore.cs`
- `src/Infrastructure/GameJson.cs`
- `src/Domain/Survival/ColonySnapshot.cs`
- `src/Domain/Survival/Colony.Snapshot.cs`
- `src/Domain/Survival/GameTime.cs`
- `src/Domain/Survival/Colony.cs`
- `tests/Domain.Tests/Infrastructure/SaveFileTests.cs`
- `tests/Domain.Tests/Infrastructure/SaveStoreTests.cs`
- `docs/ARCHITECTURE.md`
- `docs/VERSIONING.md`
- `docs/TECHNICAL_NOTES.md`

A auditoria original foi estática: os arquivos foram inspecionados, mas nenhum build, teste automatizado ou ensaio de migração foi executado. As conclusões abaixo descrevem o código e a cobertura encontrada naquele momento, não certificam seu comportamento em execução. A implementação posterior da identidade de conteúdo está registrada na seção final.

## Resumo executivo

O projeto já possui versionamento explícito do formato de save e migrações encadeadas. O formato atual é **schema 3**, independente da versão pública do jogo (**0.27.0**). Há recuperação por backup, slots manuais e rotação de autosaves.

A lacuna principal não é a ausência de um schema: é a ausência de proveniência do conteúdo com que a campanha foi criada e atualizada. O envelope não registra versão pública, SHA/build, identificador de conteúdo ou versão dos dados de regras/mapa. O snapshot guarda a seed climática e o minuto da partida, mas o mapa, as regras e o cenário são fornecidos externamente ao reconstruir a colônia. Portanto, um save pode ser estruturalmente legível e ainda ser carregado sob regras ou conteúdo diferentes, sem que o arquivo identifique essa diferença.

Também há uma lacuna de evidência: a migração v2→v3 existe no código, mas os testes de infraestrutura encontrados não contêm um teste explícito dessa migração nem fixtures históricas independentes.

## 1. Formato e versão atuais

### Fatos observados

- `SaveFile.CurrentVersion` é `3`.
- O envelope JSON tem dois campos obrigatórios: `version` e `game`.
- `game` contém a serialização de `ColonySnapshot`.
- A serialização usa nomes camelCase, enums como strings, ignora comentários na leitura e omite propriedades nulas na escrita.
- Versões 1 e 2 são aceitas e convertidas para o modelo atual; versões diferentes de 1, 2 ou 3 são rejeitadas.
- A versão pública do jogo, configurada em `project.godot`, é `0.27.0`. Ela não é usada como versão do schema de save.

### Interpretação

A separação entre versão pública e schema já existe na implementação, embora ainda não haja uma política documental completa de compatibilidade por campanha.

O número 3 deve continuar sendo tratado como versão do formato persistido, não como versão do jogo nem como número de build.

## 2. Migrações existentes

### v1 → v2 → v3

A leitura da versão 1 executa duas transformações encadeadas:

1. Converte construções `Shelter` em `Tent`, atribui proprietários a partir das pessoas e atualiza eventos que referenciam o abrigo.
2. Aplica a conversão de idade implementada para a transição v2→v3.

### v2 → v3

A migração ajusta a contagem usada para idade quando a duração do ano de vida mudou de 3 para 12 dias. O código calcula o tempo vivido e atualiza `AgeFromDay` para preservar a idade e a fração do ciclo já vivida, considerando também o dia da morte quando aplicável.

### Limites da evidência

- O código contém a migração v2→v3.
- Os testes de `SaveFileTests` cobrem a conversão de abrigos da versão 1, mas não foi encontrado teste explícito e isolado para a migração v2→v3.
- O teste v1 constrói um JSON derivado da serialização atual por substituições. Ele cobre o caso de abrigo, mas não equivale a uma fixture histórica completa e independente de um save v1 real.
- Não foram encontrados, na pasta de testes de infraestrutura inspecionada, arquivos de fixture versionados que representem saves reais de cada schema anterior.

**Recomendação:** adicionar fixtures imutáveis e representativas para v1, v2 e v3, especialmente uma fixture v2 que valide nascimento, idade, fase de vida e pessoas falecidas. A fixture deve ser mantida como dado de teste, não gerada a partir do serializador atual, para evitar que uma alteração futura reescreva inadvertidamente a referência histórica.

## 3. Conteúdo persistido e dependências externas

### O que o snapshot guarda

O `ColonySnapshot` guarda, entre outros dados:

- `ScenarioId`;
- `Seed`, descrita no código como semente do clima;
- `Minute`, o total de minutos do relógio do jogo;
- acampamento, estoque, pessoas, visitantes, ausentes, construções, fontes, ferramentas, animais, eventos, decisões, relações, sucessão, negócios, contas e demais estados da partida.

O relógio do jogo avança em minutos. `GameTime.TotalMinutes` é o total de minutos desde a meia-noite do primeiro dia. Isso não é um contador de ticks independente: embora a simulação avance um minuto por tick, o campo persistido representa o tempo do jogo e não declara um contrato de `tickCount`.

### O que não está no envelope

Não foram observados campos de proveniência como:

- `saveId`;
- `createdWithBuild` ou `lastWrittenBuild`;
- SHA do commit;
- versão pública do jogo;
- `contentTag` ou versão dos dados de conteúdo;
- versão identificada de regras, mapa ou cenário.

A seed climática e o relógio estão dentro de `game`, não como metadados independentes do envelope.

### Dependências externas

A reconstrução usa `Colony.FromSnapshot(rules, map, snapshot, scenario)`. O snapshot contém `ScenarioId`, mas regras e mapa são passados como argumentos externos; o cenário também pode ser fornecido para completar fontes, ferramentas e animais que não existiam em saves antigos.

Isso significa que o formato do save, por si só, não identifica exatamente o conjunto de regras, mapa e cenário usado na campanha. A validação atual verifica diversas invariantes do snapshot em relação ao mapa recebido, mas não comprova que o conteúdo recebido seja o mesmo conteúdo com que a campanha foi criada.

**Risco:** compatibilidade estrutural do JSON não garante continuidade semântica da simulação. Alterações de balanceamento, regras, conteúdo do mapa ou cenário podem alterar uma campanha carregada mesmo sem exigir mudança no schema.

## 4. Campos ausentes e valores padrão

O snapshot contém diversos campos opcionais ou inicializados com defaults para acomodar saves anteriores. Exemplos documentados no código incluem:

- seed padrão zero;
- ferramentas e animais nulos em saves anteriores a esses sistemas;
- energia padrão cheia em saves anteriores ao cansaço;
- stress e lazer com valores padrão;
- aptidões ausentes completadas a partir do cenário;
- crônica ausente reconstruída a partir dos fatos registrados;
- termos de liderança ausentes preenchidos com a liderança do fundador.

A documentação de arquitetura afirma que alguns campos novos com defaults seguros não exigem incremento do schema. O código confirma que existem defaults e caminhos de preenchimento, mas **default de desserialização não é, isoladamente, prova de compatibilidade**.

Antes de manter o schema, cada campo novo deve ser avaliado quanto a:
- se o default reproduz uma condição válida e coerente para saves antigos;
- se o campo altera regras, decisões futuras ou resultados acumulados;
- se o preenchimento depende de conteúdo externo mutável;
- se a ausência pode ser distinguida de um valor legítimo igual ao default;
- se há teste com fixture anterior e teste de round-trip.

Se a interpretação dos dados persistidos mudar ou se a migração for necessária para manter invariantes, a versão do schema deve avançar.

## 5. Gravação, backup e recuperação

### Fatos observados

- A gravação cria o diretório, escreve primeiro em um arquivo `.tmp`, move o save anterior para `.bak` e depois move o temporário para o caminho principal.
- A leitura tenta o arquivo principal e pode recorrer ao backup quando ocorre `FormatException` ou `FileNotFoundException`, desde que o backup exista.
- `Exists` considera tanto o arquivo principal quanto o backup.
- O armazenamento tem cinco slots manuais: `partida`, `partida-2` até `partida-5`.
- Há três autosaves por seed/partida e a rotação mantém autosaves para até cinco partidas.
- A limpeza automática remove grupos antigos de autosaves; não remove slots manuais.
- A listagem representa saves ilegíveis com `Game = null`.

### Limites e recomendações

O mecanismo de backup é uma proteção útil, mas não deve ser descrito como garantia absoluta contra qualquer falha de energia, falha de disco ou interrupção do processo. O código não demonstra, por si só, durabilidade em disco nem cobre todos os tipos de exceção na recuperação.

Recomenda-se testar explicitamente:
- falha/interrupção entre escrita do temporário, rotação do backup e substituição do arquivo principal;
- arquivo principal ausente, corrompido e backup corrompido;
- comportamento quando o temporário antigo permanece após uma falha;
- preservação do backup durante uma migração que falhe.

A migração atual ocorre durante a leitura/parsing; não foi observado que a leitura regrave automaticamente o arquivo no schema atual. Assim, não documentar a leitura de um save antigo como conversão persistida até que exista esse comportamento.

## 6. Matriz de compatibilidade recomendada

A classificação deve manter separadas duas dimensões:

### Compatibilidade estrutural

- **Save-compatible:** o save é lido sem conversão estrutural.
- **Requires migration:** há conversão determinística do formato antes de reconstruir a partida.
- **Incompatible:** não há leitura/migração suportada ou a integridade não pode ser preservada.

### Impacto na campanha

- **Sem ressalva conhecida:** não há alteração semântica relevante identificada.
- **Save-compatible com ressalva:** o arquivo abre, mas a simulação ou o conteúdo pode produzir resultados diferentes.
- **Impacto ainda não avaliado:** não há evidência suficiente para afirmar preservação do comportamento.

As dimensões não devem ser colapsadas. Uma migração estrutural pode ser bem-sucedida e, ainda assim, a campanha ter ressalvas semânticas. Da mesma forma, uma alteração de balanceamento pode manter o schema intacto, mas alterar o futuro da campanha.

A versão pública PATCH/MINOR/MAJOR é uma decisão de release separada. Não deve ser usada como substituto dessa matriz.

## 7. Lacunas priorizadas

| Prioridade | Lacuna | Consequência | Próxima ação recomendada |
| --- | --- | --- | --- |
| Alta | Não há identidade de conteúdo/regras/mapa no save | Não é possível identificar com precisão o conteúdo de origem da campanha | Persistir a tag somente após definir UX e política de compatibilidade |
| Alta | Não há fixture histórica v2 nem teste explícito v2→v3 | Migração de idade importante sem evidência automatizada específica encontrada | Criar fixtures v1/v2 e testes de migração com casos vivos e falecidos |
| Alta | Defaults são usados sem matriz explícita de compatibilidade por campo | Campo ausente pode ser aceito sem avaliação semântica suficiente | Documentar cada campo retrocompatível e seu teste |
| Média | Não há proveniência de build/commit no save | Diagnóstico de campanha e reprodução ficam limitados | Avaliar metadados opcionais de build, sem acoplar o schema à versão pública |
| Média | Recuperação por backup não cobre todos os cenários de falha demonstrados por testes | Robustez do ciclo de escrita não está totalmente caracterizada | Adicionar testes de falha e documentar limites |
| Média | `Minute` não é um `tickCount` explícito | Pode haver confusão ao comparar simulações/replays | Preservar a semântica atual; só criar contador separado se houver requisito real |

## 8. Decisões recomendadas antes de alterar o código

1. **Manter o schema 3 por enquanto.** A auditoria não encontrou evidência de uma alteração de formato que exija imediatamente schema 4.
2. **Não adicionar todos os metadados propostos de uma vez.** A identidade de conteúdo foi especificada e implementada em memória; a persistência deve aguardar avaliação de UX e compatibilidade.
3. **Não usar `contentTag` como substituto de `schemaVersion`.** Um identifica conteúdo; o outro identifica estrutura persistida.
4. **Não chamar `Minute` de `tickCount`.** São conceitos próximos no fluxo atual, mas o campo representa tempo de jogo.
5. **Criar fixtures históricas e cobertura da migração v2→v3 antes de declarar a política de migração validada.**
6. **Manter a versão pública `0.27.0` independente do schema 3.**
7. **Não prometer modo legado somente leitura, migração reversível ou determinismo entre versões** sem implementação e testes que sustentem essas garantias.

## Decisão posterior: identidade de conteúdo

A especificação está em [CONTENT_IDENTITY.md](CONTENT_IDENTITY.md). Desde o commit `e62a0c5`, o runtime calcula a identidade SHA-256 normalizada dos arquivos de regras, cenário e mapa efetivamente referenciado e a disponibiliza em `GameData.Content`. O carregador usa o mesmo caminho de mapa que foi incluído no cálculo.

A implementação cobre cálculo em memória e testes automatizados adicionados para estabilidade, mutação de cada arquivo, ordenação canônica, normalização de CRLF/BOM, preservação de quebras finais, UTF-8 inválido, arquivo ausente e caminhos que escapam da raiz. **Esses testes ainda não foram executados neste ambiente.**

O envelope do save e `SaveFile.CurrentVersion = 3` permanecem intocados. Saves existentes continuam sem proveniência de conteúdo; a política de interface para conteúdo divergente ou ausente permanece pendente.

## Conclusão

A persistência atual tem uma base funcional de versionamento e migração, e a identidade de conteúdo já está disponível no contexto de carregamento em memória. Ainda não há rastreabilidade de conteúdo gravada no save, nem evidência executada dos novos testes ou da migração histórica v2→v3. A próxima decisão de produto é definir a UX de divergência antes de alterar o envelope.

Nenhuma alteração no formato de produção do save foi feita nesta etapa. O código de identidade foi implementado, mas build e testes ainda não foram executados.
