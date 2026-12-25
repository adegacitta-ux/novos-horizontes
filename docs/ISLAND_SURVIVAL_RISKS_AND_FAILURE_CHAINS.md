# Sobrevivência em ilha isolada: riscos e falhas em cadeia

> Diretriz de design aprovada por Ronan em 2026-12-25. Este documento organiza riscos e relações causais para a sobrevivência; não afirma que as mecânicas descritas já estejam implementadas. Deve ser lido junto com `docs/ECOSYSTEM_PRINCIPLES.md`, `docs/FRESHWATER.md`, `docs/ISLAND_ECOSYSTEM.md`, `docs/BOTANY_AND_MEDICINAL_KNOWLEDGE.md`, `docs/HEAT_STRESS_AND_HEATSTROKE.md` e `docs/EMERGENT_BEHAVIOR.md`.

## 1. Princípio central

Sobreviver numa ilha isolada é gerir riscos interdependentes e evitar que uma falha pequena se transforme numa sequência de perdas. Não é apenas encontrar alimento e construir abrigo.

A simulação deve representar uma rede de dependências: água segura, alimentação suficiente, abrigo, fogo, roupas, higiene, saúde, descanso, conhecimento, ferramentas, segurança e cooperação. Uma crise pode comprometer várias dessas capacidades ao mesmo tempo.

**Causa antes da consequência.** Cada agravamento deve resultar de condições simuladas e rastreáveis. **Aviso antes da perda**, sempre que a situação permitir perceber o risco e agir. Um incidente não deve ser fatal por conveniência narrativa nem resolvido por um recurso mágico.

A ordem de urgência abaixo é uma referência de design, não uma classificação universal de letalidade. O perigo real depende do clima, bioma, geografia, estação, população, condição individual e recursos disponíveis.

## 2. Riscos fisiológicos imediatos

### 2.1 Água, desidratação e água insegura

Quantidade, acesso, qualidade e segurança para beber são dimensões diferentes, conforme `docs/FRESHWATER.md`.

- A água do mar não é água potável; beber água salgada agrava o desequilíbrio hídrico e não deve ser uma alternativa de hidratação.
- Água aparentemente limpa pode conter microrganismos ou contaminantes. Risco depende da fonte, do entorno, de animais, de dejetos, de carcaças, de escoamento e de armazenamento.
- Poças, recipientes abertos e água parada podem oferecer riscos, mas não devem receber automaticamente um patógeno específico sem uma causa ambiental e biológica plausível.
- Tratamento tem limites: decantação, filtragem e fervura não removem todos os tipos de contaminante. Fervura consome combustível e tempo; não remove contaminantes químicos.
- A desidratação reduz a capacidade de trabalhar, pensar e regular a temperatura. A falta de água pode agravar exaustão térmica e doença.

A simulação deve distinguir água disponível, água alcançável, água coletada, água armazenada, água contaminada e água considerada segura. Não atribuir doença a uma pessoa sem exposição plausível e regra implementada.

### 2.2 Exposição térmica: frio e calor

Calor e frio devem ser modelados como riscos distintos, mas integrados às mesmas condições ambientais, necessidades, abrigo, roupas, esforço e hidratação.

- Calor, exposição solar, umidade, esforço e falta de água podem causar estresse térmico, exaustão e, em casos graves, golpe de calor.
- Vento, chuva, roupa molhada, baixa temperatura, fadiga e abrigo inadequado podem acelerar perda de calor e levar à hipotermia.
- A temperatura do ar, isoladamente, não descreve toda a exposição. Vento, umidade, radiação, roupa e atividade importam.
- O clima da ilha do projeto é subtropical, com influência oceânica e inverno frio. Não aplicar automaticamente um perfil de ilha tropical nem introduzir doenças, vetores ou extremos climáticos incompatíveis com a região biogeográfica escolhida.

