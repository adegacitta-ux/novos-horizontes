# Pertences pessoais dos sobreviventes

Status: proposta de design para a abertura; não implementada.

## Problema

A chegada mostra pessoas desembarcando com barris e cestos de água/comida, mas não comunica que viajaram por dias e tinham roupas, bolsas, cordas, utensílios e objetos pessoais. A praia parece receber pessoas sem equipamento básico, enfraquecendo a credibilidade do naufrágio e a possibilidade de improvisação.

## Princípio

Cada sobrevivente deve chegar com roupa de viagem e algum recipiente ou volume pessoal plausível. A carga representa o que aquela pessoa conseguiu salvar do Constância. Parte pode estar molhada, danificada, perdida no mar ou presa no casco.

## Aparência de chegada

- Roupas de viagem gastas, adequadas ao clima e à condição social, sem uniformizar o grupo.
- Bolsas de ombro, sacolas de tecido, mochilas simples, trouxas amarradas e pequenos embrulhos; variar por pessoa.
- Corda enrolada, faca, cantil, agulha, pano, manta e utensílios aparecem como objetos carregados quando fizer sentido.
- Não colocar todos com mochilas grandes nem transformar cada item visual em recurso contabilizado.
- Ao chegar ao acampamento, os volumes são pousados/abertos e itens úteis passam ao estoque ou permanecem como pertences identificados.

## Pertences com identidade

- **Fundador:** pequena bolsa de viagem e um objeto útil de uso geral; o machado do cenário continua sendo equipamento do grupo.
- **Ana:** trouxa simples e algum pano/utensílio doméstico; sua história não deve ser reduzida a um item simbólico.
- **Bento:** manta ou cobertor gasto, coerente com sua preocupação com abrigo e frio.
- **Clara:** estojo pequeno de ferramentas ou peças recuperadas, não uma oficina completa.
- **Demais sobreviventes:** volumes variados, coerentes com ofícios e histórias já estabelecidas, sem inventar passado novo.

## Recursos e equilíbrio

- **Corda/fibra:** material de improvisação, amarração e construção leve, se e quando as receitas existirem.
- **Panos/roupas:** proteção e reparo; roupa vestida não conta automaticamente como estoque.
- **Manta/cobertor:** item de conforto/abrigo, sujeito a sistema de equipamento pessoal se implementado.
- **Ferramentas:** recuperar o que sobreviveu ao naufrágio; não conceder ferramenta completa a cada pessoa.
- **Pertences danificados:** podem exigir secagem/reparo, mas não devem criar microgerenciamento ou penalidade sem solução.

A quantidade inicial deve ajudar a primeira noite sem eliminar a necessidade de recolher materiais, desmontar o casco ou improvisar.

## Interação na abertura

1. No desembarque, mostrar volumes pessoais e roupas distintas.
2. Ao escolher o acampamento, cada pessoa leva o que conseguiu salvar.
3. Ao depositar os pertences, mostrar brevemente o que fica com a pessoa, o que vira material comum e o que está danificado.
4. O jogador descobre corda, pano ou ferramenta ao observar o grupo, não por uma lista longa de tutorial.
5. A Crônica registra perdas relevantes apenas quando forem fatos definidos pela simulação.

## Requisitos técnicos para uma entrega futura

- Definir modelo de pertences por pessoa ou por grupo, com persistência em save/snapshot.
- Separar equipamento vestido/na mão de recursos armazenados.
- Criar itens e receitas somente quando houver usos reais no gameplay.
- Implementar variações visuais 2D e 3D para bolsas, trouxas, roupas e objetos carregados.
- Garantir que cargas não desapareçam em troca de ordem, depósito, morte ou sucessão.
- Adicionar testes de distribuição inicial, depósito, persistência e equilíbrio da primeira noite.
- Fazer playtest para confirmar leitura visual e ausência de excesso de recursos.

## Fora do escopo

- Não adicionar inventário de sobrevivência com dezenas de itens.
- Não conceder corda, roupas e ferramentas em quantidades ilimitadas.
- Não alterar o cânone das histórias pessoais.
- Não afirmar que os objetos já existem no jogo: esta proposta descreve a direção necessária.
