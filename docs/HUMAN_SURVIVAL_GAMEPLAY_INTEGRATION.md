# Integração de sobrevivência humana — plano de aplicação no jogo

Status: plano técnico coordenador. Não declara funcionalidades futuras como implementadas. Preserva `docs/FIRST_HOUR.md` como roteiro canônico da primeira hora e não altera o cânone do Constância.

## 1. Objetivo

Aplicar à simulação os aprendizados de relatos históricos de sobrevivência e isolamento: abrigo improvisado, fogo como infraestrutura vital, logística, conhecimento compartilhado, cooperação, conflito por recursos, rotina, esperança e adaptação ao ambiente.

A meta não é reproduzir um naufrágio histórico específico. É fazer com que os sistemas existentes produzam uma comunidade cuja história seja consequência do que as pessoas viveram.

## 2. Evidência atual no código (auditoria inicial)

### Sistemas já existentes — reutilizar, não duplicar

- `Person` já contém saúde, energia, esforço, aptidões, hábitos/gestos, humor, estresse, lazer, confiança no fundador, ordens, carga e estado de trabalho.
- `Mood.cs` já distingue causas de humor como fome, sede, frio, falta de abrigo, ferimento, luto, rivalidade, racionamento, inverno, promessas cumpridas/quebradas e relações.
- `Colony.Mood.cs` já calcula fatores de humor, afinidade entre moradores, amizades, rivalidades e casais. A proximidade e o lazer influenciam vínculos; rivalidades podem afetar a escolha de trabalho.
- `Chronicle.cs` e `Colony.Chronicle.cs` já registram fatos persistentes e calculam memórias com pesos diferentes por pessoa. A memória considera fatos vividos desde a chegada e vínculos existentes.
- `Colony.Gestures.cs` já apresenta hábitos discretos, incluindo Ana diante de tocos, Bento verificando barracas e Clara cuidando das ferramentas.
- `Colony.FirstMission.cs` já organiza a primeira missão, distribui comida e água em cargas, permite escolher acampamento, erguer a primeira barraca e acender a fogueira.
- `Arrival.cs` já anima o barco à deriva e o desembarque, mas as pessoas saltam em intervalos regulares e caminham normalmente até posições definidas.
- O cenário inicial já estabelece o Constância, seis sobreviventes nomeados no elenco inicial (fundador, Ana, Bento, Clara, Davi e Elisa), oito perdas no naufrágio, água/comida iniciais e ferramentas coletivas.

### Lacunas confirmadas nesta auditoria

1. A chegada visual não comunica a desordem e o impacto humano de um naufrágio; a apresentação atual parece um desembarque ordenado.
2. O luto pelos oito ausentes não está representado como acontecimento inicial próprio. Não criar oito pessoas fictícias para preencher essa lacuna.
3. A carga inicial é distribuída como comida/água organizada; não há, nesta auditoria, evidência de inventário pessoal persistente para bolsas, mantas, roupas danificadas ou pertences individuais.
4. Saúde, energia e esforço existem, mas isso não prova a existência de um ciclo completo de lesão, tratamento e recuperação. Não introduzir ferimentos com consequências sem auditar esse ciclo.
5. Humor, afinidade, rivalidade, confiança e memória já existem. O próximo passo é ligar fatos relevantes a esses sistemas com causalidade e percepção, não criar outro sistema paralelo de emoções.
6. Os documentos identificam uma janela pouco ativa entre os dias 8 e 10. O ritmo deve ser preenchido por exploração e descobertas condicionadas ao estado da partida, não por eventos obrigatórios sem causa.

## 3. Princípios inegociáveis

1. Todo acontecimento tem causa identificável no mundo.
2. Uma pessoa só reage ao que percebeu, viveu ou sofreu diretamente.
3. O mesmo acontecimento pode gerar interpretações diferentes.
4. Nenhum personagem é reduzido a uma história, trauma, atributo ou emoção.
5. Conflito nasce de interesses, necessidades e valores incompatíveis — não de rolagem aleatória de briga.
6. Toda crise oferece sinais, alternativas possíveis e consequências legíveis.
7. Não há ferimento, item, receita, tratamento, relação ou ação autônoma fictícia para preencher uma lacuna.
8. A simulação continua durante a narrativa; sem cutscenes longas ou pausas obrigatórias.
9. O jogador lidera pessoas, não controla cada movimento. A autonomia deve respeitar capacidades, ordens e urgências existentes.
10. Dias tranquilos e momentos de respiro são necessários; não encadear crises sem espaço para resposta.

## 4. Matriz de aplicação: causa → pessoa → conflito → escolha → consequência

