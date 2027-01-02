#!/bin/bash
# 탈출 지점의 모양을 게임 빌드 없이 그려 본다 (지도의 질감과 둘레 물건은 없고, 땅과 담장만 곁들인다).
# 사용법: UNITY_DATA=<편집기 Data 폴더> [OUT_DIR=<만들 곳>] [NIGHT=1] bash ETC/Tools/exit_view.sh <보기,보기> <지도:지점> [지도:지점@closed ...]
#   보기: top skew eye gate back   적는 법은 ExitView/Program.cs 첫머리.  all 만 적으면 모든 지점의 면과 그리기 횟수를 적는다
set -e
REPO="$(cd "$(dirname "$0")/../.." && pwd)"
D="${UNITY_DATA:-$HOME/unity/Editor/Data}"
OUT="${OUT_DIR:-/tmp/dollcov-build}/exitview"
mkdir -p "$OUT"
CSC="$D/NetCoreRuntime/dotnet $D/DotNetSdkRoslyn/csc.dll -nologo -langversion:9.0 -nostdlib -noconfig -debug- -optimize+ -r:$D/NetStandard/ref/2.1.0/netstandard.dll"
$CSC -target:library -out:"$OUT/Dollcov.Core.dll" $(find "$REPO/GAME/Assets/Systems/Rules" -name '*.cs')
$CSC -target:library -out:"$OUT/Dollcov.Data.dll" -r:"$OUT/Dollcov.Core.dll" $(find "$REPO/GAME/Assets/Data" -name '*.cs')
$CSC -target:exe -out:"$OUT/ExitView.dll" -r:"$OUT/Dollcov.Core.dll" -r:"$OUT/Dollcov.Data.dll" "$REPO/ETC/Tools/ExitView/Program.cs"
echo '{"runtimeOptions":{"tfm":"net6.0","framework":{"name":"Microsoft.NETCore.App","version":"6.0.0"}}}' > "$OUT/ExitView.runtimeconfig.json"
V=$1; shift
"$D/NetCoreRuntime/dotnet" "$OUT/ExitView.dll" "$OUT" "$@"
[ "$1" = all ] && exit
node "$REPO/ETC/Tools/ExitView/view.js" "$OUT" "$V"
echo "그림: $OUT"
