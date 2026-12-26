#!/bin/sh
# Só entre "Time = Time.Next();" e o fim do Tick.
sed -E '/Time = Time.Next\(\);/,/^    }$/{
s/^( +)([A-Z][A-Za-z]+)\(\);$/\1NovosHorizontes.Bench.Clock.Run("\2", \2);/
s/^( +)([A-Z][A-Za-z]+)\(person\);$/\1NovosHorizontes.Bench.Clock.Run("\2", \2, person);/
}' "$1" | sed "1i #nullable enable" > "$2"
