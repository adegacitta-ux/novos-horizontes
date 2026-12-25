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


## 10. Acontecimentos causais e histórias que continuam

**Princípio:** acontecimentos devem nascer do estado real do mundo, produzir consequências coerentes e continuar influenciando a simulação depois que a janela, notificação ou cena termina. O jogo não deve parecer uma sequência de missões isoladas.

### 10.1 Origem simulada
- Todo acontecimento relevante deve ter uma origem identificável no domínio: condições ambientais, necessidades, decisões, deslocamentos, relações, disponibilidade de recursos ou outros estados simulados.
- Não criar encontros, visitantes, animais, descobertas ou crises apenas para entregar conteúdo ao jogador.
- A apresentação pode revelar um acontecimento ao jogador, mas não pode ser a causa dele.
- Quando a origem depender de informação ainda não modelada, tratar a ideia como proposta futura, não como fato já simulado.

### 10.2 Consequências e continuidade
- Uma decisão deve alterar estados reais: pessoas, relações, recursos, tarefas, população, ambiente, conhecimento ou outros sistemas pertinentes.
- As consequências devem poder persistir, propagar-se e gerar novas situações por relações causais compreensíveis.
- Um acontecimento não termina quando o jogador fecha a janela. O mundo continua a partir do estado resultante.
- Consequências devem ser proporcionais e respeitar capacidade, tempo, recursos e regras dos sistemas envolvidos.
- Não criar consequências artificiais só para tornar a escolha aparentemente importante.

### 10.3 Nem todo acontecimento é uma decisão do jogador
Classificar a forma de apresentação conforme a natureza e a urgência:
- **Decisão necessária:** usar uma janela quando uma escolha do jogador for realmente necessária e a simulação precisar aguardar essa decisão, como em um dilema definido pelas regras do jogo.
- **Observação:** apresentar como avistamento, relato, sinal no ambiente ou item da crônica quando não houver escolha necessária.
- **Resposta autônoma:** deixar os habitantes ou sistemas agirem conforme suas regras quando tiverem capacidade e autoridade para resolver a situação sem o jogador.
- **Aviso:** informar risco, bloqueio ou mudança importante sem exigir uma decisão quando o jogador puder apenas acompanhar ou orientar prioridades.

Não interromper a partida com uma janela modal para cada novidade. A pausa deve ser reservada a situações que realmente dependam da decisão do jogador; respeitar as regras próprias de dilemas, eventos e pausa global.

### 10.4 Pessoas com história própria
- Cada pessoa deve ser compreendida como indivíduo persistente, com passado, aptidões, conhecimentos, necessidades, relações e circunstâncias.
- Motivações e preferências devem influenciar escolhas apenas quando houver estado simulado que as sustente.
- Conhecimentos declarados em um evento, como experiência com ervas ou plantio, devem corresponder a capacidades utilizáveis no domínio quando essa mecânica existir; não podem ser apenas texto decorativo.
- A chegada, permanência, partida, acolhimento ou recusa de um visitante deve ter motivos e efeitos coerentes com sua história e com as condições da comunidade.
- Relações, aprendizados, conflitos e contribuições podem evoluir após o evento inicial; não reduzir personagens a bônus, penalidades ou missões descartáveis.
- Não inventar pensamentos, memórias, parentescos ou experiências que não estejam registrados ou sustentados pela simulação.

### 10.5 Animais e acontecimentos ecológicos
- Animais devem ter origem, habitat, necessidades e comportamento compatíveis com o ecossistema definido para a ilha.
- Descobertas de fauna, capturas, fugas, ataques, deslocamentos e reprodução devem decorrer de populações e condições ecológicas plausíveis.
- A domesticação deve ter custos, manejo e consequências próprias, sem apagar a distinção entre fauna selvagem e animais sob cuidado humano.
- O jogador pode observar animais sem que todo avistamento vire missão ou janela de escolha.
- Seguir docs/ISLAND_ECOSYSTEM.md para a direção ecológica e distinguir fatos biológicos, inferências e simplificações da simulação.

