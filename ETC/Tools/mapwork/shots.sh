#!/bin/bash
# 사용: shots.sh <결과 폴더> 지도:자리,자리 …   게시된 브라우저판을 받아 지도마다 나란히 찍는다 (한꺼번에 셋씩 차례로, 지도마다 자리 둘까지. 3~4분. 두 번째부터는 저장을 떠 둔 것으로 준비를 건너뛴다)
# 지도마다 길 기록도 보인다: "(미리 지은 길)" 이 나와야 한다. 자리 이름은 web_screenshot.js 의 *_SPOTS, 이름 없는 자리는 @x_z.
cd "$(dirname "$0")/../../.."; R=$(realpath -m "$1"); shift; P=${PORT:-8790}; mkdir -p "$R"
git fetch -q origin gh-pages; H=$(git rev-parse --short FETCH_HEAD); W=${MAP_OUT:-/tmp/dollcov-map}/web_$H
git log -1 --format='게시판: %s' FETCH_HEAD
[ -d "$W" ] || { mkdir -p "$W"; git archive FETCH_HEAD | tar -x -C "$W"; }
python3 -m http.server $P --bind 127.0.0.1 --directory "$W" >/dev/null 2>&1 & SRV=$!; trap 'kill $SRV' EXIT; sleep 1
export GAME_URL=http://127.0.0.1:$P/index.html WEATHER=${WEATHER:-Clear} SAVE=${MAP_OUT:-/tmp/dollcov-map}/save_$P.json; J=()
for a in "$@"; do f=${a%%:*}; SPOTS=${a#*:} timeout 290 node ETC/Tools/web_screenshot.js "$R/$f" "$f" > "$R/$f.log" 2>&1 & J+=($!); [ ${#J[@]} -lt ${AT_ONCE:-3} ] || { wait "${J[@]}"; J=(); }; done; [ ${#J[@]} -eq 0 ] || wait "${J[@]}"   # 빈 채로 wait 하면 서버까지 기다려 끝나지 않는다
for a in "$@"; do f=${a%%:*}; echo "$f: $(grep -o '(길을 새로.*자리 기록[^)]*)\|(미리 지은 길)' "$R/$f.log" | cut -c1-260 | tr '\n' ' ') $(grep -i '게임 오류' "$R/$f.log" | head -3)"; done