A progressão, prevenção e recuperação seguem `docs/HEAT_STRESS_AND_HEATSTROKE.md` para calor e a futura especificação de exposição ao frio. Não criar sistemas paralelos de temperatura, hidratação ou saúde.

### 2.3 Alimentação e colapso nutricional

O alimento deve ser avaliado além da quantidade de calorias ou unidades no estoque.

- Diferenciar energia, proteína, gordura, micronutrientes, variedade, segurança e regularidade alimentar quando o nível de simulação comportar isso.
- Uma dieta baseada por muito tempo em alimentos pouco variados pode causar deficiências e perda de condição.
- Peixes magros e crustáceos não devem ser tratados como dieta completa por padrão. O efeito depende da composição total da alimentação e da duração.
- A tentativa de obter alimento pode custar mais energia e tempo do que rende, especialmente sem ferramenta, conhecimento, equipamento ou condições adequadas.
- Toxinas marinhas e de peixes não são necessariamente neutralizadas pelo cozimento. Ciguatera e toxinas associadas a florações algais são riscos regionais e específicos; só devem existir se espécies, águas e biogeografia da ilha justificarem.
- Não declarar que qualquer peixe, marisco ou fruto é tóxico por ser desconhecido. A incerteza deve ser representada como incerteza, e o risco depende de espécie, parte, local, época e preparo.

A pesca, caça, coleta e criação devem integrar-se ao ecossistema e aos documentos próprios, sem garantir alimento nem reposição infinita.

## 3. Riscos médicos e biológicos

### 3.1 Ferimentos, infecção e agravamento

Cortes, perfurações, queimaduras, mordidas, quedas e lesões podem comprometer a sobrevivência quando não são limpos, protegidos ou tratados.

- O risco de infecção depende do tipo e profundidade da lesão, contaminação, ambiente, estado de saúde e cuidado recebido.
- Um ferimento não deve evoluir automaticamente para sepse. Sepse é uma condição grave associada a infecção e resposta sistêmica; exige uma cadeia causal e sinais clínicos simulados.
- Limpeza, proteção, repouso e tratamento podem reduzir riscos, mas cada intervenção tem limites, custos e requisitos.
- Antissépticos, antibióticos e tratamentos específicos não devem surgir como recursos genéricos sem conhecimento, produção, conservação e regras médicas coerentes.
- Recifes, cracas e animais marinhos só entram como fonte de lesões se a geografia costeira e a fauna definida da ilha incluírem esses elementos.

### 3.2 Vetores e zoonoses

Mosquitos, carrapatos, roedores e outros vetores não são universais nem intercambiáveis. A presença de um vetor não prova a presença de uma doença.

- Cada vetor e patógeno precisa ser compatível com a região biogeográfica, clima, hospedeiros e ecologia da ilha.
- Dengue, malária, febre amarela, leptospirose e outras doenças não devem ser adicionadas como uma lista genérica de perigos. Sua ocorrência exige evidência de distribuição plausível, hospedeiros e ciclo de transmissão.
- Abrigos, água armazenada, lixo, alimentos expostos e proximidade de animais podem alterar riscos apenas quando houver uma relação epidemiológica sustentada.
- Prevenção pode envolver proteção de alimentos e água, manejo de resíduos, barreiras físicas, abrigo e conhecimento comunitário.

### 3.3 Plantas, fungos e animais perigosos

A fome e a falta de conhecimento podem levar à coleta ou ao consumo de espécies perigosas. O jogo deve tratar identificação como conhecimento incerto, não como certeza automática do jogador.

- Cada espécie precisa de ficha biológica e geográfica compatível com a ilha.
- Toxicidade depende da espécie, parte, dose, via de exposição e preparo. Não generalizar.
- Peixes venenosos, animais peçonhentos, plantas irritantes, frutos tóxicos e fungos só devem ser adicionados após validação da ocorrência plausível.
- Cozinhar não neutraliza todas as toxinas.
- A interface deve distinguir espécie identificada, identificação provável, suspeita e desconhecida.
- A comunidade pode aprender com observação e experiência, mas um episódio isolado não prova segurança nem eficácia.

