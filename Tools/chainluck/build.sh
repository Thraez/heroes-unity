# Chain luck meter (18 Dec). Builds a console copy of the rules with a tag on every refilled gem, outside Unity.
# Usage from the repo root: sh Tools/chainluck/build.sh OUTDIR, then: dotnet OUTDIR/cl.dll FIGHTS_PER_BOSS random,greedy,smart
# STRICT=1: a link is luck only if no matched group still holds a line of 3 old gems. NOLUCK=1: trial, cascade refills
# avoid finishing a line (measuring only, not a game rule).
set -e; O="$1"; R="$(pwd -W)"; H="$(dirname "$0")"; mkdir -p "$O"
U="C:/Program Files/Unity/Hub/Editor/6000.3.6f1/Editor/Data"; N="C:/Program Files/dotnet/shared/Microsoft.NETCore.App/8.0.34"
python "$H/patch.py" "$R/Assets/Heroes/Logic/Rules.cs" "$O/Rules.cs"
{ echo "-nologo -optimize+ -t:exe -langversion:9 -nowarn:CS0649,CS0414,CS0169 -nostdlib -out:$O/cl.dll"
  for f in "$N"/System*.dll "$N/netstandard.dll"; do case "$f" in *Native*) ;; *) echo "-r:\"$f\"";; esac; done
  echo "\"$H/Main.cs\""; echo "\"$H/ChainLuck.cs\""; echo "\"$O/Rules.cs\""; find "$R/Assets/Heroes/Logic" -name "*.cs" ! -name Rules.cs | sed 's/.*/"&"/'; } > "$O/b.rsp"
dotnet "$U/DotNetSdkRoslyn/csc.dll" @"$O/b.rsp" | grep -v warning || true
echo '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"},"configProperties":{"System.GC.Server":true}}}' > "$O/cl.runtimeconfig.json"
