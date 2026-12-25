# População de javalis e decisão de caça

## Objetivo

Definir como o jogo deve representar uma população selvagem de javalis e comunicar decisões de caça quando restarem poucos indivíduos. A tela de decisão deve refletir dados ecológicos reais do estado simulado, não simplificações narrativas apresentadas como fatos.

## 1. Indivíduos e população

Quando o nível de simulação permitir, registrar para cada javali:
- identidade individual;
- sexo;
- idade ou estágio de vida;
- condição corporal/saúde, se modeladas;
- estado reprodutivo, quando pertinente;
- localização e grupo social.

Se a escala exigir agregação, manter ao menos contagens por sexo e estágio de vida, com transições consistentes. Não inferir a composição de uma população apenas a partir do total.

## 2. Reprodução

Javalis não formam obrigatoriamente casais monogâmicos. A espécie apresenta sistema de acasalamento poligínico: um macho pode acasalar com mais de uma fêmea. Portanto, a mensagem “sem um casal não nascem filhotes” é biologicamente imprecisa.

A possibilidade de reprodução deve depender de indivíduos de sexos compatíveis e aptos, idade/maturidade, condição e contexto ecológico. A presença de um macho e uma fêmea não garante nascimento. Época reprodutiva, gestação, sobrevivência dos filhotes, alimento, habitat e mortalidade afetam o resultado.

Não definir idades, taxas, ninhadas ou calendários específicos sem validar a referência biogeográfica escolhida para a ilha e documentar as fontes.

## 3. Caça e consequências

- A captura remove um indivíduo real da população, com sexo e estágio registrados.
- A consequência ecológica depende de qual indivíduo foi removido e da estrutura populacional restante.
- A caça excessiva pode reduzir a capacidade de reposição e levar à extinção local.
- Se a população desaparecer, não reaparece automaticamente. Recolonização só pode ocorrer se houver conectividade e origem plausível na geografia da ilha.
- A recuperação depende de sobreviventes aptos, reprodução, sobrevivência dos jovens, alimento, habitat e pressão de caça.
- A caça também deve considerar o papel ecológico dos javalis e seus impactos sobre o ambiente, sem assumir que todo efeito é positivo ou negativo.

## 4. Informação apresentada ao jogador

Quando a simulação conhecer os dados, a decisão deve informar:
- número de indivíduos restantes;
- composição por sexo, se conhecida;
- estágio/condição reprodutiva, se conhecido;
- incerteza da observação;
- consequência provável de remover o indivíduo selecionado;
- possibilidade de recuperação, sem garantir reprodução futura.

Distinguir observação direta, estimativa e hipótese. Não afirmar que “os dois voltarão a se multiplicar” apenas porque restam dois animais. Se sexo, maturidade ou condição forem desconhecidos, comunicar essa incerteza.

## 5. Critérios de aceite

- A população não é representada por um total isolado quando a reprodução depende de composição individual.
- A mensagem sobre reprodução corresponde à biologia da espécie.
- Caçar um indivíduo altera a população de forma persistente e determinística.
- Não há reposição automática de animais.
- A recuperação não é garantida e depende de condições simuladas.
- Estado populacional e histórico de caça sobrevivem a save/load.
- A interface não apresenta certeza maior do que os dados disponíveis.

## 6. Implementação

Antes de implementar, auditar o sistema atual de javalis, captura e reprodução. Confirmar se indivíduos possuem sexo, idade e identidade persistente. Implementar em incrementos pequenos, com testes determinísticos. Não criar reprodução detalhada, criação doméstica ou regulamentação avançada como parte desta correção inicial.