Seguir `docs/ISLAND_ECOSYSTEM.md` e `docs/BOTANY_AND_MEDICINAL_KNOWLEDGE.md`. Não adicionar espécies incompatíveis para criar variedade de gameplay.

## 4. Riscos ambientais e geográficos

### 4.1 Marés, tempestades e costa

A costa não é um local universalmente seguro para acampar ou pescar.

- Maré, ondas, ressaca, vento, chuva e configuração costeira podem inundar áreas baixas, deslocar materiais ou tornar uma rota perigosa.
- A variação das marés depende da geografia e do regime local; marés de sizígia não devem ser tratadas como desastre automático.
- Abrigos e estoques devem considerar cota, drenagem, distância da linha de água, exposição ao vento e histórico ambiental, quando esses dados existirem.
- O jogo deve avisar sobre risco conhecido antes de uma perda previsível. Tempestades excepcionais podem reduzir a capacidade de prevenção, mas não devem apagar causas.

### 4.2 Enxurradas, encostas e terreno

- Chuva intensa, solo saturado, declive, drenagem e cobertura vegetal podem combinar-se para gerar enxurradas, erosão e instabilidade.
- Travessias de rios e canais, falésias, costões e encostas podem exigir equipamento, condição física, conhecimento e clima apropriados.
- Não permitir que personagens atravessem terreno perigoso como se fosse chão comum; risco, caminho e consequência devem ser coerentes.
- A vegetação influencia retenção, erosão, abrigo e disponibilidade de recursos, ligando a segurança humana à dinâmica ecológica.

### 4.3 Capacidade ecológica e recursos limitados

Nem toda ilha tem água subterrânea doce confiável, solo fértil, madeira adequada ou alimento abundante. A capacidade de sustentar pessoas depende de geologia, clima, ecossistemas, área, estação e pressão de uso.

- A ilha do jogo deve ter recursos e limites definidos pela sua geografia fictícia e base biogeográfica, não por uma regra genérica para todas as ilhas.
- Água, peixes, fauna, vegetação e solo respondem à extração e à regeneração.
- A população pode superar temporariamente a capacidade local, mas os efeitos devem aparecer por mecanismos reais: escassez, deslocamento, degradação, competição ou dependência de comércio.
- Resgate não deve ser presumido. Rotas marítimas, navegação, comunicação, clima e presença de outras sociedades só contam quando existirem no mundo simulado.

### 4.4 Quedas, afogamento e acidentes

- Pesca em locais expostos, coleta em altura, travessias, mergulho e transporte de cargas podem gerar acidentes.
- Risco depende de terreno, mar, clima, equipamento, habilidade, fadiga e visibilidade.
- Lesões graves podem limitar mobilidade, trabalho e capacidade de buscar ajuda. Não devem ser tratadas como simples penalidade temporária.
- A ausência de evacuação médica aumenta a importância de prevenção e cuidados locais, mas não torna toda fratura automaticamente fatal.

## 5. Riscos psicológicos e decisórios

A saúde mental e a capacidade de decidir devem emergir de condições persistentes, não de eventos aleatórios usados para punir o jogador.

### 5.1 Privação de sono, sede, fome e julgamento

- Fome, sede, dor, frio, calor, exaustão e sono insuficiente podem reduzir atenção, paciência e capacidade de avaliar riscos.
- Sob pressão, pessoas podem escolher soluções imediatas e perigosas, como insistir numa rota ruim, consumir água insegura ou gastar energia sem retorno.
- O efeito deve ser gradual, individual e explicado. Não retirar controle do jogador sem regra clara.

### 5.2 Isolamento, ansiedade e perda de rotina

