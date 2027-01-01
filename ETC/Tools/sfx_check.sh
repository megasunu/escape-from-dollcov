#!/bin/bash
# 코드로 만든 효과음을 엔진 없이 합성해 길이·크기·잘림·이음매를 검사한다. 출력 폴더를 주면 WAV 로도 저장한다.
# 사용법: UNITY_DATA=<편집기 Data 폴더> ETC/Tools/sfx_check.sh [WAV 출력 폴더]
set -e
REPO="$(cd "$(dirname "$0")/../.." && pwd)"
D="${UNITY_DATA:?UNITY_DATA 를 지정하세요}"
DOTNET="$D/NetCoreRuntime/dotnet"
CSC="$D/DotNetSdkRoslyn/csc.dll"
OUT="${OUT_DIR:-/tmp/dollcov-build}"
mkdir -p "$OUT"
REFS=""
for f in "$(dirname "$DOTNET")"/shared/Microsoft.NETCore.App/*/{System.Runtime,System.Console,System.Collections,System.Runtime.Extensions,System.Private.CoreLib,System.IO,System.Diagnostics.Process,System.ComponentModel.Primitives,System.Memory,System.Linq,System.Text.Encoding.Extensions,netstandard}.dll; do
    [ -f "$f" ] && REFS="$REFS -r:$f"
done
# 환경음을 고르는 규칙(Systems/Rules)도 함께 본다. 코드 검사가 방금 만든 것이 있으면 그것을 쓴다
CORE="$CORE_DLL"
if [ -z "$CORE" ]; then
    CORE="$OUT/Dollcov.Core.dll"
    "$DOTNET" "$CSC" -nologo -langversion:9.0 -nostdlib -noconfig -optimize+ -debug- -nowarn:1701,1702 -r:"$D/NetStandard/ref/2.1.0/netstandard.dll" -target:library -out:"$CORE" $(find "$REPO/GAME/Assets/Systems/Rules" -name '*.cs')
fi
"$DOTNET" "$CSC" -nologo -langversion:9.0 -nostdlib -noconfig -optimize+ -debug- -nowarn:1701,1702 $REFS -r:"$CORE" -target:exe -out:"$OUT/SfxCheck.dll" \
  "$REPO/GAME/Assets/Systems/Common/SfxSynth.cs" "$REPO/GAME/Assets/Systems/Common/SfxSynth.Bank.cs" "$REPO/GAME/Assets/Systems/Common/SfxSynth.Ambience.cs" "$REPO/GAME/Assets/Systems/Common/SfxSynth.Space.cs" \
  "$REPO"/ETC/Tools/SfxCheck/*.cs
FW=$(ls "$(dirname "$DOTNET")"/shared/Microsoft.NETCore.App/ | head -1)
echo "{\"runtimeOptions\":{\"tfm\":\"net6.0\",\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"$FW\"}}}" > "$OUT/SfxCheck.runtimeconfig.json"
"$DOTNET" "$OUT/SfxCheck.dll" "$@"
