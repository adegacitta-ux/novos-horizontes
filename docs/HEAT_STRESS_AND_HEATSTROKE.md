# Calor, estresse térmico e insolação

> Direção aprovada por Ronan em 2026-12-25. Este documento especifica uma evolução futura; não afirma que insolação já exista no jogo. A primeira entrega pode começar pelo fundador, mas o modelo de domínio deve nascer aplicável a qualquer pessoa viva da população.

## Objetivo

Representar os efeitos do calor e da exposição solar de forma gradual, fisiologicamente plausível, causal e compreensível. Insolação não é um evento aleatório nem uma penalidade aplicada apenas porque chegou o verão. O risco resulta da combinação de condições ambientais, exposição, esforço, hidratação, descanso, abrigo e características individuais que tenham suporte no modelo.

O sistema deve distinguir:
- **calor ambiental:** condição do ambiente, calculada pela simulação;
- **carga térmica/exposição:** calor acumulado pelo corpo conforme ambiente, sol/sombra, duração e esforço;
- **estresse térmico:** resposta progressiva do organismo, ainda reversível quando reconhecida e tratada;
- **exaustão pelo calor:** quadro mais grave, com sintomas e prejuízo funcional;
- **insolação/golpe de calor:** emergência médica grave, com risco de dano permanente e morte sem intervenção.

Não usar os termos como sinônimos. A representação simplificada do jogo deve preservar a diferença entre desconforto, exaustão e emergência.

## Escopo incremental

### Etapa 0 — fundação compartilhada

Criar conceitos e regras no domínio que aceitem qualquer pessoa, sem lógica duplicada para fundador e moradores. A primeira ativação jogável pode ser restrita ao fundador para validar ritmo, avisos e recuperação. A expansão para toda a população deve reutilizar exatamente o mesmo modelo e regras, não uma segunda implementação.

- O fundador continua sob controle direto do jogador.
- Para os demais moradores, a etapa inicial não precisa introduzir autonomia médica nova.
- Estado, exposição e evolução pertencem à simulação, não à camada visual.
- A câmera e a apresentação 2D/3D não podem alterar a exposição ou o resultado.

### Etapa 1 — exposição e sinais iniciais

A carga térmica deve depender, com contribuição proporcional e explicável, de:
- temperatura ambiental real da simulação e sua tendência;
- exposição direta ao sol versus sombra, cobertura ou interior adequado;
- duração contínua da exposição;
- esforço físico e intensidade/duração do trabalho;
- hidratação e acesso efetivo à água;
- possibilidade de repouso e dissipação de calor.

Não inferir exposição solar só pela estação ou pelo horário. Usar condições efetivas do local e do clima. Não assumir que qualquer construção protege do calor: cada tipo de abrigo precisa ter uma propriedade documentada.

Sinais possíveis, apresentados gradualmente e sem diagnóstico exagerado: sede aumentada, fraqueza, fadiga, tontura, dor de cabeça, náusea, confusão e perda de coordenação. A interface deve distinguir sintomas observados de diagnóstico confirmado.

### Etapa 2 — agravamento e consequências

Se a exposição continuar e não houver recuperação, o quadro pode evoluir:
1. desconforto/carga térmica elevada;
2. estresse térmico com redução de energia e produtividade;
3. exaustão pelo calor, com necessidade urgente de sombra, água e repouso;
4. golpe de calor/insolação grave, com comprometimento de saúde e risco de morte.

A progressão não deve ser instantânea nem inevitável. Deve haver sinais e oportunidades razoáveis de prevenção e intervenção. A gravidade depende de causas simuladas; não aplicar dano de saúde duplicado quando desidratação ou outra necessidade já estiver contabilizando a mesma consequência fisiológica. Definir explicitamente como os efeitos se combinam com UpdateNeeds, UpdateHealth e UpdateEnergy.

Crianças, idosos e pessoas debilitadas podem ter vulnerabilidade diferente apenas quando os dados e o modelo fisiológico forem definidos e testados; não inventar multiplicadores.

### Etapa 3 — prevenção e recuperação

Medidas coerentes:
- procurar sombra ou abrigo termicamente adequado;
- interromper ou reduzir esforço;
- descansar e permitir resfriamento;
- beber água disponível e segura;
- reorganizar tarefas para horários menos quentes;
- garantir pontos de água e locais de descanso próximos às frentes de trabalho.