| Situação | Causa observável | Reações possíveis, nunca obrigatórias | Conflito / decisão do jogador | Consequência a registrar |
|---|---|---|---|---|
| Oito ausentes no naufrágio | O Constância se parte; oito pessoas não chegam à praia | Procura, silêncio, contagem, cuidado com os vivos, recolha de destroços | Permanecer um instante com o grupo ou iniciar a organização imediata | Um único fato coletivo persistente; reações individuais só para quem percebeu |
| Primeira noite sem abrigo suficiente | Tempo, madeira e capacidade de construção limitados | Bento verifica barracas; outros procuram material ou ajudam | Priorizar abrigo, fogo ou dividir recursos | Quem ficou exposto, estado do fogo e custo material; sem culpa automática |
| Fogo ameaçado | Consumo real de lenha, chuva ou falha de manutenção | Alguém abastece, procura combustível ou alerta o grupo se tiver condição | Gastar madeira no fogo ou em obra | Consumo, exposição ao frio, rotina e memória apenas se o fato for relevante |
| Estoque desigual | Coleta, consumo, acesso e distribuição reais | Morador pode poupar, pedir ou contestar conforme situação e sistemas disponíveis | Definir prioridade/distribuição apenas quando a interface e regras suportarem | Confiança, humor e Crônica ligados à decisão real, sem inventar roubo |
| Ferramenta disputada | Duas tarefas precisam da mesma ferramenta limitada | Pessoas aguardam, trocam de tarefa ou reclamam se houver suporte | Priorizar um trabalho ou produzir outra ferramenta | Atraso real, produtividade e eventual relação, se houver interação observada |
| Exploração da ilha | Reservas de sobrevivência garantidas e território desconhecido | Curiosidade ou cautela de acordo com personalidade/sistemas existentes | Continuar acumulando ou explorar | Lugares conhecidos, recursos encontrados e riscos reais |
| Animal territorial | Presença, distância, proteção de filhotes/território ou ameaça percebida | Animal alerta, evita, investe defensivamente ou se retira conforme comportamento implementado | Contornar, recuar ou enfrentar quando as regras permitirem | Ferimento/resultado apenas se simulado; memória só para testemunhas/afetados |
| Promessa quebrada | Uma promessa registrada não foi cumprida no prazo | Desconfiança, cobrança, mudança de humor | Reparar, explicar ou aceitar perda de confiança, conforme opções existentes | Evento e confiança/memória vinculados à promessa real |

## 5. Uso dos personagens canônicos

- **Fundador:** cortou as cordas para salvar quem conseguiu chegar. Não o declarar culpado nem atribuir-lhe trauma mecânico automaticamente. Liderança é observada por decisões, resultados e confiança.
- **Ana:** sua história é a perda do pomar e a fome escondida. O gesto diante dos tocos já existe. Não presumir que toda decisão dela seja sobre comida ou floresta.
- **Bento:** perdeu o irmão por falta de cobertor. O gesto de verificar barracas já existe. Não o reduzir a vigia permanente nem presumir que nunca demonstre cansaço.
- **Clara:** perdeu ferramentas que havia fabricado. O gesto de guardar ferramentas já existe. Não presumir que só se importa com oficina ou propriedade.
- **Davi e Elisa:** usar apenas dados e comportamento que o cenário/simulação já definem. Não inventar biografias, vínculos ou traços canônicos.

As oito pessoas perdidas permanecem uma perda coletiva, sem nomes, corpos, parentescos ou vínculos individuais inventados.

## 6. Ordem de implementação

### Etapa 1 — Chegada e perda (primeira entrega de gameplay)

Objetivo: fazer a cena inicial comunicar naufrágio e reunir o grupo sem inventar mecânicas.

- Variar a composição do desembarque, tempos e posições, dentro dos recursos de animação existentes.
- Mostrar destroços e dispersão usando apenas props já disponíveis ou elementos cenográficos sem função de inventário.
- Mostrar o fundador e os demais sobreviventes em posturas não triunfais, sem simular ferimentos mecânicos.
- Acrescentar um breve momento de percepção da ausência dos oito, sem nomes ou personagens novos.
- Preservar o início da simulação e o controle do jogador.
- Integrar a contagem/perda à Crônica sem duplicar o evento de chegada.
- Testar apresentação em 2D e 3D, sincronização e transição para controle.

**Não fazer nesta etapa:** inventário pessoal, lesões, tratamentos, corpos, diálogos extensos, cutscene longa ou perda arbitrária de recursos.

### Etapa 2 — Desafios adaptativos da primeira semana

