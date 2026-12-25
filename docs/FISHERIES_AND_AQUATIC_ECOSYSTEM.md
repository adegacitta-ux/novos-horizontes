# Ecossistema pesqueiro e evolução da pesca

## Objetivo

A pesca é parte de um ecossistema aquático vivo e da economia da comunidade. Peixes não são depósitos infinitos de recursos: populações respondem a reprodução, mortalidade, alimentação, habitat, clima, predadores e pressão de captura.

Esta especificação define a direção de design. Não afirma que as mecânicas descritas já estejam implementadas.

## 1. Princípios biológicos

Cada espécie introduzida deve ter ficha validada para a região biogeográfica escolhida para a ilha. Não definir uma lista definitiva de espécies antes de fechar essa referência.

A ficha deve registrar, quando conhecido:
- taxonomia e distribuição;
- habitat e faixa ambiental;
- dieta e posição na cadeia alimentar;
- ciclo de vida, maturação e reprodução;
- sazonalidade, migração e comportamento;
- predadores, presas e competidores;
- relação com atividades humanas;
- evidência, variação regional e incerteza.

A população pode ser representada por estágios de vida (ovos/larvas quando relevante, juvenis e adultos), sem exigir simulação individual de cada peixe. O nível de detalhe deve ser proporcional à escala e ao desempenho.

## 2. Ecossistemas e áreas aquáticas

Distinguir ambientes marinhos costeiros, poças de maré, estuários, rios, lagos e águas abertas somente quando existirem no mapa e forem ecologicamente coerentes. Água doce, salobra e salgada não são intercambiáveis.

Cada área pode ter:
- capacidade de suporte e habitat disponível;
- qualidade da água e oxigenação, quando modeladas;
- temperatura, salinidade e profundidade pertinentes;
- disponibilidade de alimento;
- conectividade com outras áreas;
- pressão de pesca e perturbação;
- condição e tendência populacional das espécies conhecidas.

A capacidade de suporte limita a população sustentável. Poluição, destruição de habitat, alterações de fluxo e exploração excessiva podem reduzir a capacidade de recuperação.

## 3. Ciclo populacional e relações ecológicas

As populações evoluem por recrutamento/reprodução, crescimento, mortalidade natural, predação, doença ou estresse ambiental quando esses mecanismos existirem, migração e captura humana.

A reprodução depende de condições adequadas à espécie, não de uma data universal. Juvenis não devem ser tratados como adultos capturáveis em qualquer circunstância; tamanhos e épocas de captura podem ser relevantes conforme a espécie e a mecânica.

Predadores, presas e competidores respondem a mudanças na disponibilidade de alimento e habitat. A pesca pode alterar relações tróficas e deslocar predadores. Evitar efeitos instantâneos ou universais sem causa biológica.

## 4. Descoberta e exploração

O jogador não começa conhecendo todos os recursos. O conhecimento surge de observação, exploração, experiência prática, relatos e, mais tarde, estudo e pesquisa.

Fluxo:
1. Encontrar uma área aquática ou observar sinais de vida.
2. Registrar observações, sem revelar automaticamente toda a população.
3. Identificar espécies gradualmente, conforme conhecimento e ferramentas.
4. Aprender locais, épocas, técnicas e limitações.
5. Comparar capturas e sinais ambientais ao longo do tempo.
6. Desenvolver conhecimento especializado e gestão sustentável.

O conhecimento deve ter níveis explícitos de confiança: observação isolada, padrão percebido, conhecimento local consistente e conhecimento apoiado por estudo. Não apresentar hipótese como certeza.

## 5. Captura e técnicas

A progressão tecnológica deve abrir novas possibilidades e aumentar eficiência, alcance ou conservação, mas não tornar o recurso infinito.

Progressão conceitual:
- sobrevivência: coleta oportunista em áreas rasas e técnicas manuais simples, se compatíveis com o contexto;
- assentamento: ferramentas e redes simples, armadilhas e pequenas embarcações;
- vila: pescadores especializados, pontos de desembarque, conservação por métodos disponíveis e comércio;
- sociedade avançada: embarcações e equipamentos melhores, processamento, logística, pesquisa, monitoramento e gestão.

Cada técnica deve ter requisitos, custo, tempo, risco, seletividade, capacidade e impacto ecológico. Redes e armadilhas podem capturar espécies ou tamanhos não desejados; perdas e capturas incidentais devem ser consideradas quando a mecânica e os dados justificarem.

