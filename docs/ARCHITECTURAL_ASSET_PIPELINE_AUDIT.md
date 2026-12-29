# Auditoria do kit arquitetônico existente

**Base auditada:** `main` em `ea6104ea9526ad002e8ce877d2a30251bcbae885`  
**Data:** 2026-12-28  
**Natureza:** leitura estática do código e dos caminhos de assets. Nenhum gerador foi executado nesta auditoria.

Esta auditoria acompanha [Direção arquitetônica e kit modular](ARCHITECTURAL_DIRECTION_AND_MODULAR_KIT.md). Seu objetivo é impedir que a direção aprovada seja implementada como um segundo sistema paralelo ao pipeline de arte que o jogo já possui.

## 1. O que já existe

### Geração 2D

Arquivo: `tools/art/render_scenery.py`

- `cabin(index, stage, part)` produz cabanas de toras, com seis variações determinísticas e etapas de construção.
- `FORMS` define três formas de moradia: `simple`, `family` e `craft`.
- `ROOFS` define três coberturas: `thatch`, `board` e `shingle`.
- `dwelling(form, roof, parts)` separa paredes, telhado, remendo de reparo e acabamento pintável.
- `dwelling_works(form, stage, part)` desenha a construção por etapas e separa frente e fundo para a composição 2D.
- `SPRITES` registra as combinações e variantes renderizadas pelo pipeline.
- `GROWN` mantém a regra de escala comum entre moradias e outros objetos.

### Geração 3D

Arquivos: `tools/art3d/things.py`, `tools/art3d/kit.py` e `tools/art/render_scenery.py`.

- `tools/art3d/kit.py` fornece malhas, materiais por superfície, UVs, normais, cores por vértice e exportação GLB.
- `tools/art3d/things.py` reutiliza funções de `render_scenery.py` para gerar famílias de cabanas, casas e etapas de obra como GLB.
- As casas 3D são compostas em partes: paredes, acabamento, telhados por material, remendos e variantes de trabalho.
- O pipeline já possui um gerador de texturas próprio em `tools/art3d/textures.py`; ele sintetiza ruído, fibras, relevo e mapas normais, sem depender de imagens de terceiros.

### Texturas próprias

Arquivo: `tools/art3d/textures.py`.

- A geração é procedural, determinística por sementes e baseada em NumPy/Pillow.
- O gerador já grava mapas de cor e, quando solicitado, mapas normais.
- A textura `grain` é a base genérica de superfícies gastas.
- A arte 2D também cria materiais próprios no Blender por ruído, variação tonal e relevo em `tools/art/blender_kit.py`.

## 2. Matriz de cobertura

| Necessidade da direção | Cobertura encontrada | Situação |
| --- | --- | --- |
| Abrigo/cabana inicial | `tent_*`, `cabin_*` e etapas de obra | Existe |
| Casa simples | `dw_simple_*` | Existe |
| Casa de família com andar superior | `dw_family_*` | Existe |
| Moradia com espaço de ofício | `dw_craft_*` no modelo final; etapas de obra próprias ainda precisam ser conferidas no fluxo de uso | Parcial |
| Três materiais de telhado | palha, tábuas e telhas em `ROOFS` | Existe |
| Remendo visível após reparo | `dw_*_patch` | Existe |
| Acabamento com cor do morador | `dw_*_trim` | Existe |
| Construção em etapas | `cabin_work_*` e `dw_*_work_*` | Existe |
| Anexos e telheiros variados | algumas formas e detalhes já aparecem no modelo de ofício | Parcial |
| Variação por terreno e clima | há variantes sazonais e sementes fixas; não foi comprovado que a seleção arquitetônica considere exposição, orientação e recursos locais | Lacuna a investigar |
| História própria de cada casa | remendo e forma existem; ligação visual com fatos e moradores não foi comprovada nesta auditoria | Lacuna a investigar |
| Crescimento de edifícios de serviço | pipeline de armazém, oficina, mercado e criação possui variantes de trabalho; não equivale a um sistema geral de ampliação/mudança de uso | Fora da cobertura atual |

## 3. Diagnóstico

O projeto não precisa de um novo "construtor modular" genérico. Já há uma composição procedural com formas, materiais, partes, fases de obra, variações determinísticas e exportação para 2D/3D.

A lacuna mais importante não é quantidade de peças. É **coerência entre a variedade que o gerador consegue produzir e as condições reais que escolhem cada variante**. Uma casa diferente só tem significado quando sua forma decorre de terreno, família, ofício, técnica, materiais, clima ou história.

Também é necessário conferir se as combinações visuais são equivalentes nos dois modos. O fato de ambos usarem a mesma origem de desenho não prova, por si só, que renderização, recortes, colisões, sombras e orientação estejam corretos.

## 4. Próxima fatia de implementação recomendada

Antes de criar mais modelos, fazer uma prova controlada com uma família de casas já existente:

1. Escolher uma moradia simples e uma moradia de ofício já presentes.
2. Gerar e comparar a mesma variante em 2D e 3D, em estação seca e chuvosa.
3. Verificar porta, altura, telhado, beirais, interseções, oclusão e circulação de moradores.
4. Conferir se o remendo e o acabamento correspondem ao estado real da construção.
5. Só então corrigir divergências concretas e acrescentar uma única variação cuja causa de mundo esteja definida.

### O que não fazer agora

- Não adicionar dezenas de skins ou casas aleatórias.
- Não introduzir novo formato de dados ou campos de save.
- Não criar um sistema procedural concorrente.
- Não aumentar capacidade, conforto ou função apenas por aparência.
- Não transformar desgaste em ruína ou reforma automática sem simulação e aprovação.
- Não declarar o pipeline validado sem executar geração e inspeção visual dos artefatos.

## 5. Critérios de saída da auditoria

- [x] Localizar geradores 2D, 3D e de texturas.
- [x] Mapear famílias e etapas de construção já existentes.
- [x] Identificar o que é cobertura real e o que ainda é hipótese.
- [ ] Executar os geradores em ambiente com Blender, NumPy e Pillow compatíveis.
- [ ] Inspecionar renders equivalentes em 2D e 3D.
- [ ] Abrir a cena no Godot e verificar escala, colisão, circulação e sombras.
- [ ] Registrar divergências observadas antes de implementar correções.

## 6. Limites

Esta é uma auditoria estática, não uma validação visual nem um playtest. Não afirma que os modelos estejam corretos em runtime. A implementação deve partir de evidência visual e dos sistemas existentes, não de suposições sobre o que os nomes dos arquivos prometem.