- Separação, incerteza, luto, conflito, falta de perspectiva e isolamento prolongado podem afetar humor, motivação e participação na vida coletiva.
- Apatia e retraimento podem prejudicar manutenção e cooperação, mas não devem ser tratados como preguiça nem como diagnóstico clínico automático.
- Relações, atividades significativas, descanso, segurança, comunicação e esperança de futuro podem ajudar, sem uma solução instantânea universal.
- Alucinações e sintomas psiquiátricos específicos não devem ser usados como decoração dramática ou consequência automática do isolamento.

Seguir as regras de humor, relações, memória e comportamentos emergentes em `docs/EMERGENT_BEHAVIOR.md`. Preservar diferenças individuais e evitar estigmatização.

## 6. Falhas em cadeia: o núcleo do sistema

O jogo deve modelar cadeias causais reconhecíveis. Exemplos abaixo são cenários de design, não eventos já implementados:

1. **Chuva e frio:** chuva prolongada molha lenha e roupas; o fogo perde eficiência ou apaga; o grupo não consegue secar roupas; exposição ao frio aumenta; alguém adoece ou perde capacidade de trabalho; a coleta e a manutenção atrasam.
2. **Água contaminada:** uma fonte sofre contaminação por causa identificável; pessoas bebem antes de o risco ser conhecido; algumas adoecem; a força de trabalho diminui; buscar e tratar água torna-se mais difícil; o risco se espalha se a comunidade continuar usando a fonte.
3. **Escassez alimentar:** pesca ou caça rende pouco; a comunidade gasta energia e ferramentas tentando compensar; o estoque cai; a nutrição e a saúde pioram; menos pessoas conseguem trabalhar; a produção cai ainda mais.
4. **Ferimento e sobrecarga:** uma pessoa se machuca; tarefas essenciais ficam descobertas; outros assumem trabalho adicional; fadiga e acidentes podem aumentar; manutenção e prevenção são adiadas.
5. **Tempestade costeira:** um abrigo ou estoque é instalado em local vulnerável; maré e ondas atingem a área; materiais e alimentos se perdem; o grupo precisa reconstruir enquanto enfrenta falta de abrigo e comida.
6. **Colapso de rotina:** privação de sono e estresse reduzem a qualidade das decisões; tarefas essenciais são adiadas; fogo, água ou abrigo deixam de receber manutenção; a crise material aumenta o estresse e reduz ainda mais a capacidade de resposta.

Essas cadeias não devem ser scripts fechados. São exemplos de como causas já simuladas podem combinar-se. A mesma crise deve poder ser evitada por decisões diferentes e também produzir resultados diferentes conforme o contexto.

## 7. Princípios de implementação

1. **Uma fonte de verdade por fenômeno.** Não criar sistemas paralelos para temperatura, hidratação, saúde, sono, clima, estoque ou relações.
2. **Estados observáveis.** O jogador precisa entender o que mudou, por que mudou e o que está em risco.
3. **Risco proporcional.** Exposição e probabilidade dependem de duração, intensidade, contexto e condição individual.
4. **Sem fatalidade arbitrária.** A morte exige cadeia causal coerente, e os sinais devem aparecer quando a simulação tiver informação suficiente.
5. **Incerteza honesta.** O que os personagens não sabem não aparece como diagnóstico confirmado na interface ou na crônica.
6. **Prevenção com custo real.** Água segura, combustível seco, roupas, abrigo, ferramentas, descanso e cuidados exigem recursos, tempo, conhecimento e logística.
7. **Autonomia e cooperação.** Moradores podem responder a necessidades reais, respeitando capacidades, distâncias, prioridades e ordens manuais do fundador.
8. **Ecossistema interdependente.** A exploração humana afeta a natureza; alterações ambientais afetam saúde e economia; conhecimento e instituições podem reduzir riscos ao longo do tempo.
9. **Escala gradual.** Introduzir uma cadeia por vez, com aviso e demonstração jogável, sem implementar toda a medicina e ecologia simultaneamente.
10. **Determinismo e persistência.** Mesma semente, estado e comandos produzem os mesmos resultados; saves preservam condições e consequências.
11. **Paridade 2D/3D.** A apresentação não muda a simulação.
12. **Desempenho.** Modelar populações, fontes e regiões com agregação adequada, sem exigir simulação individual de cada gota, microrganismo ou onda.

