#!/bin/bash
# 유니티 편집기 라이브러리로 게임 코드를 컴파일해 오류를 검사한다.
# 사용법: UNITY_DATA=<편집기 Data 폴더> tools/compile_check.sh
set -e
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
D="${UNITY_DATA:?UNITY_DATA 를 지정하세요}"
DOTNET="$D/NetCoreRuntime/dotnet"
CSC="$D/DotNetSdkRoslyn/csc.dll"
OUT="${OUT_DIR:-/tmp/dollcov-build}"
mkdir -p "$OUT"
COMMON="-nologo -langversion:9.0 -nostdlib -noconfig -debug- -warn:4 -nowarn:1701,1702 -r:$D/NetStandard/ref/2.1.0/netstandard.dll"
ENGINE_REFS=""
for f in "$D"/Managed/UnityEngine/UnityEngine*.dll; do ENGINE_REFS="$ENGINE_REFS -r:$f"; done
EDITOR_REFS=""
for f in "$D"/Managed/UnityEngine/UnityEditor*.dll; do EDITOR_REFS="$EDITOR_REFS -r:$f"; done

echo "[1/4] Core"
"$DOTNET" "$CSC" $COMMON -target:library -out:"$OUT/Dollcov.Core.dll" $(find "$ROOT/Assets/_Project/Scripts/Core" -name '*.cs')
echo "[2/4] Game"
"$DOTNET" "$CSC" $COMMON -target:library -out:"$OUT/Dollcov.Game.dll" $ENGINE_REFS -r:"$OUT/Dollcov.Core.dll" $(find "$ROOT/Assets/_Project/Scripts/Game" -name '*.cs')
echo "[3/4] Editor"
"$DOTNET" "$CSC" $COMMON -target:library -define:UNITY_EDITOR -out:"$OUT/Dollcov.Editor.dll" $ENGINE_REFS $EDITOR_REFS -r:"$OUT/Dollcov.Core.dll" -r:"$OUT/Dollcov.Game.dll" $(find "$ROOT/Assets/_Project/Editor" -name '*.cs')
echo "[4/4] Core tests"
"$DOTNET" "$CSC" $COMMON -target:exe -out:"$OUT/CoreTests.dll" -r:"$OUT/Dollcov.Core.dll" $(find "$ROOT/tools/CoreTests" -name '*.cs')
echo '{"runtimeOptions":{"tfm":"net6.0","framework":{"name":"Microsoft.NETCore.App","version":"6.0.0"}}}' > "$OUT/CoreTests.runtimeconfig.json"
echo "컴파일 성공 — 규칙 검사 실행"
"$DOTNET" "$OUT/CoreTests.dll"
