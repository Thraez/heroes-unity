# Fusion worth (22 Dec): builds the measuring tool against the rules of any commit, outside Unity, so an old play log
# replays with the rules it was played on. The commit of a log is in its first line.
# Usage from the repo root: sh Tools/fusionworth/build.sh OUTDIR [COMMIT] [fuseleft], then: dotnet OUTDIR/fw.dll SEEDS AHEAD out.jsonl logs...
# "fuseleft" adds that switch to the copy; SWITCH=fuseleft in front of dotnet then turns it on for the swaps measured, never for the replay.
# and: python Tools/fusionworth/summary.py out.jsonl
set -e; O="$1"; C="${2:-HEAD}"; H="$(cd "$(dirname "$0")" && pwd -W)"; mkdir -p "$O"; O="$(cd "$O" && pwd -W)"
U="C:/Program Files/Unity/Hub/Editor/6000.3.6f1/Editor/Data"; N="$(ls -d "C:/Program Files/dotnet/shared/Microsoft.NETCore.App/8."* | tail -1)"
rm -rf "${O:?}/src"; mkdir -p "$O/src"; git archive "$C" Assets/Heroes/Logic | tar -x -C "$O/src"
if [ "$3" = fuseleft ]; then python "$H/fuseleft.py" "$O/src/Assets/Heroes/Logic"; fi
{ echo "-nologo -optimize+ -t:exe -langversion:9 -nowarn:CS0649,CS0414,CS0169 -nostdlib -out:\"$O/fw.dll\""
  for f in "$N"/System*.dll "$N/netstandard.dll"; do case "$f" in *Native*) ;; *) echo "-r:\"$f\"";; esac; done
  echo "\"$H/Main.cs\""; (cd "$O/src" && find . -name "*.cs") | sed "s|^\./\(.*\)|\"$O/src/\1\"|"; } > "$O/b.rsp"
dotnet "$U/DotNetSdkRoslyn/csc.dll" @"$O/b.rsp" | grep -v warning || true
echo '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"},"configProperties":{"System.GC.Server":true}}}' > "$O/fw.runtimeconfig.json"
