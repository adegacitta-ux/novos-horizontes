# Executar o piloto do núcleo de agentes

O workflow **Agent Core Pilot** executa quatro agentes especialistas distintos
(AG-01, AG-02, AG-14 e AG-15) com o OpenAI Agents SDK. É uma primeira prova de
orquestração, não uma equipe persistente em background.

## Pré-requisito obrigatório

Um administrador do repositório precisa cadastrar o segredo
`OPENAI_API_KEY` em **Settings → Secrets and variables → Actions → New
repository secret**. O valor deve ser uma chave de API da plataforma OpenAI.
Nunca coloque a chave em arquivo, issue, prompt, variável pública ou commit.

A chave não foi criada nem cadastrada por este PR. Sem esse segredo, a execução
do workflow falhará antes da chamada ao modelo.

## Executar

1. Abra **Actions → Agent Core Pilot**.
2. Clique em **Run workflow**.
3. Informe uma demanda curta e delimitada (até 12.000 caracteres).
4. Informe um modelo habilitado para a sua conta de API.
5. Execute e abra o artefato `agent-core-pilot-<run_id>`.

## O que o piloto faz

- AG-01 coordena e delimita a demanda.
- AG-02 converte o plano em fila de tarefas.
- AG-14 define validações e critérios de QA.
- AG-15 revisa criticamente as três saídas anteriores.
- O workflow gera um recibo JSON com horários, modelo, execução e resultados.

Os quatro agentes são executados em sequência no mesmo job, cada um com
instruções especializadas. Isso comprova chamadas distintas e um fluxo de
handoff por contexto, mas **não** comprova execução paralela, instâncias
persistentes, memória de longo prazo ou autonomia fora do workflow.

## Limites de segurança

- Permissão GitHub: somente leitura (`contents: read`).
- Não há ferramenta para editar arquivos, criar branches, abrir PRs ou fazer merge.
- Não há acesso ao runner de testes Godot/.NET do projeto.
- Não executa build, testes, playtest, deploy ou release.
- Não concede permissão de escrita ao modelo.
- Não use dados secretos ou pessoais na demanda.

## Próximas etapas após o piloto

1. Confirmar que o segredo existe e executar uma demanda não sensível.
2. Revisar o recibo e o parecer do AG-15.
3. Só então planejar conectores de leitura do GitHub e ferramentas de trabalho
   em sandbox, mantendo aprovação humana para qualquer escrita e merge.
4. Avaliar paralelismo e persistência somente após evidência de confiabilidade.
