#!/bin/sh
# Fast compile check for every Heroes assembly, without opening Unity, built the way their asmdefs see each other: Logic
# from source first (so a branch that changes the rules is checked against its own rules, not the last Unity build), VFX alone (no TMP, cannot see Presentation), then Presentation against it, then Heroes.Editor and the EditMode
# and PlayMode test assemblies against those two (with the editor DLLs, NUnit and the test runner, UNITY_EDITOR defined). Uses Unity's bundled Roslyn, the
# engine module DLLs and the package assemblies last built into Library/ScriptAssemblies. Prints "fxcheck OK" or errors.
# Unity batchmode stays the real check (shaders, asset refs); this catches most C# errors in seconds and several
# workers can run it at once (each run uses its own temp folder).
HERE=$(cd "$(dirname "$0")" && pwd -W 2>/dev/null || pwd); ROOT=$(cd "$HERE/../.." && pwd -W 2>/dev/null || pwd)
U="C:/Program Files/Unity/Hub/Editor/6000.3.6f1/Editor/Data"; OUT="$ROOT/_run/fxcheck/$$"; mkdir -p "$OUT"
SA="${HEROES_SA:-$ROOT/Library/ScriptAssemblies}"   # worktrees without a Library: HEROES_SA=<main repo>/Library/ScriptAssemblies
NUNIT=$(ls "$ROOT"/Library/PackageCache/com.unity.ext.nunit@*/net40/unity-custom/nunit.framework.dll 2>/dev/null | head -1)
[ -z "$NUNIT" ] && NUNIT=$(ls "$SA"/../PackageCache/com.unity.ext.nunit@*/net40/unity-custom/nunit.framework.dll 2>/dev/null | head -1)
build() { # name, source dir, extra package refs, extra dlls (space separated), editor (1 = editor DLLs and defines)
  RSP="$OUT/$1.rsp"
  {
    echo "-nologo -t:library -langversion:9 -nowarn:CS0649,CS0414,CS0169 -nostdlib"
    echo "-r:\"$U/NetStandard/ref/2.1.0/netstandard.dll\""
    for f in "$U"/Managed/UnityEngine/*.dll; do case "$(basename "$f")" in *Editor*) [ "$5" = 1 ] && echo "-r:\"$f\"";; *) echo "-r:\"$f\"";; esac; done
    if [ "$5" = 1 ]; then
      echo "-define:UNITY_EDITOR;UNITY_INCLUDE_TESTS"
      [ -n "$NUNIT" ] && echo "-r:\"$NUNIT\""
      echo "-r:\"$U/NetStandard/compat/2.1.0/shims/netfx/mscorlib.dll\""   # NUnit is built against mscorlib
    fi
    [ "$1" != Heroes.Logic ] && echo "-r:\"$OUT/Heroes.Logic.dll\""
    for n in UnityEngine.UI Unity.RenderPipelines.Universal.Runtime Unity.RenderPipelines.Core.Runtime $3; do
      [ -f "$SA/$n.dll" ] && echo "-r:\"$SA/$n.dll\""; done
    for d in $4; do echo "-r:\"$d\""; done
    echo "-out:\"$OUT/$1.dll\""
    find "$ROOT/Assets/Heroes/$2" -name '*.cs' | sed 's/.*/"&"/'
  } > "$RSP"
  dotnet "$U/DotNetSdkRoslyn/csc.dll" @"$RSP" > "$OUT/$1.log" 2>&1
  grep "error" "$OUT/$1.log" | head -40
}
E0=$(build Heroes.Logic Logic "" "")
[ -z "$E0" ] && E1=$(build Heroes.VFX VFX "" "")
[ -z "$E0" ] && E2=$(build Heroes.Presentation Presentation "Unity.TextMeshPro Unity.InputSystem Unity.Cinemachine" "$OUT/Heroes.VFX.dll")
OURS="$OUT/Heroes.VFX.dll $OUT/Heroes.Presentation.dll"
if [ -z "$E0$E1$E2" ]; then
  E3=$(build Heroes.Editor Editor "Unity.TextMeshPro Unity.InputSystem" "$OURS" 1)
  E4=$(build Heroes.Tests.EditMode Tests/EditMode "Unity.TextMeshPro UnityEngine.TestRunner UnityEditor.TestRunner" "$OURS $OUT/Heroes.Editor.dll" 1)
  E5=$(build Heroes.Tests.PlayMode Tests/PlayMode "Unity.TextMeshPro UnityEngine.TestRunner UnityEditor.TestRunner" "$OURS" 1)
  [ -z "$NUNIT" ] && E4="nunit.framework.dll not found under Library/PackageCache; set HEROES_SA to the main repo's ScriptAssemblies"
fi
rm -rf "$OUT"
if [ -n "$E0$E1$E2$E3$E4$E5" ]; then printf '%s\n%s\n%s\n%s\n%s\n%s\n' "$E0" "$E1" "$E2" "$E3" "$E4" "$E5" | grep . ; exit 1; else echo "fxcheck OK"; fi
