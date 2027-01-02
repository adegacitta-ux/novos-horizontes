# A história do Constância

Trama aprovada inteira pelo Ronan em 2026-12-26. A abertura (seção 1) está no jogo desde a 0.39, e as descobertas do primeiro ano (seção 3, menos a última linha da tabela), desde a 0.40; **o resto ainda não.** Cada versão de código espera ele jogar e aprovar. Proposta original: https://claude.ai/artifact/DvX9jwjd1AsWtDhrGZqcUJ

Ele pediu uma narrativa com profundidade, no tom de Hideo Kojima, porque sem ela o jogo parece só mais um de sobrevivência. A trama e os personagens são originais. Este documento contém o segredo e o fim.

## 1. A abertura

Vem antes do naufrágio, com pouco mais de um minuto. Uma voz conta enquanto as imagens passam, e o jogador ainda não sabe de quem ela é. Um clique passa para a cena seguinte, e uma tecla pula tudo. O texto fica na primeira página da Crônica, para reler. A simulação ainda não começou.

| Cena | Texto |
| --- | --- |
| Tela escura; ondas e madeira rangendo | Me contaram esta história tantas vezes que eu já sei onde a voz de cada um falhava. |
| Um cais antes do amanhecer, com geada nas pedras | Do outro lado do mar, a terra tinha secado. No inverno, quem ainda tinha casa queimava as portas para se aquecer. |
| Um papel aberto sobre uma mesa; uma mão assina | Então apareceu um papel. Dez anos de trabalho em uma terra nova e, no fim, um pedaço dela com o seu nome. Ninguém perguntou por que o barco sempre voltava vazio. |
| O barco em mar aberto, com gente no convés | O barco se chamava Constância. Levava doze pessoas. Ana guardava no bolso um galho do pomar do pai. Bento contava os cobertores toda noite. Clara consertava o que quebrasse, mesmo sem ferramentas. |
| Noite; o mastro cai | Na décima nona noite, o mar levou o mastro, o leme e oito dos doze. Foi [nome do fundador] quem cortou as cordas e gritou para os outros se segurarem. |
| O barco à deriva bate nas pedras (hoje) | De manhã havia pedras, areia e quatro pessoas. O papel tinha virado polpa. Ninguém mais devia nada a ninguém. Faltava passar a noite. Depois, o inverno. Depois, ter um lugar de onde ninguém precisasse fugir. |

O texto serve para qualquer nome e pronome do fundador. Depois da abertura, o jogador escolhe onde acampar, como hoje.

## 2. A verdade

- **O nome antigo.** Sob a tinta da proa está escrito *Regresso*. O barco levava gente de volta para casa, até ser comprado por quem oferecia o papel. Trocaram o nome porque dali em diante ninguém voltaria.
- **A promessa era falsa.** Não havia fazenda nem terra medida. Quem assinava era deixado em alguma ilha, para limpar a mata e abrir um porto. Se o grupo morresse, mandavam outro.
- **O grupo não é o primeiro.** Seis pessoas viveram na ilha antes. Aguentaram dois invernos e partiram em uma jangada. Deixaram lenha seca e uma tábua: "Quem vier depois ainda acha fogo aqui."
- **O grupo é quem veio depois.** Ao gravar a própria promessa, a vila repete sem saber o gesto de quem quase foi esquecido.
- **A voz da abertura** é de alguém da família do fundador, gerações depois, lendo a Crônica para uma criança. É a cena final já aprovada.

O adversário é o esquecimento. Quem oferecia o papel dependia dele: ninguém voltava para contar.

## 3. O que se descobre, e quando

Cada descoberta nasce de um fato da partida, nunca de uma data. Nenhuma para o tempo: fica em um objeto clicável, em uma conversa junto do fogo e na Crônica.

| Fato | O que acontece | O que se entende |
| --- | --- | --- |
| Os náufragos chegam | Davi e Elisa trazem o mesmo papel, com data mais nova. Se forem recusados, ele fica na areia | Continuam mandando gente |
| O casco é desmontado, ou o primeiro inverno gasta a tinta | Aparece o nome *Regresso* | O barco já teve outro propósito |
| Passou a noite mais fria | Bento confessa que carregou os caixotes no porto, leves demais, e não contou a ninguém | A promessa era falsa, e um deles desconfiava |
| A vila já é assentamento | Alguém acha na mata a tábua antiga, seis nomes e lenha empilhada, antes de a vila gravar a própria promessa | Houve gente antes, e ela pensou em quem viria |
| Miguel chega de barco, se chegar | O nome do irmão que ele procura está na tábua | Os seis saíram vivos |
| Primeira viagem a outra ilha | Há sinais da jangada e de quem veio nela | O que aconteceu com os seis |

- Miguel e o irmão desaparecido já existem em `data/scenarios/first_landing.json`.
- Se Bento tiver morrido, um caixote vazio dentro do casco conta a parte dele. Nenhuma descoberta pode depender de uma única pessoa viva.
- O casco desmontado não apaga o nome: a tábua da proa fica guardada.

## 4. As duas escolhas

1. **O que contar às crianças.** Quando a primeira criança pergunta de onde a família veio, a vila conta a verdade ou uma versão mais bonita. A Crônica guarda a versão escolhida, e o herdeiro cresce acreditando nela. Se foi a bonita, ele pode descobrir a verdade sozinho.
2. **O nome do barco que parte.** No fim da primeira versão pública, uma família parte para avisar quem ainda vai assinar o papel. O jogador escolhe o que pintar na proa: *Regresso*, *Constância* ou um nome novo. O barco que parte não é o casco do naufrágio.

Nenhuma resposta é a certa. As duas mudam o que os descendentes dizem e o que a voz conta no fim.

## 5. Entregas

1. **A abertura,** em versão própria, depois da 0.38. Nos modos 2D e 3D. Feito na 0.39 (`OpeningStory.cs`, `Texts.Opening.cs`). Desde 2/1/2027 a partida nova abre com quatro quadros curtos (PR 267, escolha do Ronan) e vai direto para a praia, sem a cena do barco, e o texto completo fica na Crônica.
2. **As descobertas do primeiro ano:** o papel, o nome sob a tinta, a confissão de Bento e a tábua antiga. Entra no formato das partidas salvas; as antigas abrem sem descobertas inventadas. Feito na 0.40 (`Colony.Discoveries.cs`, `Texts.Discoveries.cs`; números em `survival.json`, seção `discoveries`). O irmão de Miguel entrou junto.
3. **As escolhas e o fim:** o que contar às crianças, feito na 0.49 (`Colony.Tale.cs`, `Texts.Heritage.cs`). O nome do barco e o fim esperam a primeira travessia, porque hoje nenhum barco da vila parte.
