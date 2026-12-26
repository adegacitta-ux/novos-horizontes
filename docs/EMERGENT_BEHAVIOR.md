# Rotinas e comportamentos emergentes

> Documento de direção de produto para tornar a sociedade perceptivelmente viva. Descreve princípios e propostas de evolução; não afirma que todos os comportamentos estejam implementados nem aprova automaticamente cada ideia como requisito de escopo imediato.

## 1. Princípio de design

**O mundo não deve esperar o jogador para viver.**

Os habitantes têm necessidades, rotinas, relações, iniciativa e histórias próprias. Mesmo quando o jogador não está olhando, a comunidade continua funcionando dentro das regras da simulação.

O objetivo não é criar animações aleatórias ou uma lista rígida de atividades para cada pessoa. Os comportamentos devem surgir de necessidades, oportunidades, relações, contexto, capacidades e condições reais do mundo. A apresentação deve tornar essas decisões legíveis.

Este princípio complementa os pilares de Sociedade, Economia e Ambiente do GDD.

## 2. Regras gerais

1. **Causa antes de animação.** Um gesto visual representa uma ação ou estado real; nunca inventar uma atividade só para preencher a tela.
2. **Autonomia com explicação.** Decisões autônomas devem ter fatores identificáveis e, quando relevante, um motivo principal consultável.
3. **Prioridade ao necessário.** Sobrevivência, segurança e trabalhos urgentes prevalecem sobre lazer e conveniência, conforme as regras de cada sistema.
4. **Interrupção coerente.** Uma atividade livre pode ser interrompida por uma necessidade ou tarefa prioritária; não interromper ações críticas sem regra explícita.
5. **Personalidade sem excesso de atributos.** Preferências e diferenças individuais só entram quando alterarem escolhas ou relações de forma observável.
6. **Determinismo.** Com a mesma partida, semente e comandos, a simulação deve produzir os mesmos resultados.
7. **Escala.** Não atualizar todos os habitantes em todos os quadros. Usar agendamento, frequências adequadas e níveis de detalhe sem mudar resultados importantes.
8. **Separação de camadas.** Domínio decide o que acontece; Presentation mostra postura, gesto, objeto e feedback. O modo 2D e o 3D devem representar a mesma simulação.
9. **Sem microgerenciamento obrigatório.** O jogador pode orientar prioridades e dar ordens ao fundador, mas a comunidade deve continuar capaz de operar sozinha.
10. **Sem punição invisível.** Se uma rotina falhar ou for bloqueada, a causa precisa ser verificável.

## 3. O que já existe e deve ser reaproveitado

Não recriar sistemas existentes com nomes diferentes. A documentação atual já descreve:

- necessidades, trabalho, cansaço, sono e recuperação;
- alimentação e consumo de estoque;
- humor, estresse, amizades, rivalidades, casais e memória;
- ocupações de tempo livre: cuidar de barracas, ensinar, cuidar dos animais, calçar trilhas, plantar mudas e passear;
- roda de conversa e festas;
- escolha autônoma de trabalho, com prioridade, aptidão, falta de recursos e distância;
- ajuda entre moradores nas obras, e a de todos quando falta algo para o dia;
- limite de pessoas por meta e por fonte, para o grupo não correr todo para o mesmo lugar;
- ofícios das casas, que os outros cobrem quando falta para o dia, e primeiros negócios;
- visitantes, pedidos para ficar e partidas;
- rotina de animais e criação.

Esses sistemas são a base. O trabalho futuro deve identificar lacunas reais, melhorar coerência e conectar comportamentos, em vez de duplicar funcionalidades.

## 4. Grupos de comportamento

### 4.1 Rotina e autocuidado

**Direção:** cada pessoa responde às próprias necessidades e ao ambiente sem exigir uma ordem constante.

Possíveis refinamentos:
- procurar abrigo disponível durante chuva ou condições severas, quando isso for compatível com o trabalho e a distância;
- escolher um local adequado para comer, descansar ou dormir, respeitando os abrigos e estados já existentes;
- considerar recuperação, fome, frio e urgência antes de iniciar atividades não essenciais;
- tornar mais clara a transição entre trabalho, pausa, alimentação, descanso e sono.

