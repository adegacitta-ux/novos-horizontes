# Novos Horizontes — Página-mãe do projeto

> Documento de continuidade: reúne as decisões de direção aprovadas até 30/12/2026 para que o trabalho possa continuar em outra conversa sem depender do histórico do chat.
>
> **Status:** referência de design aprovada; não representa implementação concluída.

## 1. Visão do projeto

**Novos Horizontes** é um jogo de sobrevivência e RPG que começa com um pequeno grupo de náufragos tentando entender o que aconteceu e sobreviver em uma ilha desconhecida. A experiência evolui gradualmente para a formação de uma comunidade e, mais adiante, para uma experiência de construção e gestão em escala maior, próxima de um city builder.

A progressão deve ser sentida na história e nas ações do jogador. O jogo não deve começar como um painel de administração, uma lista de tarefas ou um tutorial longo.

## 2. Direção visual aprovada

- **Formato:** 3D como identidade visual e de gameplay. O desenvolvimento 2D deixa de ser a direção principal, mas assets, código e branches existentes não devem ser apagados sem auditoria de dependências e decisão técnica explícita.
- **Estética:** 3D estilizado com cel shading cinematográfico.
- **Tom:** sério, vivido, humano e com senso de escala; referências de atmosfera em *O Senhor dos Anéis* e *Game of Thrones*.
- **Limites:** não buscar fotorealismo de GTA; evitar também expressividade cartunesca exagerada ou aparência de super-heróis.
- **Personagens:** proporções humanas estilizadas, expressões contidas, silhuetas reconhecíveis, roupas e materiais críveis, animações com peso e intenção.
- **Iluminação e materiais:** sombras gráficas, mas naturais; contornos seletivos; textura suficiente para dar materialidade sem imitar fotografia.
- **Cenários:** profundidade, escala, clima e composição cinematográfica.
- **Consistência:** a identidade visual permanece do naufrágio à civilização. Os atos podem mudar em escala, luz, composição, densidade e emoção, mas não ganham estilos incompatíveis.

## 3. Direção narrativa

A história começa com quatro sobreviventes — o protagonista, Ana, Bento e Clara — na praia após um naufrágio.

Eles não devem agir como amigos antigos nem como uma equipe que já sabe o que fazer. São pessoas que acabaram de passar por uma experiência traumática, estão cansadas, assustadas e não sabem quem mais sobreviveu.

O mistério sobre o naufrágio e o barco deve ser revelado gradualmente. A verdade dos acontecimentos precisa ser definida nos bastidores do roteiro para que as revelações futuras sejam coerentes, mesmo que o jogador ainda não saiba a resposta.

Os diálogos devem soar naturais e contidos. Evitar piadas constantes, discursos heroicos e explicações artificiais de tutorial.

## 4. Estrutura macro dos atos

Os atos são marcos narrativos e de gameplay, não períodos definidos por uma data fixa.

1. **Ato I — O Desconhecido:** naufrágio, choque, reencontro, reconhecimento da praia, busca por sobreviventes e primeiras necessidades.
2. **Ato II — As Consequências:** água, comida, abrigo, recursos e sobrevivência coletiva.
3. **Ato III — Novos Horizontes:** formação da comunidade, especialização, organização, exploração e progressão de RPG.
4. **Ato IV — Uma Nova Civilização:** expansão para uma experiência de construção e gestão em escala maior, mantendo a continuidade dos personagens, do mundo e das consequências anteriores.

A passagem de um ato para outro deve acontecer quando marcos de experiência e narrativa forem alcançados, não simplesmente porque um dia do calendário terminou.

## 5. Abertura aprovada como referência — Capítulo 1: A Chegada

**Ato I — O Desconhecido**

Objetivo emocional: fazer o jogador sentir que sobreviveu a algo grave, sem compreender ainda o que aconteceu. Primeiro apresentar o mundo e as pessoas; depois, gradualmente, ensinar o jogo.

### Cena 1 — O mar

- Tela escura; ondas, vento, madeira rangendo e respiração irregular.
- O protagonista aparece caído na areia molhada, tosse e tenta levantar, mas sente dor e falha.
- A câmera fica próxima e sem glamour. O ambiente sonoro conduz a cena.
- O protagonista percebe os destroços e pergunta: “Meu Deus... o que aconteceu?”

### Cena 2 — Os sobreviventes

- Ana está sentada perto das pedras, desorientada. Ela pergunta se o protagonista consegue ouvi-la e se viu mais alguém.
- Bento aparece cambaleando, sem respostas: “Eu procurei... não achei mais ninguém.”
- Clara examina objetos que chegaram à praia: “Tem coisas aqui... não sei se serve pra alguma coisa.”
- Os quatro não são apresentados como um grupo unido. O silêncio, o cansaço e a incerteza são parte da cena.

### Cena 3 — Controle do jogador

- A câmera passa para terceira pessoa, atrás do protagonista.
- O jogador pode olhar, caminhar e se aproximar das pessoas.
- Dicas são discretas e contextuais. Não despejar uma lista de teclas ou sistemas.
- Os sobreviventes reagem à aproximação; a ordem de conversa não precisa ser obrigatória.

### Cena 4 — O que restou

- A praia contém objetos como corda, tecido, madeira, bolsa e garrafa danificada.
- Objetos podem ser observados ou examinados quando fizer sentido.
- Não abrir o inventário completo como tutorial.
- A condição de um objeto importa: estar presente não significa estar limpo, intacto ou seguro para uso.

### Cena 5 — Primeira tensão

