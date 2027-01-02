# Contexto compartilhado para agentes de IA

## Projeto
NOVOS HORIZONTES é um simulador para PC, em 2D isométrico e em passagem para 3D (ver DECISIONS.md), sobre sobrevivência, colonização, construção de cidades e civilização. O jogador começa em uma ilha/território desconhecido com poucos sobreviventes e desenvolve sociedade com população, famílias, empresas, ciência, governo, ambiente e diplomacia.

## Pilares
Sociedade; Economia; Civilização; Ciência e Tecnologia; Diplomacia; Ambiente.

Os pilares formam um único mundo. Ler `docs/ECOSYSTEM_PRINCIPLES.md` antes de projetar um sistema novo: ligá-lo aos existentes só por causas reais, aos poucos.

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
16. Ao trabalhar com animais e ambiente, seguir `docs/ISLAND_ECOSYSTEM.md`: ele separa o que o jogo faz hoje da direção futura. Antes de o jogador acabar com uma espécie, o jogo pergunta, sem proibir; os moradores poupam os últimos. A ilha é inventada, com clima subtropical de inverno frio, e espécies novas precisam de base biológica real (seções 10 e 11). Água, areia e capim têm documentos próprios, indicados na seção 3.3. Calor, ferimentos e outros riscos seguem `docs/ISLAND_SURVIVAL_RISKS_AND_FAILURE_CHAINS.md`: um por vez, com causa, aviso e saída.

## Estado
Os Marcos 0, 1, 1B, 2 e 2B estão implementados, e o Marco 3 está em andamento, com os ofícios das casas (0.18), as contas do estoque (0.19), as moedas e a banca (0.20) e os primeiros negócios (0.21). A 0.22 refaz o primeiro dia como a primeira missão, e a 0.23 guia o grupo até o dia 7. A 0.24 calcula a temperatura e a neve acumulada, a 0.25 traz o jornal, a 0.26, o primeiro banco, a 0.27 faz o fundador ajudar sozinho quando está sem ordem, e a 0.28 faz os cardumes diminuírem e voltarem conforme o que sobrou, a 0.31 traz obras propostas pelos moradores, a 0.33, o naufrágio e a promessa para quem vem depois, a 0.35, a noite mais fria do primeiro inverno, a 0.37, o suporte e o conserto das ferramentas e os troncos em volta da fogueira, a 0.38, a barraca que vira cabana e casa e a casa de quem se casa, a 0.39, a história do Constância que abre a partida, a 0.40, as descobertas do primeiro ano, a 0.41, o clima de cada casa e a rivalidade que nasce de um fato, a 0.42, a mata que cresce, do toco à árvore adulta, a 0.43, os moradores que conhecem lugares, a 0.44, a primeira lavoura, a 0.45, a caça em etapas e a trilha dos lobos, a 0.46, o casamento junto da fogueira, a gravidez e a adoção, a 0.47, o morador que recebe o barco, os pais que levam os filhos aos lugares e a rua com o nome de quem fundou a vila, a 0.48, a vila que chega a 40 moradores conforme a comida, com vários canteiros, e a 0.49, a promessa herdada, os valores da família, o herdeiro com opinião e o que contar às crianças. A 0.50 cobre a ilha de neblina, que se abre explorando, e põe as partidas novas em uma ilha maior, com nascente, riacho e um morro de onde se vê longe. A 0.51 faz a vila grande gastar mais: fogo em cada casa, roupa que puí, conserto conforme a moradia e praga na lavoura. A 0.55 dá a cada pessoa uma disposição por dia, com as causas na ficha dela. A 0.57 faz cada serviço pedir aprendizado: quem começa demora e estraga, e quem sabe ensina trabalhando ao lado. A 0.59 traz o risco no serviço pesado: um susto avisa, e quem insiste se machuca. A 0.62 faz pesar o serviço que ninguém quer, limpar, carregar pedra e vigiar à noite, e deixa escolher como dividir. Existem: sobrevivência, trabalho por escolha própria, humor, relações, visitantes, criação de bichos, promessas, crônica, ocupações do tempo livre, famílias e sucessão do fundador. Os demais sistemas existem apenas na documentação.

## Rotinas e comportamentos emergentes
Seguir `docs/EMERGENT_BEHAVIOR.md` ao propor ou implementar rotinas e comportamentos autônomos. Distinguir claramente o que já existe das propostas futuras; não duplicar sistemas, não tratar propostas como funcionalidades implementadas e manter decisões no domínio, determinismo, explicabilidade e desempenho. Para o modo como os moradores escolhem, reservam e abandonam tarefas, seguir `docs/AUTONOMOUS_BEHAVIOR_SYSTEM.md`, que parte da escolha de trabalho atual.

