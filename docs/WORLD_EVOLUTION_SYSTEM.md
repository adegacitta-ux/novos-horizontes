# Sistema de evolução orgânica do mundo

> Especificação técnica conceitual. Define contratos, responsabilidades, regras de cálculo iniciais e testes para memória territorial, integridade de estruturas, gargalos de escala e diagnóstico. Não afirma que essas capacidades estejam implementadas, não fixa balanceamento definitivo e não altera o calendário ou o escopo de um marco.

## 1. Objetivo e princípios

A evolução do assentamento deve resultar das condições reais da simulação. O território guarda consequências da ocupação; as estruturas refletem materiais, exposição, uso e manutenção; o crescimento revela gargalos; e ferramentas de gestão aparecem antes que esses gargalos tornem a experiência frustrante.

**Princípio:** o city-builder é uma capacidade conquistada pela comunidade, não uma fase acionada por uma data.

Princípios técnicos:
- domínio C# puro como fonte de verdade; apresentação 2D/3D apenas representa estado;
- determinismo para a mesma semente, estado e comandos;
- modelos pequenos, explicáveis e mensuráveis;
- atualização por eventos e intervalos adequados, nunca por quadro para cada entidade;
- reutilizar ecologia, economia, trabalho, relações, prioridades, crônica e salvamento existentes;
- nenhum sistema deve gerar recursos, desgaste, contaminação ou conflitos sem causa simulada;
- avisar tendências antes de consequências graves;
- valores e limiares permanecem hipóteses até serem medidos.

## 2. Limites e integração com o projeto

Esta especificação complementa:
- `docs/ISLAND_ECOSYSTEM.md`: habitats, água, vegetação, fauna e regeneração;
- `docs/ECONOMY.md`: estoques, produção, consumo, logística, negócios e desenvolvimento econômico;
- `docs/AUTONOMOUS_BEHAVIOR_SYSTEM.md`: escolha de trabalho, prioridades, reservas, dependências e manutenção autônoma;
- `docs/EMERGENT_BEHAVIOR.md`: relações, acontecimentos e explicabilidade;
- `docs/DECISIONS.md`: decisões aprovadas e regras atuais.

Antes de implementar, auditar os modelos existentes e identificar a fonte de verdade de cada dado. Não criar inventário, planejador, sistema ecológico ou modelo de relações paralelo. Se esta especificação divergir de decisão aprovada, a decisão existente prevalece até revisão explícita.

## 3. Memória do território

### 3.1 Unidade de simulação

Começar por regiões ecológicas já identificáveis no mapa ou por agrupamentos espaciais de células. Não armazenar um conjunto completo de variáveis em cada célula sem demonstrar que a resolução regional é insuficiente.

Uma região deve ter identidade estável, tipo de habitat e vínculo com as células que a compõem. Modificadores locais só devem existir quando um efeito localizado não puder ser representado adequadamente pela região.

### 3.2 Contrato conceitual de dados

| Campo | Domínio conceitual | Significado |
|---|---|---|
| `VegetationCondition` | faixa normalizada | Cobertura/condição vegetal relativa |
| `SoilCompaction` | faixa normalizada | Compactação por tráfego e obras |
| `ResidueLevel` | faixa normalizada | Resíduos provenientes de fontes identificadas |
| `ResourceAvailability[resource]` | faixa normalizada ou estoque ecológico | Disponibilidade relativa de cada recurso |
| `RegenerationPotential[resource]` | faixa normalizada | Capacidade ambiental de recuperação |
| `Trend[metric]` | enumeração | Recuperando, estável ou degradando |

Os nomes são conceituais, não nomes obrigatórios de classes ou propriedades C#.

### 3.3 Causas e atualizações

- Coleta reduz a disponibilidade do recurso coletado na região de origem.
- Corte de árvores pode alterar cobertura vegetal conforme quantidade e tipo de vegetação removida.
- Tráfego aumenta compactação conforme intensidade e tipo de terreno.
- Construções alteram a área ocupada e podem aumentar compactação local.
- Resíduos só são adicionados por fontes explícitas da simulação.
- Chuva, declive, drenagem e proximidade da água podem transportar resíduos, se esses fatores já estiverem representados com dados suficientes.
- Regeneração depende do habitat, estação, clima e condição local.
- A recuperação pode ser lenta ou entrar em dormência, mas a causa e as condições para sair desse estado devem ser identificáveis.

Não modelar contaminação de lençol freático, erosão costeira ou escoamento detalhado antes de existirem dados e consequências de jogo que justifiquem cada processo.

### 3.4 Regras de cálculo iniciais

Usar atualizações agregadas por período ou eventos, com limites explícitos e unidades coerentes. Como forma conceitual:

