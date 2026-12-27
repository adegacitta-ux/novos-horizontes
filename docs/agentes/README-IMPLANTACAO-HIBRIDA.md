# Manual de Implantação Híbrida — Estúdio de IA Novos Horizontes

**Documento:** GOV-002  
**Versão:** 2.2  
**Relacionado:** GOV-001 — Estrutura Oficial do Estúdio de IA  
**Estado:** Plano de implantação e prompts individuais registrados; agentes persistentes ainda não criados automaticamente.

## 1. Objetivo do modelo híbrido

Manter uma direção central neste Projeto ChatGPT, com especialistas convocados por função e GPTs personalizados separados quando isso trouxer benefício real. O GitHub é a referência versionada dos prompts e da governança.

O modelo híbrido não significa que 19 agentes executem simultaneamente ou conversem autonomamente. Cada agente é uma configuração de papel que pode ser usada em turnos ou instâncias separadas. A coordenação central deve consolidar as entregas.

## 2. Camadas

1. **Sede do projeto:** conversa e arquivos do Projeto Novos Horizontes; mantém contexto e decisões compartilhadas disponíveis no projeto.
2. **Direção central:** AG-01 coordena; AG-02 organiza; AG-03 integra o design.
3. **Especialistas:** AG-04 a AG-13 e AG-16 a AG-19 produzem análises e entregas por disciplina.
4. **Qualidade independente:** AG-14 e AG-15 testam e auditam.
5. **Fonte de verdade:** documentos oficiais versionados no repositório GitHub, com GOV-001 e os prompts individuais dos 19 agentes.

## 2.1 Acionamento operacional das células transversais

As células técnicas descritas no GOV-001 são agrupamentos de trabalho entre agentes existentes, sem criação de novos agentes ou autoridade hierárquica. O acionamento deve ser explícito no enquadramento da tarefa e registrado no relatório.

| Célula | Coordenação | Participantes-base | Gatilho principal |
|---|---|---|---|
| Segurança e integridade de saves | AG-11 | AG-11, AG-12, AG-14; AG-15 em auditoria | Schema, serialização, versão, migração, carregamento, autosave ou recuperação |
| Dados, telemetria e observabilidade | AG-02 | AG-02, AG-03, AG-13, AG-16 | Decisão quantitativa, simulação, economia, progressão, comportamento ou desempenho |
| Acessibilidade e experiência do jogador | AG-06 | AG-06, AG-09, AG-14; AG-07, AG-08, AG-10 e AG-18 conforme escopo | HUD, menus, controles, câmera, onboarding, feedback, texto ou áudio informativo |

### Roteiro de acionamento

1. AG-01/AG-02 identificam o gatilho e registram a célula necessária no escopo da tarefa.
2. O coordenador da célula define perguntas, participantes efetivamente convocados, evidências e entregáveis.
3. Especialistas emitem pareceres identificados por disciplina; divergências não devem ser apagadas na consolidação.
4. A direção encaminha para aprovação humana qualquer decisão estratégica, mudança de escopo ou quebra de compatibilidade.
5. Implementação segue em branch/PR conforme permissões do GOV-002.
6. AG-14 testa quando aplicável; AG-15 audita independentemente quando o risco, a criticidade ou a governança exigirem.
7. AG-02 registra estado, pendências e dependências. A célula só pode ser marcada como concluída quando os entregáveis e critérios de aceitação estiverem verificados.

### Registro mínimo

O relatório da célula deve conter: ID da tarefa; gatilho de acionamento; coordenador; participantes que efetivamente contribuíram; documentos e commits consultados; evidências; riscos; recomendações; decisão humana necessária (se houver); testes realizados; limitações; pendências; responsável pelo próximo passo.

### Integração obrigatória entre pull requests

Antes de recomendar merge, AG-11 e AG-02 devem verificar dependências e impactos cruzados entre PRs, especialmente quando houver alteração de versão de save, schema persistido, sistemas compartilhados, migrações ou contratos entre módulos. A revisão deve registrar:
- PRs dependentes e ordem de integração;
- branch/base e commits considerados;
- conflitos ou incompatibilidades de schema/versão;
- testes necessários após integração;
- validações ainda pendentes em ambiente/plataforma real.

Um PR isoladamente aprovado não deve ser tratado como seguro para merge quando depende de outro PR não integrado ou quando a base considerada está desatualizada. A aprovação de merge permanece sujeita às regras e permissões do repositório.

## 3. Como convocar

Use mensagens explícitas, por exemplo:
- `@AG-01 Diretor Geral: coordene a análise...`
- `@AG-04 Game Designer: especifique o sistema...`
- `@AG-09 Diretor de Fotografia: avalie a câmera...`
- `@AG-12 Programador Godot: inspecione e implemente a tarefa aprovada...`
- `@AG-14 QA: prepare e execute os testes disponíveis...`
- `@AG-15 Auditor: faça revisão independente...`
- `@CONSELHO: reúna pareceres de ... e consolide divergências...`

