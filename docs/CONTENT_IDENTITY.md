# Identidade de conteúdo

## Estado desta especificação

**Status: implementada no cálculo e no carregamento em memória; ainda não gravada nos saves.**

Esta especificação define como identificar os dados que influenciam a criação e a evolução de uma campanha. A identidade fica disponível no contexto de carregamento, mas não altera `SaveFile.CurrentVersion`, não cria um `contentTag` em saves existentes e não declara compatibilidade retroativa ainda não testada.

## Objetivo

Identificar o conjunto exato de conteúdo de simulação usado por uma campanha, independentemente de:

- versão pública do jogo (`0.27.0`);
- SHA do código-fonte;
- número de build;
- versão estrutural do save (`SaveFile.CurrentVersion = 3`).

O objetivo é permitir detectar quando um save é aberto com regras, mapa ou cenário diferentes dos que estavam ativos quando a campanha foi criada ou salva pela última vez.

## O que compõe a identidade

A identidade deve cobrir todos os arquivos que influenciam o estado inicial ou a evolução determinística da campanha.

No conteúdo atual auditado, o conjunto mínimo é:

| Componente | Arquivo atual | Responsabilidade |
| --- | --- | --- |
| Regras | `data/rules/survival.json` | Balanceamento, calendário, necessidades, economia, clima e parâmetros da simulação |
| Cenário | `data/scenarios/first_landing.json` | Situação inicial, elenco, recursos, ferramentas, animais, posições e referência ao mapa |
| Mapa | `data/maps/prototype_island.txt` | Terreno e dimensões do mundo |

O mapa é resolvido a partir do diretório do arquivo de cenário, subindo para o diretório irmão `maps` e acrescentando `.txt` ao identificador `map`. O caminho final é canonicalizado e precisa permanecer dentro da raiz `data`. O identificador do mapa não pode ser absoluto nem conter separadores de diretório. Arquivo ausente ou caminho inválido causa falha explícita; não há fallback para outro mapa.

Quando novos dados externos passarem a influenciar a simulação — por exemplo, tabelas de tecnologia, recursos, geração procedural, eventos ou definições de entidades — eles deverão entrar no conjunto de conteúdo. A lista deve acompanhar as dependências reais de carregamento, não ser uma lista arbitrária de todos os assets do jogo.

### Fora do escopo inicial

Não incluir automaticamente texturas, sprites, áudio, modelos, shaders ou elementos exclusivamente visuais. Esses arquivos só entram na identidade de conteúdo se passarem a alterar regras, colisões, navegação, resultados ou qualquer outro estado relevante da simulação.

## Algoritmo de identidade

A versão `content-v1` é explícita e reproduzível:

1. Ler cada arquivo incluído como bytes e decodificá-lo como UTF-8 estrito. UTF-8 inválido causa falha explícita.
2. Remover somente um BOM UTF-8 inicial (`EF BB BF`), se presente.
3. Converter somente pares `CRLF` (`\\r\\n`) em `LF` (`\\n`). Preservar `LF` existentes, `CR` isolados, espaços, linhas em branco finais e todas as quebras de linha finais. Não aparar nem reformatar o conteúdo.
4. Codificar o texto normalizado em UTF-8 sem BOM e calcular SHA-256 individual.
5. Normalizar o caminho relativo para separadores `/`, sem prefixo local ou absoluto.
6. Ordenar as entradas pelo caminho normalizado, em ordem ordinal crescente.
7. Montar um manifesto UTF-8 sem BOM com uma linha por entrada, no formato `caminho<TAB>sha256<LF>`. Não incluir timestamp, branch, caminho absoluto ou metadados de máquina.
8. Calcular SHA-256 dos bytes do manifesto.
9. Expor a identidade composta como `content-v1:<64 caracteres hexadecimais minúsculos>`.

Exemplo ilustrativo (não é um valor real do repositório):

```text
content-v1:0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef
```