```
availability_next =
    clamp(availability_current
          - extraction
          - environmental_loss
          + regeneration, minimum, maximum)
```

```
compaction_next =
    clamp(compaction_current
          + traffic_impact
          + construction_impact
          - natural_recovery, minimum, maximum)
```

```
residue_next =
    clamp(residue_current
          + generated_residue
          + imported_residue
          - removal
          - natural_decay, minimum, maximum)
```

Essas expressões descrevem relações, não fórmulas finais. Cada termo precisa ter origem, unidade, frequência de atualização e teste. Não usar um piso artificial que produza recursos: o piso de regeneração representa capacidade ecológica e pode ser zero em condições realmente inviáveis.

### 3.5 Proteção contra esgotamento irreversível

- A taxa de regeneração deve ser visível ou inferível antes de a disponibilidade chegar a um nível crítico.
- O diagnóstico deve distinguir estoque atual, taxa de exploração e capacidade de recuperação.
- A coleta não deve ficar bloqueada silenciosamente por um recurso que parece disponível.
- Uma região degradada pode recuperar-se quando as condições permitirem; não prometer recuperação quando o habitat foi removido ou a condição necessária não existe.
- O jogador deve ter alternativas legíveis: reduzir coleta, alternar regiões, restaurar habitat, cultivar ou aguardar recuperação, conforme os sistemas disponíveis.

## 4. Integridade e manutenção das estruturas

### 4.1 Estado estrutural

Estados de apresentação e regras:

1. **Conservada:** funcionamento normal.
2. **Desgastada:** manutenção recomendada; sem penalidade automática obrigatória.
3. **Danificada:** capacidade ou eficiência afetada, conforme o tipo de estrutura.
4. **Insegura:** uso limitado ou proibido por regra explícita.
5. **Irrecuperável:** não pode ser restaurada por manutenção comum; substituição necessária.

A passagem de um estado a outro deve ocorrer por condições de integridade e risco específicas da classe de estrutura, não por idade universal.

### 4.2 Contrato conceitual de dados

| Campo | Significado |
|---|---|
| `Integrity` | Integridade estrutural atual |
| `MaterialProfile` | Propriedades relevantes dos materiais existentes |
| `ExposureProfile` | Exposição ambiental pertinente |
| `UsageLoad` | Carga de uso acumulada ou recente |
| `MaintenanceHistory` | Reparos relevantes e seus efeitos |
| `StructuralState` | Estado derivado conforme regras da estrutura |

Evitar duplicar dados que já existam no objeto da construção. `MaterialProfile` e `ExposureProfile` podem ser referências a definições compartilhadas, não cópias por instância.

### 4.3 Causas de desgaste

- qualidade e durabilidade dos materiais efetivamente usados;
- chuva, vento, maresia, umidade, inundação ou outras exposições suportadas pelo modelo ambiental;
- intensidade de uso e carga, quando relevantes à estrutura;
- dano por evento, acidente ou ameaça;
- manutenção e reparos realizados.

Não aplicar maresia a estruturas sem exposição costeira relevante, nem carga de uso a objetos cuja integridade não dependa dela. Poços, depósitos, abrigos, cercas e oficinas podem precisar de regras diferentes.

### 4.4 Cálculo e transições

O desgaste pode ser acumulado por evento ou período:

```
integrity_next =
    clamp(integrity_current
          - material_degradation
          - exposure_damage
          - usage_damage
          - event_damage
          + repair_effect, minimum, maximum)
```

Cada termo deve ser calculado apenas quando a estrutura e o ambiente forem compatíveis. A integridade é a medida subjacente; o estado estrutural é derivado por limiares próprios da classe. Os limiares não são definidos neste documento.

A manutenção deve:
- consumir materiais e tempo reais;
- respeitar acesso, ferramentas, aptidões e segurança;
- ter efeito mensurável;
- não restaurar automaticamente uma estrutura irrecuperável;
- registrar causa, custo e resultado;
- evitar reparos repetidos que não alterem o estado.

### 4.5 Manutenção autônoma e prioridades

Reaproveitar o planejador e as prioridades já existentes em `docs/AUTONOMOUS_BEHAVIOR_SYSTEM.md`.

A evolução desejada:
- no começo, o jogador pode ordenar reparos específicos;
- quando a escala e a fricção justificarem, pode definir prioridades ou políticas de manutenção por categoria/área;
- emergências e estruturas críticas podem continuar permitindo intervenção direta;
- não exigir clique manual para cada estado Desgastado em uma comunidade grande.

Não criar um planejador de manutenção separado. Rotinas por área só entram quando houver sistema de áreas ou agrupamentos compatível.

## 5. Gargalos de escala

