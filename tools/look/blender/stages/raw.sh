#!/bin/bash
# raw.sh <main|story2|pets> [today] [pet]: builds PetRaw.exe if needed and writes the plain bodies of the last offline compile (csc2.sh) into run6/bodies/raw, prints the measures
N=${1:-story2}; T=C:/games/NeonSyndicate_LookRevamp/Builds/LookTools; H=$T/run6/bodies; E="C:/Program Files/Unity/Hub/Editor/6000.3.16f1/Editor/Data"
DN="$E/NetCoreRuntime/dotnet.exe"; CS="$E/DotNetSdkRoslyn/csc.dll"; A="$(ls -d "$E"/MonoBleedingEdge/lib/mono/4.*-api | tail -1)"
if [ ! -f $H/PetRaw.exe ] || [ $H/PetRaw.cs -nt $H/PetRaw.exe ]; then "$DN" exec "$CS" -nologo -noconfig -nostdlib+ -out:"$H/PetRaw.exe" -r:"$A/mscorlib.dll" -r:"$A/System.dll" -r:"$A/System.Core.dll" "$H/PetRaw.cs" || exit 1; fi
mkdir -p $H/raw; "$E/MonoBleedingEdge/bin/mono.exe" "$H/PetRaw.exe" "$T/run5/csc/${N}_NeonSyndicate.Runtime.dll" "$H/raw" "$2" "$3" 2>&1 | cut -c1-300