O prefixo `content-v1` identifica a versão do algoritmo/manifesto, não a versão pública do jogo nem a versão do schema de save.

A identidade composta muda quando:
- o conteúdo normalizado de um arquivo incluído muda;
- um arquivo é adicionado ou removido do conjunto;
- o caminho relativo de um arquivo muda;
- o algoritmo de composição muda e sua versão é incrementada.

A identidade não muda apenas porque o código C# mudou, desde que os arquivos de conteúdo incluídos permaneçam idênticos. O SHA do commit/build cobre a proveniência do código.

## Manifesto e fonte de verdade

O cálculo atual recebe a raiz de conteúdo, o caminho relativo do cenário e o identificador de mapa já desserializado pelo carregador. A regra é fixa em `rules/survival.json`; o cenário é o arquivo efetivamente carregado; o mapa é resolvido a partir do diretório desse cenário. O carregador usa o mesmo caminho resolvido para ler o mapa, evitando que o hash e a simulação apontem para arquivos diferentes.

Todos os caminhos são canonicalizados com `Path.GetFullPath` e validados por `Path.GetRelativePath` para permanecerem dentro da raiz de conteúdo. Caminhos absolutos indevidos, traversal para fora da raiz, identificadores de mapa com separadores, arquivos ausentes e arquivos que não sejam UTF-8 válido causam erro. Não é gerada identidade parcial.

A identidade em memória expõe:
- `Tag`: tag composta;
- `Files`: caminhos relativos canônicos e hashes individuais;
- `MapPath`: caminho resolvido que o carregador usa para ler o mapa.

## O que o save deve registrar futuramente

Quando a identidade estiver implementada e testada, o envelope do save poderá registrar metadados independentes do objeto `game`:

- `contentTag`: identidade composta do conteúdo carregado;
- opcionalmente, hashes individuais ou referência a um manifesto para diagnóstico;
- `createdWithBuild`: proveniência da build que criou o save;
- `lastWrittenBuild`: proveniência da última build que gravou o save.

A versão pública do jogo pode ser registrada para exibição e diagnóstico, mas não deve ser usada como substituto de `contentTag`.

O schema continua responsável por identificar a estrutura JSON. A identidade de conteúdo responde a outra pergunta: quais dados externos estavam ativos?

## Semântica de comparação

| Situação | Interpretação | Comportamento recomendado |
| --- | --- | --- |
| Mesmo `contentTag` | Conteúdo identificado é igual | Não há divergência de conteúdo detectada; isso não prova determinismo total do código |
| `contentTag` diferente | Ao menos um componente incluído mudou | Sinalizar conteúdo diferente; avaliar impacto e política antes de carregar |
| Tag ausente em save antigo | Proveniência não registrada | Classificar como **conteúdo não verificado**, nunca assumir que corresponde ao conteúdo atual |
| Tag desconhecida ou algoritmo não suportado | Identidade não interpretável | Não declarar equivalência; preservar o arquivo e informar a limitação |

Um `contentTag` diferente não significa automaticamente que o save seja estruturalmente incompatível. Da mesma forma, uma tag igual não prova que o código de simulação se comporta da mesma forma: para isso também importam código, ordem de execução, plataforma e eventuais fontes externas de não determinismo.

### Saves legados

Os saves atuais não possuem `contentTag`. Não é possível reconstruir com segurança o hash histórico a partir do conteúdo atual. Ao introduzir a identidade, saves sem tag devem permanecer **não verificados**.

Não preencher retroativamente uma tag atual em um save antigo durante a leitura: isso afirmaria uma proveniência que o arquivo não contém. Qualquer decisão de permitir carregamento, mostrar aviso ou criar uma cópia atualizada deve ser explícita e testada. Não sobrescrever o original só por ter sido aberto.

## Relação com versões e compatibilidade

As dimensões devem permanecer independentes:

- **Versão pública:** comunica a entrega do produto.
- **Build/SHA:** identifica código e execução de compilação.
- **Schema do save:** identifica a estrutura persistida e suas migrações.
- **Content tag:** identifica regras, cenário, mapa e demais dados de simulação incluídos.
- **Impacto na campanha:** descreve se a alteração do conteúdo muda resultados ou decisões futuras.

Exemplos:
- Alterar um texto de interface fora do conjunto de simulação não muda o `contentTag`.
- Ajustar o custo de uma construção em `survival.json` muda o `contentTag`, mas não exige necessariamente um novo schema.
- Alterar a estrutura de `ColonySnapshot` pode exigir novo schema mesmo com o `contentTag` inalterado.
- Corrigir código de simulação pode mudar o comportamento sem mudar o `contentTag`; o SHA/build permite rastrear essa diferença.
- Alterar o mapa muda a identidade mesmo se as regras e o cenário mantiverem os mesmos bytes.

## Critérios mínimos para persistência futura

1. Confirmar que o cálculo cobre todos os dados externos que influenciam a simulação.
2. Definir a experiência de carregamento para tag igual, diferente, ausente e desconhecida.
3. Só então decidir se a inclusão dos metadados exige alteração do schema do save.
4. Adicionar testes de compatibilidade e fixtures históricas antes de afirmar suporte.

## Decisões desta especificação

- A identidade é composta, não apenas o hash do arquivo de regras.
- O conteúdo inicial inclui regras, cenário e mapa efetivamente referenciado.
- O hash é calculado sobre UTF-8 normalizado: remove BOM inicial e converte CRLF para LF, preservando todos os demais caracteres e quebras finais.
- A identidade de conteúdo não será usada como número de versão pública nem como versão de schema.
- Saves sem tag serão não verificados, não retroativamente classificados como equivalentes.
- Nenhuma migração estrutural será criada apenas porque o conteúdo mudou.
- A política de aviso/bloqueio para conteúdo divergente permanece pendente de implementação e teste.

## Relação com a auditoria

A fotografia do sistema de persistência atual está em [SAVE_AUDIT.md](SAVE_AUDIT.md). A identidade já é calculada e anexada ao contexto de carregamento em memória; a gravação no envelope e a política de UX continuam pendentes.

## Contrato de carregamento e divergência (decisão documental)

Esta seção fecha o comportamento esperado antes de qualquer alteração no envelope do save ou na interface. Ela é uma especificação; **não descreve comportamento já implementado**.

### Estados de comparação

A comparação ocorre depois de ler e validar estruturalmente o envelope e calcular a identidade do conteúdo atualmente carregado, mas antes de reconstruir a colônia com regras, cenário e mapa atuais.

| Estado | Condição | Tratamento |
| --- | --- | --- |
| **Igual** | O save contém uma tag suportada igual à tag atual | Prosseguir sem aviso de divergência de conteúdo. Isso não certifica equivalência do código de simulação. |
| **Diferente** | O save contém uma tag suportada diferente da tag atual | Não carregar silenciosamente. Exibir aviso de conteúdo divergente e apresentar as opções permitidas pela política de produto. |
| **Não verificado** | O save não contém tag, como os saves legados | Informar que a proveniência do conteúdo é desconhecida. Nunca atribuir a tag atual durante a leitura. |
| **Não suportado** | A tag tem algoritmo/prefixo desconhecido ou formato inválido | Não declarar equivalência. Preservar o arquivo e informar que a identidade não pode ser interpretada. |

Uma tag diferente ou ausente **não é, por si só, erro estrutural**. A camada de compatibilidade deve manter separadas a leitura do schema e a avaliação da identidade de conteúdo. A interface não deve chamar um save de corrompido apenas por divergência de conteúdo.

### Política para cada estado

