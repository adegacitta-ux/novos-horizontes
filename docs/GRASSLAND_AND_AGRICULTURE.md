# Capim, pasto e lavoura

Direção aprovada pelo Ronan em 2026-12-25. Hoje o capim é só o chão: some onde muita gente passa, formando trilha, e volta com o tempo. Os bichos criados comem do estoque. Desde a 0.44 há uma primeira lavoura (seção 8). Não há feno, pasto, pomar nem segunda cultura.

**Ideia central:** o capim faz parte da natureza da ilha e não é só o material que vira plantação. Colher, manejar ou converter um pedaço de terra muda bichos, solo, trabalho e a comida do futuro.

## 1. Três coisas diferentes
1. **Vegetação natural:** nasce sozinha e abriga e alimenta bichos.
2. **Pasto manejado:** usado de propósito pelos animais da criação, e ainda depende de o capim crescer.
3. **Lavoura:** terra preparada para uma cultura.

Uma ordem de construção não transforma capim em lavoura de uma vez.

## 2. Como a vegetação se comporta
- A conta é por área, com quantidade, altura e estado conforme a estação. Sem folha por folha.
- Cresce aos poucos, com água, luz, solo e temperatura. Corte, pisoteio e bichos demais a enfraquecem, e o solo pode endurecer.
- As espécies seguem a regra de realismo de `docs/ISLAND_ECOSYSTEM.md`, seção 10.

## 3. Usos
- **Feno:** cortar, secar e guardar para os animais.
- **Pasto:** os animais comem o que há; se comerem demais, ele demora a voltar.
- **Fibras e cobertura:** só de plantas com esse uso conhecido.
- **Composto:** restos viram adubo com tempo e trabalho, sem efeito mágico.

## 4. Da terra à colheita
Observar o lugar, escolher, limpar aproveitando o que sai, preparar o solo, conseguir sementes, plantar, cuidar, colher, guardar e separar sementes. O saber vem de quem já viveu isso, da experiência, do ensino e, mais tarde, do estudo. Os ofícios ligados à terra surgem como os outros, conforme `docs/ECONOMY.md`.

O jogador não sabe de saída se uma terra é boa. A informação melhora com a observação e pode continuar incerta.

## 5. Efeitos
Proporcionais e no lugar: menos cobertura pode trazer erosão; solo pisado absorve menos água; a lavoura tira abrigo de alguns bichos e atrai outros; esterco ajuda aos poucos. A comida guardada, o trabalho e o comércio mudam, e uma safra ruim faz falta. Nem toda conversão é ruim, e nem todo cultivo melhora o solo.

## 6. Etapas
1. Capim que cresce, seca e se recupera, com feno e pasto.
2. Pequenas lavouras: preparo, sementes, crescimento, colheita e estoque.
3. Rodízio, irrigação, solo em detalhe, melhoria de sementes, mercado e regras de uso da terra.

Começa no Marco 3, depois das etapas já em andamento na economia. Cada etapa é validada antes da seguinte.

## 7. Pronto quando
- A tela explica por que uma área cresce, enfraquece ou não serve.
- Colheita, seca, chuva forte, excesso de animais e abandono têm resultado testado.
- Partidas longas não dão comida sem fim nem tornam a caça e a pesca inúteis.
- Salvar, abrir, 2D e 3D mostram o mesmo estado.

## 8. A primeira lavoura (0.44)
Um canteiro de milho, de quatro quadrados, com uma colheita por ano. É a menor versão da seção 4. Desde a 0.48, depois da primeira colheita a vila pede mais canteiros conforme o número de pessoas (`Colony.Village.cs`).

| Estação | O que se faz | O que pode dar errado |
| --- | --- | --- |
| Primavera | Revirar a terra com enxada e semear | Semear tarde demais: a terra pronta volta ao mato, e o ano se perde |
| Verão | Regar em dia seco, com água do estoque; arrancar o mato em dia de chuva | Dia sem cuidado, chuva de dois dias seguidos, coelhos demais na ilha |
| Outono | Colher em cestos, até três pessoas | Estoque cheio: a colheita espera no pé |
| Inverno | A terra descansa | O que ficou de pé some em poucos dias |

- **Quando aparece:** depois de um inverno em que a comida do assentamento chegou a dar para quatro dias ou menos.
- **Vigor:** começa em 76 e muda a cada amanhecer, com a causa anotada no painel. Com vigor 100, rende 45 de comida.
- **Quem trabalha:** os moradores, conforme a linha Lavoura em Prioridades, ou o fundador, pelo painel.
- **Lagartas (0.51):** na vila grande, com três canteiros ou mais, uma praga pode começar em um deles enquanto o milho cresce, com mariposas em cima do milho. Catar todo dia a segura; largada, ela come a folha, tira vigor e passa para os canteiros a até três quadrados.
- **O que não entrou:** feno, pasto, pomar, segunda cultura, solo que cansa, conservação da comida e bichos que entram no canteiro. Os coelhos pesam pela quantidade na ilha, sem serem vistos comendo.
