# 지도 작업 이어받기

지도 다듬기를 여러 작업 자리(세션)가 이어서 할 때 보는 문서다. **일을 넘기기 전에 맨 아래 "지금 상태"를 고쳐 쓴다.**

## 준비
```
bash ETC/Tools/mapwork/unity_libs.sh          # 유니티 라이브러리 (한 번만)
bash ETC/Tools/mapwork/check.sh               # 지도 그림 + 전체 검사, 1~2분. "실패 0" 이어야 올린다
```
- 그림: `/tmp/dollcov-map/mapview/<지도>.png` (1500칸 = 700m, x=(px-750)*0.4667, z=(750-py)*0.4667), 놓인 것 목록은 같은 이름의 `.txt`.
- 지도 이름: `factory residential woods resort downtown airfield marsh`. 설계도는 `GAME/Assets/Data/Maps/*Plan.cs`.
- 빈 자리 찾기: `mapwork/gaps.py` (가장 넓게 빈 곳을 큰 것부터), `mapwork/spot.py`, `mapwork/rect.py`. 사진 모으기: `mapwork/sheet.py`.
- `GAME/Assets` 에 새 파일을 더하면 `python3 ETC/Tools/gen_meta.py`.

## 한 차례의 흐름
1. 지도 그림과 화면을 보고 허전하거나 어색한 곳을 고른다 → 고친다 → `check.sh`.
2. 커밋하고 올린다. `claude/**` 에 `GAME` 이 바뀌어 올라가면 "게임 빌드"가 돌고(8~16분) 게시까지 저절로 된다. **새로 올리면 돌던 빌드가 취소되므로** 앞 빌드가 끝난 뒤 올린다. 기다리기: `mapwork/wait_build.sh <커밋>` 을 뒤에서 돌리고 그동안 다음 것을 만든다.
3. 게시되면 `mapwork/shots.sh <폴더> resort:green woods:retreat` 로 찍어 **눈으로 본다**. 자리 이름은 `ETC/Tools/web_screenshot.js` 의 `*_SPOTS` 에 더한다 (한 지도 안에서 이름이 겹치면 안 된다). 기록에 `(미리 지은 길)` 이 나오는지도 본다.
4. `quality-pass.md` 에 한 줄, 놀이하는 사람에게 보이는 것은 `ETC/Docs/Design/how-to-play.md` 에 적는다.

## 설계도 도우미 (`PlanKit`, `SceneKit`, `TownKit`)
- 건물 `Rooms, Big`, 바닥 `Parking, Court, Mark/Outline, Trail`, 물건 `Put, Scatter, Fill`, 전리품과 적 `Loot, Foe, ScatterCrates, ScatterEnemies, ScatterSpots`, 길가 `Walkways, StreetFurniture, LampsAlong, Curbside, Jam`, 동네 시설 `GasStation, FireStation, DriveIn, Stadium, Bandstand, SwimmingPool, Ballpark, WaterPlant, GravelYard, RidingArena, ForestHalt, Paddies, Boneyard`.
- 좁은 콘크리트 안길: `Create()` 앞쪽에서 `m.Roads.Add(new PlanRoad(x0, z0, x1, z1, false))`, 너비 약 3.5m. 비워 둘 곳은 `m.Keep`, 나무 없는 곳은 `m.NoTrees`.
- 물과 길: 둥근 호수 `Lake`(널마루·섬·비울 자리·얼음), 오솔길 `PathKit.Footpaths`(장소를 다 놓은 뒤, 바위 따위를 뿌리기 전에), 산책로 등과 의자 `Promenade`.
- 새 물건: `MapPlan.cs` 의 `PlanProp` 과 `PlanItem.SizeOf`, 모양은 `RaidPlan.Molds.cs` 의 `Shape` (바깥에 `wood, iron, paint, steel` 이름이 이미 있다). 높이 0 은 지나다닐 수 있음. 지붕은 `Roof` + `Occluder`.
- `MarkLook.Turf`, `MarkLook.Sand`: 둥근 잔디와 모래.

