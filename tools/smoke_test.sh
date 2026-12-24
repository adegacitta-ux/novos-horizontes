#!/usr/bin/env bash
# Abre o jogo sem janela por alguns quadros e falha se o mapa não carregar ou houver erro no log.
# Uso: tools/smoke_test.sh <executável> [argumentos...]
set -euo pipefail

log="$(mktemp -d)/smoke.log"
status=0
"$@" --headless --log-file "$log" --quit-after 60 || status=$?
cat "$log"

if [[ $status -ne 0 ]]; then
  echo "Falha: o jogo terminou com código $status." >&2
  exit 1
fi
if grep -qE 'ERROR|Exception' "$log"; then
  echo "Falha: há erros no log." >&2
  exit 1
fi
if ! grep -q 'Mapa carregado' "$log"; then
  echo "Falha: o mapa não foi carregado." >&2
  exit 1
fi
echo "O jogo abriu e carregou o mapa."
