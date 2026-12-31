# Is the vault aim or luck (Main.cs says how to call it)? Builds a console copy of the rules outside Unity.
# From the repo root: sh Tools/vaulttest/build.sh OUTDIR
set -e; O="$1"; R="$(pwd -W)"; H="$(dirname "$0")"; mkdir -p "$O"
U="C:/Program Files/Unity/Hub/Editor/6000.3.6f1/Editor/Data"; N="$(ls -d "C:/Program Files/dotnet/shared/Microsoft.NETCore.App/8."* | tail -1)"
{ echo "-nologo -optimize+ -t:exe -langversion:9 -nowarn:CS0649,CS0414,CS0169 -nostdlib -out:$O/vt.dll"
  for f in "$N"/System*.dll "$N/netstandard.dll"; do case "$f" in *Native*) ;; *) echo "-r:\"$f\"";; esac; done
  echo "\"$R/Tools/vaulttest/Main.cs\""; find "$R/Assets/Heroes/Logic" -name "*.cs" | sed 's/.*/"&"/'; } > "$O/b.rsp"
dotnet "$U/DotNetSdkRoslyn/csc.dll" @"$O/b.rsp" | grep -v warning || true
echo '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"},"configProperties":{"System.GC.Server":true}}}' > "$O/vt.runtimeconfig.json"
