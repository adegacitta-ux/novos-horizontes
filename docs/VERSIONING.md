# Versionamento e histórico de evolução

## Objetivo

Manter uma identificação única e verificável para cada estado distribuível de **Novos Horizontes**, permitindo acompanhar a evolução sem confundir versões do jogo, commits de desenvolvimento, branches ou versões de salvamento.

## Versão atual

- **Versão do jogo:** `0.27.0`
- **Estado:** desenvolvimento (pré-release)
- **Base de referência desta política:** commit `b915227461b08212eeecca592ec7740bea81ad62`
- **Fonte da versão em runtime/exportação:** `config/version` em `project.godot`

A versão anterior `0.27` foi normalizada para `0.27.0`. Isso não representa uma nova funcionalidade nem uma alteração de conteúdo; apenas explicita o componente de correção.

## Convenção

O projeto usa `MAJOR.MINOR.PATCH`, mantendo o major em zero enquanto o jogo estiver em desenvolvimento:

- **MINOR** (`0.x.0`): novo marco jogável, sistema relevante ou conjunto coerente de funcionalidades que amplia o escopo do jogo.
- **PATCH** (`0.x.y`): correções, ajustes internos, regressões e melhorias compatíveis que não constituem um novo marco.
- **MAJOR** (`1.0.0`): primeira versão considerada lançamento público estável, quando o núcleo prometido estiver completo e os critérios de compatibilidade e qualidade de lançamento forem aprovados.

Não aumentar a versão por cada commit. Vários commits podem compor uma versão; branches e PRs não recebem automaticamente uma versão oficial.

## Identidade e rastreabilidade

Cada versão publicada ou candidata a publicação deve apontar para:

1. número da versão em `project.godot`;
2. commit Git exato (SHA completo);
3. PR ou conjunto de mudanças que compõe a versão;
4. resultado de build e testes executados;
5. notas de mudança em `CHANGELOG.md`.

Uma tag Git anotada `vMAJOR.MINOR.PATCH` deve ser criada somente quando a versão estiver validada e aprovada para marcar. Não criar tags para cada commit de trabalho.

## Processo para cada atualização

1. Implementar e revisar as mudanças em branch própria.
2. Executar build e testes aplicáveis; registrar exatamente o que foi executado e seu resultado.
3. Decidir se as mudanças justificam PATCH ou MINOR, conforme a convenção acima.
4. Atualizar `config/version` em `project.godot` e acrescentar a entrada correspondente em `CHANGELOG.md` no mesmo PR.
5. Registrar o SHA resultante após o merge. Só então criar a tag anotada correspondente, se a versão for uma candidata validada.
6. Atualizar a seção de versão atual deste documento quando a mudança entrar na branch principal.

Não declarar uma versão validada quando build/testes não tiverem sido executados. Não inferir aprovação a partir de um PR aberto ou de uma branch.

## Formato do changelog

Organizar por versão, da mais recente para a mais antiga, com as categorias:

- **Adicionado:** funcionalidades novas.
- **Alterado:** mudanças perceptíveis em sistemas existentes.
- **Corrigido:** bugs e regressões resolvidos.
- **Removido:** funcionalidades retiradas.
- **Técnico:** arquitetura, ferramentas e manutenção relevantes.

Descrever efeitos observáveis e decisões importantes, não listar cada commit. Quando uma alteração não tiver sido testada, indicar isso explicitamente.

## Separação da versão dos salvamentos

A versão do jogo não substitui a versão do formato de salvamento. Migrações e compatibilidade de saves devem continuar usando o mecanismo próprio de versionamento de dados. Atualizar a versão do jogo, por si só, não deve invalidar nem migrar um save.

## Fonte de verdade

- Versão executável: `project.godot`.
- Histórico resumido: `CHANGELOG.md`.
- Regras e processo: este documento.
- Identidade exata de um estado: SHA do Git.