Água não deve ser consumida magicamente: respeitar estoque, transporte, qualidade e acesso. A sombra também deve existir no mapa e depender de cobertura real, quando essa informação estiver disponível.

### Etapa 4 — população e autonomia

Expandir para todas as pessoas vivas usando o mesmo código de domínio. Cada pessoa deve acumular sua própria exposição de acordo com onde está e o que faz. A comunidade pode:
- perceber sintomas e interromper trabalho perigoso;
- priorizar água, sombra e descanso;
- ajudar alguém incapacitado quando houver capacidade e acesso;
- reorganizar tarefas e turnos conforme a necessidade coletiva.

Não transformar toda a população em pacientes ao mesmo tempo por um modificador global. A exposição é individual e espacial. A autonomia deve respeitar tarefas manuais do fundador, urgências, ferramentas, reservas, distâncias e limites de trabalhadores.

## Integração com o ecossistema

O sistema liga-se somente por causalidade real:
- **clima e estações:** temperatura, radiação/exposição e duração das condições quentes;
- **água:** hidratação, disponibilidade, acesso, qualidade e transporte;
- **vegetação e território:** sombra real e sua mudança conforme crescimento ou remoção;
- **construções:** abrigo e condições internas conforme materiais e projeto, quando simulados;
- **trabalho e economia:** produtividade, faltas temporárias, reorganização de tarefas e custos de prevenção;
- **saúde e sociedade:** cuidados, recuperação, incapacidade, mortalidade e memória de acontecimentos;
- **informação:** avisos, explicações e crônica somente quando eventos confirmados ocorrerem.

Não criar um sistema de temperatura paralelo: integrar com a temperatura ambiental já prevista no GDD e com a futura medição térmica da simulação.

## Interface e explicabilidade

Um aviso importante deve responder: o que está acontecendo, qual a causa, quem está afetado, o que pode acontecer se continuar e o que pode ser feito. Mostrar:
- estado atual e tendência;
- fatores confirmados (calor, sol/sombra, esforço, água);
- pessoa(s) afetada(s);
- gravidade e urgência;
- ação preventiva ou de recuperação disponível.

Não mostrar percentuais de risco falsamente precisos. Quando o jogo não souber se alguém está com insolação, mostrar sinais observados e indicar que o diagnóstico é incerto.

## Regras técnicas e compatibilidade

- Implementar no domínio C# puro, por minuto de simulação, com determinismo.
- Mesmo estado, semente e comandos devem produzir o mesmo resultado.
- Estado de exposição e condição térmica deve ser salvo e restaurado sem saltos; definir defaults/migração para saves anteriores antes de ativar a mecânica.
- Não depender da câmera, do modo 2D/3D ou de a pessoa estar visível.
- Evitar nós individuais para representar o sistema.
- Integrar com saúde, energia, necessidades, clima, abrigo e tarefas existentes; não duplicar hidratação nem dano.
- Manter desempenho com população crescente.

## Testes e critérios de aceite

1. Exposição contínua em calor e sol aumenta a carga mais que repouso à sombra, mantendo os demais fatores iguais.
2. Esforço físico aumenta a carga térmica em comparação com repouso no mesmo ambiente.
3. Acesso efetivo à água, sombra e repouso favorece recuperação; água indisponível não é consumida.
4. O sistema apresenta sinais antes de consequências graves e permite intervenção.
5. A condição não progride quando a pessoa está em ambiente de recuperação apropriado, salvo limites documentados.
6. Cada pessoa tem estado individual; uma pessoa abrigada não recebe exposição de outra que trabalha ao sol.
7. O fundador mantém controle manual; a autonomia dos moradores não cancela ordens manuais do jogador.
8. Saves antigos continuam carregando e o save/load preserva a evolução térmica.
9. Resultados são idênticos em execuções determinísticas e nos modos 2D/3D.
10. Testes cobrem recuperação, agravamento, limites, mortes, ausência de água, condições de abrigo e regressões em saúde/energia.

## Fora do primeiro passo

Não incluir de início doenças infecciosas, queimaduras solares, medicamentos, tratamentos clínicos complexos ou pesquisa médica. Plantas medicinais e conhecimento de saúde seguem o Marco 4 e o documento BOTANY_AND_MEDICINAL_KNOWLEDGE.md. A prioridade é uma mecânica pequena, causal, segura e testável.
