#!/bin/bash
# 지도 그림 일곱 장과 전체 코드 검사를 함께 돌리고, 실패를 까닭별로 모아 보인다 (1~2분).
# 그림과 목록: $MAP_OUT/mapview/<지도>.png, .txt
cd "$(dirname "$0")/../../.."; T=ETC/Tools/mapwork
export UNITY_DATA=${UNITY_DATA:-~/unity/Editor/Data} MAP_OUT=${MAP_OUT:-/tmp/dollcov-map}; export OUT_DIR=$MAP_OUT; mkdir -p "$OUT_DIR"; L=$OUT_DIR/check.log
(bash ETC/Tools/map_view.sh 2>&1 | grep "error\|건물") &
bash ETC/Tools/compile_check.sh > "$L" 2>&1 & wait
grep "error\|통과" "$L" | sort -u | cut -c1-200 | head -20
grep 실패: "$L" | cut -c1-120 | head -50
grep 실패: "$L" | python3 $T/why.py "$OUT_DIR/mapview" | head -40
