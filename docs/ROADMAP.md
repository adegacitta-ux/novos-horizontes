# Roadmap de desenvolvimento

## Regra
Roadmap orientado a marcos verificáveis. Estimar datas apenas quando equipe, disponibilidade e experiência forem conhecidas.

## Regra dos desafios
Em todos os marcos, cada novo sistema entra aos poucos na partida, com aviso ao jogador. Os sistemas são desenvolvidos de forma independente, mas precisam afetar uns aos outros.

## Marco 0 — Pré-produção técnica
Confirmar plataforma e Godot .NET; criar repositório/estrutura; convenções e testes; cena vazia e build; protótipo de grid/isométrico e câmera.
**Pronto quando:** projeto compila, abre, versiona e roda no PC de referência.

## Marco 1 — Protótipo de sobrevivência
Fundador controlado diretamente pelo jogador, com idade registrada; mapa pequeno; recursos coletáveis; estoque; necessidades de comida/água/abrigo; construção/demolição básica; relógio; save/load.
**Pronto quando:** grupo inicial sobrevive por vários ciclos e o jogador entende causas de falha.

## Marco 1B — Clima, estações e perigos da noite
Chuva e proteção contra ela; estações, com inverno mais frio, menos frutas e menos peixes; pesca; animais que ameaçam o grupo à noite; ferramentas, primeiro o machado velho e a faca que vieram no barco e se desgastam, depois as feitas à mão no acampamento com pedra, que passa a ser um recurso, e madeira; uma bancada de trabalho libera vara de pesca, rede, pá e serrote; caça de porcos selvagens e outros animais, com carne e pele, que vira roupa quente para o inverno, e o risco de esgotá-los. Cada elemento entra aos poucos, com aviso.
**Pronto quando:** o grupo atravessa um ano inteiro se preparando para o inverno, e o jogador entende o efeito de cada estação.

## Marco 2 — Assentamento funcional
Atribuição de trabalho; produção/consumo; moradias; população simplificada; humor e estresse simples, com uma primeira opção de entretenimento; chegada e partida de moradores; criação de galinhas e porcos, com ovos, carne, cercas e reprodução; relacionamentos simples, em que quem trabalha e convive junto vira amigo ou rival, e das amizades podem nascer casais; prioridades do assentamento, que cada morador atende conforme suas aptidões e seu humor; caminhos/logística, com trilhas que surgem sozinhas onde os habitantes mais passam; alertas e indicadores.

Também entram: avisos com antecedência, que dizem a causa e o que fazer; metas de estoque proporcionais à população; promessas do fundador, que mexem com a confiança e ficam na memória; visitantes, que passam uns dias e decidem se ficam; e pessoas e famílias que o jogador escolhe acompanhar.

Com a sociedade formada, os animais deixam de atacar, mas a cidade precisa de formas de controlar as ameaças, ainda a definir.
**Pronto quando:** assentamento produz recursos essenciais e cresce de forma controlável; os moradores escolhem tarefas simples sozinhos, e o jogador entende e orienta as prioridades sem corrigir pessoa por pessoa.

## Marco 2B — Sucessão do fundador
Versão simples, antecipada do Marco 6: o fundador forma família, envelhece e morre; o jogador passa a controlar um herdeiro, que continua a gestão da cidade. O herdeiro tem aptidões e relações próprias, e os moradores reagem à troca.
**Pronto quando:** o jogador atravessa uma troca de geração, inclusive com save/load, sem perder o assentamento.

Fora deste marco: herança de bens, genealogia profunda e dinastias completas.

## Marco 3 — Sociedade e economia
Pessoas com habilidades/profissões; famílias/grupos domésticos simplificados; empresas básicas; emprego, salários, receitas, custos e comércio local. Famílias assumem atividades para atender às necessidades da cidade, como a falta de madeira, e delas nascem os primeiros comércios e indústrias. O entretenimento também pode virar atividade comercial. O fundador e sua família também podem abrir negócios.
**Pronto quando:** trabalho, produção e consumo formam ciclo coerente.

## Marco 4 — Infraestrutura e tecnologia
Problemas de água/saneamento; pesquisa; formação profissional e atração de especialistas; construção/manutenção; efeitos sobre saúde e produtividade. Doenças precisam de diagnóstico e pesquisa de vacinas e curas, e afetam a produção.
**Pronto quando:** pesquisa resolve problema observável e tem custos recorrentes.

## Marco 5 — Cidade e governo
Serviços públicos, segurança pública, corpo de bombeiros, que sempre atende os incêndios, impostos, orçamento, políticas, indicadores sociais, eventos e crises. Políticas podem incentivar comércios e indústrias de que a cidade precisa. A população pode pedir outra forma de governo se o fundador for ganancioso demais. Os impostos surgem quando a sociedade precisa pagar educação, saneamento básico e saúde.

O saneamento inicial do Marco 4 é pago com trabalho e recursos da comunidade; a partir deste marco, os impostos passam a mantê-lo e ampliá-lo.

## Marco 6 — Famílias e gerações
Aprofunda a sucessão simples do Marco 2B para toda a população.
Relacionamentos completos, a partir da versão simples do Marco 2; casais, descendentes, envelhecimento, herança, sucessão, dinastias e empresas familiares.

## Marco 7 — Mundo externo
Cidades independentes, comércio internacional, rotas, contratos, diplomacia e acordos científicos. O comércio traz navios mais pesados, caminhões maiores e pedidos de estação de trem, e engenheiros especialistas precisam resolver a logística. A segurança entre divisas inclui a criação de um exército.

A cidade se expande para ilhas vizinhas e depois para o continente, conforme o GDD.

## Marco 8 — Alpha e produto
Conteúdo, tutorial, balanceamento, otimização, testes de escala, acessibilidade, saves robustos e preparação para distribuição.

## Critério de avanço
Cada marco exige testes, inclusive de recuperação depois de uma crise, demonstração jogável, documentação atualizada e revisão de desempenho.

## Sistemas transversais: eventos e desempenho
Em todos os marcos, preservar simulação independente do FPS, IDs persistentes, eventos estruturados e testes de determinismo. Introduzir scheduler e níveis de detalhe progressivamente; medir CPU, memória, filas, GC, save/load e desempenho visual. Não aguardar o Marco 8 para iniciar profiling.

- **Marco 1:** fundamentos de tick determinístico, dados separados da renderização e testes básicos.
- **Marco 2:** memórias essenciais disparadas por eventos, dados individuais persistentes e perfis de carga com população crescente.
- **Marco 3:** empresas semiautônomas, economia rastreável, contabilidade e primeiro banco/casa financeira; primeira versão do jornal periódico.
- **Marco 4:** educação, qualificações, mobilidade profissional e pagamentos digitais conforme infraestrutura disponível.
- **Marco 5:** bancos públicos e privados estruturados, regulação e finanças públicas.
- **Marco 6:** patrimônio, dívidas, herança e sucessão empresarial/familiar.
- **Marco 7:** relações financeiras entre cidades, comércio externo e instituições avançadas.

As frequências de atualização, população suportada e orçamento de CPU são hipóteses sujeitas a benchmark, não promessas de desempenho. Critérios completos em [docs/PERFORMANCE_AND_FINANCIAL_SYSTEMS.md](PERFORMANCE_AND_FINANCIAL_SYSTEMS.md).
