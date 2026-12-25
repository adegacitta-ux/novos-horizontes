# Contexto compartilhado para agentes de IA

## Projeto
NOVOS HORIZONTES é um simulador para PC, em 2D isométrico e em passagem para 3D (ver DECISIONS.md), sobre sobrevivência, colonização, construção de cidades e civilização. O jogador começa em uma ilha/território desconhecido com poucos sobreviventes e desenvolve sociedade com população, famílias, empresas, ciência, governo, ambiente e diplomacia.

## Pilares
Sociedade; Economia; Civilização; Ciência e Tecnologia; Diplomacia; Ambiente.

## Stack
Godot 4.8 .NET e C# (.NET 10) para domínio/simulação. GDScript pode ser usado para cenas/integração quando fizer sentido.

## Regras obrigatórias
1. Ler README.md, docs/GDD.md, docs/ARCHITECTURE.md e documentos do módulo antes de alterar arquitetura.
2. Não apresentar hipóteses como requisitos aprovados.
3. Não implementar tudo de uma vez; seguir roadmap e manter MVP pequeno.
4. Separar domínio/simulação da apresentação.
5. Não usar Nodes individuais para milhares de entidades sem benchmark.
6. Criar testes para regras econômicas e de simulação.
7. Preservar compatibilidade de saves ou documentar migrações.
8. Não alterar arquivos de outro agente sem coordenar.
9. Não fazer commit direto em main; trabalhar em branch e abrir PR.
10. Atualizar documentação após decisões aprovadas.
11. Capricho nos detalhes (regra do Ronan para o jogo inteiro): toda ação aparece na tela com o objeto certo, como o balde de quem busca água; nada flutua, ninguém fica sobreposto e ninguém atravessa construções. Conferir de perto, na tela, cada recurso novo.
12. Memória, crônica e jornal só contam fatos da simulação; nada é inventado.
13. Não criar dinheiro, empresas ou bancos antes do Marco 3. As regras aprovadas estão em docs/ECONOMY.md.
14. Seguir `docs/UI_UX.md` ao trabalhar na interface: navegação híbrida, painéis da partida que não pausam o tempo (só o menu do Esc pausa) e densidade adaptável. Eventos e dilemas têm regras próprias de pausa.
15. Ferramentas e equipamentos comunitários seguem `docs/EQUIPMENT_AND_SHARED_INVENTORY.md`: estoque compartilhado, reserva exclusiva por unidade, desgaste e trabalho à mão quando não há unidade livre; não criar inventários individuais paralelos sem decisão documentada.


16. Ao trabalhar com fauna e ambiente, seguir `docs/ISLAND_ECOSYSTEM.md`: ecossistema completo é direção de design; lobos podem ser indivíduos ou matilhas; distinguir regras já registradas de propostas futuras, manter determinismo, preservar populações e não afirmar mecânicas ecológicas ainda não implementadas.
17. A ilha é fictícia, mas fauna e flora devem ser biologicamente realistas e compatíveis com uma região biogeográfica coerente. Antes de adicionar espécies, verificar distribuição, habitat, clima, dieta, reprodução e relações ecológicas em fontes confiáveis; separar evidência, inferência e simplificação. Não misturar espécies incompatíveis nem inventar fatos biológicos para facilitar o gameplay. Consultar a seção 17 de `docs/ISLAND_ECOSYSTEM.md`.
18. A base climática aprovada para a ilha é subtropical com influência oceânica. Desenvolver geografia, habitats e espécies de forma coerente com essa base, sem tratar a decisão como uma localização real já definida. Consultar a seção 18 de `docs/ISLAND_ECOSYSTEM.md`.

## Estado
Os Marcos 0, 1, 1B, 2 e 2B estão implementados, e o Marco 3 está em andamento, com os ofícios das casas (0.18), as contas do estoque (0.19), as moedas e a banca (0.20) e os primeiros negócios (0.21): sobrevivência, trabalho por escolha própria, humor, relações, visitantes, criação de bichos, promessas, crônica, ocupações do tempo livre, famílias e sucessão do fundador. Os demais sistemas existem apenas na documentação.

## Rotinas e comportamentos emergentes
Seguir `docs/EMERGENT_BEHAVIOR.md` ao propor ou implementar rotinas e comportamentos autônomos. Distinguir claramente o que já existe das propostas futuras; não duplicar sistemas, não tratar propostas como funcionalidades implementadas e manter decisões no domínio, determinismo, explicabilidade e desempenho.

## O que evitar
Reclamações mais comuns de quem joga títulos parecidos. Conferir a cada versão se o trabalho feito cai em alguma delas e dizer no PR o que foi conferido.

1. **Perde a graça quando a cidade se estabiliza.** Famílias, negócios, política e dilemas precisam continuar criando histórias.
2. **O jogo não explica o que deu errado.** Avisar antes da crise, com a causa e o que fazer; ninguém para de trabalhar sem motivo visível.
3. **As pessoas parecem sem vida ou somem na multidão.** Moradores têm relações e memória, e o jogador pode acompanhar suas pessoas favoritas.
4. **O herdeiro só muda de nome.** Ele tem aptidões, amigos e rivais próprios, e os moradores reagem à troca.
5. **As escolhas têm pouco efeito.** As consequências são reais e voltam anos depois.
6. **O combate é raso.** Fica para mais tarde e só entra se ficar bom.
7. **Há esperas longas e lentidão com a cidade grande.** Manter o controle da velocidade do tempo, o detalhe conforme o zoom e medir o desempenho.
8. **Os moradores tomam decisões burras.** Ninguém atravessa o mapa ignorando o que está perto; a escolha de fonte, estoque e tarefa considera a distância.
9. **Há microgerenciamento demais.** O jogador orienta por prioridades e regras; corrigir pessoa por pessoa não pode ser necessário para a comunidade funcionar.
10. **A dificuldade parece injusta.** Toda crise vem de escolhas ou de algo avisado antes, e tem saída.

