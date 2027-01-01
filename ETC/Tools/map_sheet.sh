#!/bin/bash
# 출격 지도 화면(M)의 밑그림과 이름 자리를 빌드 없이 그림으로 본다 (일곱 지도, 1분쯤). 그리는 데 걸린 시간과 적지 못한 이름도 나온다.
# 사용법: UNITY_DATA=<편집기 Data 폴더> bash ETC/Tools/map_sheet.sh <결과 폴더> [한 변 화소=880] [배율=1] [글자 크기=17]
# check.sh 를 돌린 뒤라면 DLLS=$MAP_OUT 을 주어 컴파일을 건너뛴다.
set -e
REPO="$(cd "$(dirname "$0")/../.." && pwd)"; D="${UNITY_DATA:-$HOME/unity/Editor/Data}"; R=$(realpath -m "$1"); W="$R/work"; mkdir -p "$W"
CSC="$D/NetCoreRuntime/dotnet $D/DotNetSdkRoslyn/csc.dll -nologo -langversion:9.0 -nostdlib -noconfig -debug- -optimize+ -r:$D/NetStandard/ref/2.1.0/netstandard.dll"
if [ -n "$DLLS" ]; then cp "$DLLS/Dollcov.Core.dll" "$DLLS/Dollcov.Data.dll" "$W/"; else
$CSC -target:library -out:"$W/Dollcov.Core.dll" $(find "$REPO/GAME/Assets/Systems/Rules" -name '*.cs')
$CSC -target:library -out:"$W/Dollcov.Data.dll" -r:"$W/Dollcov.Core.dll" $(find "$REPO/GAME/Assets/Data" -name '*.cs'); fi
$CSC -target:exe -out:"$W/MapSheetView.dll" -r:"$W/Dollcov.Core.dll" -r:"$W/Dollcov.Data.dll" "$REPO/ETC/Tools/MapSheetView/Program.cs"
echo '{"runtimeOptions":{"tfm":"net6.0","framework":{"name":"Microsoft.NETCore.App","version":"6.0.0"}}}' > "$W/MapSheetView.runtimeconfig.json"
"$D/NetCoreRuntime/dotnet" "$W/MapSheetView.dll" "$W" "${2:-880}" "${3:-1}" "${4:-17}"
python3 "$REPO/ETC/Tools/map_sheet.py" "$W" "$R"
