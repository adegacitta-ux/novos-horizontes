# Sistema político e regimes de governo

## Status e propósito
Este documento registra a direção aprovada para a evolução política de NOVOS HORIZONTES. É especificação de longo prazo, não descrição de funcionalidades já implementadas. Regras concretas, números, interfaces e marcos de implementação deverão ser definidos em etapas próprias e validados por testes.

A partida começa com sobrevivência e liderança informal do fundador. Conforme a comunidade cresce, surgem regras, instituições, governo e formas mais complexas de representação e concentração de poder. O jogador pode conduzir a sociedade por diferentes regimes e mudar sua organização política ao longo da história.

## O que já existe
Na versão 0.21, quem lidera tem a confiança de cada morador, faz promessas e enfrenta dilemas. Quando a casa dele junta 45% das moedas, os outros se ressentem, e o jogador pode dividir. Não há governo, leis, impostos nem eleições. A troca de líder segue `docs/SUCCESSION.md`.

## Princípios
1. O protagonista de longo prazo é a civilização; o fundador é o primeiro personagem controlado.
2. Nenhum regime é universalmente superior: cada forma de governo cria capacidades, limitações, incentivos e riscos diferentes.
3. A política produz consequências simuladas, não apenas bônus e penalidades abstratas.
4. Instituições, leis e cargos têm continuidade para além de um governante.
5. Habitantes e grupos sociais reagem a condições materiais, experiências, interesses, valores, informação e decisões que conhecem.
6. Mudanças políticas exigem condições e processos coerentes; não são uma troca instantânea sem consequências.
7. O jogador orienta a sociedade em escala crescente, sem microgerenciar cada cidadão.
8. Crônica e jornal registram apenas acontecimentos realmente ocorridos.
9. Regimes e instituições são conteúdo futuro até serem implementados e testados.

## Evolução da liderança
### Sobrevivência
O fundador lidera um grupo pequeno. As decisões são pessoais e imediatas: abrigo, alimento, segurança e organização do trabalho. Ainda não há Estado, partidos, eleições ou burocracia.

### Assentamento
A convivência e a divisão de tarefas criam necessidade de regras comunitárias, acordos, responsabilidades e formas simples de resolver disputas. Pode existir conselho informal, mas não se deve chamar isso de democracia ou república sem instituições correspondentes.

### Cidade
A escala exige administração pública, orçamento, serviços, regras comuns, autoridade reconhecida e instituições permanentes. Surgem condições para regimes políticos distintos.

### Sociedade complexa
Com vários territórios, atividades, infraestrutura e relações externas, o governo coordena regiões, instituições, diplomacia, defesa e políticas de longo prazo.

### Quem o jogador controla
O jogador sempre pode andar com quem governa e dar ordens a essa pessoa, mesmo que ela tenha sido eleita e seja de outra família. O que muda com o tempo é o peso: no começo, quase tudo se decide pelas mãos do fundador; na cidade e depois dela, cada vez mais por leis, orçamento e políticas. Andar com o governante nunca passa a ser obrigatório para a sociedade funcionar.

### O fundador ganancioso
É a primeira porta para a mudança de regime. O ressentimento que já existe com a concentração de moedas cresce, no Marco 5, para um pedido de outra forma de governar, como um rei com limites, uma república ou um conselho. O pedido nasce de fatos que os moradores viveram: riqueza concentrada, promessas quebradas, impostos sem retorno. O jogador é avisado antes e pode dividir, negociar, reformar ou resistir, e cada caminho tem consequência.

## Famílias de regimes
Os regimes são modelos institucionais, não classes fechadas com efeitos automáticos. Devem poder combinar características e evoluir conforme leis e instituições.

### Monarquia
O cargo soberano é associado a uma dinastia ou linhagem.
- Sucessão hereditária conforme lei ou costume.
- Possibilidade de regência quando o sucessor não pode governar.
- Nobreza, casas influentes ou conselhos podem limitar ou apoiar a Coroa.
- Riscos: disputa de legitimidade, herdeiro incapaz, facções dinásticas e crise de regência.
- Variantes futuras: monarquia absoluta, constitucional e parlamentar.

### República
A autoridade deriva de instituições públicas e cargos não necessariamente hereditários.
- Cargos, mandatos e regras de escolha definidos por lei.
- Assembleia, conselho ou outras instituições podem representar interesses.
- Sucessão por eleição, nomeação institucional ou mecanismo constitucional.
- Riscos: bloqueio institucional, captura por grupos influentes, instabilidade de coalizões e crise de legitimidade.