Para o fundador, a ordem direta do jogador continua prevalecendo. A automação de velocidade durante o sono deve seguir a decisão registrada em `docs/DECISIONS.md` e a especificação correspondente no GDD; não alterar pausa global nem confundir sono de outros habitantes com o sono do fundador.

### 4.2 Cooperação espontânea

**Direção:** moradores podem ajudar quando há uma necessidade coletiva, sem transformar a ajuda em uma ordem permanente.

Já existe, e deve ser reaproveitado: o grupo se ajuda nas obras, cada meta e cada fonte recebem só as pessoas de que precisam, e todos ajudam quando falta algo para o dia.

Propostas a validar:
- levar materiais até a obra ou o posto de outra pessoa quando isso realmente reduzir o tempo de conclusão;
- cobrir uma atividade essencial assim que a pessoa responsável ficar indisponível, antes de a falta aparecer no estoque.

A cooperação não deve ignorar aptidão, distância, ferramentas, reservas, limites de trabalho ou prioridades já existentes. Toda ajuda deve ter um efeito mensurável no domínio.

### 4.3 Aprendizado e transmissão de conhecimento

**Direção:** habilidades podem se desenvolver pela prática e pela convivência entre pessoas.

O sistema atual já inclui lições no tempo livre, em que quem sabe mais ensina quem sabe menos, e o filho que pode seguir o ofício da casa. Evoluções possíveis:
- levar em conta também a relação entre aprendiz e instrutor;
- registrar prática e aprendizado sem conceder progresso instantâneo ou ilimitado;
- permitir que conhecimento útil seja transmitido entre gerações;
- futuramente, ligar educação formal, profissões e instituições ao avanço da sociedade.

O aprendizado deve ter custo de tempo, limites e resultados testáveis. Não confundir observar uma ação na apresentação com adquirir conhecimento no domínio.

### 4.4 Convivência e vida social

**Direção:** relações influenciam onde as pessoas passam tempo, com quem cooperam e como reagem a acontecimentos.

Propostas a validar:
- visitas espontâneas a amigos e familiares, quando distância, disponibilidade e contexto permitirem;
- conversas em locais adequados, sem criar aglomerações artificiais;
- preferências por companhia ou atividades coerentes com relações existentes;
- encontros e celebrações motivados por fatos reais, como casamento, nascimento, chegada de moradores ou recuperação de uma crise.

As relações devem continuar sendo calculadas pelas regras existentes. Não criar afinidade apenas porque duas pessoas foram colocadas lado a lado para uma animação.

### 4.5 Ecossistema e animais

**Direção:** animais e ambiente devem parecer parte de um ecossistema, não objetos estáticos.

Possíveis evoluções:
- rotinas de procura de alimento, água, descanso e abrigo;
- mudanças de comportamento por clima, estação, ameaça e presença humana;
- consequências observáveis da pressão de caça e da recuperação de recursos;
- escolhas de caminhos e locais de descanso coerentes com o terreno.

A simulação deve manter custos computacionais proporcionais. Para animais distantes ou pouco relevantes, usar atualização simplificada sem perder consequências importantes.

### 4.6 Visitantes e acontecimentos emergentes

**Direção:** visitantes chegam com motivos e circunstâncias que possam ser explicados.

Possíveis evoluções:
- visitantes interessados em morar, trabalhar, comerciar ou encontrar alguém;
- permanência influenciada por condições reais, acolhimento, recursos e relações;
- oportunidades e problemas que surjam da situação da comunidade, sem eventos aleatórios sem causa;
- consequências futuras ligadas a acontecimentos registrados na crônica e às memórias dos envolvidos.

Não antecipar sistemas econômicos, políticos ou diplomáticos antes do marco correspondente no roadmap.

### 4.7 Celebrações e marcos comunitários

**Direção:** conquistas e acontecimentos importantes podem ganhar expressão coletiva.

Propostas a validar:
- pequenas comemorações por eventos reais;
- festas que exijam tempo, preparação e recursos compatíveis;
- participação variável conforme relações, humor, disponibilidade e contexto;
- registro do acontecimento na crônica e nas memórias pertinentes.