- O vento aumenta e o céu pesa. As pessoas estão cansadas; a água encontrada pode não ser segura.
- Ana pergunta quanto tempo ficaram na água. Bento diz que não podem ficar ali. Clara pergunta para onde ir.
- Não forçar imediatamente a construção de um acampamento.
- A sequência termina com a percepção da escala da praia e da ilha.

**Frase de encerramento proposta:**

> “Antes de construir uma nova vida, precisamos descobrir o que restou da antiga.”

A cena termina com o jogador curioso e inseguro, não com um painel de tarefas.

## 6. Regras de experiência e interface

- O mundo deve aparecer antes dos menus.
- Ensinar controles quando uma ação contextual dá motivo para aprendê-los.
- Não presumir que o jogador descobrirá sozinho teclas ou interações importantes: usar sinais visuais discretos e claros.
- Liberar sistemas gradualmente, conforme a necessidade da história.
- Não exibir no início painel de moradores, árvore de habilidades, catálogo de construção, indicadores de produção ou lista extensa de missões.
- Evitar transformar sobrevivência em checklist. Cada ação deve ter contexto, consequência e motivação compreensível.
- As necessidades humanas devem surgir como parte da experiência, sem virar imediatamente uma planilha de barras e números.

## 7. Próxima sequência narrativa

Após a abertura, desenvolver a primeira exploração da ilha. O jogador deve aprender deslocamento, observação, interação e coleta por meio de pequenas situações.

A primeira necessidade a ganhar importância é encontrar água segura e um lugar para passar a noite. A construção de abrigo só deve ser apresentada quando a situação tornar essa decisão natural.

## 8. Próxima etapa técnica — ainda não executada

Antes de migrar ou reescrever sistemas:

1. Auditar a arquitetura atual do projeto e identificar o que já é 3D, o que é 2D e quais sistemas são independentes da apresentação.
2. Mapear assets, cenas, dependências, branches e código que podem ser reaproveitados.
3. Não apagar nem abandonar definitivamente arquivos ou branches 2D antes dessa auditoria.
4. Definir um protótipo vertical pequeno: trecho da praia, protagonista 3D cel shading, câmera em terceira pessoa, animações básicas, mar, areia, destroços e uma interação contextual.
5. Avaliar se o protótipo transmite a direção visual e emocional aprovada antes de expandir a migração.

**Critérios para validar o protótipo:**
- A estética parece uma obra de animação 3D séria e cinematográfica, sem fotorealismo e sem caricatura exagerada.
- O protagonista tem presença e movimento com peso.
- A câmera permite sentir a escala do lugar sem perder a intimidade da cena.
- O jogador entende como começar a explorar sem receber um checklist.
- A identidade visual pode sustentar tanto a sobrevivência quanto a futura fase de construção da comunidade.

## 9. Estado das decisões

| Tema | Estado |
|---|---|
| Direção principal em 3D | Aprovada como direção |
| Cel shading cinematográfico sério | Aprovado como direção |
| Atmosfera de fantasia épica realista, sem fotorealismo | Aprovada como referência tonal |
| Ato I e abertura “A Chegada” | Roteiro-base aprovado para continuidade |
| Progressão gradual da interface e dos sistemas | Diretriz aprovada |
| Arquitetura 3D e migração técnica | Pendente de auditoria |
| Protótipo visual da praia | Pendente de validação |
| Roteiro detalhado dos minutos seguintes | Próxima etapa de design |


## 9.1 Identidade do protagonista — decisão aprovada em 30/12/2026

A criação inicial do personagem deve ser curta, para que o jogador entre rapidamente na experiência.

- O jogador escolhe apenas entre duas opções visuais do protagonista: **masculino** ou **feminino**.
- O jogador informa o **nome** que deseja usar.
- Não haverá, nesta etapa, editor detalhado de rosto, cabelo, corpo, roupas, personalidade ou atributos.
- O protagonista continua sendo o mesmo personagem narrativo nas duas opções; a escolha altera sua apresentação visual e as formas de tratamento e concordância nos diálogos quando necessário.
- Os outros três sobreviventes permanecem personagens fixos: **Ana, Bento e Clara**. Seus nomes, identidades, personalidades e papéis narrativos não são editáveis pelo jogador.
- A história principal permanece compartilhada entre as duas versões do protagonista. Não criar campanhas separadas por gênero ou nome.

### Diretriz técnica

A identidade escolhida deve ser armazenada como dados do jogador, separada da identidade narrativa do protagonista. Usar um identificador interno estável para o protagonista e armazenar, no mínimo, a opção visual/gênero e o nome informado. O nome exibido em diálogos deve ser inserido com segurança e os textos devem tratar adequadamente as variações gramaticais em português.

A implementação deve primeiro auditar a seleção atual de personagens e seus vínculos com cenas, diálogos, salvamento e modelos 3D. Não remover nem substituir o sistema existente antes de mapear essas dependências.

**Estado:** decisão de design aprovada; ainda não implementada nem testada.

## 10. Como retomar em uma nova conversa

Use este texto como contexto e diga:

> “Vamos continuar o Novos Horizontes. Leia a página-mãe do GDD no GitHub e siga as decisões aprovadas. Não reabra decisões já travadas sem apresentar um motivo concreto. Diferencie claramente proposta, documentação, implementação e teste. A próxima etapa é [descrever a tarefa].”

---

**Regra de manutenção deste documento:** atualizar esta página quando uma decisão de direção for aprovada ou alterada. Registrar propostas como propostas, e nunca marcar como implementado algo que ainda está apenas documentado.
