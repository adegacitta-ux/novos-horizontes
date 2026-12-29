# Chegada após o naufrágio — a praia não é um desembarque normal

Status: proposta de apresentação e gameplay; não implementada.

## Diagnóstico do código atual

`src/Presentation/Survival/Arrival.cs` apresenta o barco à deriva, aproxima-o da praia, faz cada pessoa saltar para a areia e depois caminhar normalmente até sua posição. O código descreve explicitamente o grupo desembarcando com pertences nas mãos. Em `Colony.FirstMission.cs`, comida e água são distribuídas entre os moradores como cargas organizadas e cada pessoa começa em uma posição limpa na praia.

Isso contradiz o naufrágio estabelecido para o Constância. O jogador vê um desembarque tranquilo, não um grupo que acabou de sobreviver à destruição do barco. O roteiro de abertura informa que oito pessoas morreram, mas a apresentação não faz o jogador sentir essa perda.

## Objetivo

A chegada deve comunicar, sem explicação longa, três fatos:
1. O barco foi destruído e o grupo não desembarcou em segurança.
2. Os sobreviventes estão abalados, molhados, desorientados e precisam se reunir.
3. Oito pessoas não chegaram à praia; sua ausência é percebida pelos que sobreviveram.

O tom é humano e contido, sem espetáculo gratuito ou violência gráfica.

## Nova sequência visual

### 1. O impacto
- O Constância bate nas pedras; o casco se parte e perde partes visíveis.
- A câmera acompanha destroços e ondas levando objetos, sem transformar a cena em uma sequência longa.
- O barco não deve simplesmente parar intacto no ponto de ancoragem.

### 2. A chegada desordenada
- Não fazer todos saltarem em fila, em intervalos regulares, e caminharem em formação.
- Os sobreviventes chegam em momentos e condições diferentes: alguém consegue alcançar a areia, outro é ajudado, outro cai de joelhos ou fica sentado tentando recuperar o fôlego.
- O fundador também chega abalado; não deve parecer um herói ileso comandando uma excursão.
- Pelo menos uma pessoa ajuda outra a se levantar ou a se afastar da água.
- Variar poses e posições de forma coerente, evitando que todos fiquem de pé com a mesma postura.
- Se não houver animações adequadas, priorizar poses estáticas convincentes, deslocamentos curtos e composição da cena em vez de fingir uma simulação física complexa.

### 3. O que o mar devolve
- Tábuas, cordas, tecido, barris, cestos e objetos pessoais aparecem dispersos na faixa de areia e na água rasa.
- Parte dos pertences está molhada, tombada, presa ou danificada; parte foi levada pelo mar.
- Não colocar todos os recursos perfeitamente organizados nas mãos dos sobreviventes.
- O estoque inicial precisa corresponder ao que foi efetivamente recuperado. Não retirar recursos do jogador sem uma regra clara e legível.
- Ferramentas úteis podem ser recuperadas entre os destroços; não assumir que cada pessoa possui uma ferramenta.

### 4. A ausência
- Um sobrevivente olha para o mar, chama por alguém ou procura entre os destroços.
- Outro percebe que alguém não voltou e tenta contar os que chegaram.
- Não criar corpos, nomes ou parentescos para os oito ausentes sem aprovação do cânone.
- A cena deve deixar claro que oito pessoas foram perdidas, sem transformar isso em uma tela de estatísticas.

### 5. Reunião na praia
- Os sobreviventes se aproximam de quem precisa de ajuda e tentam se reunir.
- Alguns choram; outros ficam em silêncio, tremem, olham para o mar ou começam a recolher objetos por necessidade.
- O fundador tenta organizar o grupo, mas não precisa estar emocionalmente intacto.
- O jogador assume o controle quando entende a situação. O primeiro objetivo é reunir e proteger os sobreviventes, não iniciar uma rotina de coleta como se nada tivesse acontecido.

