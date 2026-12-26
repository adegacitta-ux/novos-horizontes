# Versionamento, builds e rastreabilidade

## Objetivo

Identificar de forma inequívoca cada estado distribuível de **Novos Horizontes**, acompanhar a evolução do produto e comunicar mudanças sem confundir versão pública, build técnica, estado do roadmap ou formato dos salvamentos.

O número da versão é um identificador de entrega. Ele não é um plano de arquitetura, uma medida de progresso nem uma garantia de qualidade.

## Camadas de identificação

### 1. Versão de entrega

- **Versão atual registrada:** `0.27.0`
- **Estado:** desenvolvimento.
- **Fonte no projeto:** `config/version` em `project.godot`.

A versão de entrega é usada no changelog e, quando houver distribuição, nas notas públicas. Enquanto o major for zero, o projeto segue em desenvolvimento e pode haver mudanças incompatíveis entre versões.

Convenção `MAJOR.MINOR.PATCH`:

- **MINOR** (`0.x.0`): novo marco jogável, sistema relevante ou conjunto coerente de funcionalidades que amplie o produto.
- **PATCH** (`0.x.y`): correções, ajustes e melhorias compatíveis que não constituam um novo marco.
- **MAJOR** (`1.0.0`): primeiro lançamento público estável, após aprovação dos critérios de conteúdo, qualidade, desempenho e compatibilidade.

Não incrementar a versão a cada commit. Vários commits podem compor uma entrega. Branches, PRs e builds de diagnóstico não recebem automaticamente uma versão pública.

A normalização de `0.27` para `0.27.0` apenas explicitou o componente PATCH; não representa uma nova funcionalidade.

### 2. Identidade técnica da build

Uma build candidata ou distribuída deve registrar, quando disponível:

- versão de entrega;
- número/identificador da build e data de geração;
- SHA completo do commit;
- branch de origem;
- plataforma e configuração de exportação;
- versão do Godot/.NET usada;
- resultado de build e testes, com comandos e ambiente;
- versão do formato de salvamento e política de migração aplicável.

O SHA identifica o código-fonte exato. O número da build identifica uma execução de compilação/exportação. Nenhum dos dois substitui a versão de entrega.

Não preencher metadados com valores presumidos. Se uma informação não foi coletada, marcar como **não registrado**. Não chamar uma build de validada quando os testes correspondentes não foram executados.

### 3. Evolução do produto

O progresso dos sistemas e marcos é acompanhado em [DEVELOPMENT_STATUS.md](DEVELOPMENT_STATUS.md), tendo [ROADMAP.md](ROADMAP.md) como planejamento de referência.

O roadmap descreve intenção, dependências e critérios de conclusão; não promete datas ou inclusão automática em uma versão. Um sistema pode estar em desenvolvimento, parcialmente implementado ou aguardando validação sem estar pronto para distribuição.

### 4. Comunicação e aprendizagem

- [CHANGELOG.md](../CHANGELOG.md): mudanças agrupadas por versão de entrega, com foco no que muda para o jogador.
- [TECHNICAL_NOTES.md](TECHNICAL_NOTES.md): validações técnicas, riscos conhecidos, regressões, decisões e análises pós-incidente.

Notas públicas devem explicar efeitos observáveis. Notas técnicas podem registrar detalhes internos necessários para reproduzir, investigar ou prevenir problemas. Não misturar as duas audiências.

## Processo de uma entrega

1. Desenvolver em branch própria e revisar as mudanças.
2. Identificar o escopo: correção, melhoria compatível ou marco/sistema relevante.
3. Executar build e testes aplicáveis. Registrar comandos, ambiente, resultados e limitações em notas técnicas ou no registro de validação da entrega.
4. Verificar especialmente os sistemas conectados afetados, não apenas o arquivo ou módulo alterado.
5. Avaliar regressões em saves existentes, ordem de atualização da simulação, desempenho e partidas longas quando forem relevantes.
6. Definir PATCH ou MINOR; atualizar `project.godot` e o `CHANGELOG.md` no mesmo conjunto de mudanças de entrega.
7. Registrar o SHA exato da versão candidata e os resultados reais de validação.
8. Após aprovação explícita para distribuição, criar uma tag Git anotada `vMAJOR.MINOR.PATCH` apontando para o commit validado.

Uma branch experimental, harness de diagnóstico, instrumentação temporária ou hook de teste não deve entrar numa entrega por acidente. Antes de distribuir, revisar o diff e confirmar que ferramentas temporárias, flags de diagnóstico e alterações de ambiente foram removidas ou deliberadamente mantidas.

## Formato do changelog

Organizar por versão, da mais recente para a mais antiga, usando quando aplicável:

- **Adicionado:** funcionalidades novas.
- **Alterado:** mudanças perceptíveis em sistemas existentes.
- **Corrigido:** bugs e regressões resolvidos.
- **Removido:** funcionalidades retiradas.
- **Técnico:** mudanças internas relevantes para manutenção ou compatibilidade.

Não listar cada commit. Não anunciar como concluído algo que ainda esteja em desenvolvimento. Identificar limitações conhecidas e validações pendentes quando forem relevantes.

## Salvamentos e compatibilidade

A versão do jogo não é a versão do formato de salvamento. O formato dos dados persistidos deve ter identificação e migrações próprias, com regras explícitas de leitura, atualização e compatibilidade.

Uma mudança de versão do jogo não deve, por si só, invalidar ou migrar um save. Mudanças em estruturas persistidas precisam incluir testes de leitura de saves anteriores e de recuperação, conforme a política específica de persistência do projeto.

Replay, determinismo, seeds, mods e compatibilidade de rede (caso esses recursos venham a existir) também exigem contratos próprios. Não presumir que o número da versão pública seja suficiente para garantir compatibilidade.

## Identidade de conteúdo

A especificação e a implementação do cálculo em memória para regras, cenário e mapa estão em [CONTENT_IDENTITY.md](CONTENT_IDENTITY.md). O carregador disponibiliza a identidade em `GameData.Content`, mas ela **ainda não é gravada no envelope do save**. Portanto, saves existentes não ganham proveniência retroativa e `SaveFile.CurrentVersion = 3` permanece inalterado.

A política de UX para conteúdo divergente ou ausente e a eventual persistência de `contentTag` continuam pendentes. Os testes adicionados ao cálculo ainda precisam ser executados.

## Auditoria de persistência

A fotografia documental do sistema atual de saves, incluindo migrações, cobertura encontrada e lacunas de rastreabilidade, está em [SAVE_AUDIT.md](SAVE_AUDIT.md). O relatório não substitui testes de migração nem define sozinho uma nova política de compatibilidade.

## Fonte de verdade

- Versão de entrega configurada: `project.godot`.
- Identidade exata do código: SHA Git.
- Histórico público de mudanças: `CHANGELOG.md`.
- Estado de desenvolvimento: `docs/DEVELOPMENT_STATUS.md`, com o roadmap como referência.
- Registros técnicos, validações e riscos: `docs/TECHNICAL_NOTES.md`.
- Planejamento e critérios dos marcos: `docs/ROADMAP.md`.
- Compatibilidade de saves: mecanismo próprio de versionamento dos dados persistidos.