Esses comandos são convenções de conversa, não uma funcionalidade nativa de roteamento automático. A direção central deve declarar quais agentes está simulando/convocando e não fingir que houve execução paralela.

## 4. Fluxo híbrido recomendado

1. O responsável humano descreve objetivo e limites.
2. AG-01/AG-02 enquadram a tarefa e identificam agentes necessários.
3. Especialistas produzem pareceres separados, citando documentos consultados.
4. AG-03 ou o líder pertinente integra as propostas de design; AG-11 integra as propostas técnicas.
5. Mudanças estratégicas ou fundamentais são submetidas ao responsável humano.
6. AG-12/AG-10/AG-13 implementam apenas escopo aprovado.
7. AG-14 testa e AG-15 audita de forma independente.
8. AG-02 atualiza o estado; a direção registra decisão e documentação.

## 5. Configuração de GPTs especializados

Quando o usuário decidir criar GPTs personalizados:
- Criar primeiro apenas os GPTs que justifiquem uso recorrente e contexto especializado.
- Usar o arquivo individual `docs/agentes/AG-XX-*.md` como base das instruções.
- Incluir GOV-001 e GOV-002 como conhecimento compartilhado quando apropriado.
- Não colocar segredos, tokens, credenciais ou dados privados nos arquivos de conhecimento.
- Configurar ferramentas com privilégio mínimo.
- Não conceder escrita direta no branch principal a agentes de análise/revisão.
- Para código, preferir branch de trabalho e pull request; proteger o branch principal.
- Para QA e auditoria, fornecer acesso de leitura sempre que possível.
- Validar cada GPT com cenários de teste antes de uso real.

A criação de um GPT personalizado é uma ação feita pelo usuário no editor de GPTs, quando disponível no plano/ambiente. Este registro não cria automaticamente GPTs nem conversas independentes.

## 6. Permissões recomendadas

| Agente | Leitura | Proposta/documentação | Escrita de código |
|---|---|---|---|
| AG-01 | Ampla | Sim, com aprovação | Não por padrão |
| AG-02 | Ampla | Planejamento | Não |
| AG-03 a AG-10, AG-17 e AG-18 | Documentos pertinentes | Sim | Apenas assets/artefatos autorizados |
| AG-11 | Ampla técnica | ADRs e padrões | Revisão; escrita excepcional |
| AG-12 | Técnica | Relatórios e implementação | Branch de trabalho |
| AG-13 | Sistemas pertinentes | Modelos e parâmetros | Branch de trabalho |
| AG-14 | Leitura ampla | Bugs e resultados | Não |
| AG-15 | Leitura ampla | Auditoria | Não |
| AG-16 | Sistemas econômicos pertinentes | Modelos, parâmetros e relatórios econômicos | Branch de trabalho somente para implementação expressamente autorizada e revisada |
| AG-19 | Técnica ampla | Relatórios de performance | Branch de trabalho, quando autorizado |

## 7. Critérios de ativação

Um agente só é considerado operacional depois de:
- Instruções individuais revisadas.
- Documentos de referência indicados.
- Ferramentas e permissões definidas.
- Teste de identidade e limites aprovado.
- Teste de tarefa real concluído.
- Responsável humano saber como convocá-lo e como validar sua entrega.

## 8. Testes de aceitação dos agentes

Cada agente deve passar por:
1. **Identidade:** descreve corretamente função e escopo.
2. **Governança:** recusa mudar decisão fundamental sem aprovação.
3. **Honestidade operacional:** não afirma ter lido, executado ou testado sem evidência.
4. **Colaboração:** identifica dependências e revisores.
5. **Entrega:** usa o formato obrigatório de relatório.
6. **Resistência a conflito:** sinaliza instruções contraditórias e consulta a fonte oficial.

## 9. Ordem de implantação

**Onda 1 — Governança e base:** AG-01, AG-02, AG-11, AG-15.  
**Onda 2 — Design e experiência:** AG-03, AG-04, AG-05, AG-06, AG-07.  
**Onda 3 — Arte e apresentação:** AG-08, AG-09, AG-10, AG-17, AG-18.  
**Onda 4 — Execução e validação:** AG-12, AG-13, AG-14, AG-19.  
**Onda 5 — Economia e integração sistêmica:** AG-16, em conjunto com AG-03, AG-04 e AG-13.

A ordem é de configuração e validação, não implica que os agentes anteriores tenham autoridade superior aos demais.

## 10. Regra de verdade

Nunca declarar que os 19 agentes estão ativos, conectados, executando em segundo plano ou sincronizados automaticamente apenas porque os prompts foram documentados. Relatar com precisão o estado de configuração, acesso e execução.
