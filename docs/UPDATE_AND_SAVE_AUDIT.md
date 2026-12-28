# Auditoria técnica — atualizações e preservação de saves

**Data:** 2026-12-28  
**Base auditada:** `main` em `ea6104ea9526ad002e8ce877d2a30251bcbae885`  
**Escopo:** leitura estática de persistência, versão do produto e exportação Windows. Não houve execução do jogo, build, teste de migração ou ensaio de atualização.

## 1. Resumo executivo

O projeto já tem uma camada de persistência consideravelmente mais madura do que um save simples: JSON versionado, arquivo temporário, cópia anterior, recuperação de arquivo ausente/danificado, classificação de saves incompatíveis, cópias preservadas antes de uma versão diferente gravar e rotação de autosaves.

Isso reduz o risco de perda de progresso, mas **não equivale a um sistema de atualização do jogo**. Nesta auditoria não foi localizada evidência de atualizador, verificação de integridade de pacotes, canal beta, manifesto de release, rollback de instalação ou pipeline de publicação por loja.

O trabalho recomendado é completar e provar o ciclo de preservação antes de escolher uma solução de distribuição. Não se recomenda criar launcher próprio neste momento.

## 2. Inventário verificado

| Área | Estado observado | Evidência |
|---|---|---|
| Versão do produto | Existe | `project.godot` declara `config/version="0.60"`. |
| Versão do formato de save | Existe | `src/Infrastructure/SaveFile.cs`: `CurrentVersion = 20`. É independente da versão do produto. |
| Envelope do save | Existe | JSON com `version`, `gameVersion` opcional e `game`. |
| Migração histórica | Parcial | Conversões explícitas para formatos 1 e 2; versões 3 a 19 são tratadas como aditivas e lidas diretamente. |
| Escrita protegida | Existe, com ressalvas | Escreve `.tmp`, faz flush do conteúdo para disco, move o save íntegro para `.bak` e move o temporário para o caminho principal. |
| Recuperação | Existe | `Open()` tenta `.bak` quando o principal falta ou está danificado; informa `IsBackup`. |
| Save de versão futura | Existe | Arquivo íntegro não compreendido gera `OtherVersionException`; não abre silenciosamente o backup antigo. |
| Cópia antes de versão diferente | Existe | `SaveStore.Open` guarda uma cópia com prefixo `antes-` quando a versão do jogo difere, antes de permitir que a partida seja usada/salva. |
| Retenção de cópias pré-atualização | Existe | `SaveStore.KeptCopies = 10`. |
| Autosaves | Existe | Três autosaves por semente/partida; retenção dos autosaves das cinco partidas mais recentes. |
| Slots manuais | Existe | Cinco slots: `partida` e `partida-2` a `partida-5`. |
| Histórias encerradas | Existe | Cópias de família com prefixo `familia-`, separadas dos slots e autosaves. |
| Salvamento automático | Existe | README documenta amanhecer e saída; `Main.cs` chama `AutoSave()` ao amanhecer e no fluxo de saída. |
| Exportação Windows | Existe como preset | `export_presets.cfg` define Windows Desktop x86_64, saída em `build/windows/NovosHorizontes.exe`, PCK embutido. |
| Atualizador/launcher | Não localizado nesta auditoria | Nenhuma evidência nos arquivos inspecionados. |
| Canal beta/staging | Não localizado nesta auditoria | Não consta no preset Windows nem nos arquivos de persistência inspecionados. |
| Manifesto, assinatura ou hash de pacote | Não localizado nesta auditoria | Não há evidência suficiente para afirmar integridade/autenticidade do instalador/export. |
| Rollback da instalação do jogo | Não localizado nesta auditoria | O backup de saves não reverte binários ou recursos do jogo. |

## 3. Como a proteção atual funciona

### SaveFile

`SaveFile` recebe um caminho e mantém um arquivo principal, um `.bak` e um `.tmp`.

Na escrita:
1. cria a pasta de destino;
2. grava a serialização no temporário;
3. chama `Flush(flushToDisk: true)`;
4. se o principal parece íntegro, move-o para `.bak`;
5. move o temporário para o caminho principal.

Na leitura:
- tenta o principal;
- se estiver ausente ou danificado e houver backup, abre o backup;
- se o principal estiver íntegro, mas pertencer a um formato desconhecido, informa incompatibilidade em vez de voltar silenciosamente no tempo.

### SaveStore

O armazenamento organiza:
- cinco slots manuais;
- até três autosaves por semente de partida;
- autosaves das cinco partidas mais recentes;
- dez cópias anteriores à atualização;
- arquivos de famílias encerradas.

Ao abrir uma partida gravada por outra versão do jogo, o armazenamento tenta preservar uma cópia anterior, identificada com versão e dia, antes que ela seja usada pela versão atual. O código também evita sobrescrever slots que contenham uma partida de outra versão não compreendida.

### Interface de jogo

`Main.cs` liga os comandos de salvar/carregar ao `GameData`, mostra avisos quando não consegue salvar e distingue uma partida íntegra de outra versão de um arquivo simplesmente danificado. Ao sair, `LeaveGame` tenta salvar e pergunta antes de prosseguir se o salvamento falhar.

## 4. Testes já existentes

