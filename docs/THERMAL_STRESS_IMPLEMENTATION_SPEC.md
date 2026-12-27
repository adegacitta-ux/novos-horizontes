# Calor e frio — especificação técnica da primeira implementação

**Estado:** proposta técnica para revisão; não altera a simulação nesta entrega.
**Base examinada:** `main` em `c4f648a39b89ae816f3a53d56ad6d80c716e4f19`.
**Escopo:** integrar temperatura ambiente já calculada às condições individuais, sem criar um segundo modelo climático.

## 1. Base existente confirmada

- `Colony.Temperature` expõe a temperatura do ar em décimos de °C.
- `Colony.Climate.cs` calcula temperatura de forma determinística a partir da semente, estação, hora, variação diária, chuva e noite fria.
- `Colony.Simulation.cs` avança a partida minuto a minuto; `UpdateNeeds` e `UpdateHealth` já centralizam necessidades e saúde.
- A necessidade `Shelter` já representa frio e usa `WarmthChange`; roupa, abrigo, fogueira e casas já interferem nessa proteção.
- O calor ainda não causa efeitos. A sede é uma necessidade separada e não deve ser penalizada duas vezes.
- As regras de balanceamento ficam em `data/rules/survival.json`; a semente e o passo fixo preservam determinismo.
- A regra atual de saúde só reduz saúde quando uma necessidade chega a zero. A primeira entrega não deve introduzir dano de saúde por calor.

## 2. Decisão de arquitetura

Reutilizar a temperatura já calculada. Não adicionar outro relógio, sorteio, estado climático paralelo ou temperatura persistida no save.

A exposição térmica deve ser derivada do estado atual da pessoa e do ambiente. Qualquer acumulador individual novo precisa ser serializado e ter migração/valor padrão explícito; a preferência desta primeira entrega é evitar novo estado persistente e usar condições derivadas por minuto, com suavização/limiares configuráveis apenas se os testes demonstrarem necessidade.

A implementação permanece no domínio C# puro. A apresentação apenas comunica estados e causas.

## 3. Frio

Manter `NeedKind.Shelter` como medida de proteção térmica, mas ligar sua variação à temperatura ambiente em vez de depender exclusivamente do percentual fixo da estação.

A contribuição térmica deve considerar:
- temperatura atual e período do dia;
- pessoa dentro ou fora do abrigo;
- tipo/estágio da moradia e fogo disponível;
- roupa de pele em uso;
- chuva e exposição, aproveitando as condições já existentes.

Não duplicar o efeito atual da chuva nem aplicar simultaneamente a penalidade antiga e a nova. O cálculo deve produzir uma única variação final de `Shelter`.

**Compatibilidade:** preservar o significado e a faixa de `Need.Shelter`, snapshots e saves antigos. Se a nova regra exigir qualquer campo persistente, isso deverá ser tratado em migração separada e explicitamente testada.

## 4. Calor — primeira versão limitada

Adicionar dois estados derivados, sem dano direto à saúde:
1. **Desconforto:** temperatura e exposição elevadas aumentam a necessidade de hidratação ou reduzem o intervalo confortável entre pausas, mas não devem retirar água automaticamente do estoque.
2. **Estresse pelo calor:** exposição prolongada e esforço podem reduzir rendimento/energia ou induzir pausa de recuperação. A ação de recuperação precisa ser observável e não deve bloquear o jogador sem explicação.

A intensidade deve considerar:
- temperatura ambiente;
- esforço real da atividade, não apenas uma ordem atribuída;
- exposição ao sol ou proteção por sombra/abrigo, caso o domínio já consiga determinar isso com dados confiáveis;
- descanso e acesso efetivo à água.

Não presumir que toda pessoa está ao sol. Se a simulação ainda não representa sombra/exposição de forma confiável, a primeira implementação deve limitar o efeito ao esforço e à temperatura, deixando sombra como extensão posterior.

Não implementar exaustão grave, golpe de calor, diagnóstico, doença, ferimentos ou tratamento nesta entrega.

## 5. Duplicidade de sede e saúde

- A necessidade de água continua sendo a única conta de hidratação.
- O calor não deve reduzir água diretamente nem adicionar uma segunda perda de saúde.
- Se o calor acelerar a sede, isso deve ocorrer por uma única contribuição claramente identificada à taxa de perda de Water, com testes que provem que o consumo do estoque não é duplicado.
- Na primeira entrega, preferir não alterar a taxa de sede até que o impacto seja medido em simulação; o primeiro efeito pode ser apenas esforço/recuperação.
- Saúde continua seguindo a regra existente de necessidades vazias. Não introduzir dano térmico direto.

## 6. Dados e balanceamento

Adicionar parâmetros nomeados em `survival.json` somente depois de estabelecer as unidades e pontos de aplicação no código. Temperaturas usam décimos de °C. Não fixar limiares de perigo por intuição.

Os valores iniciais devem ser calibrados com simulações determinísticas de dias quentes, noites frias, chuva e diferentes níveis de abrigo. Registrar no PR:
- valores testados;
- sementes e cenários usados;
- duração das simulações;
- extremos observados;
- comparação com a versão anterior.

A dificuldade Tranquilo/Equilibrado/Difícil permanece fora deste primeiro PR se ainda não houver infraestrutura de configuração já integrada a essas regras.

## 7. Testes obrigatórios

### Frio
- temperatura amena não deve causar perda térmica indevida;
- em condições equivalentes, temperatura menor piora a proteção;
- roupa, abrigo e fogo reduzem o efeito;
- chuva não é contabilizada duas vezes;
- a mesma semente e os mesmos comandos geram o mesmo resultado;
- a noite fria existente continua coerente.

### Calor
- temperaturas amenas não geram estresse;
- sob calor equivalente, maior esforço causa maior pressão que repouso;
- descanso reduz/encerra o estado de estresse;
- o efeito não drena estoque de água por um caminho paralelo;
- o efeito não causa dano direto de saúde;
- nenhuma pessoa recebe exposição solar presumida se o domínio não comprovar essa condição.

### Integração
- testes de necessidades, saúde, clima, inverno, saves/snapshots e sobrevivência longa;
- abrir e continuar snapshot antigo;
- verificar que 2D e 3D leem o mesmo estado de domínio;
- build e testes completos no SHA final.

## 8. Fora do escopo

- golpe de calor, exaustão grave e risco de morte;
- água contaminada, infecções, doenças e tratamentos;
- vento, roupa molhada como novo sistema e umidade corporal persistente;
- sombra geográfica, se ainda não houver dado de domínio confiável;
- mudanças na dificuldade global;
- novas telas ou painel térmico dedicado.

## 9. Critério para avançar

A implementação só deve ser considerada pronta quando os testes comprovarem causalidade, ausência de dupla cobrança, determinismo e compatibilidade com saves. O PR de código deve identificar os arquivos tocados, os testes executados no SHA exato e os pontos que permanecerem fora do escopo. Não fazer merge sem autorização humana explícita.
