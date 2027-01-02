#!/bin/bash
# 눈높이의 하늘을 게임 빌드 없이 그려 본다 (Dollcov/Horizon 의 셈을 옮긴 것. 창고 셋은 60, 100, 140미터 앞).
# 사용법: UNITY_DATA=<편집기 Data 폴더> [OUT_DIR=<만들 곳>] bash ETC/Tools/sky_view.sh [지도:날씨:시각 ...]
#   지도: Factory Marsh Snow   날씨: Clear Cloudy Rain   구름이 하늘(높이 5도 위)을 덮는 몫도 적는다
set -e
REPO="$(cd "$(dirname "$0")/../.." && pwd)"
D="${UNITY_DATA:-$HOME/unity/Editor/Data}"
OUT="${OUT_DIR:-/tmp/dollcov-build}/skyview"
mkdir -p "$OUT"
CSC="$D/NetCoreRuntime/dotnet $D/DotNetSdkRoslyn/csc.dll -nologo -langversion:9.0 -nostdlib -noconfig -debug- -optimize+ -r:$D/NetStandard/ref/2.1.0/netstandard.dll"
$CSC -target:library -out:"$OUT/Dollcov.Core.dll" $(find "$REPO/GAME/Assets/Systems/Rules" -name '*.cs')
$CSC -target:exe -out:"$OUT/SkyView.dll" -r:"$OUT/Dollcov.Core.dll" "$REPO/ETC/Tools/SkyView/Program.cs"
echo '{"runtimeOptions":{"tfm":"net6.0","framework":{"name":"Microsoft.NETCore.App","version":"6.0.0"}}}' > "$OUT/SkyView.runtimeconfig.json"
[ $# -gt 0 ] || set -- Factory:Clear:12 Factory:Cloudy:12 Factory:Rain:12 Factory:Clear:6 Factory:Clear:18.7 Factory:Cloudy:18.7 Marsh:Clear:12 Snow:Clear:12
"$D/NetCoreRuntime/dotnet" "$OUT/SkyView.dll" "$OUT" "$@"
python3 - "$OUT" "$@" <<'P'
import sys
from PIL import Image
o, names = sys.argv[1], sys.argv[2:]
ims = [Image.open(f"{o}/{n.replace(':', '-')}.ppm") for n in names]
w, h = ims[0].size
sheet = Image.new("RGB", (w * 2, h * ((len(ims) + 1) // 2)))
for i, im in enumerate(ims): sheet.paste(im, (i % 2 * w, i // 2 * h))
sheet.save(o + "/sheet.png")
P
echo "그림: $OUT/sheet.png (왼쪽에서 오른쪽, 위에서 아래로 적은 차례)"
