# 개발용 도구 사용법

모든 도구는 `ETC/Tools` 에 있고 저장소 맨 위 폴더에서 실행한다.

## 코드 검사 `compile_check.sh`
```
UNITY_DATA=<유니티 편집기 Data 폴더> OUT_DIR=<임시 폴더> bash ETC/Tools/compile_check.sh
```
- 유니티를 켜지 않고 편집기에 들어 있는 컴파일러로 6단계를 돈다: 규칙(Core) → 자료(Data) → 게임 → 편집기 → 규칙 검사(`ETC/Tools/CoreTests`, 끝에 `통과 N, 실패 0`) → 효과음 합성 검사.
- 프로젝트가 켜지 않은 엔진 모듈은 빼고 컴파일하므로, 실제 빌드에 없는 기능을 쓰면 여기서 걸린다.
- `OUT_DIR` 를 안 주면 `/tmp/dollcov-build` 에 만든다. 제출 전에 반드시 통과시킨다 (저장소의 코드 검사도 같은 것을 돈다).

## 경제 모의 계산 `economy_sim.sh`

```bash
UNITY_DATA=<유니티 편집기 Data 폴더> OUT_DIR=<임시 폴더> bash ETC/Tools/economy_sim.sh
```

게임 규칙과 자료를 그대로 불러와 표로 보인다 (10초쯤): 상인에게 사서 되팔기, 제작법마다 재료값과 결과값(처음 → 모든 보너스를 받았을 때),
상자 종류별 평균 판매가, 시설·방·임무·일일 의뢰의 돈과 경험치. 값을 바꾼 뒤 `★`(사서 만들어 되팔면 이득)나 `허점` 줄이 없는지 본다.
같은 허점은 코드 검사의 규칙 검사(`MoneyLoopTests`)에서도 걸린다.

## 효과음 검사 `sfx_check.sh`
```
UNITY_DATA=<편집기 Data 폴더> bash ETC/Tools/sfx_check.sh [WAV 저장 폴더]
```
- 엔진 없이 `Systems/Common/SfxSynth*.cs` 의 모든 소리를 만들어 크기·깨짐·직류·반복 이음매·길이를 숫자로 검사한다 (코드 검사 6단계와 같음). 시작과 끝의 튐, 이어 붙인 자리의 꺾임과 크기 차이도 본다.
- 모든 지도·낮밤·날씨·실내의 환경음 묶음(`Rules/Progress/AmbienceRules.cs`)을 그대로 섞어, 10m 밖 적의 발소리와 120m 밖 총소리가 바탕에 묻히지 않는지 잰다. 바탕을 키우거나 새로 더하면 여기서 걸린다.
- 폴더를 주면 모든 소리를 WAV 로 내보내므로 귀로 들어 볼 수 있다.

## `.meta` 파일 만들기 `gen_meta.py`
```
python3 ETC/Tools/gen_meta.py
```
- `GAME/Assets` 아래 `.meta` 가 없는 파일·폴더에 경로로 계산한 고정 식별자를 가진 `.meta` 를 만든다 (몇 번 돌려도 같음). 코드·셰이더·글 파일만 만들고 그 밖의 파일은 유니티에 맡긴다.
- 새 파일을 만들면 돌리고 `.meta` 를 함께 제출한다.

## 브라우저판 화면 찍기 `web_screenshot.js`
브라우저판을 이 컴퓨터에서 띄워 정해진 순서대로 누르고 찍는다 (playwright 의 chromium, 소프트웨어 그리기).
```
git fetch origin gh-pages && mkdir -p <web 폴더> && git archive FETCH_HEAD | tar -x -C <web 폴더>
python3 -m http.server 8765 --bind 127.0.0.1 --directory <web 폴더> &
node ETC/Tools/web_screenshot.js <사진 저장 폴더> [순서] [앞에서 몇 단계만]
```
- 끝에 브라우저 기록 가운데 오류만 모아 찍는다 (없으면 `게임 오류 기록 없음`).
- 환경 변수: `GAME_URL`(기본 `http://127.0.0.1:8765/index.html`), `SCALE=2`(두 배 해상도), `PERF_MAPS=0,2`(perf 에서 잴 지도 번호), `PERF_MAP=n`(perfx 의 지도 번호). 지도 번호: 0 공업 항만 지구, 1 주거 구역, 2 숲, 3 리조트, 4 도심지.
- 좌표는 가로 1600 사진 기준이다. 사진을 보고 단추 자리를 골라 단계 목록을 고치면 된다.
- 순서 (주지 않으면 기본: 시작 화면 → 은신처 → 공장 출격 → 가방·정조준·걷기):

