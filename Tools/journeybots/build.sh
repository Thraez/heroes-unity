# The journey's bot runner as a console program (Main.cs says how to call it). From the repo root: sh Tools/journeybots/build.sh OUTDIR
# then: dotnet OUTDIR/jb.dll 200 all commons,best
set -e; O="$1"; R="$(pwd -W)"; mkdir -p "$O"
U="C:/Program Files/Unity/Hub/Editor/6000.3.6f1/Editor/Data"; N="$(ls -d "C:/Program Files/dotnet/shared/Microsoft.NETCore.App/8."* | tail -1)"; S="$R/Assets/Heroes/Presentation"; D="${DRAFT:-$S/Data}"; L="${LOGIC:-$R/Assets/Heroes/Logic}"   # DRAFT, LOGIC: folders to read instead, while Unity compiles
{ echo "-nologo -optimize+ -t:exe -langversion:9 -nowarn:CS0649,CS0414,CS0169 -nostdlib -out:$O/jb.dll"
  for f in "$N"/System*.dll "$N/netstandard.dll"; do case "$f" in *Native*) ;; *) echo "-r:\"$f\"";; esac; done
  for f in "$R/Tools/journeybots/Main.cs" "$R/Tools/journeybots/Shim.cs" "$D/ChapterData.cs" "$D/JourneyData.cs" "$D/DailyRecipe.cs" "$S/Tuning/DailyTuning.cs" "$S/Settings/Ownership.cs"; do echo "\"$f\""; done
  find "$L" -name "*.cs" | sed 's/.*/"&"/'; } > "$O/b.rsp"
rm -f "$O/jb.dll"   # a failed build must not leave the old bots to answer
dotnet "$U/DotNetSdkRoslyn/csc.dll" @"$O/b.rsp" | grep -v warning || true; [ -f "$O/jb.dll" ] || exit 1
echo '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"},"configProperties":{"System.GC.Server":true}}}' > "$O/jb.runtimeconfig.json"
