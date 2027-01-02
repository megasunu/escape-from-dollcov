#!/bin/bash
# 총·부착물·칼·수류탄의 모양을 게임 빌드 없이 그려 본다.
# 사용법: UNITY_DATA=<편집기 Data 폴더> [OUT_DIR=<만들 곳>] bash ETC/Tools/gun_view.sh <보기,보기> <물건> [물건 ...]
#   보기: fp(정조준) reload(재장전) side left top angle back front   물건 적는 법은 GunView/Program.cs 첫머리
#   예: bash ETC/Tools/gun_view.sh fp,side wpn_ar_t2 wpn_ar_t2+att_dot wpn_hg_t1@empty
set -e
REPO="$(cd "$(dirname "$0")/../.." && pwd)"
D="${UNITY_DATA:-$HOME/unity/Editor/Data}"
OUT="${OUT_DIR:-/tmp/dollcov-build}/gunview"
mkdir -p "$OUT"
CSC="$D/NetCoreRuntime/dotnet $D/DotNetSdkRoslyn/csc.dll -nologo -langversion:9.0 -nostdlib -noconfig -debug- -optimize+ -r:$D/NetStandard/ref/2.1.0/netstandard.dll"
$CSC -target:library -out:"$OUT/Dollcov.Core.dll" $(find "$REPO/GAME/Assets/Systems/Rules" -name '*.cs')
$CSC -target:library -out:"$OUT/Dollcov.Data.dll" -r:"$OUT/Dollcov.Core.dll" $(find "$REPO/GAME/Assets/Data" -name '*.cs')
$CSC -target:exe -out:"$OUT/GunView.dll" -r:"$OUT/Dollcov.Core.dll" -r:"$OUT/Dollcov.Data.dll" "$REPO/ETC/Tools/GunView/Program.cs"
echo '{"runtimeOptions":{"tfm":"net6.0","framework":{"name":"Microsoft.NETCore.App","version":"6.0.0"}}}' > "$OUT/GunView.runtimeconfig.json"
V=$1; shift
"$D/NetCoreRuntime/dotnet" "$OUT/GunView.dll" "$OUT" "$@"
node "$REPO/ETC/Tools/GunView/view.js" "$OUT" "$V"
echo "그림: $OUT"
