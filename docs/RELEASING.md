# Publicação de versões para Windows

As versões oficiais são distribuídas por **GitHub Releases**, com o ZIP associado a uma tag e a um commit.

## Processo
1. Integrar a versão na `main` após revisão e validação.
2. Criar uma tag anotada `vMAJOR.MINOR.PATCH` no commit integrado.
3. Enviar a tag. O workflow `.github/workflows/release-windows.yml` chama a CI reutilizável completa (domínio, abertura do jogo e cenas 2D/3D), e só então exporta, testa e publica o ZIP Windows.
4. Tags com hífen, como `v0.60.0-rc.1`, geram pré-lançamento.

Downloads: https://github.com/adegacitta-ux/novos-horizontes/releases

## Critérios
- A CI é reutilizada em vez de duplicada: mudanças nela também afetam a porta de publicação.
- A exportação Windows e o smoke test precisam passar no mesmo SHA da tag.
- O smoke test automatizado não substitui teste em computador Windows físico nem playtest humano.
- Não criar tag de versão oficial para PR não integrado ou sem critérios de validação atendidos.
- A Release deve registrar commit, testes e limitações conhecidas.