## Governo, sucessão e expansão territorial
Seguir `docs/POLITICAL_SYSTEM.md`, `docs/SUCCESSION_AND_LEGACY.md` e `docs/TERRITORIAL_GOVERNANCE.md`, que são direção futura; o que existe hoje está em `docs/SUCCESSION.md`. Idade, fases da vida e famílias seguem `docs/LIFE_CYCLE_AND_FAMILIES.md`: um ano de idade por ano do calendário, no jogo desde a 0.23.1. O jogador sempre pode andar com quem governa e decide cada vez mais por leis e políticas. Conquistar não é integrar, e toda mudança política tem causa e custo na simulação.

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
11. **O sistema novo não fala do legado.** Ele precisa ajudar a responder "O que a sua família fez com o mundo que herdou?" (`docs/ECOSYSTEM_PRINCIPLES.md`, seção 7).
12. **A novidade chega por data, sem que ninguém sinta falta dela.** Instituição nasce da dor que resolve (`docs/ORGANIC_PROGRESSION.md`).

Critérios acrescentados a partir da segunda pesquisa do Ronan (2026-12-24):
- **Todo aviso importante responde cinco perguntas:** o que aconteceu, qual a causa, quem é afetado, o que deve acontecer e o que pode ser feito. A solução sugerida precisa atacar a causa verdadeira.
- **O jogador descobre para onde foi cada recurso.** Quando houver cadeias de produção, isso exige histórico de produção, consumo e perdas.
- **A progressão não termina quando os prédios acabam.** Cada etapa traz problemas e oportunidades novos, vindos da própria sociedade.
- **O desempenho é medido com população crescente,** e uma partida salva não pode se perder.

## Primeiros 45 minutos
Ao mexer no começo da partida, seguir as metas de `docs/OPENING_EXPERIENCE.md`, seção 13.1. São metas a validar com jogadores, não resultados.

## Fluxo de trabalho
Antes: resumir objetivo, identificar módulos/arquivos, propor plano e critérios de aceite, inspecionar estado real do repositório.
Depois: implementar escopo combinado, executar testes/build, informar arquivos/decisões/testes/limitações, atualizar docs e abrir PR.

## Como testar
Regra do Ronan, de 2026-12-25: testes direcionados, rastreáveis e suficientes, sem gastar uso à toa. Quantidade de testes não é qualidade.

1. **Antes:** veja que arquivos mudaram, que sistemas isso pode afetar e quais resultados anteriores continuam válidos. O que não foi afetado não roda de novo.
2. **Primeiro o rápido:** compilação; depois, só os testes dos módulos alterados (`dotnet test --filter NomeDaClasse`); depois, os de integração, se houver dependência.
3. **Cenas em 2D e em 3D:** só quando a mudança toca apresentação, interação ou algo visível.
4. **Pesados:** a bateria completa e a simulação de 90 dias ficam para marcos de integração, para antes de uma versão ou para mudanças que possam abalar o conjunto. Não se repetem sem motivo técnico, nem rodam em paralelo.
5. **Relatório:** o que mudou, o que foi executado, o que foi reaproveitado, o que passou e falhou, o que falta executar e os riscos não cobertos.

Nenhum teste é removido e nenhuma cobertura diminui sem justificativa. Com testes parciais, não se declara validação completa.


## Qualidade da experiência e playtest

Seguir obrigatoriamente `docs/PLAYTEST_AND_PLAYER_QA.md` em toda entrega que afete abertura, câmera, interface, sobrevivência, moradores, trabalho, construção, progressão, arte ou áudio. Testes automatizados, testes de cena, builds e simulações verificam aspectos diferentes e **não substituem playtest com pessoas reais**.

Toda versão relevante deve registrar build/commit, plataforma, jornadas avaliadas, perfil agregado dos participantes, observações objetivas, problemas rastreáveis, limitações e decisão de experiência. Quem implementou não pode ser o único avaliador. Não inventar sessões ou resultados. Sem sessão humana adequada, declarar explicitamente “não validada por playtest”; CI verde não significa que o jogo é divertido ou compreensível.

A 0.57.3 (Construir e Trabalho) exige avaliação em partida real do fluxo de construção, leitura de custos e faltas, início/cancelamento de obra, prioridades, ferramentas e retorno ao mundo. A validação de plataforma Windows exige teste em hardware real; testes automatizados 2D/3D não a substituem.

## Coordenação multi-IA
GitHub é fonte única da verdade. Cada agente trabalha em branch própria com tarefas e arquivos delimitados. Evitar editar o mesmo arquivo simultaneamente. Integrar por PR, revisão e testes. Um coordenador mantém o roadmap e as decisões, registradas em docs/DECISIONS.md.

## Pendências
Época inicial; geração de mapas; classificação etária; combate; campanha/sandbox.