A captura é removida da população local e registrada no estoque como entrada com origem. Não criar peixe do nada nem duplicar recursos entre captura, transporte, armazenamento e venda.

## 6. Sobrepesca e recuperação

Captura acima da reposição pode reduzir adultos reprodutores, recrutamento futuro e rendimento. A queda pode ser gradual e variar por espécie e área.

Consequências possíveis:
- menor captura por esforço;
- mudança de tamanho/estrutura etária;
- deslocamento de pescadores para outras áreas;
- aumento de preço ou escassez;
- alterações nas relações predador-presa;
- conflito entre usuários e pressão por regras.

Recuperação depende de reprodução, conectividade, habitat, qualidade ambiental e redução da pressão. Fechar uma área não deve restaurá-la instantaneamente. Áreas protegidas, limites, épocas de defeso e restrições de técnica são opções de gestão, com custos e efeitos que precisam ser simulados.

## 7. Economia e sociedade

A pesca conecta famílias, trabalho, ferramentas, embarcações, armazenamento, conservação, transporte, mercados, preços e alimentação. A especialização surge de oportunidades e necessidades, conforme as regras gerais de economia.

Pescadores e empresas devem decidir de forma autônoma com base em conhecimento, demanda, custo, risco, disponibilidade e regras vigentes. O jogador influencia por infraestrutura, prioridades, incentivos e políticas, sem precisar ordenar cada captura.

A oferta de peixe afeta alimentação e mercado; preço e demanda afetam esforço de pesca; escassez pode incentivar substitutos ou importação quando essas opções existirem. A cadeia deve manter rastreabilidade de produção, perdas, consumo e venda.

## 8. Aquicultura é um sistema separado

Criação controlada de organismos aquáticos não é apenas pesca com maior rendimento. Exige espécie adequada, conhecimento, água, espaço, alimento, manejo, saúde, reprodução, infraestrutura e descarte de resíduos.

Aquicultura só entra quando a sociedade tiver condições e conhecimento necessários. Deve considerar riscos de doença, fuga, impacto sobre espécies nativas, uso de água e alimentação. Não introduzir espécies incompatíveis nem presumir que criação elimina pressão sobre ecossistemas naturais.

## 9. Interface e informação

O painel de pesca e vida aquática pode apresentar, conforme os dados realmente disponíveis:
- áreas conhecidas e nível de exploração;
- espécies identificadas e confiança da identificação;
- condição/tendência populacional;
- esforço e histórico de captura;
- sazonalidade e conhecimento disponível;
- efeitos das regras e alertas de risco.

Não mostrar números fictícios ou estimativas com aparência de medição exata. Diferenciar observação, estimativa e previsão. A UI lê o domínio, sem duplicar regras.

## 10. Integração com o ecossistema

A pesca deve se conectar causalmente a:
- clima e temperatura da água;
- estações e ciclos reprodutivos;
- qualidade da água e poluição;
- habitat, flora aquática e cadeias alimentares;
- predadores e demais animais;
- alimentação, saúde e necessidades da população;
- ferramentas, ofícios, empresas, estoques e comércio;
- conhecimento, pesquisa, políticas e expansão territorial.

Toda consequência precisa ter mecanismo identificável, escala plausível e persistência coerente. Não implementar ligações apenas para produzir efeitos decorativos.

## 11. Determinismo, desempenho e salvamento

A mesma semente, estado e comandos devem produzir o mesmo resultado. Evitar aleatoriedade não controlada. Usar agregação por área/espécie e atualização por eventos ou períodos quando apropriado, sem perder causalidade.

Estado populacional, conhecimento, capturas e regras relevantes precisam sobreviver ao save/load. Testar conservação de recursos, reprodução, mortalidade, migração, pressão de captura, recuperação, compatibilidade de salvamento e desempenho.

## 12. Critérios para implementação

Antes de adicionar espécies ou números:
1. definir a referência biogeográfica da ilha;
2. validar fichas ecológicas com fontes adequadas;
3. auditar o sistema atual de pesca e os dados existentes;
4. propor o menor incremento jogável;
5. estabelecer testes determinísticos e critérios observáveis;
6. integrar os sistemas sem criar uma simulação paralela.

Parâmetros numéricos devem ser calibrados com base biológica e testes; não inventar taxas de reprodução, mortalidade, captura ou recuperação.
