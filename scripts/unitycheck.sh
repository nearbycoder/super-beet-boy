#!/usr/bin/env bash
# Fast type-check of the Unity runtime scripts (Sim + Runtime) without opening the Unity editor.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
U=/Applications/Unity/Hub/Editor/6000.3.29f1/Unity.app/Contents
DOTNET=$U/Resources/Scripting/NetCoreRuntime/dotnet
CSC=$U/Resources/Scripting/DotNetSdkRoslyn/csc.dll
OUT="${TMPDIR:-/tmp}/sbb_unitycheck"; mkdir -p "$OUT"
refs=(-r:$U/Resources/Scripting/NetStandard/ref/2.1.0/netstandard.dll)
for d in $U/Resources/Scripting/Managed/UnityEngine/UnityEngine*.dll; do refs+=("-r:$d"); done
refs+=("-r:$ROOT/SuperBeetBoyUnity/Library/ScriptAssemblies/UnityEngine.UI.dll")
srcs=()
while IFS= read -r f; do srcs+=("$f"); done < <(find "$ROOT/SuperBeetBoyUnity/Assets/Scripts" -name '*.cs' -not -path '*/Editor/*')
set +e
out=$("$DOTNET" "$CSC" -nologo -nostdlib -noconfig -langversion:9 -target:library -nowarn:1701,1702 -out:"$OUT/check.dll" -define:UNITY_2023_1_OR_NEWER "${refs[@]}" "${srcs[@]}" 2>&1); rc=$?
printf '%s\n' "$out" | grep -v "^$" | head -"${MAXLINES:-60}"
[ $rc -eq 0 ] && echo "unitycheck: OK"
exit $rc