- Fazer objetivos consultarem estoques, consumo, reservas sazonais, pessoas desabrigadas e tarefas bloqueadas.
- Se comida/lenha estiverem acima das metas calculadas, não pedir coleta redundante.
- Priorizar necessidades urgentes e oferecer exploração quando houver margem real.
- Exibir um objetivo principal; avisos secundários apenas quando importantes.
- Testar dias 2, 5, 7, 8 e 10 em partidas com estoques e decisões diferentes.

### Etapa 3 — Causalidade social

- Auditar todos os eventos já emitidos e quais moradores poderiam percebê-los.
- Ligar apenas eventos observáveis a humor, confiança, vínculos e memória já existentes.
- Não adicionar pontuações paralelas de personalidade ou emoção.
- Criar primeiro dois ou três conflitos pequenos com opções e consequências rastreáveis.
- Evitar notificação repetitiva; usar comentário de morador, comportamento e Crônica contextual.

### Etapa 4 — Ecologia e risco

- Auditar comportamento atual de javalis e lobos antes de mudar regras.
- Para cada animal: sinais, distância, motivação, reação, limite de perseguição e retirada.
- Não introduzir dano ou tratamento sem ciclo completo e testes.
- Clima deve alterar apenas sistemas realmente conectados: abrigo, fogo, deslocamento, recursos e saúde, conforme suporte existente.

### Etapa 5 — Pertences e infraestrutura comunitária

- Só criar itens pessoais persistentes quando houver modelo de dados, save, apresentação 2D/3D, depósito e uso real.
- Priorizar poucos itens com função sistêmica, não dezenas de objetos decorativos.
- A evolução para cidade deve surgir de gargalos reais: armazenamento, ferramentas, alimentos, saúde, ensino, comércio e organização coletiva.

## 7. Primeiro corte técnico recomendado

A primeira entrega de código deve ser a **chegada após o naufrágio**, pois é o primeiro contato do jogador com a promessa do jogo e a divergência entre apresentação e cânone já está demonstrada em `Arrival.cs` e `Colony.FirstMission.cs`.

Antes de codificar, revisar os chamadores de `Arrival`, os renderizadores 2D/3D, as animações e os testes existentes. A implementação deve ser pequena, isolada, com testes determinísticos para tempos/posições e validação visual humana. Não alterar simultaneamente o sistema de humor, saves ou balanceamento.

## 8. Critérios globais de aceitação

- O jogador consegue explicar o que aconteceu no naufrágio e por que o grupo precisa agir.
- A abertura não parece um desembarque turístico nem uma sequência de checklist.
- Estoques cheios não geram objetivos de coleta sem sentido.
- Pelo menos dois moradores podem reagir de maneira diferente ao mesmo fato por razões sustentadas por dados e história.
- Conflitos têm causa observável, alternativas reais e consequência persistente.
- A Crônica registra fatos, não interpretações que o jogo não pode comprovar.
- Animais não atacam por conveniência de roteiro.
- Nenhuma funcionalidade documental é apresentada como implementada.
- Build e testes automatizados passam; além disso, jogadores novos validam leitura, ritmo, agência e emoção em 2D e 3D.

## 9. Plano de validação humana

Executar sessões observadas com três perfis: jogador apressado, jogador cuidadoso e explorador. Não explicar a história antes da sessão.

Perguntar depois:
1. O que aconteceu com o Constância?
2. O que você entendeu sobre as pessoas que chegaram?
3. Por que escolheu aquele lugar e aquela prioridade?
4. O que aconteceu quando faltou (ou sobrou) um recurso?
5. Qual morador você reconheceu e por quê?
6. Que decisão sua mudou a vida de alguém?
7. Em que momento ficou sem saber o que fazer?

Registrar evidências em vez de opiniões genéricas. Uma compilação bem-sucedida não substitui essas sessões.

## 10. Relação com documentos e PRs existentes

Este documento coordena, não substitui nem duplica:
- `docs/FIRST_HOUR.md` — roteiro canônico da primeira hora; prevalece em ritmo e capítulos.
- `docs/OPENING_EXPERIENCE.md` — detalhamento da primeira semana, subordinado a FIRST_HOUR.
- PR #236 — auditoria da jornada dos sobreviventes.
- PR #237 — mundo emocional e antagonistas.
- PR #240 — pertences pessoais.
- PR #241 — luto pelos oito ausentes.
- PR #242 — desafios da sobrevivência inicial.
- PR #243 — chegada após o naufrágio.

As PRs acima continuam propostas documentais até serem revisadas e implementadas. Não devem ser tratadas como funcionalidades entregues. Este plano não aprova alterações de cânone e não autoriza merge.
