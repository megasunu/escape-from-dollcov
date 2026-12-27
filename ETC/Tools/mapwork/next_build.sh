#!/bin/bash
# 사용: next_build.sh <앞 빌드 커밋 7자리> <결과 폴더> 지도:자리,자리 …
# 앞 빌드가 끝나기를 기다려 지금 브랜치 끝으로 빌드를 걸고, 끝나면 이어서 찍는다 (뒤에서 돌린다. 20분 남짓). 도는 촬영이 있으면 그것부터 기다린다.
cd "$(dirname "$0")/../../.."; T=ETC/Tools/mapwork; B=claude/ecstatic-euler-4dpf76; R=repos/megasunu/escape-from-dollcov/actions; prev=$1; shift
bash $T/wait_build.sh "$prev" 2>/dev/null | head -1
H=$(git ls-remote origin $B | cut -c1-7); gh api -X POST $R/workflows/build.yml/dispatches -f ref=$B && echo "새 빌드 $H"; sleep 20
bash $T/wait_build.sh "$H" 2>/dev/null
while pgrep -f web_screenshot.js >/dev/null; do sleep 5; done
bash $T/shots.sh "$@"
