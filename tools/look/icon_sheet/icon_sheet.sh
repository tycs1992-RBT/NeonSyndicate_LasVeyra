#!/bin/bash
# icon_sheet.sh [project folder] [output folder]: paints the icon sheets outside Unity with the game's own icon code.
# It compiles UI/IconGlyphs*.cs (engine-free) and IconSheet.cs with the compiler that ships with the Unity editor.
HERE="$(cd "$(dirname "$0")" && pwd)"; P="${1:-$(cd "$HERE/../../.." && pwd)}"; OUT="${2:-C:/games/NeonSyndicate_LookRevamp/Builds/Look/F4/icons}"
E="${UNITY_DATA:-/c/Program Files/Unity/Hub/Editor/6000.3.16f1/Editor/Data}"
DOTNET="$(find "$E" -name dotnet.exe | head -1)"; CSC="$(find "$E" -name csc.dll | head -1)"; RT="$(dirname "$(find "$E/NetCoreRuntime/shared/Microsoft.NETCore.App" -name System.Runtime.dll | head -1)")"
B="${TEMP:-/tmp}/ns_icon_sheet"; mkdir -p "$B" "$OUT"; R="$B/IconSheet.rsp"
{ echo "-nologo"; echo "-nostdlib"; echo "-langversion:9"; echo "-optimize+"; echo "-out:\"$(cygpath -w "$B/IconSheet.dll")\""
  for d in "$RT"/System*.dll "$RT"/mscorlib.dll "$RT"/netstandard.dll; do case "$d" in *Native*) continue;; esac; echo "-r:\"$(cygpath -w "$d")\""; done
  echo "\"$(cygpath -w "$HERE/IconSheet.cs")\""; for f in "$P"/Assets/NeonSyndicate/Scripts/Runtime/UI/IconGlyphs*.cs; do echo "\"$(cygpath -w "$f")\""; done; } > "$R"
"$DOTNET" exec "$CSC" -noconfig "@$(cygpath -w "$R")" || exit 1
V="$(basename "$RT")"; echo "{\"runtimeOptions\":{\"tfm\":\"net6.0\",\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"$V\"}}}" > "$B/IconSheet.runtimeconfig.json"
"$DOTNET" exec --runtimeconfig "$(cygpath -w "$B/IconSheet.runtimeconfig.json")" "$(cygpath -w "$B/IconSheet.dll")" "$(cygpath -w "$OUT")"
