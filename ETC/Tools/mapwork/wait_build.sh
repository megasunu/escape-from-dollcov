#!/bin/bash
# 사용: wait_build.sh <커밋 앞 7자리>  그 커밋의 "게임 빌드" 가 끝나기를 기다렸다가 결과를 보인다 (8~16분. 뒤에서 돌린다)
R=repos/megasunu/escape-from-dollcov/actions; h=$1
for i in $(seq 90); do
 r=$(gh api "$R/runs?per_page=10" -q '.workflow_runs[]|select(.name=="게임 빌드" and (.head_sha|startswith("'$h'")))|(.id|tostring)+" "+.status+" "+(.conclusion//"")')
 case "$r" in *completed*) break;; esac; sleep 15; done
echo "$r"; id=${r%% *}
gh api $R/runs/$id/jobs -q '.jobs[]|(.id|tostring)+" "+.name+" "+(.conclusion//"")' | tee /dev/stderr | while read j n; do gh api $R/jobs/$j/logs | grep "돌코프 빌드\] \(길\|결과\)\|error CS\|exit code 1" | cut -c30-200; done
