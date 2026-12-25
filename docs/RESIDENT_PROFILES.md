# Perfil interativo dos moradores

## Objetivo

Clicar em um morador visível na ilha ou em sua entrada na lista de população deve abrir um perfil individual útil. A interação deve permitir conhecer e acompanhar a pessoa, não apenas selecionar um elemento visual.

## Comportamento de abertura

- Clique em um morador no mundo ou em sua representação identificada na interface abre o perfil correspondente.
- O perfil é contextual e sempre aponta para o mesmo indivíduo selecionado.
- Abrir ou consultar o perfil não pausa a simulação.
- Fechar o perfil retorna à visão anterior sem alterar ordens ou estado do morador.
- Cliques em controles internos do perfil não devem propagar-se como clique no mundo.
- A interação deve funcionar de forma consistente em 2D e 3D, com mouse e controles de toque quando suportados.
- Se o clique não puder abrir o perfil, a interface deve evitar sugerir que o elemento é interativo.

## Conteúdo do perfil

Exibir somente informações existentes no estado da simulação, organizadas progressivamente:

1. Identidade: nome, idade, fase de vida quando conhecida, retrato/modelo e características registradas.
2. Estado atual: atividade, necessidades relevantes, saúde/condição e motivo de ociosidade ou bloqueio quando disponível.
3. Habilidades e conhecimentos: capacidades registradas e usos funcionais já suportados pelo jogo.
4. Relações: vínculos familiares, amizades, conflitos e confiança somente quando esses estados existirem.
5. Memórias e trajetória: acontecimentos reais associados ao personagem, com data e contexto quando disponíveis.
6. Trabalho: ocupação, tarefa atual, histórico ou preferências apenas quando simulados.

Não preencher seções com valores inventados. Estados desconhecidos devem ser omitidos ou identificados como desconhecidos.

## Integração e consistência

- O perfil lê diretamente o estado do domínio; não mantém uma cópia independente de necessidades, relações ou idade.
- Mudanças na simulação devem refletir-se no perfil enquanto estiver aberto, respeitando o modelo de atualização da UI.
- O identificador do indivíduo deve permanecer estável durante seleção, save/load e mudanças de apresentação.
- A interface não pode criar parentescos, sentimentos ou memórias a partir de texto narrativo sem estado correspondente.

## Critérios de aceite

- Clicar em qualquer morador selecionável abre o perfil correto.
- A abertura não pausa a simulação.
- O perfil não bloqueia controles fora de sua área e pode ser fechado claramente.
- O mesmo morador é identificado corretamente em 2D e 3D.
- Informações exibidas correspondem ao estado atual e não são inventadas.
- Cliques em controles internos não acionam ordens no mundo.
- Testes cobrem abertura, fechamento, troca de seleção e ausência de dados opcionais.

## Auditoria antes da implementação

Verificar hit-testing e eventos de clique nos moradores, camadas/painéis que possam interceptar entrada, seleção de entidade e existência de componentes de perfil não conectados. Reutilizar componentes e dados existentes; implementar a menor correção funcional, sem criar um segundo sistema de população.