Celebrações não devem ser gratuitas por padrão nem bloquear tarefas urgentes. A festa existente deve ser reaproveitada e ampliada, não duplicada.

## 5. Prioridade sugerida

A ordem abaixo é uma recomendação de planejamento, não uma promessa de implementação nem uma mudança automática no roadmap.

| Prioridade | Tema | Motivo |
|---|---|---|
| P0 — validar base | Rotina de sono, alimentação, trabalho e descanso | Tornar transições existentes coerentes e compreensíveis |
| P1 | Cooperação espontânea | Reduzir períodos ociosos e gargalos sem microgerenciamento |
| P1 | Convivência e visitas entre conhecidos | Dar presença às relações já simuladas |
| P1 | Aprendizado entre moradores | Reforçar aptidões e transmissão entre gerações |
| P2 | Rotina ecológica mais rica | Fazer animais e ambiente reagirem ao contexto |
| P2 | Visitantes com motivações mais variadas | Conectar sociedade, oportunidades e crescimento |
| P2 | Celebrações ligadas a acontecimentos | Dar expressão emocional a marcos reais |

## 6. Arquitetura e desempenho

- A lógica pertence ao domínio, em C# puro, e não à cena ou ao script visual.
- Preferir decisões por eventos e avaliações agendadas em intervalos adequados, não por quadro.
- Reaproveitar os sistemas e dados existentes de necessidades, trabalho, relações, memórias, animais e eventos.
- Registrar fatores relevantes e motivo principal quando a decisão autônoma puder surpreender o jogador.
- Evitar criar uma entidade, timer ou Node visual separado para cada microatividade sem necessidade medida.
- A apresentação pode simplificar animações fora da tela, mas não pode alterar o resultado da simulação.
- Preservar determinismo, IDs estáveis e compatibilidade de salvamentos. Se uma nova decisão exigir estado persistente, documentar a migração e testá-la.
- Medir CPU e memória com população crescente antes de aumentar a frequência ou o detalhe.
- Não transformar cada gesto em um evento histórico. A crônica guarda acontecimentos significativos; ações repetitivas devem ser agregadas ou permanecer apenas no estado atual.

## 7. Transparência para o jogador

Quando uma escolha autônoma for relevante, a interface deve conseguir responder:
1. O que a pessoa decidiu fazer?
2. Qual foi o principal motivo?
3. O que ela precisa para concluir?
4. O que pode interromper ou impedir a atividade?

A explicação deve vir dos fatores reais usados pela simulação, não de uma justificativa criada apenas para a interface.

## 8. Critérios de aceite para futuras implementações

Uma dinâmica só deve ser considerada pronta quando:

- tiver uma causa de domínio reproduzível;
- respeitar necessidades, prioridades, capacidades, distância e recursos;
- puder ser interrompida ou concluída segundo regras explícitas;
- não duplicar sistemas já existentes;
- apresentar gesto, objeto e postura corretos nos modos 2D e 3D;
- não gerar sobreposição, atravessamento de construções ou objetos flutuantes;
- tiver testes de domínio para decisão, limites, interrupções e determinismo;
- tiver testes de apresentação para feedback visual e interação;
- não exigir microgerenciamento para a comunidade funcionar;
- tiver impacto de desempenho medido em escala representativa;
- registrar fatos na memória ou crônica somente quando forem realmente significativos.

## 9. Fora do escopo deste documento

Este documento não autoriza, por si só:
- implementar todos os comportamentos de uma vez;
- adicionar dezenas de traços de personalidade ou rotinas fixas;
- criar eventos aleatórios sem causa simulada;
- alterar o calendário, a velocidade geral ou as regras de pausa;
- antecipar sistemas de marcos futuros;
- reescrever a arquitetura ou duplicar sistemas existentes.

Cada comportamento deve ser proposto em uma etapa pequena, ligado ao roadmap, com escopo, critérios de aceite e testes próprios.

## 10. Acontecimentos que continuam

**Princípio:** um acontecimento nasce do estado do mundo, muda esse estado e segue tendo efeito depois que a janela fecha. A partida não deve parecer uma lista de missões soltas.

