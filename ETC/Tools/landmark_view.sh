#!/bin/bash
# 큰 건축물의 모양을 게임 빌드 없이 그려 본다 (지도의 질감과 그림자는 없다).
# 사용법: UNITY_DATA=<편집기 Data 폴더> [OUT_DIR=<만들 곳>] bash ETC/Tools/landmark_view.sh <보기,보기> <물건> [물건 ...]
#   보기: front back top near   물건 적는 법은 LandmarkView/Program.cs 첫머리
set -e
REPO="$(cd "$(dirname "$0")/../.." && pwd)"
D="${UNITY_DATA:-$HOME/unity/Editor/Data}"
OUT="${OUT_DIR:-/tmp/dollcov-build}/landmarkview"
mkdir -p "$OUT"
CSC="$D/NetCoreRuntime/dotnet $D/DotNetSdkRoslyn/csc.dll -nologo -langversion:9.0 -nostdlib -noconfig -debug- -optimize+ -r:$D/NetStandard/ref/2.1.0/netstandard.dll"
$CSC -target:library -out:"$OUT/Dollcov.Core.dll" $(find "$REPO/GAME/Assets/Systems/Rules" -name '*.cs')
$CSC -target:exe -out:"$OUT/LandmarkView.dll" -r:"$OUT/Dollcov.Core.dll" "$REPO/ETC/Tools/LandmarkView/Program.cs"
echo '{"runtimeOptions":{"tfm":"net6.0","framework":{"name":"Microsoft.NETCore.App","version":"6.0.0"}}}' > "$OUT/LandmarkView.runtimeconfig.json"
V=$1; shift
"$D/NetCoreRuntime/dotnet" "$OUT/LandmarkView.dll" "$OUT" "$@"
node "$REPO/ETC/Tools/LandmarkView/view.js" "$OUT" "$V"
echo "그림: $OUT"
