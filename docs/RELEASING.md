# Publicação de versões para Windows

As versões oficiais distribuídas ao público devem ser publicadas em **GitHub Releases**, não apenas como artefatos temporários do GitHub Actions.

## Como publicar

1. Integrar a versão à `main` após os critérios de revisão, CI e validação definidos pelo estúdio.
2. Criar uma tag anotada no commit integrado, no formato `vMAJOR.MINOR.PATCH` (por exemplo, `v0.59.0`).
3. Enviar a tag ao GitHub. O workflow `.github/workflows/release-windows.yml` exporta o jogo no Windows, executa o teste de inicialização, empacota a pasta exportada e publica o ZIP como ativo da Release.
4. Se a tag contiver hífen (por exemplo, `v0.60.0-rc.1`), a Release será marcada como pré-lançamento.

## Download permanente

Depois da publicação, a página estável de versões é:

`https://github.com/adegacitta-ux/novos-horizontes/releases`

O link direto de cada ZIP segue o padrão:

`https://github.com/adegacitta-ux/novos-horizontes/releases/download/TAG/NOME-DO-ZIP`

Os artefatos de Actions continuam sendo usados para CI e testes internos; eles expiram conforme a retenção configurada. Os ativos de uma GitHub Release permanecem disponíveis até que a Release ou o ativo seja removido.

## Regras de segurança da publicação

- Nunca criar uma tag de versão oficial em um commit que ainda não esteja integrado à `main`.
- Nunca publicar como estável uma versão que ainda esteja em revisão ou sem CI aprovada.
- O teste automatizado de inicialização não substitui o teste em Windows físico nem o playtest humano exigido pelo marco.
- Registrar na Release a versão, o commit de origem, as limitações conhecidas e os testes realmente executados.