### 10.6 Exemplo de aplicação
Uma população de galinhas ferais existe em uma área costeira porque há habitat e alimento adequados. Os habitantes podem descobrir rastros, ouvir cacarejos ou avistar as aves. Se a comunidade tiver condições e capacidade, pode organizar uma captura; o jogador pode decidir construir um galinheiro ou deixar as aves livres, conforme as opções realmente implementadas. Depois disso, alimentação, manejo, fugas, reprodução e predação continuam sendo resolvidos pelas regras do mundo.

Uma viajante pode chegar ao assentamento por uma rota e motivo plausíveis. Sua história, habilidades e condições são apresentadas ao jogador. Se for acolhida, passa a integrar a população e suas relações, necessidades e conhecimentos continuam evoluindo; se for recusada, segue seu caminho conforme as regras de deslocamento e sobrevivência existentes. O evento não deve congelar sua história no momento da escolha.

Esses exemplos ilustram a direção de design; não afirmam que todas as mecânicas descritas já estejam implementadas.

### 10.7 Critérios de aceite
- O acontecimento tem causa identificável no estado da simulação.
- A interface distingue decisão necessária, observação, aviso e resposta autônoma.
- A janela modal só aparece quando uma decisão do jogador for necessária.
- As opções oferecidas correspondem a ações realmente disponíveis e consequências sustentadas pelo domínio.
- A decisão altera estados reais e suas consequências persistem depois que a janela fecha.
- Pessoas mantêm identidade, conhecimentos, relações e trajetória coerentes após eventos de chegada ou acolhimento.
- Acontecimentos envolvendo fauna respeitam a ecologia e a origem plausível dos animais.
- A crônica registra somente fatos que ocorreram, sem criar causas ou motivações retroativamente.
- A mesma semente, estado e comandos mantêm o determinismo.
- A simulação continua sem exigir microgerenciamento ou interrupções desnecessárias.


## 11. Personagens e continuidade de vida

Um evento de chegada, acolhimento, recusa, descoberta ou conflito é um capítulo da trajetória de uma pessoa, não a finalidade da sua existência. Depois que o evento termina, o personagem continua vivendo segundo necessidades, conhecimentos, habilidades, relações, objetivos, circunstâncias e oportunidades reais do mundo.

### Chegada e acolhimento
Antes de uma decisão de acolhimento, apresentar apenas consequências relevantes que o domínio consiga sustentar: capacidade de abrigo, disponibilidade de alimento, pressão adicional sobre recursos, necessidades imediatas e benefícios plausíveis das habilidades/conhecimentos do visitante. Não inventar projeções numéricas nem garantir que uma habilidade será útil sem tarefa compatível.

Se acolhido, o visitante passa a integrar a população e segue as mesmas regras de necessidades, autonomia, trabalho, descanso, relações, envelhecimento e história dos demais. Deve procurar abrigo e participar da vida comunitária de forma coerente com o estado e as oportunidades disponíveis.

Se recusado, não desaparece sem explicação: segue uma trajetória plausível, caso o mundo e a simulação suportem essa continuidade. Relações formadas antes da decisão podem influenciar reações e memória, mas não presumir amizade ou tristeza sem estado relacional correspondente.

### Identidade além do evento
- Habilidades e conhecimentos devem ter efeito funcional apenas nos sistemas em que existam oportunidades compatíveis.
- Preferências e traços influenciam decisões sem determinar mecanicamente toda a personalidade.
- Relações mudam por interações e experiências; não são concedidas automaticamente pelo texto de um evento.
- Personagens podem mudar de ocupação, formar vínculos, constituir família, envelhecer e deixar legado quando as mecânicas correspondentes existirem.
- A Crônica registra fatos e mudanças efetivas; não antecipa acontecimentos futuros como se fossem garantidos.

### Critérios de aceite
- A decisão de acolher ou recusar altera estados persistentes, não apenas fecha uma janela.
- O visitante mantém identidade e continuidade depois do evento.
- Custos e benefícios apresentados têm origem em dados ou regras reais.
- A recusa produz uma saída coerente quando suportada, sem apagar relações já estabelecidas.
- A mesma semente, estado e comandos preservam o resultado determinístico.
