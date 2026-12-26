# Telas de passagem entre as etapas

**Substituído em 2026-12-26.** O Ronan trocou estas telas por mudanças vistas no próprio mundo e uma página da Crônica (`docs/FIRST_HOUR.md`, seção 6). O texto abaixo fica só como histórico, e as frases podem servir à Crônica. Não implementar.

Direção do Ronan, de 2026-12-25.

## 1. A ideia

Quando a comunidade alcança uma etapa pela primeira vez, uma tela própria marca o momento: o que ela construiu, o que mudou e o que passa a ser responsabilidade dela. É uma virada de capítulo, e não uma tela de carregamento nem um tutorial.

## 2. Regras

- **Uma vez por partida.** Depois, dá para rever pela Crônica. Abrir a partida salva não repete a tela.
- **Só fatos.** Pessoas, construções, estação e acontecimentos são os daquela partida. Sem dado, o item não aparece. Perdas não são escondidas nem viram bronca.
- **Curta e pulável,** por mouse ou teclado. Pular não desfaz a etapa.
- **O tempo para enquanto ela está aberta** e volta na velocidade anterior. É um evento, como os dilemas, e não um painel; a regra dos painéis em `docs/UI_UX.md` não muda.
- **Uma de cada vez.** Ela espera dilemas e outras janelas e toma o lugar do aviso que o jogo já mostra naquele momento, para não haver dois.
- **A simulação decide** que a etapa chegou. A tela só mostra, sem mexer no relógio, nas ordens ou nos sorteios.
- **Igual no 2D e no 3D,** salvo a imagem de fundo, que vem do modo em uso.

## 3. O que aparece

1. Nome da etapa, sem o número do marco, que é organização nossa.
2. Uma vista do mundo da partida.
3. Uma frase de passagem.
4. Até três fatos do que mudou.
5. O novo desafio, sem contar o que vem depois.
6. Botão para continuar.

A aparência é a de `docs/UI_UX.md`, seção 17. Texto legível, opção de menos movimento, e nada dito só por cor ou som. A música toca só nesse momento e respeita o volume.

## 4. Etapas

As frases são ponto de partida, e não texto final. Os momentos são sugestão.

| Etapa | Momento | Frase |
| --- | --- | --- |
| O começo | Prólogo, que já tem roteiro em `docs/OPENING_EXPERIENCE.md` | "Tudo o que virá começa com um lugar desconhecido." |
| Sobreviver | Manhã depois da primeira noite, junto do resumo que já existe | "O primeiro desafio não é conquistar a ilha. É atravessar a próxima noite." |
| Viver com a ilha | Primeira mudança de estação | "A ilha tem seus próprios ritmos. Sobreviver exige aprender a respeitá-los." |
| O assentamento | O acampamento vira assentamento | "Já não são apenas sobreviventes dividindo um abrigo. É uma comunidade começando a criar raízes." |
| Uma geração dá lugar à próxima | Troca de quem lidera, depois da despedida | "Uma vida termina. O que foi construído pode continuar." |
| Produzir e trocar | Primeiro ofício ou primeira venda | "O trabalho já não sustenta apenas cada pessoa. Começa a conectar toda a comunidade." |
| Conhecimento e infraestrutura | A definir com o Marco 4 | "Crescer é aprender a cuidar do que mantém todos vivos." |
| Governo e vida pública | A definir com o Marco 5 | "Quando a comunidade cresce, suas escolhas passam a moldar a vida de todos." |
| Famílias e gerações | A definir com o Marco 6 | "O futuro pertence a quem ainda está aprendendo a história que começamos." |

O Marco 0 foi a preparação técnica do projeto e não acontece dentro da partida; a frase dele fica com o prólogo.

## 5. Ordem

1. Gravar na partida quais etapas chegaram e quais telas já foram vistas. Em partidas antigas, o que já passou conta como visto.
2. Uma só tela reutilizável, começando pelo assentamento. O dia 1 e a primeira semana já têm resumo próprio e não precisam de mais uma janela agora.
3. As outras, com o conteúdo em dados. Nada de uma tela programada por etapa.
4. Animação e voz, só se a versão simples agradar.

## 6. Pronto quando

- Cada etapa abre a tela uma vez, mesmo salvando e abrindo durante ela.
- Duas etapas seguidas aparecem em ordem, e um dilema nunca fica embaixo.
- Tudo o que ela mostra existe na partida.
- Rever ou pular não altera a simulação.
- Funciona em janela pequena, em tela cheia, no 2D e no 3D.