### Democracia
É uma forma de participação e responsabilização política que pode existir dentro de uma república ou monarquia constitucional.
- Eleições ou outras formas de participação, conforme direitos e instituições.
- Oposição, debate público e alternância possível.
- Participação real depende de acesso à informação, regras eleitorais e instituições funcionais.
- Riscos: polarização, desinformação, impasse, baixa confiança e exclusão política.
- Não tratar democracia como sinônimo automático de república.

### Império
É uma estrutura de poder que administra vários povos, regiões ou territórios sob autoridade central ou dinástica.
- Províncias, governadores e administrações regionais.
- Diferentes níveis de autonomia.
- Leis centrais podem coexistir com costumes e regras locais.
- Sucessão pode ser dinástica, constitucional ou disputada, conforme a estrutura adotada.
- Riscos: sobrecarga administrativa, separatismo, desigualdade regional, custos militares e dificuldades logísticas.
- Império não é necessariamente um regime único: pode ser monárquico, republicano ou ter instituições híbridas.

### Governo autoritário ou ditadura
O poder fica concentrado em uma pessoa, partido, junta ou pequeno grupo, com competição e participação política limitadas.
- Decisão centralizada e menor número de instâncias de veto.
- Sucessão depende de regras internas, indicação, acordo de elite ou disputa de poder.
- Riscos: repressão, oposição clandestina, concentração de informação, corrupção, golpe, resistência e crise sucessória.
- O jogo deve simular custos humanos, institucionais e econômicos, sem glorificar ou reduzir o regime a um bônus de eficiência.

### Tecnocracia
A autoridade e a seleção de dirigentes dão peso elevado a competência técnica e instituições especializadas.
- Conselhos, agências e especialistas em áreas estratégicas.
- Decisões apoiadas em dados, pesquisa e capacidade administrativa.
- Pode coexistir com participação popular ou concentração de poder.
- Riscos: tecnocratas desconectados das necessidades locais, baixa responsabilização, conflitos de valores e dependência de especialistas.

## Regimes híbridos
O jogador pode combinar instituições, por exemplo:
- Monarquia constitucional: soberano hereditário com poderes limitados por leis e parlamento.
- República presidencialista: chefe de Estado e governo eleito, com poderes definidos.
- República parlamentar: governo depende de apoio parlamentar.
- Federação: regiões com competências próprias sob constituição comum.
- Império descentralizado: autoridade imperial com províncias autônomas.
- Estado de partido dominante: instituições formais existem, mas a competição política é limitada.
- Administração tecnocrática: especialistas conduzem setores dentro de um regime mais amplo.

Não é necessário disponibilizar todas as variantes no começo. Cada uma exige regras e conteúdo próprios antes de ser apresentada como opção funcional.

## Instituições
Instituições são entidades persistentes, com competências, recursos, regras, responsáveis e histórico. Possíveis instituições futuras:
- Chefia de Estado e/ou governo.
- Assembleia, parlamento, senado ou conselho.
- Justiça e tribunais.
- Administração pública e serviço civil.
- Governos regionais e municipais.
- Tesouro, arrecadação e orçamento.
- Forças armadas e segurança pública.
- Órgãos de educação, saúde, infraestrutura e ambiente.
- Instituições eleitorais e de auditoria.
- Diplomacia e representação externa.

Uma instituição não deve ser apenas um edifício. Construções podem abrigá-la, mas sua existência depende de regras, pessoas, competência, orçamento e continuidade.

## Leis e políticas
Leis definem regras estáveis e direitos/deveres; políticas orientam prioridades e ações administrativas. Devem ser diferenciadas de ordens pontuais.

Categorias possíveis:
- propriedade, contratos e comércio;
- impostos, orçamento e dívida;
- trabalho, remuneração e proteção;
- educação, pesquisa e saúde;
- uso de terra, água e recursos naturais;
- transporte, infraestrutura e energia;
- segurança, defesa e serviço militar;
- autonomia regional e cidadania;
- imigração, residência e integração;
- direitos civis e participação política.

Cada lei deve especificar autoridade competente, população e territórios afetados, entrada em vigor, custos de administração e fiscalização, efeitos esperados e indiretos, grupos afetados, revisão e expiração quando aplicável.

Não implementar uma lei como multiplicador global sem mecanismo causal. Exemplo: imposto altera receitas e incentivos, mas também pode afetar preços, investimento, consumo, evasão e confiança.

## Grupos sociais e interesses
Grupos surgem da estrutura real da população e da economia, não de facções arbitrárias. Possíveis grupos:
- agricultores e criadores;
- trabalhadores e profissionais;
- comerciantes e transportadores;
- artesãos e industriais;
- proprietários e investidores;
- militares;
- pesquisadores, professores e especialistas;
- funcionários públicos;
- comunidades regionais e culturais.

Cada grupo pode ter interesses diversos e conflitos internos. Uma pessoa pode pertencer a mais de um grupo. Não reduzir toda a população a uma única opinião coletiva.