### 5.1 Objetivo

Detectar quando a forma atual de organizar a comunidade perde eficiência e antecipar ferramentas de gestão. O sistema não deve desbloquear menus só porque a população atingiu um número fixo.

### 5.2 Dimensões

**Atenção e coordenação**
- tarefas pendentes e tempo de espera;
- conflitos de prioridade;
- tarefas que dependem repetidamente de intervenção do jogador;
- manutenção necessária sem trabalhador ou material disponível.

**Espaço e logística**
- distância e tempo de deslocamento;
- congestionamento ou disputa por rotas, se houver modelo correspondente;
- competição por terreno apropriado, água, instalações e locais de produção;
- viagens de transporte repetidas e gargalos de entrega.

**Organização social e econômica**
- especialização de trabalho e dependência de funções;
- grupos de interesse e relações já simuladas;
- conflitos recorrentes com causa identificada;
- serviços ou atividades coletivas que exigem coordenação.

### 5.3 Contrato conceitual de dados

Cada dimensão de gargalo deve produzir uma avaliação derivada, não uma variável independente que se afaste dos fatos:

| Campo | Significado |
|---|---|
| `Pressure` | Intensidade estimada da fricção |
| `Trend` | Melhorando, estável ou piorando |
| `Evidence` | Métricas e fatos que sustentam o diagnóstico |
| `AffectedSystems` | Sistemas ou áreas impactados |
| `CandidateResponses` | Respostas compatíveis com a situação atual |

Os limiares de pressão devem ser calibrados por testes. Não fixar agora um número universal de habitantes, tarefas ou percentual de tempo perdido.

### 5.4 Gatilho duplo para ferramentas de gestão

Uma nova ferramenta só deve ser apresentada quando os dois requisitos forem verdadeiros:

1. **Capacidade:** população, tarefas, especialização ou complexidade tornam a ferramenta útil.
2. **Fricção observada:** a simulação registra problema recorrente que a ferramenta realmente pode reduzir.

A fricção deve persistir por uma janela de observação suficiente para filtrar picos isolados. A janela e os limiares serão definidos em testes, não aqui.

A ferramenta deve ser apresentada antes de o problema se tornar frustrante, com explicação da causa e do benefício. Não deve ser imposta: o jogador precisa compreender o que muda e, quando adequado, poder adiar sua adoção.

### 5.5 Respostas não equivalem sempre a desbloqueios

Antes de liberar uma ferramenta abstrata, verificar se uma solução local resolve o problema:
- estrada, trilha ou depósito melhor localizado antes de zoneamento;
- ajuste de prioridade e distribuição de trabalho antes de delegação formal;
- acordo ou regra comunitária simples antes de instituição complexa.

Zoneamento, políticas, leis, chefias e instituições devem depender de sistemas e marcos sociais/econômicos existentes. Esta especificação não antecipa automaticamente conteúdo de marcos futuros.

## 6. Diagnóstico e legibilidade

Todo diagnóstico deve responder a três perguntas:

1. **O que está acontecendo?** Causa sustentada por evidências.
2. **Para onde está indo?** Tendência e horizonte qualitativo.
3. **O que pode resolver?** Duas ou três alternativas viáveis no estado atual.

### 6.1 Contrato conceitual de diagnóstico

| Campo | Significado |
|---|---|
| `Subject` | Região, estrutura ou gargalo analisado |
| `Cause` | Causa principal sustentada por dados |
| `Evidence` | Observações usadas no diagnóstico |
| `Trend` | Estável, melhorando ou piorando |
| `Severity` | Informativo, atenção, grave ou crítico |
| `AvailableResponses` | Ações atualmente possíveis |
| `Confidence` | Grau de certeza permitido pelos dados |

Não exibir precisão falsa. Se a simulação não sabe por que algo aconteceu, dizer que a causa ainda não foi identificada. Distinguir fato observado de interpretação ou hipótese.

### 6.2 Três níveis de comunicação

1. **Sinal visual:** mudanças perceptíveis no terreno, estrutura, rota ou comportamento.
2. **Sinal social/operacional:** moradores, tarefas e cadeias produtivas revelam a fricção.
3. **Diagnóstico:** painel curto explica causa, tendência e alternativas.

A apresentação deve anteceder o colapso sempre que o sistema tiver informação suficiente para prevê-lo. Alertas devem ser proporcionais à gravidade e não repetir a mesma mensagem sem mudança relevante.

## 7. Persistência, determinismo e desempenho