### 10.1 Causa e consequência
- Todo acontecimento importante tem uma causa que a simulação conhece: ambiente, necessidade, decisão, relação ou recurso. A tela revela o que aconteceu, mas não o provoca.
- A escolha do jogador muda algo real, como pessoas, relações, estoque ou tarefas, e o efeito pode gerar situações novas.
- O efeito é proporcional. Não se inventa consequência só para a escolha parecer importante.

### 10.2 Nem tudo pede uma decisão

| Tipo | Quando usar | Como aparece |
| --- | --- | --- |
| Decisão | O jogo precisa da escolha do jogador, como em um dilema | Janela, com o tempo parado |
| Aviso | Há risco, bloqueio ou mudança importante | Alerta, com causa e solução |
| Observação | Algo interessante foi visto e nada é exigido | Balão, sinal no mapa ou crônica |
| Resposta dos moradores | O grupo sabe resolver sozinho | Ação visível, sem interromper |

Valem as regras de pausa de `docs/UI_UX.md` e dos dilemas.

### 10.3 Pessoas com história
- O que se diz de alguém precisa valer no jogo. Hoje a história dos visitantes é só texto: Glória "conhece ervas e plantio", mas isso só aparece como aptidão para a natureza. Quando houver plantio e ervas, o conhecimento dela passa a contar.
- Quem chega, fica ou parte tem motivo ligado à própria história e às condições da comunidade.
- Depois de aceita, a pessoa vive pelas mesmas regras dos outros: necessidades, abrigo, trabalho, descanso, relações, família e velhice. Ela continua mudando, aprende, faz amigos, discorda, troca de ocupação e deixa legado. Não vira um bônus.
- Relações vêm da convivência, não do texto de um evento. Gostos e jeito de ser influenciam as escolhas, sem decidir tudo.

**Antes de acolher.** A janela mostra só o que a simulação sustenta: se há abrigo e comida, o que mais uma pessoa pesa no estoque, do que ela precisa e em que é boa. Não promete que uma aptidão será útil se não houver trabalho para ela, nem inventa previsões em números.

**Se for recusada.** A pessoa vai embora no barco e, como já acontece hoje, pode voltar em outra visita. Os laços que ela fez continuam, e só sente falta quem de fato se ligou a ela.

Se a simulação não conhece um pensamento, um parentesco ou uma lembrança, o jogo não o afirma.

### 10.4 Animais
Avistar um bicho não vira missão nem janela. Descobertas, fugas, ataques e filhotes vêm das populações da ilha, conforme `docs/ISLAND_ECOSYSTEM.md`.

### 10.5 Exemplos
- **Galinhas:** hoje elas surgem no dia 18, vindas de um naufrágio. No futuro, os moradores podem ouvir cacarejos ou achar rastros antes. O jogador decide se faz o galinheiro; depois, trato, fugas e filhotes seguem sozinhos.
- **Viajante:** chega com motivo e história. Se fica, passa a fazer parte das relações e do trabalho. Se é recusada, segue viagem, e quem a conheceu pode se lembrar.

### 10.6 Pronto quando
- A causa pode ser apontada no estado da simulação.
- A janela com o tempo parado só aparece quando há uma decisão a tomar.
- As opções oferecidas são ações que o jogo sabe executar.
- Acolher ou recusar muda o estado da partida, e a pessoa mantém identidade e laços depois disso.
- O efeito continua depois de salvar e carregar, e a mesma semente dá o mesmo resultado.
- A crônica conta só o que aconteceu.

### 10.7 Conflitos: causa, escolha e memória
Furto, disputa por recursos e quebra de acordo nascem do estado da simulação. A janela é só um momento de algo que continua.

**Hoje.** O único conflito desse tipo é o furto de comida, a partir do dia 25. Só furta quem está tenso e desconfiado, e o jogo diz o que mais pesa no humor da pessoa. Saem 12 de comida do estoque, e o jogador pode punir, perdoar ou abrir o estoque, que custa 2 de comida por pessoa. Além do efeito em quem furtou, a escolha muda a confiança de todos os outros na mesma medida.

