#!/bin/bash
# 나무와 덤불의 모양을 게임 빌드 없이 그려 본다 (해 그림자까지. 겉면의 질감은 없다).
# 사용법: UNITY_DATA=<편집기 Data 폴더> [OUT_DIR=<만들 곳>] bash ETC/Tools/tree_view.sh <보기,보기> <갈래> [갈래 ...]
#   보기: game(게임처럼 위에서) eye(눈높이) close(가까이)   갈래: TreeKind 나 BushKind 의 이름, Hedge(생울타리). 뒤에 @far 를 붙이면 먼 모양
#   한 줄에 한 갈래, 가로로 모양 다섯. 면 수도 적는다.
set -e
REPO="$(cd "$(dirname "$0")/../.." && pwd)"
D="${UNITY_DATA:-$HOME/unity/Editor/Data}"
OUT="${OUT_DIR:-/tmp/dollcov-build}/treeview"
mkdir -p "$OUT"
CSC="$D/NetCoreRuntime/dotnet $D/DotNetSdkRoslyn/csc.dll -nologo -langversion:9.0 -nostdlib -noconfig -debug- -optimize+ -r:$D/NetStandard/ref/2.1.0/netstandard.dll"
$CSC -target:library -out:"$OUT/Dollcov.Core.dll" $(find "$REPO/GAME/Assets/Systems/Rules" -name '*.cs')
$CSC -target:exe -out:"$OUT/TreeView.dll" -r:"$OUT/Dollcov.Core.dll" "$REPO/ETC/Tools/TreeView/Program.cs"
echo '{"runtimeOptions":{"tfm":"net6.0","framework":{"name":"Microsoft.NETCore.App","version":"6.0.0"}}}' > "$OUT/TreeView.runtimeconfig.json"
V=$1; shift
"$D/NetCoreRuntime/dotnet" "$OUT/TreeView.dll" "$OUT" "$@"
node "$REPO/ETC/Tools/TreeView/view.js" "$OUT" "$V"
echo "그림: $OUT"