## 지켜야 할 것
- 빌드가 막 시작했을 때가 아니면 `GAME` 을 더 올리지 않는다. 빌드 중에 올려야 하면 커밋 제목 끝에 `[skip ci]` 를 붙인다: 새 빌드가 돌지 않으므로 도는 빌드도 취소되지 않고, 그 내용은 다음 차례의 빌드에 함께 들어간다. 뒤이어 올릴 것이 없으면 `gh api -X POST repos/megasunu/escape-from-dollcov/actions/workflows/build.yml/dispatches -f ref=<지금 가지>` 로 빌드만 돌린다.
- 촬영은 한 번에 지도 넷까지. 빌드를 기다린 뒤 이어 찍게 뒤에서 한 줄로 건다: `wait_build.sh <커밋> && shots.sh …`.
- 검사가 보는 것: 겹침, 벽, 걸어서 닿음, 탈출구(출발점마다 열린 것 3 + 조건 1, 90m 넘게), 정예 자리는 모든 출발점에서 52m 이상, 적 자리 수. 검사를 끄거나 느슨하게 해서 통과시키지 않는다.
- 고정 지도의 충돌체는 판 난수에 따라 달라지면 안 된다. 소품은 `Reseed` 로 물건마다 난수를 새로 시작한다.
- `MapPlan` 에 난수로 채우는 목록을 더하면 `MapPlan.Store.cs` 의 저장 목록에도 넣는다. 건물도 이제 담는다(작은 집을 난수로 놓는다). 빠뜨리면 검사는 통과해도 게임에서만 자리가 어긋나고, 촬영 기록에 `(길을 새로 지음` 이 나온다.
- **검사한 지도와 게임에 실린 지도가 같아야 한다.** 실수 끝자리가 달라 유니티 편집기에서 그린 설계도는 검사 프로그램의 것과 어긋난다. 그래서 빌드(`NavBake.DrawPlans`)가 검사와 같은 실행기로 `ETC/Tools/PlanDraw` 를 돌려 그린 것을 싣는다. 빌드 기록의 `길 <지도> 설계도 지문` 이 `check.sh` 가 보이는 지문과 같은지 본다 (`wait_build.sh` 가 보여 준다). "따로 그리지 못함" 이 나오면 고쳐야 한다.
- 물건 자리를 뿌리는 씨앗이 이어지므로 `Create()` 앞쪽을 고치면 뒤의 자리도 바뀐다. 고친 뒤에는 정예·출발점 거리 검사를 꼭 본다.

## 빌드와 촬영을 이어 거는 법 (세 번째 자리에서 쓴 방식)
- 빌드가 도는 동안 만든 것은 제목 끝에 `[skip ci]` 를 붙여 올려 둔다. 뒤에서 앞 빌드가 끝나기를 기다렸다가 위의 `dispatches` 로 다음 빌드를 걸고, `wait_build.sh` 와 `shots.sh` 를 이어 부른다. 촬영마다 `PORT` 를 다르게 준다.
- 문서와 도구만 고친 커밋은 빌드를 일으키지 않으므로 그냥 올려도 된다.
- 촬영과 검사를 겹쳐 돌리면 소리 합성 시간 검사가 넘칠 수 있다(`check.sh` 가 까닭을 보인다). 코드 탓으로 여기지도, 그냥 넘기지도 말고, 촬영이 끝난 뒤 다시 돌려 통과를 확인한다.
- 펼치는 지도 그림(`MapSheet`)은 엔진 없이 그려 볼 수 있다: `MapSheet.Paint(plan, 1400, 눈지도인지)` 를 부르는 짧은 콘솔 프로그램을 `Dollcov.Core.dll`, `Dollcov.Data.dll` 로 컴파일한다.

