#!/bin/bash
# 경제 모의 계산: 상인 되팔기·제작 이득·상자 값·시설 비용을 게임 규칙으로 계산해 보인다.
# 사용법: UNITY_DATA=<편집기 Data 폴더> [OUT_DIR=<만들 곳>] bash ETC/Tools/economy_sim.sh
set -e
REPO="$(cd "$(dirname "$0")/../.." && pwd)"
D="${UNITY_DATA:?UNITY_DATA 를 지정하세요}"
OUT="${OUT_DIR:-/tmp/dollcov-build}/economy"
mkdir -p "$OUT"
DOTNET="$D/NetCoreRuntime/dotnet"
CSC="$DOTNET $D/DotNetSdkRoslyn/csc.dll -nologo -langversion:9.0 -nostdlib -noconfig -debug- -r:$D/NetStandard/ref/2.1.0/netstandard.dll"
$CSC -target:library -out:"$OUT/Dollcov.Core.dll" $(find "$REPO/GAME/Assets/Systems/Rules" -name '*.cs')
$CSC -target:library -out:"$OUT/Dollcov.Data.dll" -r:"$OUT/Dollcov.Core.dll" $(find "$REPO/GAME/Assets/Data" -name '*.cs')
$CSC -target:exe -out:"$OUT/EconomySim.dll" -r:"$OUT/Dollcov.Core.dll" -r:"$OUT/Dollcov.Data.dll" "$REPO/ETC/Tools/EconomySim/Program.cs"
echo '{"runtimeOptions":{"tfm":"net6.0","framework":{"name":"Microsoft.NETCore.App","version":"6.0.0"}}}' > "$OUT/EconomySim.runtimeconfig.json"
"$DOTNET" "$OUT/EconomySim.dll"