## 8. Observabilidade e avisos

Todo aviso importante deve responder:
- O que aconteceu ou está começando a acontecer?
- Qual causa foi confirmada?
- Quem ou o que está em risco?
- O que pode acontecer se nada mudar?
- Que ações estão disponíveis e quais custos ou limitações têm?

Separar observação, suspeita, avaliação e diagnóstico. Não afirmar que água contém cólera, que um corte virou sepse ou que um peixe tem ciguatera sem uma cadeia de dados e conhecimento que sustente isso.

A crônica registra acontecimentos confirmados pela simulação. Não transforma possibilidades, previsões ou suspeitas em fatos consumados.

## 9. Ordem sugerida de desenvolvimento

A ordem abaixo é uma sequência de dependências, não um calendário rígido:

1. **Água segura e contaminação:** evoluir `docs/FRESHWATER.md` com qualidade, risco, proteção e tratamento limitado, ligado a efeitos de saúde que realmente existam.
2. **Exposição térmica:** integrar calor e frio à temperatura, hidratação, roupa, abrigo, esforço e descanso. Calor segue `docs/HEAT_STRESS_AND_HEATSTROKE.md`.
3. **Ferimentos e cuidados básicos:** representar lesões, limpeza, proteção, infecção e recuperação sem introduzir um sistema médico amplo de uma vez.
4. **Alimentação e segurança:** ampliar nutrição e riscos alimentares conforme espécies e biogeografia validadas.
5. **Riscos de terreno e costa:** introduzir maré, tempestade, inundação, quedas e afogamento apenas quando mapa e clima sustentarem as regras.
6. **Saúde psicológica e decisões:** ligar sono, estresse, relações, memória e autonomia a comportamentos observáveis.
7. **Cadeias comunitárias:** testar efeitos indiretos, cooperação, prevenção e recuperação em populações crescentes.

Antes de cada etapa, auditar o que já existe e reutilizá-lo. A prioridade é a menor fatia que fecha uma cadeia causal completa e testável.

## 10. Critérios de aceite

- O jogador distingue quantidade de água, acesso, qualidade e segurança.
- Água imprópria só causa efeito quando há exposição e regra de saúde implementadas.
- Calor e frio usam condições ambientais e individuais, sem sistemas duplicados.
- Dieta e coleta não são avaliadas apenas pelo número bruto de itens.
- Espécies e doenças são compatíveis com a biogeografia aprovada.
- Ferimentos e infecções têm progressão, prevenção e recuperação explicáveis.
- Maré, chuva, terreno e abrigo têm efeitos coerentes com a geografia.
- Fadiga e estresse alteram comportamento de forma gradual, individual e rastreável.
- Pelo menos uma cadeia de falhas pode ser evitada por preparação e mitigada por resposta comunitária.
- O jogo avisa sobre riscos conhecidos antes de perdas previsíveis.
- A crônica nunca apresenta suspeitas como fatos.
- Saves antigos continuam válidos; determinismo, paridade 2D/3D e desempenho são testados.
- O sistema permite recuperação depois de crises e não exige microgerenciamento de cada morador.

## 11. O que não fazer

- Não transformar a ilha em catálogo de perigos desconectados.
- Não presumir que toda ilha tem o mesmo clima, doenças, fauna, flora, marés ou recursos.
- Não introduzir patógenos, vetores, toxinas ou espécies sem compatibilidade biológica.
- Não tornar caça, pesca, fogo, água ou abrigo soluções garantidas.
- Não usar morte súbita ou doença invisível para criar dificuldade.
- Não fazer o jogador precisar conhecer medicina real para compreender o jogo.
- Não implementar todos os riscos de uma vez.
- Não confundir esta direção com funcionalidades já disponíveis na versão atual.