## 지금 상태 (2026-12-28, 여섯 번째 자리. 가지는 `claude/tender-newton-ept9zf` 로 옮겼다)
- 끝난 것은 `quality-pass.md` 끝부분에 차례대로 있다. 이번 자리의 큰 줄기: 딸린 마당(`YardKit`: `BackYard, HomeYard, PoolDeck, StoryPond, CabinYards`), 한 번씩만 나오는 새 장소(`SiteKit`: `FilmSet, CableStation, CargoCrash, CharcoalVillage, StandingStones, DriftedHomes, DeicingBay, DeconPost, SpecimenYard`), 차고와 시장의 속(`Use.Fire, Buses, Army, Plows, Bazaar`), 컨테이너 적치장.
- 새 도구: `mapwork/next_build.sh` (앞 빌드를 기다려 다음 빌드와 촬영을 잇는다), `mapwork/crop.py` (지도 그림에서 여러 곳을 잘라 모은다).
- 이 자리에서 더한 것: 작은 장소 열일곱(`StoryScenes`), 공장 마당 셋, 리조트 본관 안뜰·온천 마당·테니스장. 고친 큰 버그: 검사한 지도와 실린 지도가 달랐던 것, 항구 투광등이 켜지지 않던 것.
- 화면으로 본 것은 `quality-pass.md` 에서 "화면으로 확인" 을 찾는다.
- 돌등은 자리에 따라 넷에 하나가 꺼져 있다(`SmallFires`: (x*5 반올림)*7 + (z*5 반올림)*13 이 4로 나누어떨어지면 꺼짐). 꼭 켜져야 하는 등은 20cm 옮겨 피한다.
- 빈틈 채우기는 `DenseKit.Thicken(m, 씨앗, 구역 갈래, 작은 집, 집터, 담, 물건 더미, 네모)` 이고 `Create()` 의 맨 끝(`Landmarks` 앞)에 있다. 더 비우거나 채우려면 이 수만 고친다. 비워 둘 곳은 `Keep` 이나 `NoTrees` 로 막거나 네모를 나눈다(비행장 활주로).
- 밤은 `HOUR=21`, 날씨는 `WEATHER=Rain` 을 앞에 붙여 찍는다.
- 길잡이 장소는 `PlanKit.Landmarks` 에 이름을 더해야 전체 지도에 보인다. 이름표가 포장 바닥이나 `Keep` 안의 길 위에 있으면 이미 길에 닿은 것으로 보아 오솔길이 나지 않으니, 마당 밖 풀밭에 둔다.
- 건물 이름을 바꾸면 방 배치의 씨앗도 바뀐다. 방의 새 배치는 `BuildingKit.Row` 에 `look` 을 더하고 `Looks` 의 수를 올린다. 작은 장소의 물건은 적어 둔 자리 크기 밖으로 나가면 안 되고, 한가운데가 트여야 하는 곳은 `m.NoTrees` 를 넣는다.
- `gaps.py` 가 주거 구역 (60, -56) 을 비었다고 하지만 구조 대상과 적의 정해진 자리라 비워 둔다. 옛 구역(±75) 은 새 장소를 놓기 전에 정해진 자리를 본다.
- 촬영: 저장을 떠 둔 `save_<포트>.json` 이 있으면 준비를 건너뛰어 세 지도에 2분 남짓이다 (첫 촬영만 4분 남짓). 검사와 겹치면 검사가 세 배쯤 느려지고 소리 합성 시간 검사가 넘치니 따로 돌린다. 이름 없는 자리는 `@x_z`.
- 확인하지 못한 것: 떠돌이 분대가 110m 밖에서 시작하게 고친 뒤 일찍 당하는 일이 줄었는지, 그리기 속도(`perf`).
- 하지 않기로 한 것: 큰 흙길을 굽이치게 하는 일 (길을 토막 천여 개로 쪼개야 해서 무겁다).
- 다음에 할 것
  - 비행장 눈보라의 밤에 허물어진 집터의 담은 아직 꽤 어둡다(@-87_-166). 더 밝히려면 `SceneLighting` 의 `s_SnowNightEquator`.