`tests/Domain.Tests/Infrastructure/SaveFileTests.cs` cobre:
- gravar e ler o mesmo estado;
- recuperar backup quando o principal é apagado ou corrompido;
- não abrir backup antigo quando o principal é íntegro, mas tem formato/evento desconhecido ou versão futura;
- identificar quando a leitura veio do backup;
- preservar a cópia boa após arquivo principal danificado;
- rejeitar JSON vazio/inválido e formatos não suportados;
- converter um save de versão 1, transformando abrigos coletivos em barracas.

**Limite da evidência:** a existência desses testes foi verificada no código; eles não foram executados nesta auditoria. Não foram encontrados, no recorte inspecionado, ensaios automatizados de atualização de uma build completa nem uma matriz de fixtures representativas de todas as versões históricas.

## 5. Lacunas e riscos que precisam ser fechados

1. **Migrações aditivas não são uma política suficiente por si só.** O comentário de 3 a 19 afirma que essas versões só acrescentaram campos, mas isso precisa continuar sendo verdade em cada mudança futura. Mudanças semânticas, renomeações, remoções e alterações de unidades exigem conversão explícita e testes.
2. **Falta uma matriz de compatibilidade publicada.** Precisamos definir quais saves a build atual abre, o que acontece com saves de versões futuras e qual é a política de downgrade. Não se deve prometer que uma build antiga abrirá um save gravado por uma build nova.
3. **A versão do jogo precisa ser injetada e rastreada com clareza.** O formato suporta `gameVersion`, e `SaveStore` recebe uma versão no construtor; nesta auditoria ainda não foi confirmado o ponto exato que fornece esse valor nem o caminho de armazenamento usado em cada plataforma.
4. **O backup é local e limitado.** O sistema mantém dez cópias pré-atualização, mas isso não substitui backup externo/exportável nem resolve falha física do disco, remoção da pasta de usuário ou corrupção que afete principal e backup.
5. **A troca de arquivos precisa de ensaio de falhas.** A escrita usa temporário e backup, mas não foi testado o comportamento real se o processo for encerrado entre cada operação, se o disco ficar sem espaço ou se houver bloqueio/permissão negada.
6. **Retenção merece teste de fronteira.** Os autosaves são rotacionados por semente e pelas cinco partidas mais recentes. É necessário testar nomes, colisões, restauração e coexistência de slots manuais, automáticos, famílias e cópias pré-atualização.
7. **Atualização de binários é outra camada.** O `.bak` do save não é rollback da instalação. Não há prova nesta auditoria de atualização atômica de executáveis/PCK, hash/assinatura de pacote, download retomável ou recuperação da instalação.
8. **Exportação Windows não é release.** O preset comprova configuração de exportação, não que o artefato foi gerado, testado em Windows físico, assinado, publicado ou atualizado por uma loja.
9. **O diretório real e o fluxo de sincronização ainda precisam ser confirmados.** É necessário rastrear a criação de `SaveStore`, o caminho de dados por sistema operacional, permissões e eventual sincronização em nuvem da plataforma escolhida.

## 6. Recomendações técnicas

### Prioridade 1 — provar o que já existe
- Rastrear o construtor de `SaveStore`, a versão injetada, o diretório de dados e todos os chamadores de salvar/carregar.
- Criar fixtures representativas de saves históricos e testar cada caminho de leitura/migração.
- Acrescentar testes de falha entre gravação temporária, rotação para backup e promoção do novo arquivo.
- Testar retenção e restauração de todos os tipos de save.
- Registrar explicitamente o resultado de abrir backup, migrar e salvar novamente, sem modificar o original até a validação.

### Prioridade 2 — formalizar contratos
- Manter versão do produto, build/commit e versão do formato do save como identificadores distintos.
- Definir uma política de compatibilidade e downgrade.
- Para cada mudança não aditiva, criar migrador explícito e fixture da versão anterior.
- Fazer backup verificável antes da primeira gravação em uma partida aberta por versão diferente.
- Considerar exportação/importação de saves para suporte e recuperação, sem depender de cópia manual da pasta interna.

### Prioridade 3 — distribuição, após decisão de plataforma
- Preferir o mecanismo de atualização nativo da loja/plataforma quando houver uma loja escolhida.
- Só avaliar launcher próprio se a distribuição direta justificar o custo de mantê-lo.
- Definir canal beta, artefatos versionados, hash/assinatura e notas de versão.
- Ensaiar atualização interrompida, instalação incompleta, rollback de binários e preservação dos saves em cada plataforma real.

## 7. Decisões que não devem ser presumidas

- A plataforma prioritária documentada é PC/Windows; isso não confirma loja nem canal de distribuição.
- Xbox aparece como referência de pesquisa de experiência, não como plataforma de lançamento aprovada.
- Não há decisão de criar launcher próprio.
- Não há autorização nesta etapa para alterar schema, formato ou dados de saves.
- Não foi feita publicação, instalação ou atualização de build.

## 8. Próxima etapa proposta

Uma tarefa técnica pequena e de baixo risco: concluir o rastreamento de `GameData`/`SaveStore` até o diretório de usuário e a versão do produto; depois acrescentar uma suíte de testes de falha/compatibilidade sem alterar o formato atual. A mudança funcional de persistência só deve vir após esses testes revelarem uma lacuna reproduzível.

---

Agent: ChatGPT
Agent-Role: documentation
Validation: not run
Validation-Reason: static repository audit and documentation only; no build, automated tests, runtime test or Windows export executed