**Direção:**
- Dizer o que sumiu, quanto e quem foi afetado. A quantidade na janela, no estoque e na crônica é a mesma, cobrada uma vez só.
- Explicar o que contribuiu quando a simulação souber, como fome, escassez, regra de divisão, confiança ou histórico. Separar o que foi visto do que é suposição, sem inventar intenção.
- Tratar de modo diferente erro, necessidade e quebra de regra, quando houver dados para isso.
- Cada morador reage conforme a relação com quem furtou, o que viveu e o que sabe, no lugar de um efeito igual para todos.
- Repetir, reparar o dano e recuperar a confiança dependem do que acontece depois, e não só de um prazo.
- Regras da comunidade e justiça vêm com o governo, mais adiante.

### 10.7.1 Tensões e conflitos cotidianos

Nem toda divergência vira uma briga, e a comunidade não deve permanecer em conflito constante. Cooperação, amizade, tolerância e períodos de harmonia são resultados legítimos da convivência. O objetivo é que diferenças individuais e circunstâncias possam produzir tensões reconhecíveis quando houver causa, sem sortear discussões para preencher a rotina.

**Possíveis causas, quando sustentadas pelo estado da simulação:**
- percepção de distribuição injusta de comida, abrigo, roupas, ferramentas ou outros recursos escassos;
- desequilíbrio persistente na contribuição para tarefas coletivas, considerando aptidão, saúde, idade, disponibilidade e responsabilidades;
- competição por oportunidades, espaço, propriedade ou trabalho;
- divergências sobre decisões do fundador ou regras comunitárias, conforme confiança, experiência e interesses;
- histórico de desrespeito, promessas quebradas, dano não reparado ou rivalidade entre pessoas e famílias;
- chegada de novos moradores, que pode gerar acolhimento, curiosidade, cautela ou desconfiança diferentes entre os habitantes.

**Escala possível de reação, não uma sequência obrigatória:**
1. desconforto ou insatisfação;
2. ressentimento que persiste quando a causa não é resolvida;
3. mudança de convivência, cooperação ou preferência por companhia;
4. reclamação ou confronto aberto;
5. consequência duradoura, como afastamento, ruptura, mudança de grupo ou partida, apenas quando as regras e a gravidade justificarem.

A pessoa não deve ser considerada preguiçosa ou injusta apenas por contribuir menos. A simulação precisa distinguir escolha, incapacidade, doença, cansaço, falta de oportunidade, tarefa bloqueada e responsabilidades diferentes. A percepção de injustiça também pode estar equivocada: mostrar o que cada morador sabe e percebe, sem atribuir conhecimento que não possui.

**Regras de coerência:**
- a tensão nasce de fatos e percepções individuais; não usar sorteios independentes de briga;
- relações prévias, personalidade já representada, memória e contexto influenciam a reação;
- moradores diferentes podem interpretar o mesmo acontecimento de formas distintas;
- uma causa resolvida pode reduzir a tensão, mas não apaga automaticamente o histórico;
- conflito não deve interromper necessidades críticas nem produzir sabotagem sem regra e motivação sustentadas;
- uma discussão não precisa causar dano material, violência ou partida;
- a interface distingue fato observado, interpretação do morador e causa ainda desconhecida;
- eventos sociais só são registrados quando tiverem importância para a pessoa ou comunidade, evitando transformar cada reclamação em notícia.

**Exemplos para validar:**
- Uma pessoa saudável e disponível percebe que sempre assume uma tarefa pesada enquanto outra evita colaborar; pode reclamar, mas a avaliação precisa considerar as tarefas e limitações reais de ambas.
- Um recurso escasso é distribuído de modo desigual; moradores afetados reagem conforme necessidade, relação com os envolvidos e conhecimento da decisão.
- Um recém-chegado é acolhido por um amigo e recebido com cautela por um rival; não há reação coletiva uniforme.
- Uma obra ou crise exige cooperação; rivais podem evitar o mesmo trabalho conforme a regra existente, mas uma necessidade urgente pode justificar exceção.
- A causa de uma tensão é resolvida; alguns vínculos melhoram, enquanto outros preservam ressentimento por causa de experiências anteriores.