## Condição física e ferimentos

A cena pode mostrar cansaço, roupas encharcadas, postura abatida, sujeira e pequenos machucados visuais sem afirmar que existe um sistema médico.

O código atual possui `Person.Health`, energia e esforço, mas esta proposta não presume que exista um sistema completo de ferimentos, diagnóstico, tratamento ou recuperação. Antes de aplicar lesões com consequências, auditar o domínio e projetar o ciclo inteiro:
- causa e gravidade;
- efeito observável e proporcional;
- possibilidade real de repouso e cuidado;
- recuperação com prazo e critérios;
- apresentação na interface e na Crônica;
- persistência e testes.

Não introduzir penalidades invisíveis ou ferimentos sem solução. Não usar sangue ou feridas gráficas como substituto de narrativa.

## Pertences e recursos

A chegada deve distinguir roupa que a pessoa veste, pertences pessoais que tenta salvar, ferramentas coletivas, comida e água recuperadas, carga danificada ou perdida.

A PR de direção de pertences pessoais (`docs/SURVIVOR_PERSONAL_BELONGINGS.md`) é uma proposta separada e ainda não implementa inventário individual. Não criar mochila, corda, manta ou item persistente fictício só para decorar a cena. Até existir suporte, usar cenografia e props sem alegar que são itens funcionais.

## Integração com o primeiro desafio

1. O jogador percebe quem precisa de ajuda e o que foi recuperado.
2. O grupo precisa escolher um lugar para se reunir e montar abrigo antes do anoitecer.
3. A primeira barraca e a fogueira são construídas com esforço coletivo visível.
4. O luto e a urgência de sobrevivência coexistem; a cena não deve parar o jogo por muito tempo.
5. O estado real de abrigo, água, comida, lenha e pessoas define a próxima orientação.

## Direção audiovisual

- Som de casco estalando, ondas fortes, madeira arrastada, respiração e vozes distantes.
- Após o impacto, reduzir a música e permitir um breve silêncio.
- Câmera baixa e próxima à praia, mostrando a escala humana dos destroços.
- Paleta e iluminação permanecem na direção visual natural aprovada; a dramaticidade vem da composição, clima e atuação, não de filtros exagerados.
- Cel shading dos personagens, se implementado, não deve tornar a cena cartunesca ou cômica.

## Limites

- Sem gore, corpos explícitos ou sofrimento gráfico.
- Sem inventar nomes ou relações dos oito ausentes.
- Sem fazer todos reagirem da mesma maneira.
- Sem longa cutscene obrigatória; permitir pular/acelerar quando tecnicamente possível.
- Sem remover recursos de forma arbitrária.
- Sem prometer ferimentos, roupas molhadas funcionais ou pertences persistentes enquanto esses sistemas não existirem.

## Critérios de aceitação

- Em poucos segundos, um jogador novo reconhece que houve um naufrágio violento, não um desembarque normal.
- A chegada não é uma fila ordenada de pessoas pulando e caminhando com cestos.
- A praia mostra destroços e pertences dispersos em composição coerente.
- As reações são variadas e humanas, incluindo a percepção dos desaparecidos.
- O fundador também parece ter sobrevivido a uma situação difícil.
- O jogador entende por que precisa reunir e proteger o grupo.
- Recursos iniciais e estado da simulação correspondem ao que a cena mostra.
- A cena não inventa ferimentos mecânicos, relações ou itens funcionais.
- A abertura continua curta e o jogador mantém agência.

## Validação obrigatória

- Rever a cena em 2D e 3D, se ambas exibem a chegada.
- Testar diferentes escalas de tela e velocidades de animação.
- Verificar sincronização entre destroços, pessoas, áudio e passagem para controle.
- Playtest com jogadores novos: perguntar o que aconteceu, quem parece precisar de ajuda e o que foi perdido.
- Build e testes automatizados não substituem o playtest humano.
