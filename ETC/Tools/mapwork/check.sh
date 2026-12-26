#!/bin/bash
# 지도 그림 일곱 장과 전체 코드 검사를 함께 돌리고, 실패를 까닭별로 모아 보인다 (1~2분).
# 그림과 목록: $MAP_OUT/mapview/<지도>.png, .txt
cd "$(dirname "$0")/../../.."; T=ETC/Tools/mapwork
export UNITY_DATA=${UNITY_DATA:-~/unity/Editor/Data} MAP_OUT=${MAP_OUT:-/tmp/dollcov-map}; export OUT_DIR=$MAP_OUT; mkdir -p "$OUT_DIR"; L=$OUT_DIR/check.log
rm -f "$OUT_DIR/data.ready"; bash ETC/Tools/compile_check.sh > "$L" 2>&1 & C=$!
until [ -f "$OUT_DIR/data.ready" ] || ! kill -0 $C 2>/dev/null; do sleep 0.2; done
[ -f "$OUT_DIR/data.ready" ] && (DLLS=$OUT_DIR bash ETC/Tools/map_view.sh 2>&1 | grep "rror\|건물") &
wait $C; R=$?; wait
grep "error\|통과" "$L" | sort -u | cut -c1-200 | head -20
grep 실패: "$L" | cut -c1-120 | head -50
grep 실패: "$L" | python3 $T/why.py "$OUT_DIR/mapview" | head -40
# 실패가 조용히 묻히지 않게: 종료 번호와 소리 검사의 까닭까지 보인다 (소리 합성 시간은 촬영과 겹쳐 돌리면 넘칠 수 있으니 따로 다시 잰다)
[ $R = 0 ] || { echo "검사가 실패로 끝남 (종료 $R)"; grep "오래 걸림\|검사 실패" "$L"; }
exit $R
