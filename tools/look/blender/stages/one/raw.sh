#!/bin/bash
# raw.sh <main|story2>: builds OneRaw.exe against the last offline compile (csc2.sh) and writes the plain bodies and poses of the five one bodies into run7/one/raw
N=${1:-story2}; T=C:/games/NeonSyndicate_LookRevamp/Builds/LookTools; H=$T/run7/one; E="C:/Program Files/Unity/Hub/Editor/6000.3.16f1/Editor/Data"; A="$(ls -d "$E"/MonoBleedingEdge/lib/mono/4.*-api | tail -1)"
D="$T/run5/csc/${N}_NeonSyndicate.Runtime.dll"; mkdir -p $H/raw; cp "$D" "$H/${N}_NeonSyndicate.Runtime.dll"
"$E/NetCoreRuntime/dotnet.exe" exec "$E/DotNetSdkRoslyn/csc.dll" -nologo -noconfig -nostdlib+ -out:"$H/OneRaw.exe" -r:"$A/mscorlib.dll" -r:"$A/System.dll" -r:"$A/System.Core.dll" -r:"$A/Facades/netstandard.dll" -r:"$H/${N}_NeonSyndicate.Runtime.dll" -r:"$E/Managed/UnityEngine/UnityEngine.CoreModule.dll" C:/games/NeonSyndicate_LookRevamp/tools/look/blender/stages/one/OneRaw.cs || exit 1
"$E/MonoBleedingEdge/bin/mono.exe" "$H/OneRaw.exe" "$H/raw" 2>&1 | cut -c1-330
