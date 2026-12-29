# The hero ladder as a console program (Main.cs says how to call it). From the repo root: sh Tools/heroladder/build.sh OUTDIR
# then: dotnet OUTDIR/hl.dll OUTDIR/all.csv 1500 n0,n1,n2,n3,j10,j17,j18,j20 commons,random all; python Tools/heroladder/ladder.py OUTDIR/all.csv
set -e; O="$1"; R="$(pwd -W)"; mkdir -p "$O"
U="C:/Program Files/Unity/Hub/Editor/6000.3.6f1/Editor/Data"; N="$(ls -d "C:/Program Files/dotnet/shared/Microsoft.NETCore.App/8."* | tail -1)"; S="$R/Assets/Heroes/Presentation"; L="${LOGIC:-$R/Assets/Heroes/Logic}"   # LOGIC: another folder with the rules, to try one without touching the game
{ echo "-nologo -optimize+ -t:exe -langversion:9 -nowarn:CS0649,CS0414,CS0169 -nostdlib -out:$O/hl.dll"
  for f in "$N"/System*.dll "$N/netstandard.dll"; do case "$f" in *Native*) ;; *) echo "-r:\"$f\"";; esac; done
  for f in "$R/Tools/heroladder/Main.cs" "$R/Tools/journeybots/Shim.cs" "$S/Data/ChapterData.cs" "$S/Data/JourneyData.cs" "$S/Settings/Ownership.cs"; do echo "\"$f\""; done
  find "$L" -name "*.cs" | sed 's/.*/"&"/'; } > "$O/b.rsp"
dotnet "$U/DotNetSdkRoslyn/csc.dll" @"$O/b.rsp" | grep -v warning || true
echo '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"},"configProperties":{"System.GC.Server":true}}}' > "$O/hl.runtimeconfig.json"
