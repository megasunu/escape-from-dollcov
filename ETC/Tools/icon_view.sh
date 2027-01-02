#!/bin/bash
# 물건 그림을 게임 빌드 없이 모두 만들어 한 장에 늘어놓고, 만드는 시간과 크기와 같은 그림을 쓰는 물건을 적는다 (10초쯤).
# 사용법: UNITY_DATA=<편집기 Data 폴더> [OUT_DIR=<만들 곳>] bash ETC/Tools/icon_view.sh [배율]
#   sheet.png: 키운 것 (기본 3배), actual.png: 기준 화면에서 보이는 크기
set -e
REPO="$(cd "$(dirname "$0")/../.." && pwd)"
D="${UNITY_DATA:-$HOME/unity/Editor/Data}"
OUT="${OUT_DIR:-/tmp/dollcov-build}/iconview"
mkdir -p "$OUT"
CSC="$D/NetCoreRuntime/dotnet $D/DotNetSdkRoslyn/csc.dll -nologo -langversion:9.0 -nostdlib -noconfig -debug- -optimize+ -r:$D/NetStandard/ref/2.1.0/netstandard.dll"
$CSC -target:library -out:"$OUT/Dollcov.Core.dll" $(find "$REPO/GAME/Assets/Systems/Rules" -name '*.cs')
$CSC -target:library -out:"$OUT/Dollcov.Data.dll" -r:"$OUT/Dollcov.Core.dll" $(find "$REPO/GAME/Assets/Data" -name '*.cs')
$CSC -target:exe -out:"$OUT/IconView.dll" -r:"$OUT/Dollcov.Core.dll" -r:"$OUT/Dollcov.Data.dll" "$REPO/ETC/Tools/IconView/Program.cs"
echo '{"runtimeOptions":{"tfm":"net6.0","framework":{"name":"Microsoft.NETCore.App","version":"6.0.0"}}}' > "$OUT/IconView.runtimeconfig.json"
"$D/NetCoreRuntime/dotnet" "$OUT/IconView.dll" "$OUT"
node "$REPO/ETC/Tools/IconView/view.js" "$OUT" "${1:-3}"
echo "그림: $OUT/sheet.png, $OUT/actual.png"