Esses exemplos são cenários de validação, não eventos obrigatórios nem novos gatilhos numéricos. Reaproveitar humor, estresse, relações, memória, confiança, promessas, regras de trabalho e eventos já existentes. Não criar um segundo sistema de relações ou uma personalidade paralela.

### 10.8 Promessas
Uma promessa é um compromisso com alguém, e não só uma escolha de diálogo.

**Hoje.** A partir do dia 23, um morador pede algo que falta de verdade, uma promessa de cada vez e com prazo. O jogo guarda quem pediu, o quê, até quando e o resultado: pedida, em aberto, cumprida, quebrada ou recusada. Tudo continua depois de salvar. Cumprir ou quebrar muda a confiança de todo o grupo, com peso maior em quem pediu.

**Direção:**
- O efeito vem primeiro para quem pediu e para quem prometeu. Outra pessoa só reage se tinha interesse, esperava aquilo, participou ou ficou sabendo. Isso substitui a mudança igual para todos.
- O tamanho da reação depende da importância do pedido, da relação e das promessas anteriores.
- Cancelar ou combinar outro prazo pode existir mais tarde, com regra própria. Nada é dado como quebrado antes do prazo.
- Uma festa prometida pode aproximar quem participou, deixar lembranças ou gerar atritos, conforme quem esteve lá e o que houve.
- O jogo mostra quem espera o quê e até quando, sem interromper à toa. A crônica registra a promessa, o resultado e o que veio depois, e não cada conferência de prazo.

### 10.9 Pronto quando, em conflitos e promessas
- A causa e os números da janela batem com a simulação.
- Só reage quem tem motivo que o jogo consegue explicar.
- Prazo, resultado e efeitos continuam depois de salvar e carregar, e a mesma semente dá o mesmo resultado.
- Tudo amplia os sistemas atuais de promessas, confiança, relações e crônica, sem um segundo sistema.

### 10.10 Passado, presente e futuro de cada pessoa
- **Passado:** de onde veio, família, trabalho, perdas e o que viveu na ilha.
- **Presente:** necessidades, desejos, relações, ofício e como vê o que acontece.
- **Futuro:** o que pode mudar, aprender ou deixar. É possibilidade, nunca fato certo.

Uma parte influencia a outra. O que alguém viveu explica um desejo, e o resultado muda o que vem depois. Ninguém se resume a um traço.

**Hoje.** Ana, Bento e Clara, que vieram no barco, contam a sua história junto do fogo, entre os dias 3 e 7, e cada um revela um desejo. A história e o desejo ficam no painel da pessoa. O andamento é contado do estado real e aparece nos objetivos da primeira semana. Quando o desejo se cumpre, a pessoa passa a render 10% a mais, sem prazo para acabar, e a Crônica registra.

| Quem | O que viveu | Desejo |
| --- | --- | --- |
| Ana | O pomar da família perdido na seca, e a fome | 40 de comida guardada |
| Bento | O irmão morto em uma noite de geada | Roupa de pele para todos |
| Clara | As ferramentas que fez, vendidas por outros | Uma bancada |

O que a pessoa viveu explica o desejo, mas não dá ofício nem habilidade que ela não tenha.

**Direção:**
- Todo desejo tem dono, motivo, condição, andamento e efeito definidos, e pode ser cumprido, abandonado ou trocado por outro, com motivo registrado.
- O andamento continua à vista depois da primeira semana.
- Outros moradores também têm desejos, nascidos do que viveram, inclusive na ilha.
- Um desejo frustrado ou cumprido muda a pessoa só por regra que exista. Sem regra, a história é contada sem prometer efeito.
- Separar o que aconteceu, o que a pessoa lembra, o que ela acha e o que pode vir.
- Quem morre ou parte deixa a história na Crônica e nos laços.

### 10.11 Pronto quando, em histórias pessoais
- O passado mostrado foi estabelecido no jogo, e conversa, painel e Crônica contam a mesma coisa.
- O efeito anunciado é aplicado uma vez só, com condição e duração ditas na tela.
- Tudo continua depois de salvar e abrir, com o mesmo resultado para a mesma semente.
- Amplia memória, relações, promessas e Crônica, sem outro sistema de personalidade.
