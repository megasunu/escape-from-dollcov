#!/bin/bash
# 지붕을 게임 빌드 없이 지어 지도마다 면 수와 그리는 횟수를 재고 그려 본다 (게임 코드를 그대로 뽑아 컴파일한다. 질감과 쌓인 눈, 그림자는 없다).
# 사용법: bash ETC/Tools/roof_view.sh [지도=x,z ...]     그림: $OUT_DIR/roofview/roof_over.png, 지붕마다의 수: roofs.txt
#   SRC=<저장소> 로 다른 판의 코드를 재 견줄 수 있다 (예전 판을 git worktree 로 꺼내 둔 폴더)
set -e
REPO="$(cd "$(dirname "$0")/../.." && pwd)"; SRC="${SRC:-$REPO}"; D="${UNITY_DATA:-$HOME/unity/Editor/Data}"; OUT="${OUT_DIR:-/tmp/dollcov-build}/roofview"; mkdir -p "$OUT"
CSC="$D/NetCoreRuntime/dotnet $D/DotNetSdkRoslyn/csc.dll -nologo -langversion:9.0 -nostdlib -noconfig -debug- -optimize+ -nowarn:0108,0649,0169,0414,0660,0661 -r:$D/NetStandard/ref/2.1.0/netstandard.dll"
python3 "$REPO/ETC/Tools/RoofView/pick.py" "$SRC" "$OUT/Picked.cs"
$CSC -target:library -out:"$OUT/Dollcov.Core.dll" $(find "$SRC/GAME/Assets/Systems/Rules" -name '*.cs')
$CSC -target:library -out:"$OUT/Dollcov.Data.dll" -r:"$OUT/Dollcov.Core.dll" $(find "$SRC/GAME/Assets/Data" -name '*.cs')
grep -q "void TopRoof(" "$OUT/Picked.cs" && TOPS="-define:TOPS" || TOPS=
$CSC $TOPS -target:exe -out:"$OUT/RoofView.dll" -r:"$OUT/Dollcov.Core.dll" -r:"$OUT/Dollcov.Data.dll" "$REPO/ETC/Tools/RoofView/Program.cs" "$REPO/ETC/Tools/DollView/Engine.cs" "$OUT/Picked.cs"
echo '{"runtimeOptions":{"tfm":"net6.0","framework":{"name":"Microsoft.NETCore.App","version":"6.0.0"}}}' > "$OUT/RoofView.runtimeconfig.json"
"$D/NetCoreRuntime/dotnet" "$OUT/RoofView.dll" "$OUT" "$@"
if [ $# -gt 0 ]; then ZOOM=${ZOOM:-1.15} NAME=roof node "$REPO/ETC/Tools/LandmarkView/view.js" "$OUT" "${VIEW:-over}"; echo "그림: $OUT"; fi
