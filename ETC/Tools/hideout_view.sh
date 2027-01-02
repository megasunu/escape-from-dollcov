#!/bin/bash
# 걷는 은신처의 벽과 마당, 벽에 건 것, 창빛을 게임 빌드 없이 그려 본다 (무늬와 그림자와 시설·가구·동료는 없다).
# 사용법: [OUT_DIR=<만들 곳>] bash ETC/Tools/hideout_view.sh <이름=층,등급,시각,날씨,가운데x,z,보는 방향,기울기,거리> ...
#   예: bash ETC/Tools/hideout_view.sh noon=Ground,3,13,Clear,8,4,0,52,10 night=Ground,3,23,Clear,8,4,0,52,10
set -e
REPO="$(cd "$(dirname "$0")/../.." && pwd)"
D="${UNITY_DATA:-$HOME/unity/Editor/Data}"
OUT="${OUT_DIR:-/tmp/dollcov-build}/hideoutview"
mkdir -p "$OUT"
CSC="$D/NetCoreRuntime/dotnet $D/DotNetSdkRoslyn/csc.dll -nologo -langversion:9.0 -nostdlib -noconfig -debug- -optimize+ -r:$D/NetStandard/ref/2.1.0/netstandard.dll"
$CSC -target:library -out:"$OUT/Dollcov.Core.dll" $(find "$REPO/GAME/Assets/Systems/Rules" -name '*.cs')
$CSC -target:library -out:"$OUT/Dollcov.Data.dll" -r:"$OUT/Dollcov.Core.dll" $(find "$REPO/GAME/Assets/Data" -name '*.cs')
$CSC -target:exe -out:"$OUT/HideoutView.dll" -r:"$OUT/Dollcov.Core.dll" -r:"$OUT/Dollcov.Data.dll" "$REPO/ETC/Tools/HideoutView/Program.cs"
echo '{"runtimeOptions":{"tfm":"net6.0","framework":{"name":"Microsoft.NETCore.App","version":"6.0.0"}}}' > "$OUT/HideoutView.runtimeconfig.json"
"$D/NetCoreRuntime/dotnet" "$OUT/HideoutView.dll" "$OUT" "$@"
echo "그림: $OUT"
