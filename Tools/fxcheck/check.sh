#!/bin/sh
# Fast compile check for Heroes.VFX and Heroes.Presentation without opening Unity, built the way their asmdefs see each
# other: VFX alone (no TMP, cannot see Presentation), then Presentation against it. Uses Unity's bundled Roslyn, the
# engine module DLLs and the package assemblies last built into Library/ScriptAssemblies. Prints "fxcheck OK" or errors.
# Unity batchmode stays the real check (shaders, asset refs); this catches most C# errors in seconds and several
# workers can run it at once (each run uses its own temp folder).
HERE=$(cd "$(dirname "$0")" && pwd -W 2>/dev/null || pwd); ROOT=$(cd "$HERE/../.." && pwd -W 2>/dev/null || pwd)
U="C:/Program Files/Unity/Hub/Editor/6000.3.6f1/Editor/Data"; OUT="$ROOT/_run/fxcheck/$$"; mkdir -p "$OUT"
SA="${HEROES_SA:-$ROOT/Library/ScriptAssemblies}"   # worktrees without a Library: HEROES_SA=<main repo>/Library/ScriptAssemblies
build() { # name, source dir, extra package refs, extra dll
  RSP="$OUT/$1.rsp"
  {
    echo "-nologo -t:library -langversion:9 -nowarn:CS0649,CS0414,CS0169 -nostdlib"
    echo "-r:\"$U/NetStandard/ref/2.1.0/netstandard.dll\""
    for f in "$U"/Managed/UnityEngine/*.dll; do case "$(basename "$f")" in *Editor*) ;; *) echo "-r:\"$f\"";; esac; done
    for n in Heroes.Logic UnityEngine.UI Unity.RenderPipelines.Universal.Runtime Unity.RenderPipelines.Core.Runtime $3; do
      [ -f "$SA/$n.dll" ] && echo "-r:\"$SA/$n.dll\""; done
    [ -n "$4" ] && echo "-r:\"$4\""
    echo "-out:\"$OUT/$1.dll\""
    find "$ROOT/Assets/Heroes/$2" -name '*.cs' | sed 's/.*/"&"/'
  } > "$RSP"
  dotnet "$U/DotNetSdkRoslyn/csc.dll" @"$RSP" > "$OUT/$1.log" 2>&1
  grep "error" "$OUT/$1.log" | head -40
}
E1=$(build Heroes.VFX VFX "" "")
E2=$(build Heroes.Presentation Presentation "Unity.TextMeshPro Unity.InputSystem Unity.Cinemachine" "$OUT/Heroes.VFX.dll")
rm -rf "$OUT"
if [ -n "$E1$E2" ]; then printf '%s\n%s\n' "$E1" "$E2" | grep . ; exit 1; else echo "fxcheck OK"; fi