| 순서 | 하는 일 |
|---|---|
| `final` | 시작 화면, 은신처 탭 8개, 지도 고르기, 지도 다섯 곳마다 출격 장면·멀리 보기·짧은 교전 (마무리 점검용) |
| `ui` | 창고 빠른 이동, 여러 탭, 다친 상태의 출격 화면, 출격 중 가방 |
| `room` | 시작 화면·은신처 탭·외형 얼굴·걸어 다니기를 화질 높음·낮음으로 |
| `avatars` | 캐릭터 고르기: 무료 외형 9종 전신·얼굴, 총 든 모습, 은신처 걷기 |
| `looks` `skin` `hair` `hairs` `scroll` | 외형 꾸미기, 피부 층, 무작위 머리, 뒷머리 모양별, 꾸미기 칸 내리기 |
| `pose` `walk` `aim` | 캐릭터 자세(서기·걷기·달리기·겨누기·웅크리기), 걸어 다니는 은신처, 긴 총 겨누는 팔 |
| `furnish` | 걸어 다니는 은신처 1층 방을 되찾고 가구를 놓은 뒤 방 네 곳을 멀리·가까이 찍기 (저장 파일이 바뀐다) |
| `stations` | 걸어 다니는 은신처의 시설 11곳을 한 곳씩, 마지막에 전시실 유물을 가까이 찍기. 시설 단계는 환경 변수 `STATION_LEVEL`(기본 5) (저장 파일이 바뀐다) |
| `fight` `boom` | 적을 세워 맞히고 쓰러뜨리기·벽 쏘기·폭발, 느린 화면 폭발 |
| `impacts` | 재질마다 세운 상자 때리기, 창문의 금과 깨짐, 폭발, 흔들리는 빨래·마네킹·표지판·허수아비 (`IMPACT_MAP` 지도 번호, `IMPACT_AT` 자리, `HOUR`, `WEATHER`) |
| `tactics` | 적 분대의 엄폐·옆돌기·숨어서 재장전·후퇴·치료 (적 머리 위에 행동 글자) |
| `scopes` | 총과 조준경을 바꿔 가며 1인칭 정조준 화면, 사격 반동, 시선 돌리기, 원래 시점으로 돌아오기 |
| `industry` `hospital` `port` | 공업 항만 지구의 새 구역·인형 병원·항구: 출발 장면, 지도 화면(전체·확대), 장소마다 찍기 |
| `factory` | 공업 항만 지구의 공장지대: 장소 18곳. `SPOTS=kiln,yard` 처럼 고르면 그곳만 |
| `residential` | 폐쇄 주거 구역: 출발 장면, 지도 화면, 장소 24곳 (`SPOTS` 도 됨) |
| `woods` | 안개 숲 연구소: 출발 장면, 지도 화면, 장소 23곳 (`SPOTS` 도 됨. `AIM=1` 이면 장소마다 정조준 화면도 찍음, 다른 지도도 같음) |
| `day` | 한자리에서 시각만 바꿔 새벽부터 한밤까지 찍기 (`DAY_MAP` 지도 번호, `DAY_AT` 자리, `HOURS=18.8,21` 시각) |
| `resort` `downtown` `airfield` | 산속 리조트 19곳, 도심지 22곳, 눈 덮인 고원 비행장 23곳 (`SPOTS` 도 됨) |
| `nature` | 까마귀 떼가 앉은 모습과 날아오르는 모습, 비 오는 날 번개가 번쩍인 순간 |
| `marsh` | 가라앉은 습지 16곳 (`SPOTS` 도 됨). 모든 지도에서 `WEATHER=Rain`(Clear·Cloudy·Fog·Rain·Blizzard)과 `HOUR=21` 로 날씨와 시각을 정해 찍는다 |
| `sound` | 화면 대신 소리 점검: 소리 시작 수·출력 최대 크기·깨짐을 단계마다 적음 |
| `load` | 출격할 때 화면이 멈춘 시간과 단계별 짓는 시간 (`LOAD_MAP` 지도 번호). 게임 안에서는 출격할 때마다 콘솔에 "출격 준비" 한 줄로 남는다 |
| `perf` `perfx` `perfh` | 지도·화질별 프레임 시간, 출격·은신처에서 그리기 항목(그림자·다중 표본·조명·소품 등)을 하나씩 끄며 잰 비용 |
| `perfs` | 출격(화질 보통)에서 해 그림자의 단계 나눔·지도 크기·딱딱한 그림자·거리·물체별 그림자를 바꿔 가며 잰 비용, 그림자 드리우는 것 세기 |

