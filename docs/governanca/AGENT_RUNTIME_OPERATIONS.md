# Operação do núcleo de agentes — Novos Horizontes

**Estado:** especificação pronta; implantação de runtime pendente.  
**Modelo:** estúdio / autonomia híbrida.  
**Responsável humano:** Ronan.

## Objetivo

Transformar a estrutura aprovada de 19 agentes em um fluxo operacional rastreável,
sem confundir perfis documentados com agentes executando de forma independente.

## Núcleo inicial

| Agente | Responsabilidade operacional | Evidência de conclusão |
|---|---|---|
| AG-01 — Diretor Geral | Receber demanda, decompor trabalho, convocar especialistas e consolidar pareceres | Plano de execução com tarefas, responsáveis e dependências |
| AG-02 — Produtor Executivo | Guardar fila, identificar duplicidades, acompanhar PRs, riscos e bloqueios | Quadro de tarefas atualizado e relatório de produção |
| AG-14 — QA Tester | Executar testes pertinentes, reproduzir falhas e registrar SHA e logs | Relatório de teste reproduzível |
| AG-15 — Auditor Independente | Revisar evidências, conformidade e riscos sem ser autor da entrega | Parecer independente com achados e decisão de conformidade |

## Fluxo operacional

1. AG-01 recebe a solicitação e verifica decisões aprovadas e escopo.
2. AG-02 consulta issues, PRs, branches e dependências antes de abrir trabalho novo.
3. AG-01 designa os agentes especialistas e define critérios de aceitação.
4. O agente executor trabalha em branch própria; não faz commit direto em `main`.
5. AG-14 testa o SHA exato produzido, sem substituir playtest humano quando necessário.
6. AG-15 audita independentemente o diff, os testes e a rastreabilidade.
7. AG-01 consolida resultados e pendências para Ronan.
8. Merge, decisões estratégicas, alterações de escopo e mudanças fundamentais continuam sob autoridade humana.

## Estados que não podem ser confundidos

- **defined:** perfil e missão descritos.
- **configured:** instruções e ferramentas mapeadas para um executor.
- **provisioned:** instância de agente criada em uma plataforma.
- **connected:** credenciais e integrações necessárias conectadas.
- **running:** execução iniciada e identificada por um recibo verificável.
- **completed / failed / blocked:** resultado explícito da execução.

O arquivo `AGENT_RUNTIME_REGISTRY.yml` é a fonte legível por máquina para perfis,
responsabilidades e limites. Seu campo `runtime_status` permanece
`specification_only` até que a infraestrutura de execução seja instalada e
testada. Não marcar agentes como provisionados ou ativos apenas porque seus
prompts existem.

## Contrato mínimo de execução

Toda tarefa deve registrar: ID, objetivo, agente responsável, solicitante, repositório,
SHA base, escopo, critérios de aceitação, riscos e estado.

Toda conclusão deve registrar: ID da tarefa, agente, ID de execução, início e fim,
arquivos alterados, validação, SHA testado, evidências e riscos remanescentes.

## Limites de segurança

- Nenhum agente faz merge sem autorização explícita de Ronan.
- Nenhum agente altera trabalho de outra frente sem coordenação.
- AG-14 não valida trabalho que produziu.
- AG-15 não audita como independente trabalho que produziu.
- Não expor tokens, segredos ou credenciais em prompts, logs ou commits.
- Não executar deploy, release ou alterações destrutivas sem aprovação humana.
- Não alegar execução em segundo plano sem identificador e recibo de execução.
- CI verde não substitui revisão do diff nem playtest humano.

## Próxima dependência técnica

Para ativar execução autônoma real, conectar um executor de agentes compatível
com o repositório e configurar, no mínimo:

1. Identidade e instruções separadas por agente.
2. Ferramentas e permissões mínimas por função.
3. Orquestração de tarefas e persistência de estado.
4. Registro de execução e artefatos de evidência.
5. Revisão independente e gates de aprovação.
6. Teste piloto sem permissão de merge ou publicação.

Este PR prepara a configuração e o contrato operacional; não cria, por si só,
instâncias persistentes nem concede credenciais a agentes.
