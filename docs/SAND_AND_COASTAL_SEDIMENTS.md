# Areia, sedimentos e usos humanos

## Objetivo
Representar a areia como parte do sistema costeiro vivo da ilha e, quando houver conhecimento e tecnologia compatíveis, como matéria-prima utilizável. A areia não é um depósito infinito nem um recurso que aparece por reposição arbitrária.

## Formação e transporte
A disponibilidade e a distribuição dos sedimentos resultam de processos coerentes com a geografia e a região biogeográfica definidas para a ilha:
- intemperismo e erosão de rochas;
- transporte por chuva, escoamento e cursos d'água;
- ação de ondas e correntes costeiras;
- transporte eólico, especialmente em praias e dunas;
- deposição em praias, enseadas, bancos e outras áreas costeiras.

A taxa e a direção desses processos dependem de condições locais. Não aplicar uma taxa universal nem assumir que toda praia recebe sedimento continuamente. Tempestades podem redistribuir ou remover sedimento; a recuperação pode ser lenta, parcial ou não ocorrer no horizonte observado.

## Modelo de simulação
Não simular grãos individuais. Representar unidades espaciais costeiras e estoques agregados de sedimento, com resolução compatível com a escala do mapa e o desempenho.
Cada unidade pode registrar, quando os dados existirem:
- quantidade/intervalo estimado de sedimento;
- granulometria ou classe de material, quando conhecida;
- entradas e saídas por transporte;
- cobertura e estabilidade de dunas;
- estado do habitat e restrições ecológicas;
- incerteza da estimativa.

Separar observações, estimativas e dados desconhecidos. A interface não deve exibir precisão falsa.

## Extração e sustentabilidade
A extração só é possível em locais acessíveis e geologicamente adequados, com método, ferramentas e conhecimento disponíveis. A quantidade retirada deve ser descontada do estoque local e registrada.
A extração pode alterar balanço sedimentar, erosão, dunas, habitats e proteção natural da costa. O impacto deve decorrer do contexto local; não aplicar penalidade idêntica a todo local. Áreas sensíveis podem ser inadequadas ou protegidas.
A deposição natural não deve compensar automaticamente a extração. Recuperação depende de fontes de sedimento, ondas, correntes, vento e condições costeiras reais.

## Usos e conhecimento
A areia não é um material uniforme. Usos dependem da composição, granulometria, limpeza, seleção e processamento:
- construção: agregado em misturas e camadas de assentamento quando houver ligante e técnica adequados; areia sozinha não equivale a argamassa ou concreto;
- drenagem e preparação de caminhos: apenas quando a granulometria, o solo e o projeto forem compatíveis;
- cerâmica: certas areias/minerais podem atuar como componentes ou temperos em formulações específicas; não presumir que qualquer areia de praia seja apropriada;
- vidro: requer fonte suficientemente rica em sílica e controle de impurezas, além de forno e temperaturas/tecnologia adequados. Não liberar vidro a partir de areia genérica sem beneficiamento e conhecimento.

A progressão é gradual: observação/coleta simples quando apropriado; conhecimento de materiais e seleção; técnicas e oficinas; processamento especializado e vidro em estágio tecnológico posterior. Não inventar receitas, propriedades ou tecnologias antes de validar materiais e processos.

## Integração ecológica e econômica
Conectar sedimentos a:
- geomorfologia e mudanças da costa;
- vegetação costeira e dunas;
- fauna que usa praias, dunas e margens;
- habitats aquáticos e dinâmica pesqueira;
- navegação e assoreamento, quando houver infraestrutura pertinente;
- construção, estoque, trabalho, transporte, comércio e regras de gestão.

Mudanças costeiras precisam de causa rastreável e efeitos proporcionais. Não criar um sistema de areia isolado: reutilizar recursos, tarefas, conhecimento, economia, ambiente, eventos, memória e salvamentos existentes.

## Escopo de implementação
A documentação define a direção, não afirma que o sistema já existe. A implementação deve ser faseada:
1. representar areia/sedimento e locais costeiros coerentes, sem extração industrial;
2. conectar transporte/deposição/erosão em escala agregada;
3. habilitar coleta/extração limitada e contabilizada, com impacto local;
4. liberar usos básicos apenas quando receitas, materiais e técnicas forem sustentados;
5. deixar beneficiamento, vidro, gestão costeira e cadeias avançadas para marcos tecnológicos posteriores.

## Validação
Testar conservação/contabilidade dos estoques, determinismo, save/load, limites de extração, mudanças costeiras com causas, ausência de reposição gratuita, e efeitos ecológicos apenas onde houver relação plausível. Medir desempenho com população e mapa crescentes.
