#!/bin/bash
# 적 인형의 차림새를 게임 빌드 없이 지어 그려 본다 (게임 코드를 그대로 컴파일하고 엔진만 흉내 낸다. 그리는 횟수와 면 수, 짓는 시간도 적는다).
# 사용법: bash ETC/Tools/doll_view.sh <보기,보기> <인형> [인형 ...]      그림: $OUT_DIR/dollview/<보기>.png
#   보기: front back left right angle angleback game gameback head headback headside chest chestback chestside feet feetback
#   인형: 지도:갈래:씨앗:자세:총:방어구:초   (뒤는 비워도 된다. 예: marsh:sniper:3:aim  airfield:soldier:2:sit  factory:elite)
#     갈래 soldier rusher sniper elite boss bomber   자세 stand aim crouch crouchaim walk run heal sit work fall fallback fallside
#     방어구는 병사만: 머리·몸통·신발 등급을 잇따라 (예: 110 은 머리 1, 몸통 1, 신발 없음)
#   주인공과 동료: me:몸:씨앗:자세:총:걸친 물건:초   (예: me:default:1:walk:wpn_ar_t2:bag_small+arm_body_t2+arm_head_t2+arm_feet_t2)
#     몸은 default, 완성형 외형 이름표, r숫자(무작위 몸), 또는 부위=모양/수치=값/머리 장식 을 / 로 이은 것 (예: hair_back=long/chest.size=1.2/head_ribbon)
#     걸친 물건은 + 로 잇는다. bag_big 은 모드가 더할 만한 큰 배낭
#     한 번에 스물다섯까지 (더 많으면 그리는 브라우저의 메모리가 모자란다)
#   환경 변수: W H COLS(한 줄에 몇) DIST(멀리서 본 배율. 예: 8)   NOBUILD=1 이면 다시 컴파일하지 않는다
set -e
REPO="$(cd "$(dirname "$0")/../.." && pwd)"; A="$REPO/GAME/Assets/Systems"
D="${UNITY_DATA:-$HOME/unity/Editor/Data}"; OUT="${OUT_DIR:-/tmp/dollcov-build}/dollview"; mkdir -p "$OUT"
CSC="$D/NetCoreRuntime/dotnet $D/DotNetSdkRoslyn/csc.dll -nologo -langversion:9.0 -nostdlib -noconfig -debug- -optimize+ -nowarn:0108,0649,0169,0414,0660,0661 -r:$D/NetStandard/ref/2.1.0/netstandard.dll"
if [ -z "$NOBUILD" ]; then
  $CSC -target:library -out:"$OUT/Dollcov.Core.dll" $(find "$A/Rules" -name '*.cs')
  $CSC -target:library -out:"$OUT/Dollcov.Data.dll" -r:"$OUT/Dollcov.Core.dll" $(find "$REPO/GAME/Assets/Data" -name '*.cs')
  $CSC -target:exe -out:"$OUT/DollView.dll" -r:"$OUT/Dollcov.Core.dll" -r:"$OUT/Dollcov.Data.dll" "$REPO"/ETC/Tools/DollView/*.cs \
    "$A"/Actors/Doll*.cs "$A/Actors/GearView.cs" "$A/Actors/AvatarLibrary.cs" "$A/Actors/Hitbox.cs" "$A/Common/Mats.cs" "$A/Common/MeshKit.cs" "$A/Common/FacePaint.cs"
  echo '{"runtimeOptions":{"tfm":"net6.0","framework":{"name":"Microsoft.NETCore.App","version":"6.0.0"}}}' > "$OUT/DollView.runtimeconfig.json"
fi
V=$1; shift; export AVATARS="$REPO/GAME/Assets/Art/Avatars/Resources"
"$D/NetCoreRuntime/dotnet" "$OUT/DollView.dll" "$OUT" "$@"
node "$REPO/ETC/Tools/DollView/view.js" "$OUT" "$V"
echo "그림: $OUT"
