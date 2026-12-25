#!/bin/bash
# 지도 설계도를 그림으로 그린다 (게임 빌드 없이 배치 확인).
# 사용법: UNITY_DATA=<편집기 Data 폴더> [OUT_DIR=<만들 곳>] bash ETC/Tools/map_view.sh [지도이름[:x0,z0,x1,z1] ...]
set -e
REPO="$(cd "$(dirname "$0")/../.." && pwd)"
D="${UNITY_DATA:?UNITY_DATA 를 지정하세요}"
OUT="${OUT_DIR:-/tmp/dollcov-build}/mapview"
mkdir -p "$OUT"
DOTNET="$D/NetCoreRuntime/dotnet"
CSC="$DOTNET $D/DotNetSdkRoslyn/csc.dll -nologo -langversion:9.0 -nostdlib -noconfig -debug- -r:$D/NetStandard/ref/2.1.0/netstandard.dll"
$CSC -target:library -out:"$OUT/Dollcov.Core.dll" $(find "$REPO/GAME/Assets/Systems/Rules" -name '*.cs')
$CSC -target:library -out:"$OUT/Dollcov.Data.dll" -r:"$OUT/Dollcov.Core.dll" $(find "$REPO/GAME/Assets/Data" -name '*.cs')
$CSC -target:exe -out:"$OUT/MapView.dll" -r:"$OUT/Dollcov.Core.dll" -r:"$OUT/Dollcov.Data.dll" "$REPO/ETC/Tools/MapView/Program.cs"
echo '{"runtimeOptions":{"tfm":"net6.0","framework":{"name":"Microsoft.NETCore.App","version":"6.0.0"}}}' > "$OUT/MapView.runtimeconfig.json"
"$DOTNET" "$OUT/MapView.dll" "$OUT"
python3 "$REPO/ETC/Tools/map_view.py" "$OUT" "$OUT" "$@"