- 단계 종류: `click` `cclick`(Ctrl+클릭) `move` `drag` `key`(누른 채 기다림) `press` `kdown`/`kup` `rdown`/`rup`/`rhold`(우클릭) `zoom`(휠, 양수는 가까이) `wait` `shot` `burst`(쏘면서 여러 장) `reload`(처음부터 다시 불러오기) `xp`(브라우저 저장소의 경험치를 올려 모든 지도 열기) `fps`(프레임 간격 재기) `mark`(소리 기록).
- 개발용 게임 함수 (`돌코프 게임` 물체에 SendMessage): `station`→`TestStation`("단계,번호", 번호가 음수면 전시실), `spawn`→`TestSpawnEnemy`(화면 비율 자리에 적, 셋째 값 `교전`이면 주인공이 다치지 않고 그 적을 저절로 겨눔), `squad`→`TestSquad`(분대와 낮은 상자·높은 벽), `wall`→`TestWall`, `blast`→`TestBlast`, `impact`→`TestImpact`("재질" 또는 "창문·빨래·마네킹·표지판·허수아비,발 수"), `slow`→`TestTimeScale`(느린 화면), `hurt`→`TestHurt`, `equip`→`TestEquip`(1번 칸에 "총,부착물…"을 들림), `gfx`→`TestGraphics`(화질 0·1·2), `tp`→`TestTeleport`, `toggle`→`TestToggle`(그리기 항목 끄고 켜기; `cascades=N`·`sdist=N`·`sres=N`·`shard`·`cast:이름=0`·`casters` 로 해 그림자 손보기), `life`→`TestLife`(걷는 은신처의 동료를 `sit`·`work`·`out` 으로 앉히거나 시설을 만지게 하거나 복도로 내보냄, 둘째 값은 번호), `furnish`→`TestFurnish`(걷는 은신처 1층 방에 가구를 놓고 그 번호 방 문 안쪽에 섬). 도구가 첫 화면 문서를 고쳐 유니티 인스턴스를 붙잡아 두므로 쓸 수 있다.
- 출격 도중 `reload` 를 하면 게임 규칙대로 가져간 장비를 잃는다. 그래서 다음 출격 전에 창고 첫 칸 물건을 다시 장착하고, 무기가 없으면 '그래도 출격'을 누른다.

## 그 밖의 도구
- `CoreTests/`: 규칙 검사 원본 (코드 검사 5단계에서 돈다). `SfxCheck/`: 효과음 검사 원본.
- `avatar_import.py`: 무료 배포 캐릭터(VRM 0.x)를 완성형 외형 묶음으로 굽는다. 새 외형을 더하려면 이 파일의 `AVATARS` 와 `GAME/Assets/Data/Appearance/BaseAvatars.cs` 에 한 줄씩 더하고, 작은 그림(`Avatar_<이름>_thumb.bytes`, 192×240 JPG)을 함께 넣은 뒤 출처를 `asset-credits.md` 에 적는다.
- `body_import.py` `bone_import.py` `hair_*.py` `skin_paint.py` 등: 몸·뼈·머리카락·피부 자료를 만들거나 옮기는 도구. 쓰는 법은 각 파일 머리 주석과 `ETC/Tools/bodyview/README.md` 를 본다.

## 미리 짓는 길찾기 바닥

- 빌드할 때마다 `Systems/Editor/NavBake.cs` 가 고정 지도의 길찾기 바닥을 지어 `Assets/Baked` 에 넣는다 (저장소에는 넣지 않음. 편집기 메뉴 "돌코프/길찾기 바닥 미리 짓기"로도 만든다).
- 출격할 때 `NavPrint` 지형표로 지형이 빌드 때와 같은지 대조한다. 같으면 그대로 쓰고(콘솔의 "출격 준비" 줄에 "미리 지은 길"), 다르거나 자료가 없으면 실행 중에 짓는다("길을 새로 지음"과 다른 구역).
- 지도를 고쳐도 따로 할 일은 없다. 다만 고정 지도의 충돌체는 판 난수(`m_Rng`)에 따라 달라지면 안 되고, 난수를 뽑는 반복문의 끝을 딱 떨어지는 소수로 재면 안 된다 (빌드 기계와 브라우저의 끝자리 차이로 반복 수가 갈린다). 빌드 때 판 여덟 개를 지어 견주고, 다르면 경고를 남기고 그 지도는 넣지 않는다.

## 미리 지은 길이 쓰이는지 확인하기

`web_screenshot.js` 기록에 `(미리 지은 길)` 이 나오면 구운 바닥을 쓴 것이고, `(길을 새로 지음: …)` 이 나오면 지형이 빌드 때와 달라 버린 것이다(판마다 2~3초를 더 기다린다).
소품 자리의 겹침 검사는 기계마다 답이 갈릴 수 있어, 빌드할 때의 판정을 `Nav/<지도>_spots.bytes` 에 적어 두고 게임이 그대로 읽는다(`SpotTape.cs`). 괄호 안의 "자리 기록" 이 어긋났다고 나오면 판정 순서가 난수나 시간에 따라 달라지는 곳이 생긴 것이다.
설계도도 마찬가지다. 흩뿌리는 물건과 나무의 자리는 실수 끝자리에 따라 갈릴 수 있어, 빌드할 때 그린 설계도를 `Nav/<지도>_plan.bytes` 로 저장하고 게임이 읽는다(`MapPlan.Store.cs`). 편집기에서는 읽지 않는다. `MapPlan` 에 난수로 채우는 목록을 새로 더하면 저장 목록에도 넣어야 한다.

## 지도 작업 도구 `mapwork/`

라이브러리 받기(`unity_libs.sh`), 그림과 검사 한 번에(`check.sh`), 빌드 기다리기(`wait_build.sh`), 게시판 받아 찍기(`shots.sh`), 빈 자리 찾기(`spot.py`, `rect.py`), 사진 모으기(`sheet.py`). 쓰는 순서는 `ETC/Docs/Plan/map-handoff.md` 에 있다.
