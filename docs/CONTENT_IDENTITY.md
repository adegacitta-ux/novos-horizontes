# Identidade de conteúdo

## Estado desta especificação

**Status: proposta documental; ainda não implementada no runtime nem gravada nos saves.**

Esta especificação define como identificar os dados que influenciam a criação e a evolução de uma campanha. Ela não altera `SaveFile.CurrentVersion`, não cria um `contentTag` em saves existentes e não declara compatibilidade retroativa ainda não testada.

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

O caminho do mapa é resolvido pelo campo `map` do cenário. A identidade deve incluir o arquivo efetivamente resolvido, e não somente o nome textual do mapa.

Quando novos dados externos passarem a influenciar a simulação — por exemplo, tabelas de tecnologia, recursos, geração procedural, eventos ou definições de entidades — eles deverão entrar no conjunto de conteúdo. A lista deve acompanhar as dependências reais de carregamento, não ser uma lista arbitrária de todos os assets do jogo.

### Fora do escopo inicial

Não incluir automaticamente texturas, sprites, áudio, modelos, shaders ou elementos exclusivamente visuais. Esses arquivos só entram na identidade de conteúdo se passarem a alterar regras, colisões, navegação, resultados ou qualquer outro estado relevante da simulação.

## Algoritmo de identidade

A primeira versão do algoritmo deve ser explícita e reproduzível:

1. Ler os bytes exatos de cada arquivo de conteúdo incluído.
2. Calcular SHA-256 individual de cada arquivo.
3. Normalizar o caminho relativo para separadores `/`, sem prefixo local ou absoluto.
4. Ordenar as entradas pelo caminho normalizado, em ordem ordinal crescente.
5. Montar um manifesto UTF-8 com uma linha por entrada, no formato `caminho<TAB>sha256<LF>`. Não incluir timestamp, branch, caminho absoluto ou metadados de máquina.
6. Calcular SHA-256 dos bytes exatos desse manifesto.
7. Expor a identidade composta como `content-v1:<64 caracteres hexadecimais minúsculos>`.

Exemplo ilustrativo (não é um valor real do repositório):

```text
content-v1:0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef
```

O prefixo `content-v1` identifica a versão do algoritmo/manifesto, não a versão pública do jogo nem a versão do schema de save.

A identidade composta muda quando:
- o conteúdo de um arquivo incluído muda;
- um arquivo é adicionado ou removido do conjunto;
- o caminho relativo de um arquivo muda;
- o algoritmo de composição muda e sua versão é incrementada.

A identidade não muda apenas porque o código C# mudou, desde que os arquivos de conteúdo incluídos permaneçam idênticos. O SHA do commit/build cobre a proveniência do código.

## Manifesto e fonte de verdade

Quando implementado, o manifesto deve ser produzido a partir dos arquivos que a aplicação realmente carrega, ou de uma lista central compartilhada com o carregador. Evitar manter uma lista duplicada e independente que possa esquecer um novo arquivo de conteúdo.

O manifesto gerado deve conter, no mínimo:
- versão do algoritmo de identidade;
- caminho relativo de cada arquivo;
- hash SHA-256 individual;
- hash composto.

A geração deve falhar claramente se um arquivo obrigatório não existir ou não puder ser lido. Não substituir falhas por hash vazio, valor padrão ou identidade parcial.

O manifesto pode ser gerado durante o build/export ou no empacotamento, desde que a origem e o resultado sejam determinísticos e o runtime consiga identificar o conjunto efetivamente usado. Não inventar número de build para esse propósito.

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

## Critérios mínimos para implementação

Antes de adicionar o campo ao save:

1. Centralizar ou derivar a lista de arquivos de conteúdo do carregamento real.
2. Implementar hashes SHA-256 individuais e manifesto composto versionado.
3. Testar que o mesmo conjunto de bytes produz sempre a mesma identidade.
4. Testar que mudar, adicionar, remover ou renomear um arquivo muda a identidade.
5. Testar ordenação independente da ordem de enumeração dos arquivos.
6. Testar ausência, leitura inválida e arquivo obrigatório ausente.
7. Confirmar que o manifesto cobre todos os dados externos que influenciam a simulação.
8. Definir a experiência de carregamento para tag igual, diferente, ausente e desconhecida.
9. Só então decidir se a inclusão dos metadados exige alteração do schema do save.
10. Adicionar testes de compatibilidade e fixtures históricas antes de afirmar suporte.

## Decisões desta especificação

- A identidade será composta, não apenas o hash do arquivo de regras.
- O conteúdo inicial inclui regras, cenário e mapa efetivamente referenciado.
- O hash cobre bytes exatos dos arquivos, incluindo comentários e finais de linha. Uma alteração puramente editorial nesses arquivos muda a identidade; isso é deliberado para que a identidade represente exatamente os artefatos carregados.
- A identidade de conteúdo não será usada como número de versão pública nem como versão de schema.
- Saves sem tag serão não verificados, não retroativamente classificados como equivalentes.
- Nenhuma migração estrutural será criada apenas porque o conteúdo mudou.
- A política de aviso/bloqueio para conteúdo divergente permanece pendente de implementação e teste.

## Relação com a auditoria

A fotografia do sistema de persistência atual está em [SAVE_AUDIT.md](SAVE_AUDIT.md). Esta especificação resolve a decisão conceitual sobre identidade de conteúdo, mas não elimina as lacunas de fixtures históricas e testes de migração registradas na auditoria.
