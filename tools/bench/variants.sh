#!/bin/sh
# Variantes para saber quanto uma correção resolve. Sem a variável de ambiente, o resultado é o do jogo.
# MEDIR_INDICE=1: acha cada laço por uma tabela, no lugar de percorrer a lista inteira. Mesmo resultado do jogo.
# MEDIR_HUMOR=10: cada pessoa recalcula o humor a cada 10 minutos, em vez de todos a cada minuto. Muda um pouco o resultado.
sed -E '
s/public Bond\? BondBetween\(Person one, Person other\) => (.*);/public Bond? BondBetween(Person one, Person other) => NovosHorizontes.Bench.Variant.UsesIndex ? (IndexOf(one.Id, other.Id) is >= 0 and var at ? _bonds[at] : null) : \1;/
s/var index = _bonds.FindIndex\(b => b.Has\(one.Id\) && b.Has\(other.Id\)\);/var index = NovosHorizontes.Bench.Variant.UsesIndex ? IndexOf(one.Id, other.Id) : _bonds.FindIndex(b => b.Has(one.Id) \&\& b.Has(other.Id));/
s/^( +)var target = Math.Clamp\(Rules.Mood.BaseStress/\1if ((Time.TotalMinutes + person.Id) % NovosHorizontes.Bench.Variant.MoodEvery != 0) { continue; }\n&/
s/var change = Rules.Mood.ChangePerMinute;/var change = Rules.Mood.ChangePerMinute * NovosHorizontes.Bench.Variant.MoodEvery;/
' "$1" | sed "1i #nullable enable" > "$2"
