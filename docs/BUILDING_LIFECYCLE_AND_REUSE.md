# Vida, reforma e reaproveitamento das construções

Direção do Ronan, de 2026-12-25. A seção 1 descreve o jogo atual, conferido no código da versão 0.24, com a moradia da 0.38. O resto é direção futura. Para forma, materiais, famílias e composição modular, consultar também [Direção arquitetônica e kit modular](ARCHITECTURAL_DIRECTION_AND_MODULAR_KIT.md) e a [prancha de referência](art/ARCHITECTURAL_MODULAR_KIT.svg). Este documento continua sendo a fonte das regras de ciclo de vida, desgaste, reforma e reaproveitamento.

## 1. Como é hoje

**Desgaste.** Começa no dia 15, com o assentamento formado. Barraca, armazém, galinheiro e chiqueiro perdem condição todo dia e um pouco mais a cada hora de chuva. Bancada, roda de conversa, tocha, banca e oficina não se gastam.

**Conserto.** Abaixo de 60 de condição, alguém conserta por conta própria, com 3 de madeira, e a construção volta a 100. Quando ninguém conserta as muito gastas, o aviso diz a causa: falta de madeira, de gente ou prioridade parada.

**O que a condição abaixo de 25 muda:**

| Construção | Efeito |
| --- | --- |
| Barraca | Goteira, que pesa no humor do dono |
| Armazém | Perde uma comida por hora de chuva |
| Galinheiro e chiqueiro | Os bichos podem fugir, e a cerca não segura os lobos |

**O que a condição não muda.** Mesmo em zero, o armazém guarda a mesma quantidade e segue recebendo carga. Nenhuma construção vira ruína sozinha.

**Demolir** devolve metade do material, ou tudo se a obra não terminou. Os bichos do cercado ficam soltos.

**A moradia cresce (0.38).** A barraca bem cuidada vira cabana e depois casa, no mesmo lugar, com material e trabalho. Cabana e casa se gastam menos e seguram mais o frio. É a única reforma do jogo.

**Não existem** ampliação de outras construções, mudança de uso nem abandono. O que as outras fazem depende só do tipo.

## 2. Direção

Uma construção muda por uma causa que se vê: desgaste, falta de espaço, técnica nova ou outro uso. O calendário sozinho não transforma nada.

- **Consertar:** já existe.
- **Ampliar ou reduzir:** quando a demanda e o terreno justificam, com material e trabalho.
- **Mudar de uso:** a obra diz antes o que se aproveita, o que se refaz e o que para enquanto isso.
- **Especializar:** o armazém único pode ganhar a companhia de um celeiro, quando houver colheita, ou de um depósito de mercadorias, quando o comércio pedir. São possibilidades, e não uma escada obrigatória: o armazém simples pode servir para sempre.
- **Desmontar, abandonar ou preservar:** o material recuperado vale menos que o novo, como na demolição de hoje. Uma ruína pode ficar no lugar como lembrança.

## 3. Regras

- Nenhuma reforma é grátis ou instantânea. Ela pede saber, material, ferramenta, gente e tempo.
- Nome ou aparência novos não aumentam a capacidade.
- Antes de mudar de uso, o estoque, os bichos e quem mora ali têm para onde ir. Nada some sem aviso.
- Valor histórico ou afetivo só tem efeito se houver regra para isso.
- Moradores podem propor obras quando a escolha de trabalho e o transporte derem conta (`docs/AUTONOMOUS_BEHAVIOR_SYSTEM.md`).

## 4. No painel da construção

Função, condição, ocupação ou estoque, o que falta para consertar ou mudar, o que se perde durante a obra e os fatos importantes daquele lugar. Uma mudança sem os requisitos aparece com o que falta, e não como disponível. As regras do painel estão em `docs/UI_UX.md`, seção 6.

## 5. Ordem

1. Mostrar função e condição com o que já existe.
2. Dar ao armazém gasto um efeito gradual e avisado. Os números dependem de simulação, porque mexem na comida do grupo.
3. Decidir o que acontece no fim da vida útil: conserto, interdição, desmonte ou ruína.
4. Uma só mudança de uso, pequena e completa.
5. Histórico da construção.
6. Depósitos especializados, quando produção e comércio criarem a demanda.

## 6. Pronto quando

- O jogador entende por que a construção piorou ou mudou e o que pode fazer.
- Nenhum material, bicho ou estoque some ou se duplica em reforma, mudança ou desmonte.
- Salvar e abrir no meio da obra dá o mesmo resultado, no 2D e no 3D.
- Partidas simuladas mostram que a manutenção não derruba quem cuida bem do lugar.
