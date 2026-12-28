# Direção visual dos personagens — cel shading cinematográfico

**Estado:** direção aprovada por Ronan em 28 dez 2026; implementação visual ainda pendente.
**Escopo:** personagens humanos em 3D.
**Fora do escopo:** terreno, vegetação, água, construções, animais, interface e iluminação global.

## Objetivo

Dar aos moradores uma leitura visual mais forte e expressiva, com linguagem de animação cinematográfica em cel shading, sem perder a identidade histórica, humana e natural de Novos Horizontes.

A referência aprovada é a arte conceitual de Ana, Bento e Clara gerada em 28 dez 2026. Ela orienta o tratamento, não substitui os modelos 3D do jogo nem define uma cópia de personagens, figurinos ou franquias existentes.

## Princípios visuais aprovados

1. **Luz em faixas:** transição de luz e sombra mais gráfica, com poucas faixas tonais legíveis; evitar aparência plástica ou excesso de contraste.
2. **Contorno controlado:** contornos escuros discretos para separar a silhueta e detalhes importantes. Não engrossar todas as arestas nem criar halo em torno de cada peça.
3. **Rosto expressivo:** preservar as texturas faciais e a identidade de cada morador; olhos, sobrancelhas, cabelo e barba devem continuar legíveis em câmera de jogo.
4. **Materiais naturais:** tecido gasto, couro, pele, cabelo e acessórios mantêm suas cores e texturas. O cel shading modifica a resposta à luz, não transforma tudo em cor chapada.
5. **Pessoas, não super-heróis:** anatomia humana plausível, roupas históricas funcionais, poses naturais e expressões próprias. Sem armaduras, capas, emblemas ou poses heroicas genéricas.
6. **Coerência com o mundo:** a ilha mantém o tratamento natural e a atmosfera equilibrada já aprovados. O contraste entre personagens mais gráficos e cenário natural deve ser sutil e harmonioso.

## Arquitetura existente que deve ser preservada

- `Figure3D` instancia `person_{look}`, mantém o `Skeleton3D`, aplica materiais por superfície e controla postura, idade, gravidez, casacos, ferramentas e cargas.
- `Models3D.OfBody` centraliza os materiais de pele, cabelo e roupa por aparência e fase da vida.
- `skin.gdshader` usa a textura facial individual e diferencia criança/adulto/idoso.
- `hair.gdshader` trata cabelo e barba, inclusive mudanças de idade.
- `worn.gdshader` é compartilhado com superfícies do mundo; não deve receber um efeito global que altere casas, objetos ou cenário.
- Os modelos são gerados por `tools/art3d/people.py` e `tools/art3d/human_base.py`; não substituir os GLBs por retratos ou sprites.

## Plano de implementação

### Etapa 1 — materiais exclusivos de personagens

- Introduzir parâmetros de cel shading nos materiais usados exclusivamente pelos moradores.
- Separar a configuração de materiais dos personagens da configuração compartilhada de cenário, sem duplicar desnecessariamente texturas ou shaders.
- Preservar mapas de textura, cores por vértice, normais, rugosidade, transparência do cabelo e sombras recebidas.
- Usar poucas bandas de iluminação com transições controladas; manter uma opção de intensidade baixa para evitar contraste excessivo.
- Não modificar os materiais compartilhados do mundo para obter o efeito.

### Etapa 2 — contorno e silhueta

- Prototipar contorno por expansão de malha ou técnica equivalente compatível com malhas esqueléticas.
- Verificar junções de cabelo, barba, roupa, mãos e acessórios; evitar linhas duplicadas, vazamentos e contorno interno excessivo.
- Se a técnica de contorno causar artefatos em malhas animadas, priorizar silhueta e sombreamento em vez de forçar um efeito defeituoso.

### Etapa 3 — validação visual

Verificar no jogo, em 2D e 3D quando aplicável, e em diferentes distâncias de câmera:

- adulto, criança e idoso;
- diferentes tons de pele, cabelos e barbas;
- casaco vestido e retirado;
- pessoas sentadas, andando, trabalhando e carregando objetos;
- luz do dia, entardecer e noite;
- leitura em grupo, sem confundir moradores com o cenário;
- ausência de alteração visual em terreno, árvores, casas, animais e interface.

Medir o custo de renderização com população crescente. Não aceitar regressão perceptível sem medição e justificativa.

## Critérios de aceite

- O tratamento gráfico aparece nos moradores em 3D, não no mundo inteiro.
- Rostos e identidades individuais continuam reconhecíveis.
- Crianças, adultos e idosos mantêm suas diferenças.
- Animações, esqueleto, roupas, ferramentas e cargas continuam funcionando.
- A silhueta fica mais clara sem contorno grosso ou artefatos.
- A ilha continua natural e com atmosfera equilibrada.
- Build e testes direcionados passam no SHA avaliado.
- Playtest visual humano é registrado separadamente; CI não substitui avaliação em jogo.

## Limites desta entrega documental

Este documento registra a direção e o contrato técnico aprovados. Ele **não aplica ainda o shader aos modelos** e não declara que o efeito esteja ativo no jogo. A implementação visual exige protótipo nos materiais dos personagens, inspeção de cenas reais e validação de desempenho antes de ser considerada concluída.
