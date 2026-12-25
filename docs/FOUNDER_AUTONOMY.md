# Autonomia do fundador

## Objetivo

O fundador é o personagem controlado diretamente pelo jogador, mas não deve ficar imóvel ou improdutivo quando não há uma ordem manual ativa. Quando estiver sem comando, deve conseguir escolher atividades úteis e coerentes com a situação da comunidade.

A autonomia não elimina o controle direto. O jogador continua podendo direcioná-lo a qualquer ação disponível, e uma ordem manual tem prioridade sobre decisões autônomas.

Esta especificação descreve o comportamento desejado. **Não afirma que a autonomia do fundador já esteja implementada.**

## Princípios

1. **Controle do jogador primeiro:** ordens manuais explícitas prevalecem sobre a autonomia.
2. **Autonomia sem microgerenciamento:** quando não há ordem manual, o fundador avalia necessidades e escolhe uma atividade possível.
3. **Continuidade:** ao concluir uma atividade, avalia novamente o contexto e pode escolher outra, sem ficar parado à espera de clique.
4. **Causalidade:** toda atividade deve responder a uma necessidade, oportunidade ou objetivo observável.
5. **Coerência com a comunidade:** o fundador considera estoque, tarefas, construções, ferramentas, capacidade, prioridades e trabalho dos demais moradores.
6. **Não competir nem duplicar:** evita tomar tarefas que já têm trabalhadores suficientes ou consumir recursos necessários a prioridades mais urgentes.
7. **Limites humanos:** necessidades pessoais, cansaço, saúde, clima, abrigo, noite, ferramentas, distância e segurança continuam valendo.
8. **Explicabilidade:** o jogo deve conseguir indicar por que o fundador escolheu aquela atividade e por que está parado quando não há opção viável.
9. **Determinismo e persistência:** mesmas condições, comandos e semente devem produzir as mesmas decisões; saves devem preservar ordens manuais e estado necessário.
10. **Paridade visual:** a autonomia é parte da simulação e deve funcionar igualmente em 2D e 3D.

## Modos de comportamento

### 1. Ordem manual ativa

Quando o jogador emite uma ordem explícita, o fundador deve atendê-la. A autonomia fica suspensa enquanto a ordem estiver válida.

- Uma ordem manual não deve ser substituída por uma escolha autônoma de maior pontuação.
- Se a ordem se tornar impossível, inválida ou for cancelada, o fundador retorna à avaliação autônoma.
- O comportamento diante de uma interrupção deve respeitar a ação em andamento: não perder carga, materiais, progresso ou estado de ferramenta.
- Se uma ação não puder ser interrompida com segurança, deve terminar a etapa indivisível e então atender ao comando, salvo quando a regra da ação permitir cancelamento imediato.

### 2. Sem ordem manual

O fundador avalia oportunidades e escolhe uma atividade possível. A seleção deve reutilizar, sempre que adequado, os mecanismos existentes de escolha de trabalho, urgência, disponibilidade, habilidade, distância e capacidade.

Exemplos de atividades possíveis, quando os sistemas correspondentes já existirem:
- buscar água e alimentos;
- coletar madeira, pedra ou outros recursos;
- transportar materiais e abastecer o estoque;
- ajudar em uma construção ou reparo;
- fabricar ferramentas;
- cuidar de animais;
- apoiar tarefas comunitárias;
- descansar ou realizar atividades de lazer quando não houver trabalho apropriado.

A lista não é uma obrigação fixa nem uma sequência diária. O fundador só executa atividades que sejam válidas no estado atual do jogo.

### 3. Atividade concluída

Depois de terminar uma atividade, o fundador reavalia o mundo e escolhe a próxima tarefa. Deve existir uma pequena cadência de decisão para evitar reavaliação excessiva a cada minuto e comportamento nervoso entre tarefas.

### 4. Necessidades pessoais e segurança

Necessidades urgentes podem superar a escolha de trabalho autônomo, conforme as regras gerais de sobrevivência:
- sede, fome e saúde;
- frio, abrigo e descanso;
- riscos ambientais e animais;
- noite e condições de deslocamento.

Uma ordem manual deve respeitar limites de segurança já definidos pelo jogo. O sistema não deve criar imunidade ou ignorar necessidades críticas apenas porque o jogador deu uma ordem.

## Prioridade e escolha de tarefas

A seleção deve considerar, em conjunto:
1. segurança e necessidades pessoais urgentes;
2. ordens manuais explícitas;
3. tarefas comunitárias urgentes e objetivos ativos;
4. oportunidades que contribuam para estoque, construção, manutenção e produção;
5. atividades de desenvolvimento e convivência;
6. descanso ou espera, quando não houver opção adequada.

A ordem acima é uma orientação de design, não uma regra rígida que substitui a pontuação e as prioridades já existentes. A implementação deve verificar conflitos com as regras atuais e preservar exceções justificadas.

Para evitar duplicação:
- verificar quantas pessoas já estão na tarefa;
- respeitar limites de trabalhadores por obra ou fonte;
- verificar estoque atual, reservas e capacidade;
- não coletar recursos sem demanda ou espaço útil;
- não interromper tarefas comunitárias que estejam sendo executadas adequadamente por outros moradores;
- considerar se a habilidade do fundador torna a tarefa mais adequada para outra pessoa.

