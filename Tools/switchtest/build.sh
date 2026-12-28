# Bot fights with one Lab switch off and on. Builds a console copy of the rules outside Unity.
# From the repo root: sh Tools/switchtest/build.sh OUTDIR, then: SWITCH=fuseleft dotnet OUTDIR/st.dll FIGHTS_A_BOSS [FIRST_SEED]. Main.cs lists the rest.
set -e; O="$1"; R="$(pwd -W)"; H="$(dirname "$0")"; mkdir -p "$O"
U="C:/Program Files/Unity/Hub/Editor/6000.3.6f1/Editor/Data"; N="C:/Program Files/dotnet/shared/Microsoft.NETCore.App/8.0.34"
{ echo "-nologo -optimize+ -t:exe -langversion:9 -nowarn:CS0649,CS0414,CS0169 -nostdlib -out:$O/st.dll"
  for f in "$N"/System*.dll "$N/netstandard.dll"; do case "$f" in *Native*) ;; *) echo "-r:\"$f\"";; esac; done
  echo "\"$H/Main.cs\""; find "$R/Assets/Heroes/Logic" -name "*.cs" | sed 's/.*/"&"/'; } > "$O/b.rsp"
dotnet "$U/DotNetSdkRoslyn/csc.dll" @"$O/b.rsp" | grep -v warning || true
echo '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"},"configProperties":{"System.GC.Server":true}}}' > "$O/st.runtimeconfig.json"
