#!/bin/bash
# 유니티 편집기 라이브러리로 게임 코드를 컴파일해 오류를 검사한다.
# 사용법: UNITY_DATA=<편집기 Data 폴더> ETC/Tools/compile_check.sh
set -e
REPO="$(cd "$(dirname "$0")/../.." && pwd)"
A="$REPO/GAME/Assets"
S="$A/Systems"
D="${UNITY_DATA:?UNITY_DATA 를 지정하세요}"
DOTNET="$D/NetCoreRuntime/dotnet"
CSC="$D/DotNetSdkRoslyn/csc.dll"
OUT="${OUT_DIR:-/tmp/dollcov-build}"
mkdir -p "$OUT"
COMMON="-nologo -langversion:9.0 -nostdlib -noconfig -debug- -warn:4 -nowarn:1701,1702 -r:$D/NetStandard/ref/2.1.0/netstandard.dll"
ENGINE_REFS=""
# 프로젝트가 켜지 않은 엔진 모듈은 빼서, 실제 빌드에서 없는 기능을 쓰면 여기서 걸리게 한다
MANIFEST="$REPO/GAME/Packages/manifest.json"
OPTIONAL=" accessibility ai androidjni animation assetbundle audio cloth director imageconversion imgui jsonserialize particlesystem physics physics2d screencapture terrain terrainphysics tilemap ui uielements umbra unityanalytics unitywebrequest unitywebrequestassetbundle unitywebrequestaudio unitywebrequesttexture unitywebrequestwww vehicles video vr wind xr "
for f in "$D"/Managed/UnityEngine/UnityEngine*.dll; do
    m=$(basename "$f" .dll); m=${m#UnityEngine.}; m=${m%Module}; m=$(echo "$m" | tr 'A-Z' 'a-z')
    if [[ "$OPTIONAL" == *" $m "* ]] && ! grep -q "\"com.unity.modules.$m\"" "$MANIFEST"; then continue; fi
    ENGINE_REFS="$ENGINE_REFS -r:$f"
done
EDITOR_REFS=""
for f in "$D"/Managed/UnityEngine/UnityEditor*.dll; do EDITOR_REFS="$EDITOR_REFS -r:$f"; done

rm -f "$OUT/data.ready"
# 규칙·설계도·검사는 최적화해 컴파일한다 (검사 내용은 같고 도는 시간만 3분의 1쯤 준다)
echo "[1/6] Core (Systems/Rules)"
"$DOTNET" "$CSC" $COMMON -optimize+ -target:library -out:"$OUT/Dollcov.Core.dll" $(find "$S/Rules" -name '*.cs')
echo "[2/6] Data"
"$DOTNET" "$CSC" $COMMON -optimize+ -target:library -out:"$OUT/Dollcov.Data.dll" -r:"$OUT/Dollcov.Core.dll" $(find "$A/Data" -name '*.cs')
touch "$OUT/data.ready"   # 지도 그림(map_view.sh)이 이 두 파일을 그대로 가져다 쓴다
# 게임·편집기 코드 컴파일은 규칙 검사와 서로 상관없으므로 뒤에서 함께 돌리고, 끝에서 결과를 모은다
(set -e
echo "[3/6] Game (Systems, Rules·Editor 제외)"
"$DOTNET" "$CSC" $COMMON -target:library -out:"$OUT/Dollcov.Game.dll" $ENGINE_REFS -r:"$OUT/Dollcov.Core.dll" -r:"$OUT/Dollcov.Data.dll" \
  $(find "$S" -name '*.cs' -not -path "$S/Rules/*" -not -path "$S/Editor/*")
echo "[4/6] Editor"
"$DOTNET" "$CSC" $COMMON -target:library -define:UNITY_EDITOR -out:"$OUT/Dollcov.Editor.dll" $ENGINE_REFS $EDITOR_REFS -r:"$OUT/Dollcov.Core.dll" -r:"$OUT/Dollcov.Data.dll" -r:"$OUT/Dollcov.Game.dll" $(find "$S/Editor" -name '*.cs')
"$DOTNET" "$CSC" $COMMON -target:exe -out:"$OUT/PlanDraw.dll" -r:"$OUT/Dollcov.Core.dll" -r:"$OUT/Dollcov.Data.dll" "$REPO/ETC/Tools/PlanDraw/Program.cs"   # 빌드가 설계도를 그릴 때 쓰는 도구
) > "$OUT/game.log" 2>&1 &
GAME_JOB=$!
game_result() { if wait $GAME_JOB; then cat "$OUT/game.log"; else cat "$OUT/game.log"; exit 1; fi; }
echo "[5/6] Core tests"
"$DOTNET" "$CSC" $COMMON -optimize+ -target:exe -out:"$OUT/CoreTests.dll" -r:"$OUT/Dollcov.Core.dll" -r:"$OUT/Dollcov.Data.dll" $(find "$REPO/ETC/Tools/CoreTests" -name '*.cs')
echo '{"runtimeOptions":{"tfm":"net6.0","framework":{"name":"Microsoft.NETCore.App","version":"6.0.0"}}}' > "$OUT/CoreTests.runtimeconfig.json"
echo "규칙 검사 실행"
# 지도만 고칠 때: ONLY=maps 로 지도 검사만 돌린다
if [ -n "$ONLY" ]; then "$DOTNET" "$OUT/CoreTests.dll" "$ONLY"; game_result; exit; fi
# 규칙 검사와 소리 검사는 서로 상관없으므로 함께 돌린다
(set -o pipefail; CORE_DLL="$OUT/Dollcov.Core.dll" bash "$REPO/ETC/Tools/sfx_check.sh" | grep "^소리 \|^그 가운데\|^섞은\|^바탕\|실패\|^효과음 검사\|너무 오래\|error CS") > "$OUT/sfx.log" 2>&1 &
SFX=$!
# 지도 검사와 나머지 규칙 검사도 나눠 함께 돌리고, 통과와 실패의 수를 더해 한 줄로 적는다
"$DOTNET" "$OUT/CoreTests.dll" maps > "$OUT/maps.log" 2>&1 & MAPS=$!
RULES=0; "$DOTNET" "$OUT/CoreTests.dll" rest > "$OUT/rest.log" 2>&1 || RULES=$?
wait $MAPS || RULES=$?
cat "$OUT/maps.log" "$OUT/rest.log" | grep -v "통과 [0-9]*, 실패 [0-9]*$" || true
# 어느 쪽이든 끝까지 돌지 못했으면 수를 적는 줄이 없으므로 실패로 친다
[ "$(cat "$OUT/maps.log" "$OUT/rest.log" | grep -c "통과 [0-9]*, 실패 [0-9]*$")" = 2 ] || { echo "규칙 검사가 끝까지 돌지 못함"; [ $RULES != 0 ] || RULES=1; }
cat "$OUT/maps.log" "$OUT/rest.log" | sed -n 's/.*통과 \([0-9]*\), 실패 \([0-9]*\)$/\1 \2/p' | awk '{a+=$1; b+=$2} END {print "통과 " a ", 실패 " b}'
game_result
[ $RULES = 0 ] || exit $RULES
echo "[6/6] 효과음 합성 검사"
if wait $SFX; then cat "$OUT/sfx.log"; else cat "$OUT/sfx.log"; exit 1; fi
