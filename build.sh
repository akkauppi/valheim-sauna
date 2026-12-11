#!/usr/bin/env bash
set -euo pipefail

lab=false
if [[ ${1:-} == --lab ]]; then lab=true; shift; fi
if [[ $# != 3 ]]; then
    echo "Usage: $0 [--lab] VALHEIM_MANAGED_DIR BEPINEX_CORE_DIR JOTUNN_DLL" >&2
    exit 2
fi

cd -- "$(dirname -- "${BASH_SOURCE[0]}")"
managed=$1
bepinex=$2
jotunn=$3
dotnet=${DOTNET:-dotnet}
sdk_version=$("$dotnet" --version)
sdk_root=$("$dotnet" --list-sdks | awk -v version="$sdk_version" '
    $1 == version { sub(/^[^[]*\[/, ""); sub(/\]$/, ""); print; exit }
')
compiler="$sdk_root/$sdk_version/Roslyn/bincore/csc.dll"
mkdir -p dist
output=dist/ValheimSauna.dll
sources=(Sauna.cs SaunaRules.cs LoylyVisual.cs HeaterModel.cs)
if $lab; then
    output=dist/LoylyLabTests.dll
    sources=(tools/LoylyLab/Cabins.cs tools/LoylyLab/Lab.cs tools/LoylyLab/LabWalk.cs)
fi

"$dotnet" "$compiler" -nologo -noconfig -nostdlib -target:library -optimize+ \
    -deterministic+ -warnaserror+ -out:"$output" \
    -reference:"$managed/mscorlib.dll" -reference:"$managed/System.dll" \
    -reference:"$managed/System.Core.dll" -reference:"$managed/netstandard.dll" \
    -reference:"$managed/UnityEngine.CoreModule.dll" \
    -reference:"$managed/UnityEngine.AssetBundleModule.dll" \
    -reference:"$managed/UnityEngine.PhysicsModule.dll" -reference:"$managed/UnityEngine.ImageConversionModule.dll" \
    -reference:"$managed/UnityEngine.ParticleSystemModule.dll" \
    -reference:"$managed/UnityEngine.dll" -reference:"$managed/UnityEngine.AnimationModule.dll" \
    -reference:"$managed/assembly_valheim.dll" -reference:"$managed/assembly_utils.dll" \
    -reference:"$bepinex/BepInEx.dll" -reference:"$bepinex/0Harmony.dll" \
    -reference:"$jotunn" "${sources[@]}"
