#!/usr/bin/env bash
# Compiles the engine-free game simulation + playtest bot with Unity's bundled Roslyn
# and runs the headless CLI (no Unity editor needed). Usage: scripts/simcli.sh <command> [args]
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
UNITY_SCRIPTING="${UNITY_SCRIPTING:-/Applications/Unity/Hub/Editor/6000.3.29f1/Unity.app/Contents/Resources/Scripting}"
DOTNET="$UNITY_SCRIPTING/NetCoreRuntime/dotnet"
CSC="$UNITY_SCRIPTING/DotNetSdkRoslyn/csc.dll"
FW="$UNITY_SCRIPTING/NetCoreRuntime/shared/Microsoft.NETCore.App/6.0.21"
OUT="$ROOT/tools/simcli/bin"
mkdir -p "$OUT"
SRC=$(find "$ROOT/SuperBeetBoyUnity/Assets/Scripts/Sim" "$ROOT/tools/simcli" -name "*.cs" -not -path "*/bin/*" | sort)
STAMP="$OUT/.stamp"
NEED=1
if [[ -f "$OUT/simcli.dll" && -f "$STAMP" ]]; then
  NEED=0
  for f in $SRC; do if [[ "$f" -nt "$OUT/simcli.dll" ]]; then NEED=1; break; fi; done
fi
if [[ $NEED == 1 ]]; then
  refs=""
  for f in "$FW"/System*.dll "$FW/netstandard.dll" "$FW/mscorlib.dll"; do refs="$refs -r:$f"; done
  # shellcheck disable=SC2086
  "$DOTNET" "$CSC" -nologo -nostdlib -langversion:9 -optimize+ -nowarn:1701,1702 -warnaserror- $refs -out:"$OUT/simcli.dll" $SRC 1>&2
  cat > "$OUT/simcli.runtimeconfig.json" <<JSON
{"runtimeOptions":{"tfm":"net6.0","framework":{"name":"Microsoft.NETCore.App","version":"6.0.21"},"configProperties":{"System.GC.Server":false,"System.GC.Concurrent":false}}}
JSON
  touch "$STAMP"
fi
exec "$DOTNET" "$OUT/simcli.dll" --levels "$ROOT/SuperBeetBoyUnity/Assets/Resources/Levels" "$@"
