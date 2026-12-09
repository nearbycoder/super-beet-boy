#!/usr/bin/env bash
# Build (into its own output, so it never races simcli builds) and run the simulation benchmark.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT"
U=/Applications/Unity/Hub/Editor/6000.3.29f1/Unity.app/Contents/Resources/Scripting
DOTNET=$U/NetCoreRuntime/dotnet
FW=$U/NetCoreRuntime/shared/Microsoft.NETCore.App/6.0.21
OUT="$ROOT/tools/simbench/bin"; mkdir -p "$OUT"
refs=()
for d in $FW/System*.dll $FW/netstandard.dll $FW/mscorlib.dll; do refs+=("-r:$d"); done
srcs=()
while IFS= read -r f; do srcs+=("$f"); done < <(find SuperBeetBoyUnity/Assets/Scripts/Sim tools/simbench -name '*.cs')
"$DOTNET" $U/DotNetSdkRoslyn/csc.dll -nologo -nostdlib -noconfig -optimize+ -langversion:9 -nowarn:1701,1702,8321 -out:"$OUT/simbench.dll" "${refs[@]}" "${srcs[@]}"
cat > "$OUT/simbench.runtimeconfig.json" <<JSON
{"runtimeOptions":{"tfm":"net6.0","framework":{"name":"Microsoft.NETCore.App","version":"6.0.21"},"configProperties":{"System.GC.Concurrent":false}}}
JSON
"$DOTNET" "$OUT/simbench.dll" SuperBeetBoyUnity/Assets/Resources/Levels "${1:-local}"
