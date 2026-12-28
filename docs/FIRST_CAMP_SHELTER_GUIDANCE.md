# Orientação do primeiro acampamento — abrigo de todo o grupo

**Origem:** observação de Ronan em 28 dez 2026: depois de aprender a construir a primeira barraca e acender a fogueira, a experiência fica sem rumo claro e não comunica que os demais sobreviventes estão construindo suas barracas ou precisam de ajuda.
**Estado:** proposta de correção de UX/gameplay; requer implementação e playtest.

## Problema observado

O jogador aprende a erguer a primeira barraca e acender a fogueira, mas pode não compreender o que os demais moradores estão fazendo, quantos abrigos faltam, quem ainda está desprotegido ou como contribuir. O objetivo interno `ShelterAll` mede quantas pessoas têm barraca completa, mas o número por si só não conta a história do trabalho coletivo.

## Experiência desejada

Depois da primeira barraca e da fogueira, o jogo deve manter um próximo passo compreensível e mostrar a comunidade trabalhando. O jogador precisa perceber que o primeiro abrigo é coletivo: há outras pessoas, outras barracas e uma noite chegando.

### Orientação contextual

Exibir uma frase curta e dinâmica, baseada no estado real:

- Quando moradores estiverem trabalhando em barracas: dizer quem está trabalhando e o que está fazendo, sem interromper a simulação.
- Quando houver moradores sem abrigo e nenhuma construção em andamento: explicar quantas barracas faltam e sugerir uma forma concreta de ajudar.
- Quando materiais forem o bloqueio: indicar o recurso que falta e onde o jogador pode obtê-lo, se a fonte for conhecida.
- Quando houver obra em andamento: mostrar progresso e responsáveis apenas se essas informações estiverem efetivamente disponíveis no estado da simulação.
- Quando todos tiverem abrigo: reconhecer a conquista coletiva e apresentar a próxima necessidade real, como água ou comida para o dia seguinte.

### Exemplo de tom (não são falas roteirizadas obrigatórias)

- “Bento e Clara estão preparando outra barraca. Ainda faltam abrigos para duas pessoas.”
- “Ana ainda está sem abrigo. Falta madeira para levantar a barraca dela.”
- “Você também pode ajudar: leve madeira ao acampamento ou participe da construção.”
- “Agora todos têm um teto. Vamos garantir água e comida para amanhã.”

Os nomes e as ações nos exemplos só podem aparecer quando forem verdadeiros. Se o sistema não souber quem trabalha na obra, usar uma frase neutra em vez de inventar responsáveis.

## Interação do jogador

- Manter o fundador livre para observar e participar; não impor uma sequência rígida.
- Permitir que o jogador ajude com ações já existentes: coletar madeira, transportar material, iniciar/terminar uma barraca ou dar uma ordem compatível.
- Não transformar cada barraca em uma tarefa manual obrigatória se os moradores já conseguem construí-la autonomamente.
- Não esconder as tarefas essenciais de água e comida; a urgência delas deve prevalecer quando os estoques ou necessidades exigirem.

## Apresentação

- O mapa e os moradores continuam sendo o foco; evitar abrir uma lista de tarefas extensa.
- A orientação deve caber no cartão de próximo passo ou em uma fala curta de morador, com progresso visual simples (por exemplo, 2 de 4 abrigados).
- A fala desaparece ou muda quando a situação muda; não repetir notificações sem mudança relevante.
- Se o jogador já estiver ajudando, reconhecer isso sem pedir a mesma ação novamente.
- Não pausar o tempo para avisos cotidianos.

## Arquitetura existente a considerar

- `Guide.Next` e `ShelterStep` em `src/Domain/Survival/Guide.cs` já acompanham o objetivo `ShelterAll` durante o acampamento.
- `MissionGoals` já calcula quantos moradores vivos têm barracas completas.
- `Colony.FirstMission.cs` coordena a primeira barraca e a fogueira; a escolha de trabalho autônomo deve ser examinada antes de alterar comportamento dos moradores.
- `Texts.FirstMission.cs` contém textos da primeira missão e da primeira manhã.
- `docs/FIRST_HOUR.md` é o roteiro aprovado e determina que o ensino venha depois de o problema aparecer, sem lista longa de tarefas.

Antes de implementar, verificar como o guia é apresentado na HUD e como os moradores escolhem/recebem trabalho para as barracas individuais. Não duplicar sistemas nem atribuir responsáveis fictícios.

## Critérios de aceite

1. Depois da primeira barraca e da fogueira, um jogador novo consegue dizer qual é o próximo cuidado do grupo.
2. A HUD comunica quantas pessoas estão abrigadas e quantas ainda precisam de teto.
3. Quando houver construção autônoma real, o jogo torna esse trabalho perceptível e identificável.
4. Se ninguém estiver construindo, a orientação explica o bloqueio real e uma ação possível para o jogador.
5. O jogador consegue ajudar sem precisar descobrir sozinho menus ou ordens.
6. Água e comida continuam sendo priorizadas quando houver urgência.
7. A orientação não inventa nomes, tarefas, progresso nem necessidades.
8. Não há spam de avisos nem sequência obrigatória que retire liberdade do jogador.
9. Testes cobrem progresso, falta de material, ausência de trabalho, trabalho em andamento, conclusão e salvamento/retomada.
10. Playtest com pessoa que não conhece a abertura confirma compreensão; sem playtest, declarar não validada por playtest.

## Fora do escopo

- Reescrever a primeira hora inteira.
- Introduzir novas mecânicas de construção ou novos recursos.
- Forçar todos os moradores a construir ao mesmo tempo.
- Transformar a abertura em checklist ou missão linear.
- Inventar falas ou ações que não tenham acontecido na simulação.

## Definition of Done da futura implementação

- Build e testes direcionados aprovados.
- Revisão de código por alguém que não implementou a mudança.
- Playtest da sequência: primeira barraca → fogueira → abrigos restantes → primeira manhã.
- Relatório registra se o jogador percebeu o trabalho dos moradores, soube como ajudar e entendeu a próxima necessidade.
- Nenhuma integração em `main` sem autorização explícita de Ronan.
