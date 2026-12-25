# Vegetação rasteira, pastagens e transição para a agricultura

## Objetivo

Tratar a grama e a vegetação rasteira como parte viva do ecossistema da ilha, e não como uma decoração ou um recurso infinito. A vegetação conecta clima, solo, água, fauna, alimentação, materiais, trabalho, conhecimento e economia.

A ilha é fictícia, subtropical e com influência oceânica. A composição de espécies deve permanecer coerente com a região biogeográfica que vier a ser definida. Não introduzir gramíneas ou culturas específicas sem validar sua compatibilidade ecológica.

## 1. Vegetação natural

Representar a cobertura vegetal em unidades espaciais agregadas adequadas à escala do mapa. Não simular cada folha ou haste individualmente.

Cada unidade pode registrar, conforme a resolução necessária:
- cobertura e densidade da vegetação;
- altura ou estágio de crescimento;
- biomassa disponível;
- condição sazonal (crescimento, maturação, senescência ou dormência, quando aplicável);
- condição do solo e umidade;
- diversidade/composição conhecida ou estimada, sem apresentar estimativas como identificação certa.

A vegetação responde gradualmente a temperatura, precipitação, disponibilidade de água, luz, solo, relevo, distúrbios, herbivoria e competição. A regeneração não é instantânea: depende das condições locais e do histórico de uso.

## 2. Usos e exploração

A vegetação pode oferecer usos diferentes, de acordo com as espécies presentes e o conhecimento disponível:
- **corte e fenação:** colher biomassa adequada, secá-la e armazená-la como alimento animal;
- **pastoreio:** permitir que herbívoros consumam a vegetação, com pressão proporcional à quantidade e à recuperação disponível;
- **materiais vegetais:** fibras, cobertura e outros usos apenas quando as espécies e propriedades forem conhecidas;
- **compostagem:** aproveitar resíduos vegetais como matéria orgânica, com processo e tempo próprios.

Cortar ou pastorear não deve gerar recursos ilimitados. A exploração reduz a biomassa local; a recuperação depende das condições ambientais e do tempo. Pisoteio e pressão excessiva podem degradar a cobertura e compactar o solo.

## 3. Três estados de uso distintos

Não confundir:
1. **Vegetação natural:** cobertura espontânea, com composição e funções ecológicas próprias.
2. **Pastagem manejada:** área em que o uso por animais é deliberado e monitorado, ainda dependente da regeneração vegetal.
3. **Lavoura:** área preparada e destinada ao cultivo de uma cultura definida.

Uma área não se transforma automaticamente em lavoura por receber uma ordem de construção. O terreno precisa ser avaliado e preparado, e a conversão tem custos e impactos.

## 4. Transição para áreas agrícolas

A evolução deve ser gradual e baseada em conhecimento:
1. observar o terreno, a água, o relevo, a cobertura e as condições do solo;
2. selecionar uma área apropriada, evitando locais frágeis ou inadequados;
3. remover vegetação de forma seletiva e aproveitar a biomassa quando possível;
4. preparar o solo com ferramentas e trabalho disponíveis;
5. obter, reconhecer e selecionar sementes de espécies compatíveis;
6. plantar e acompanhar o desenvolvimento;
7. colher, armazenar e reservar sementes quando a cultura permitir.

O conhecimento agrícola deve ser adquirido por experiência, observação, transmissão entre moradores e, em fases posteriores, estudo especializado. Não conceder conhecimento ou técnicas sem uma fonte plausível dentro da simulação.

## 5. Consequências ecológicas e sistêmicas

A conversão e o manejo devem produzir efeitos coerentes:
- remoção de cobertura pode aumentar erosão e escoamento superficial;
- solo compactado pode reduzir infiltração e dificultar o crescimento;
- colheita e pastoreio excessivos podem reduzir a biomassa disponível e a recuperação;
- alteração do habitat afeta abrigo e alimento de fauna;
- esterco e resíduos podem devolver matéria orgânica ao solo, mas não devem funcionar como fertilizante mágico ou instantâneo;
- a produção agrícola altera alimentação, armazenamento, trabalho, especialização, comércio e vulnerabilidade a safras ruins.

Esses efeitos devem ser proporcionais, locais e explicáveis. Não presumir que toda conversão é prejudicial nem que toda área cultivada melhora o solo: resultado depende do manejo, das condições e da escala.

## 6. Informação e incerteza

Distinguir:
- fatos ecológicos definidos para a espécie/região;
- variação natural;
- inferências usadas para simplificar a simulação;
- observações e estimativas dos moradores.

O jogador não deve conhecer automaticamente a composição, fertilidade ou potencial produtivo de todo terreno. A informação melhora com observação e conhecimento, e pode continuar incerta.

## 7. Escopo incremental

### Primeira etapa
- crescimento e regeneração gradual da vegetação;
- estados visuais legíveis (por exemplo, baixa, alta e seca, quando biologicamente apropriados);
- corte e coleta contabilizados;
- produção de feno apenas quando houver biomassa adequada;
- pastoreio com consumo e recuperação, incluindo degradação por pressão excessiva.

### Etapa seguinte
- avaliação e preparação de pequenas áreas agrícolas;
- sementes e plantio de culturas compatíveis;
- crescimento, necessidades e colheita;
- armazenamento e reserva de sementes, quando aplicável.

### Evolução posterior
- fertilidade e manejo do solo mais detalhados;
- rotação de culturas;
- irrigação e drenagem;
- seleção e melhoramento de sementes;
- especialização profissional, mercados e políticas de uso da terra.

Não implementar todas as etapas de uma vez. Cada etapa deve ser validada antes de ampliar o detalhe.

## 8. Regras técnicas

- A simulação deve ser determinística: mesmo estado, comandos e semente produzem o mesmo resultado.
- Vegetação, biomassa, solo e produção devem persistir corretamente em save/load.
- Usar agregação espacial e atualização escalonada para manter desempenho.
- A apresentação 2D e 3D deve representar o mesmo estado simulado.
- A interface deve explicar por que uma área está crescendo, degradando ou inadequada, sem expor precisão que a simulação não possui.
- Testar recuperação após colheita, pastoreio, seca, chuva intensa e abandono da área, conforme os sistemas existirem.

## Princípio central

A grama não é simplesmente matéria-prima para virar plantação. É parte do ecossistema natural. O jogador pode colher, manejar ou converter uma parte do território, mas cada escolha altera recursos, habitats, solo, trabalho e futuro produtivo da comunidade.