Critérios acrescentados a partir da segunda pesquisa do Ronan (2026-12-24):
- **Todo aviso importante responde cinco perguntas:** o que aconteceu, qual a causa, quem é afetado, o que deve acontecer e o que pode ser feito. A solução sugerida precisa atacar a causa verdadeira.
- **O jogador descobre para onde foi cada recurso.** Quando houver cadeias de produção, isso exige histórico de produção, consumo e perdas.
- **A progressão não termina quando os prédios acabam.** Cada etapa traz problemas e oportunidades novos, vindos da própria sociedade.
- **O desempenho é medido com população crescente,** e uma partida salva não pode se perder.

## Fluxo de trabalho
Antes: resumir objetivo, identificar módulos/arquivos, propor plano e critérios de aceite, inspecionar estado real do repositório.
Depois: implementar escopo combinado, executar testes/build, informar arquivos/decisões/testes/limitações, atualizar docs e abrir PR.

## Coordenação multi-IA
GitHub é fonte única da verdade. Cada agente trabalha em branch própria com tarefas e arquivos delimitados. Evitar editar o mesmo arquivo simultaneamente. Integrar por PR, revisão e testes. Um coordenador mantém o roadmap e as decisões, registradas em docs/DECISIONS.md.

## Pendências
Época inicial; geração de mapas; classificação etária; combate; campanha/sandbox.

19. Acontecimentos devem nascer de causas reais da simulação, produzir consequências sistêmicas e continuar evoluindo depois da janela ou notificação. Nem todo acontecimento exige decisão do jogador: distinguir decisão necessária, observação, aviso e resposta autônoma; não interromper a partida com janelas modais sem necessidade. Pessoas devem manter história, conhecimentos, relações e motivações sustentadas pelo estado simulado; fauna deve respeitar origem e ecologia plausíveis. Seguir a seção 10 de docs/EMERGENT_BEHAVIOR.md.

20. Plantas são organismos vivos e devem seguir docs/BOTANY_AND_MEDICINAL_KNOWLEDGE.md: ecologia, crescimento, reprodução, coleta, cultivo e usos precisam ser compatíveis com a espécie e com a ilha subtropical oceânica. O conhecimento medicinal pode surgir tanto de observação/experiência quanto de estudo/pesquisa; distinguir tradição, hipótese, evidência e incerteza, documentar riscos e não inventar propriedades, curas ou dosagens. Propostas não equivalem a mecânicas implementadas.

21. Clima e estações devem transicionar gradualmente: a virada sazonal não pode congelar instantaneamente água, solo ou vegetação. Geada, neve, acúmulo, degelo e resposta biológica dependem de condições climáticas simuladas; eventos extremos precisam de causa explícita. Auditar a implementação atual antes de ajustar parâmetros e manter o mesmo estado climático nas apresentações 2D/3D. Consultar a seção 'Transições climáticas graduais' de docs/GDD.md.

22. A interface principal deve mostrar a temperatura atual em °C e, quando sustentada pelos dados, sua tendência. Alertas de geada, frio intenso e neve devem refletir condições simuladas. Não inventar temperatura se o domínio ainda não a calcular; a UI lê o estado real, sem duplicar regras. Previsões são estimativas explicitamente identificadas. Consultar 'Indicador climático na interface' em docs/GDD.md.

23. Pesca deve seguir docs/FISHERIES_AND_AQUATIC_ECOSYSTEM.md: populações aquáticas são vivas, limitadas e interdependentes; captura reduz a população e pode gerar sobrepesca, enquanto recuperação depende de condições ecológicas. Exploração, conhecimento, técnicas, economia e gestão evoluem em conjunto. Não definir espécies nem taxas sem validar a biogeografia subtropical oceânica e evidência adequada. Aquicultura é sistema separado. Propostas não equivalem a mecânicas implementadas.

24. Evoluir a interface atual incrementalmente, preservando sua estrutura útil. Melhorar hierarquia e leitura da população, tornar a Crônica um registro navegável de fatos e explicar ociosidade/bloqueios por causas confirmadas. Não mascarar problemas da simulação com texto visual, não inventar dados e não abrir modais para todo acontecimento. Consultar seção 15 de docs/UI_UX.md.

25. Personagens não existem apenas para disparar eventos: chegada, acolhimento e recusa são capítulos de trajetórias persistentes. Visitantes acolhidos passam a viver pelas mesmas regras de necessidades, autonomia, relações, envelhecimento e história; recusados seguem uma saída plausível quando suportada. Apresentar custos/benefícios somente quando fundamentados em dados reais. Habilidades só produzem efeitos em sistemas com oportunidades compatíveis. Consultar seção 11 de docs/EMERGENT_BEHAVIOR.md.
