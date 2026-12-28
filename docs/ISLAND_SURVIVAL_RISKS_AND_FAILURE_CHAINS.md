# Riscos da ilha, calor e falhas em cadeia

Direção do Ronan, de 2026-12-25. A seção 1 descreve o jogo atual, na versão 0.24. O resto é direção futura.

## 1. Como é hoje

- As necessidades são água, comida e abrigo do frio. Cada uma que chega a zero tira saúde, e a morte diz qual faltou por mais tempo.
- O frio das pessoas vem do peso de cada estação, e não dos °C. Roupa de pele, barraca e fogueira protegem.
- O calor não faz mal a ninguém. O verão tem média de 26 °C, e a sede é a mesma o ano todo.
- A caça e os lobos podem ferir, e o ferimento tira saúde de uma vez. Não há infecção nem tratamento.
- Não há doença, água suja, planta venenosa, maré, enchente, queda nem afogamento.
- O cansaço obriga a parar, e o estresse alto faz a pessoa largar o trabalho por umas horas.

## 2. Princípio

Sobreviver é evitar que uma falha pequena vire uma sequência de perdas. Todo agravamento tem causa na simulação e, sempre que der para perceber, aviso antes da perda. Nada de morte súbita, doença invisível ou azar usado como dificuldade.

## 3. Calor

O calor pesa pela soma de temperatura, sol ou sombra, esforço, tempo exposto, água e descanso. Verão sozinho não adoece ninguém.

Quatro degraus, com volta em cada um:

1. **Desconforto:** mais sede e pausas.
2. **Estresse pelo calor:** cansa antes e rende menos.
3. **Exaustão:** precisa parar já, com sombra, água e repouso.
4. **Golpe de calor, ou insolação grave:** emergência, com risco de morte.

- Cada pessoa tem a sua conta, conforme onde está e o que faz.
- O que ajuda: sombra, menos esforço, descanso, água do estoque e trabalho pesado nas horas frescas. Cada tipo de abrigo diz se protege do calor.
- A falta de água não é cobrada duas vezes: a sede que já existe e o calor precisam de uma conta combinada.
- Usa a temperatura que a simulação já calcula, sem criar outra.
- A regra serve para qualquer pessoa. A primeira versão pode valer só para o fundador, para acertar ritmo e avisos.
- Crianças, idosos e doentes só ficam mais frágeis com números definidos e testados.

## 4. Outros riscos

| Risco | O que vale |
| --- | --- |
| Água | Segue `docs/FRESHWATER.md`. Beber do mar piora a sede |
| Frio | Falta ligar aos °C, com vento, roupa molhada e abrigo. A dificuldade do inverno só muda com simulação |
| Comida | Além da quantidade, variedade e segurança. Cozinhar não tira toda toxina |
| Ferimentos | Limpar, proteger e descansar reduzem o risco de infecção, que nunca é automática |
| Bichos e plantas | Só espécies e doenças que caibam na ilha (`docs/ISLAND_ECOSYSTEM.md`, seções 10 e 11). Sem lista genérica de doenças tropicais |
| Costa e terreno | Maré, ressaca, enxurrada e queda dependem de relevo e de lugar, que o mapa precisa ter antes |
| Cabeça | Fome, sono e luto reduzem atenção e ânimo aos poucos. Não viram diagnóstico nem enfeite dramático |

Doença, diagnóstico e tratamento seguem no Marco 4, com as plantas medicinais (`docs/BOTANY_AND_MEDICINAL_KNOWLEDGE.md`).

## 5. Falhas em cadeia

Exemplos de como causas se somam. Não são roteiros:

- **Chuva e frio:** lenha e roupa molham, o fogo rende menos, alguém adoece, a coleta atrasa.
- **Água ruim:** pessoas bebem sem saber, algumas adoecem, e sobra menos gente para buscar água boa.
- **Pouca comida:** o grupo gasta força e ferramenta para compensar, a saúde cai, e a produção cai mais.
- **Ferimento:** as tarefas de um passam para os outros, que cansam e deixam a manutenção para depois.
- **Costa:** o estoque perto demais do mar se perde em uma ressaca, e o grupo reconstrói com fome.

Cada cadeia pode ser evitada por preparo e aliviada por resposta do grupo. A mesma crise pode terminar de formas diferentes.

## 6. O que o jogo diz

O aviso responde às cinco perguntas de `docs/AI_CONTEXT.md`. Ele separa o que se viu, o que se suspeita e o que se sabe: "está tonto e com muita sede, depois de horas no sol" vem antes de "é insolação". Não mostra porcentagem de risco que não se sustenta, e a Crônica não conta suspeita como fato.

## 7. Ordem

Um risco por vez, cada um com efeito, aviso e saída:

1. Calor simples, com os degraus 1 e 2, e o frio ligado aos °C.
2. Água segura, com um efeito real em quem bebe água ruim.
3. Ferimentos e cuidados básicos.
4. Os degraus graves do calor, infecção e doenças, no Marco 4.
5. Comida, costa e terreno, quando espécies e mapa permitirem.

## 8. Pronto quando

- No mesmo calor, quem trabalha ao sol piora mais que quem descansa na sombra, e quem se refresca melhora.
- Sinais aparecem antes do dano grave, com tempo de reagir.
- Ao menos uma cadeia pode ser evitada por preparo e outra aliviada por ajuda.
- Nenhum dano conta duas vezes.
- Partidas antigas abrem, a mesma semente dá o mesmo resultado, e o 2D e o 3D mostram o mesmo.
- Simulações mostram que a dificuldade continua equilibrada e que o começo segue com um desafio por vez.


## 9. Desafio progressivo e modos de dificuldade

A direção geral de desafio está detalhada em `docs/CHALLENGE_AND_DIFFICULTY.md`. O desafio nasce da simulação, não de punições arbitrárias: causas legíveis, sinais prévios quando possíveis, consequências proporcionais e caminhos de prevenção ou recuperação.

- Cinco camadas: natureza/clima; sobrevivência em cadeia; pressão sobre trabalho/capacidade; dilemas sociais/econômicos; território/recursos.
- Três modos: Tranquilo, Equilibrado (padrão) e Difícil. Todos usam a mesma lógica causal; severidade e margem de recuperação variam de forma mensurável.
- Não fixar números ou probabilidades sem simulações comparativas.
- Os primeiros dias permanecem protegidos e os riscos entram gradualmente, um por vez.
- A sequência técnica continua sendo: calor/frio; água segura; ferimentos/cuidados; infecção/doenças no Marco 4; riscos costeiros/terreno/comida quando mapa e dados sustentarem.
- Nenhuma espécie decorativa ou elemento sem simulação pode ser usado como recurso ou ameaça.
- Cada entrega exige testes em partidas longas, diferentes estilos e os três modos; saves, determinismo e equivalência 2D/3D devem ser preservados.
