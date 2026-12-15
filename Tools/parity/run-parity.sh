#!/bin/sh
# Parity check: the C# rules and bot against heroes.html + heroes-bot.cjs. Usage: Tools/parity/run-parity.sh [js dir]
# For each config it compares the fp output and a full per-event trace; prints OK or the first differing trace line.
# RETIRED on 15 Dec: Unity leads the rules now and has changed them on purpose, so the C# no longer plays like the JS
# and these nine configs cannot pass. They compare against the live JS bot and keep no recording of their own, so they
# cannot be re-recorded from Unity either. The Unity regression net is ParityTests.cs (five fingerprint hashes recorded
# from Unity's bot). FORCE=1 still runs the comparison, for an old commit that predates the change.
if [ "$FORCE" != 1 ]; then echo "run-parity.sh is retired: Unity leads the rules (see Tools/parity/README.md). FORCE=1 runs it anyway."; exit 0; fi
set -e
HERE=$(cd "$(dirname "$0")" && pwd); ROOT=$(cd "$HERE/../.." && pwd); JS=${1:-C:/Users/pvpro/Documents/lane-game-vfx}
U="C:/Program Files/Unity/Hub/Editor/6000.3.6f1/Editor/Data"; OUT="$ROOT/_run/parity"; mkdir -p "$OUT"
SRC=$(find "$ROOT/Assets/Heroes/Logic" -name '*.cs' 2>/dev/null; true)
[ -z "$SRC" ] && SRC=$(find "$ROOT/Logic.wip" -name '*.cs')
dotnet "$U/DotNetSdkRoslyn/csc.dll" -nologo -langversion:9 -nostdlib -r:"$U/NetStandard/ref/2.1.0/netstandard.dll" -out:"$OUT/parity.exe" "$HERE/ParityMain.cs" $SRC
printf '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}' > "$OUT/parity.runtimeconfig.json"
fail=0
run() { name=$1; shift
  env "$@" node "$HERE/trace.cjs" "$JS" "$OUT/$name.js.trace" > "$OUT/$name.js.fp"
  env "$@" dotnet "$OUT/parity.exe" "$OUT/$name.cs.trace" | tr -d '\r' > "$OUT/$name.cs.fp"
  a=$(md5sum < "$OUT/$name.js.fp" | cut -c1-32); b=$(md5sum < "$OUT/$name.cs.fp" | cut -c1-32)
  if cmp -s "$OUT/$name.js.fp" "$OUT/$name.cs.fp" && cmp -s "$OUT/$name.js.trace" "$OUT/$name.cs.trace"; then
    echo "OK   $name fp $b trace $(wc -l < "$OUT/$name.cs.trace") lines"
  else fail=1; echo "DIFF $name fp js $a cs $b"; cmp "$OUT/$name.js.trace" "$OUT/$name.cs.trace" | head -1
    diff "$OUT/$name.js.trace" "$OUT/$name.cs.trace" | head -6; fi; }
run default X=1
for b in 0 1 2 3; do run boss$b BOSS=$b; done
run labA LAB=shapes,boosts,revive,wants,teamup,break,elements
run labB LAB=pieces,fusion,preview,swapplaces,bonds
run labC LAB=tapfire,teamup,swapcredit,freepick CON=sooner,bosshp LEVEL=10 RANK=2
run labD BOSS=1 LAB=pieces,tapfire,shapes,boosts CON=halfheal,bench
exit $fail