- **Igual:** carregamento normal.
- **Diferente:** exigir uma decisão explícita antes de carregar sob conteúdo atual. A decisão pode permitir uma sessão de carregamento com aviso, mas não deve reescrever automaticamente o save nem apagar sua proveniência original.
- **Não verificado:** tratar de forma conservadora como conteúdo desconhecido. Se o produto permitir carregar, a confirmação deve deixar claro que não há como comprovar o conteúdo histórico.
- **Não suportado:** não tentar reinterpretar, substituir ou remover a tag desconhecida. Preservar o arquivo original e oferecer apenas ações que não destruam dados.

A decisão de produto sobre os textos, botões e possibilidade de continuar após o aviso ainda precisa de protótipo/revisão de UX. Até essa aprovação, a regra segura é não carregar silenciosamente os estados Diferente, Não verificado ou Não suportado.

### Escrita e preservação da proveniência

O envelope futuro deverá distinguir:

- `contentTag`: identidade do conteúdo efetivamente usado para reconstruir a campanha;
- `createdWithBuild`: SHA/identificador da build que criou o save, quando disponível;
- `lastWrittenBuild`: SHA/identificador da build que gravou a última versão do save, quando disponível.

A tag não pode ser preenchida retroativamente em um save legado durante a leitura. Para saves sem tag, a primeira gravação posterior só poderá registrar a identidade atual se a sessão tiver sido carregada com uma confirmação explícita de conteúdo não verificado e a política de UX tiver definido esse comportamento. A operação deverá preservar o original por backup/cópia antes de substituir o arquivo, e o histórico de proveniência deverá deixar claro que o conteúdo anterior era desconhecido; não se pode apresentar a tag atual como se fosse a tag de criação.

Para saves com tag diferente, não substituir a tag antiga por uma nova apenas porque o usuário abriu a campanha. Se a política permitir continuar e salvar sob o conteúdo atual, isso será uma atualização de proveniência deliberada, informada ao jogador e protegida por backup. O comportamento deve ser testado para save manual, autosave, rotação e fallback de backup.

### Schema: avaliação preliminar, sem incremento decidido

A inclusão de metadados opcionais no envelope não exige automaticamente schema 4. O formato atual tem `version` e `game`; a desserialização usa `System.Text.Json`, cuja configuração e comportamento efetivo para propriedades adicionais devem ser cobertos por testes antes de depender de compatibilidade.

A decisão de schema deverá seguir estes critérios:

1. **Manter schema 3** somente se os novos campos forem opcionais, os saves v3 sem metadados continuarem legíveis sem ambiguidade, e a leitura de envelopes com os metadados não quebrar os leitores/migrações existentes que o projeto se compromete a suportar.
2. **Criar schema 4** se a semântica obrigatória do envelope mudar, se campos passarem a ser necessários para interpretar corretamente o save, ou se a migração/validação exigir uma transformação estrutural explícita.
3. Não incrementar schema apenas porque `contentTag` mudou: mudança de conteúdo e mudança estrutural são dimensões independentes.
4. Antes de decidir, criar fixtures imutáveis de saves v1, v2 e v3 e testar leitura, migração, round-trip, backup e preservação dos metadados.
5. Definir explicitamente a política de leitura por versões antigas/novas; não presumir que leitores antigos aceitam campos adicionais sem teste.

**Decisão atual:** nenhum schema novo foi criado e `SaveFile.CurrentVersion = 3` permanece. A persistência de metadados e qualquer alteração em `SaveFile`, `SaveStore` ou UI ficam para uma etapa de implementação separada, depois da revisão deste contrato.

### Critérios de aceite antes da implementação

- Estados Igual, Diferente, Não verificado e Não suportado têm resultados distintos e testados.
- Saves legados nunca recebem proveniência histórica inventada.
- A divergência não é confundida com corrupção nem com incompatibilidade estrutural.
- Nenhum carregamento ou salvamento silencioso substitui a proveniência original.
- Falhas durante migração ou gravação preservam o arquivo original e o backup.
- Testes cobrem slots manuais, autosaves, fallback de backup e saves legados.
- O SHA exato submetido a build e testes é registrado no resultado de validação.