## Diferença entre fundador e moradores

O fundador continua sendo um personagem especial:
- é controlado diretamente pelo jogador;
- pode agir autonomamente apenas quando não há ordem manual ativa;
- não deve receber automaticamente a mesma atribuição persistente de trabalho dos moradores;
- deve respeitar a autonomia e as tarefas dos demais, sem assumir que é o chefe de cada atividade;
- sua autonomia não deve gerar recursos extras, produtividade artificial ou privilégios sem regra de domínio.

A implementação deve reutilizar a lógica existente de decisão dos moradores sem forçar o fundador a se comportar como um morador comum.

## Interrupção, cancelamento e retomada

Cada ordem deve ter semântica clara:
- **ordem manual:** prioridade até concluir, falhar ou ser cancelada;
- **atividade autônoma:** pode ser reavaliada ao terminar uma etapa segura ou quando surgir uma necessidade mais urgente;
- **atividade bloqueada:** explicar o motivo e procurar alternativa viável;
- **sem alternativa:** aguardar, descansar ou executar comportamento contextual apropriado, sem entrar em ciclos de tentativa.

A troca de atividade deve preservar corretamente carga, ferramentas, materiais reservados, progresso e destino de transporte. Não deve duplicar, apagar ou perder recursos.

## Interface e feedback

A interface deve distinguir:
- **Ordem do jogador:** atividade comandada manualmente.
- **Autonomia:** atividade escolhida pelo fundador.
- **Aguardando:** não há atividade viável no momento.
- **Necessidade pessoal:** interrompeu ou adiou trabalho por uma necessidade.
- **Bloqueado:** existe intenção, mas falta ferramenta, material, acesso, espaço ou outro requisito.

Quando selecionado, o fundador pode exibir uma explicação curta, como:
- “Foi buscar madeira: o estoque está baixo.”
- “Está ajudando na construção: faltam materiais e trabalhadores.”
- “Terminou a coleta e está procurando outra tarefa.”
- “Está descansando: está cansado.”
- “Aguardando: não há trabalho útil disponível.”

A explicação deve ser derivada do estado real. Não inventar intenção, motivação ou causa que não exista no domínio.

## Implementação incremental sugerida

1. **Auditar ordens atuais:** identificar como cliques, movimento, coleta, caça, construção, transporte, cancelamento e saves representam ordens do fundador.
2. **Definir distinção explícita:** separar ordem manual de atividade autônoma sem quebrar saves antigos.
3. **Primeira autonomia restrita:** quando livre, permitir que o fundador ajude em uma construção ou tarefa comunitária já elegível, respeitando limites de trabalhadores.
4. **Expandir escolhas:** adicionar coleta e transporte quando houver demanda real e espaço no estoque.
5. **Adicionar necessidades e descanso:** integrar prioridades pessoais e segurança, sem duplicar mecanismos existentes.
6. **Explicabilidade:** apresentar a atividade e a razão confirmada na interface.
7. **Ampliar autonomia:** incluir fabricação, animais e outras atividades apenas após validar cada sistema.
8. **Testar e equilibrar:** medir comportamento em simulações longas e cenários com ordens manuais frequentes.

Cada etapa precisa de testes de domínio e integração. Não implementar todas as atividades em um único passo.

## Testes obrigatórios

- Sem ordem manual, o fundador escolhe uma tarefa útil quando existe uma opção viável.
- Sem trabalho útil, não entra em ciclo infinito de tentativa nem executa atividade sem demanda.
- Uma ordem manual substitui a atividade autônoma no momento seguro correto.
- O fundador não abandona ordens manuais válidas por uma pontuação autônoma.
- Ao concluir uma atividade, reavalia e escolhe outra quando houver oportunidade.
- Não duplica trabalhadores acima dos limites.
- Não coleta acima da capacidade do estoque nem ignora reservas.
- Necessidades pessoais urgentes e segurança são respeitadas.
- Cancelar ou interromper não perde carga, ferramenta, materiais ou progresso.
- Save/load mantém estado e comportamento coerentes.
- Mesmas condições e comandos produzem decisões determinísticas.
- A simulação se comporta da mesma forma em 2D e 3D.

## Relação com outros documentos

Complementa:
- `docs/AUTONOMOUS_BEHAVIOR_SYSTEM.md` — autonomia dos habitantes;
- `docs/ORGANIC_PROGRESSION.md` — conhecimento e progressão;
- `docs/BUILDING_LIFECYCLE_AND_REUSE.md` — obras, manutenção e reaproveitamento;
- `docs/BUILDING_SYSTEM_AUDIT.md` — comportamento atual das construções;
- `docs/UI_UX.md` — apresentação de estado e motivos;
- regras de sobrevivência, tarefas, transporte, ferramentas e necessidades.

## Fora do escopo

- Retirar o controle direto do jogador.
- Permitir que o fundador execute qualquer atividade sem conhecimento, ferramenta ou requisito.
- Criar bônus de produtividade ou recursos gratuitos.
- Reescrever o sistema geral de autonomia dos moradores.
- Implementar todas as atividades na primeira entrega.