A influência política pode decorrer de população, riqueza, organização, conhecimento, posição institucional, acesso à informação e capacidade de mobilização. Fórmulas e pesos ficam para balanceamento posterior.

## Legitimidade, estabilidade e oposição
O governo precisa de uma relação explicável com a sociedade. Fatores possíveis: aceitação do processo de chegada ao poder; cumprimento de leis e promessas; segurança, abastecimento e serviços; impostos e distribuição de encargos; participação e representação; tratamento de regiões e grupos; corrupção, arbitrariedade e violência; resultados de políticas e crises.

Não criar uma única barra de estabilidade que esconda as causas. Indicadores podem resumir a situação, mas o jogador deve consultar fatores, grupos, territórios e acontecimentos que os explicam.

Possíveis respostas sociais: apoio, negociação, protesto, greve, petição, oposição institucional, migração, desobediência, sabotagem, revolta ou tentativa de golpe. Cada comportamento exige causa, capacidade e contexto; não deve surgir aleatoriamente só para gerar drama.

## Mudanças de regime e transições
A mudança pode ocorrer por reforma legal, eleição, abdicação, revolução, golpe, guerra civil, dissolução institucional ou acordo. Cada mecanismo deve ter pré-condições e consequências próprias.

Fluxo conceitual:
1. surgem pressões, propostas ou crise;
2. atores e instituições avaliam interesses e capacidades;
3. o jogador pode negociar, reformar, resistir ou apoiar uma transição;
4. o processo ocorre conforme regras e forças existentes;
5. novas instituições assumem competências;
6. leis, cargos, forças de segurança, orçamento e relações externas são atualizados;
7. a sociedade reage e a crônica registra fatos reais.

Não garantir que uma transição será pacífica nem que será violenta. O resultado depende de condições simuladas. Evitar loops de mudança de regime sem causa e sem recuperação.

## Relação entre governo, economia e logística
O governo influencia prioridades, incentivos, infraestrutura, impostos, serviços, contratos, pesquisa e defesa. Não substitui as decisões autônomas de famílias e empresas.
- Políticas podem incentivar setores, mas não criar matéria-prima ou demanda inexistente.
- Obras públicas precisam de recursos, trabalhadores, transporte e manutenção.
- Impostos entram em contas e fluxos econômicos rastreáveis.
- Serviços precisam de cobertura, capacidade, pessoal e abastecimento.
- O exército compete por mão de obra, alimentos, equipamentos, transporte e orçamento com a economia civil.
- Regiões podem ter capacidades fiscais e produtivas diferentes.

## Relação com diplomacia e territórios
O regime afeta como a civilização negocia, integra territórios, nomeia autoridades e resolve disputas, mas não determina automaticamente a atitude de outras sociedades. Ver TERRITORIAL_GOVERNANCE.md.

## Informação e explicabilidade
A interface futura deve responder: quem governa e por qual regra chegou ao poder; quais instituições existem e o que podem decidir; que leis estão vigentes e quem é afetado; quem apoia ou contesta uma política e por quê; qual é a situação fiscal e administrativa; quais decisões estão pendentes; o que causou uma crise política; quais ações estão disponíveis e quais consequências são conhecidas.

A crônica e o jornal só narram fatos registrados. Opiniões, rumores e previsões devem ser identificados como tais e só aparecer quando houver um sistema que os produza.

## Etapas sugeridas
A. Regras comunitárias e liderança inicial, sem antecipar Estado complexo.
B. Instituições locais, orçamento e políticas no desenvolvimento da cidade.
C. Primeiros regimes, cargos e sucessão institucional.
D. Grupos de interesse, legitimidade, oposição e transições.
E. Regiões, federação, império e governança externa.
F. Regimes avançados, tecnocracia e instituições de alta tecnologia.

A ordem final deve respeitar dependências do roadmap e resultados de protótipos.

## Critérios de aceite futuros
- Cada regime tem regras de poder e sucessão identificáveis.
- Instituições persistem além de indivíduos e podem falhar por causas simuladas.
- Leis têm autoridade, custo, alcance e efeitos rastreáveis.
- Grupos sociais não são blocos homogêneos.
- Mudanças políticas têm pré-condições e consequências explicáveis.
- O jogador entende apoio, oposição e crise sem depender de uma barra opaca.
- A política não interrompe a autonomia cotidiana da sociedade.
- O sistema é determinístico, salvável e testável.
- Crônica e jornal não inventam acontecimentos.
- O sistema escala com população e territórios.

## Fora de escopo
Não define números de impostos, duração de mandatos, composição de parlamentos, taxas de apoio, probabilidades de golpe, regras eleitorais detalhadas, lista final de leis, arte, interface final ou implementação. Esses itens exigem decisões e testes posteriores.