- Persistir apenas estado necessário para reproduzir consequências futuras; métricas deriváveis devem ser recalculadas quando seguro.
- Versionar novos campos de save e fornecer valores padrão coerentes para salvamentos antigos.
- Garantir que salvar e carregar não duplique coleta, desgaste, resíduos, reparos ou efeitos.
- Ordenar atualizações e eventos de forma estável; escolhas equivalentes devem respeitar determinismo e semente.
- Não usar relógio de parede, rede ou serviços externos para decisões da simulação.
- Atualizar regiões e estruturas em eventos ou lotes agendados, evitando varrer todo o mapa a cada quadro.
- Medir custo com mapas e populações crescentes.
- A mesma simulação deve produzir o mesmo estado em 2D e 3D.

## 8. Estratégia incremental e primeiro protótipo

### Etapa 0 — Auditoria

Antes de escrever código:
- mapear os dados atuais de terreno, coleta, regeneração, construções, materiais, clima, trabalho e save;
- identificar quais efeitos já existem;
- escolher uma única região florestal e um recurso coletável;
- definir unidades e frequência de atualização.

### Etapa 1 — Região florestal

Implementar apenas:
- disponibilidade de um recurso;
- coleta rastreável;
- regeneração dependente de condições existentes;
- tendência legível;
- sinal visual ou diagnóstico de exploração acima da regeneração.

Não incluir contaminação, água subterrânea, erosão ou novos habitats nesta primeira etapa.

### Etapa 2 — Uma classe de estrutura

Escolher uma estrutura existente com desgaste ou manutenção justificável. Implementar integridade, causa de desgaste, reparo e save/load. Validar antes de generalizar para outras classes.

### Etapa 3 — Diagnóstico comum

Reaproveitar dados das etapas anteriores para produzir mensagens curtas e verificáveis. Só depois estender o contrato a gargalos.

### Etapa 4 — Gargalo de atenção

Medir tarefas pendentes, espera e intervenção recorrente. Não liberar nova ferramenta até demonstrar que ela reduz a fricção medida.

### Etapa 5 — Espaço e organização social

Adicionar apenas quando os sistemas de rotas, áreas, grupos, profissões e instituições existentes oferecerem dados confiáveis.

## 9. Testes de aceitação

### Território
- coleta reduz a disponibilidade da região de origem, não de regiões sem relação;
- regeneração depende das condições configuradas;
- a mesma sequência de coleta e tempo produz o mesmo resultado;
- o diagnóstico avisa antes do esgotamento;
- recurso em dormência não volta a produzir sem condições de recuperação;
- save/load preserva disponibilidade e tendência sem aplicar efeitos duplicados.

### Estruturas
- estruturas da mesma classe, material e exposição têm comportamento reproduzível;
- classes diferentes não recebem desgaste incompatível;
- uso e exposição só afetam quando aplicáveis;
- reparo consome materiais e altera integridade de forma verificável;
- estados Danificada/Insegura têm consequências definidas;
- manutenção autônoma não compete indefinidamente com necessidades críticas;
- save/load não duplica dano ou reparo.

### Gargalos
- um pico isolado não libera ferramenta;
- fricção persistente com capacidade adequada pode apresentar ferramenta pertinente;
- ferramenta não aparece se não resolver a causa identificada;
- solução local pode resolver pressão sem desbloquear sistema abstrato;
- adotar ferramenta reduz a métrica de fricção que justificou sua apresentação.

### Diagnóstico
- cada afirmação aponta para evidência;
- tendência corresponde aos dados;
- alternativas são executáveis no estado atual;
- causas desconhecidas não são inventadas;
- alertas não se repetem sem mudança relevante.

### Integração
- determinismo com mesma semente, estado e comandos;
- compatibilidade de save/load;
- ausência de duplicação de sistemas existentes;
- paridade 2D/3D;
- desempenho medido em cenários crescentes.

## 10. Decisões em aberto

Não definir até haver protótipo e medições:
- resolução espacial definitiva das regiões;
- escalas e unidades normalizadas;
- taxas de regeneração por habitat;
- fórmula de compactação e recuperação;
- fontes e transporte de resíduos;
- curvas de desgaste por material e estrutura;
- limiares dos cinco estados estruturais;
- janelas e limiares dos gargalos;
- critérios exatos para apresentar cada ferramenta de gestão;
- quais dados devem ser persistidos e quais podem ser derivados.

Essas decisões devem ser registradas com hipótese, evidência, teste, resultado e impacto nos sistemas relacionados.

## 11. Critério de sucesso

O sistema está funcionando quando o jogador consegue perceber que suas decisões transformaram o território, entender por que estruturas se desgastam, reconhecer gargalos antes da frustração e adotar ferramentas de gestão porque elas resolvem problemas reais.

O objetivo não é simular cada detalhe físico. É criar um mundo coerente, legível, determinístico e suficientemente profundo para sustentar a evolução de assentamento para cidade.
