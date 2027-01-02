# 나눠서 하는 작업 목록 (2026-12-30)

세션 하나가 작업 하나를 맡는다. 합치기, 빌드, 게시는 모으는 세션(가지 `claude/tender-newton-ept9zf`)이 한 번에 한다.

| 번호 | 작업 | 주로 고치는 곳 | 가지 |
|---|---|---|---|
| 1 | 걷는 은신처의 시설과 유물을 단색 상자 대신 질감 있는 모양으로 | `World/HideoutProps*.cs` | `claude/task-1-hideout-props` |
| 2 | 은신처의 동료가 방 안을 돌아다니게 | `World/HideoutWalk.cs`, 새 파일, 규칙 | `claude/task-2-companion-walk` |
| 3 | 은신처 화면의 방 배경에 거처 등급과 꾸민 가구 반영 | `World/HideoutRoom.cs` | `claude/task-3-hideout-room` |
| 4 | 적의 전투: 돌린 건물 모서리의 엄폐, 동료 사선을 피하는 옆돌기 | `Actors/EnemyAI*.cs`, `Rules/Enemies` | `claude/task-4-enemy-tactics` |
| 5 | 적의 치료 동작에 붕대 같은 물건과 두 손 동작 | `Actors/DollVisual.Pose.cs` 둘레 | `claude/task-5-heal-pose` |
| 6 | 소리: 실내 울림과 앞뒤 위치감 | `Common/Sfx*.cs` | `claude/task-6-sound-space` |
| 7 | 출격 준비 시간과 그리기 부담 줄이기 (도심지, 습지 먼저) | `World/RaidWorld.cs`, `RaidPlan*.cs`, `Common/MeshBatch.cs` | `claude/task-7-raid-speed` |
| 8 | 촘촘해진 지도의 밤·비·눈보라 확인과 나머지 네 지도 속도 재기, 찾은 흠 고치기 | `Data/Maps/*.cs` | `claude/task-8-map-check` |

상태: 1~6번과 8번은 합쳤다(1번은 이미 끝나 있던 일이라 예비 모양만 고쳤다). 7번도 합쳤다.

## 둘째 묶음
| 번호 | 작업 | 주로 고치는 곳 | 가지 |
|---|---|---|---|
| 9 | 은신처를 걸어 다니며 가구 옮기기 | `World/HideoutWalk.cs`, 새 파일, 규칙 | `claude/task-9-move-furniture` |
| 10 | 긴 총을 겨눌 때 접히는 팔꿈치 | `Actors/DollVisual.Pose.cs` 둘레 | `claude/task-10-aim-elbow` |

상태: 9번과 10번도 합쳤다.

## 셋째 묶음: 지도를 더 자세하게 (2027-01-01)
| 번호 | 작업 | 주로 고치는 곳 | 가지 |
|---|---|---|---|
| 11 | 단조로운 들판과 길가 꾸미기 | 새 파일 `World/RaidFields.cs`, `World/RaidMeadow.cs`, `World/RaidPlan.Streets.cs` | `claude/task-11-fields` |
| 12 | 큰 건물(130제곱미터 넘는 것) 안 꾸미기 | `Data/Maps/BuildingKit*.cs`, `Data/Maps/*Plan.cs` | `claude/task-12-big-interiors` |
| 13 | 새 꾸밈의 밤과 날씨 확인, 어두운 집터와 빠진 문등 | `Common/SceneLighting` 둘레, `World/SmallFires` 둘레 | `claude/task-13-night-detail` |
| 14 | 나머지 다섯 지도의 속도 재기, 살림 늘어놓는 시간 줄이기 | `World/RaidClutter.cs`, `Common/MeshBatch.cs` | `claude/task-14-clutter-speed` |

고를 거리가 생기면 사용자에게 묻지 않고 모두 여기에 적어 세션을 나눠 진행한다(사용자의 지시).

상태: 11~13번은 합쳐 게시했다.

## 넷째 묶음 (2027-01-02)
| 번호 | 작업 | 주로 고치는 곳 | 가지 |
|---|---|---|---|
| 15 | 걷는 은신처의 동료가 의자에 앉고 시설을 만지고 복도로 나가게 | `World/HideoutWalk*.cs`, `Rules/Progress/CompanionRoam.cs` | `claude/task-15-companion-life` |
| 16 | 맞을 때·겨눌 때·쓰러질 때의 표정 | `Actors/DollVisual*.cs` 의 얼굴, 새 파일 | `claude/task-16-expressions` |
| 17 | 밤 가로등과 등불이 벽도 밝히게 | `World/StreetLights.cs`, `Dollcov/Surface` 셰이더 | `claude/task-17-night-walls` |
| 18 | 숨은 버그 찾기: 규칙, 저장, 화면 | `Rules/**`, `UI/**`, `Flow/SaveSystem.cs` | `claude/task-18-bug-hunt` |
| 19 | 지붕 위와 물가를 더 자세하게 | 새 파일 `World/RaidRoofs.cs`, `World/RaidShores.cs` | `claude/task-19-roofs-shores` |
| 20 | 숨은 버그 찾기: 전투, 적, 출격의 흐름 | `Actors/**`(얼굴과 자세 빼고), `Flow/GameFlow.cs`, `World/RaidWorld.cs` | `claude/task-20-combat-bugs` |
| 21 | 은신처를 더 빠르게 그리기 (생김새는 그대로) | `World/HideoutRoom*.cs`, `World/HideoutProps*.cs` | `claude/task-21-hideout-speed` |
| 22 | 소리: 지도마다의 바탕 소리와 재질별 발소리 다듬기 | 소리 만들기와 틀기 코드, 효과음 검사 | `claude/task-22-sound` |
| 23 | 일곱 지도의 빈 곳에 이야기가 있는 작은 장소 더하기 | `Data/Maps/*Plan.cs`, `ETC/Docs/Design/how-to-play.md` | `claude/task-23-small-places` |
| 24 | 적이 더 사람처럼 움직이게: 평소의 생활과 분대의 반응 | `Actors/EnemyAI*.cs`, `Rules/Enemies/**` | `claude/task-24-enemy-life` |
| 25 | 총에 맞은 물건의 반응: 재질별 파편, 깨지는 유리, 흔들리는 물건 | `Common/Fx.cs`, 새 파일 `World/RaidImpacts.cs` | `claude/task-25-impacts` |
| 26 | 처음 하는 사람을 위한 짧은 길잡이 | 새 파일 `UI/FirstSteps.cs`, `Rules/Progress` 의 새 규칙 | `claude/task-26-first-steps` |
| 27 | 하늘과 날씨: 새벽·노을빛, 비 웅덩이와 튀는 물, 안개 | `Flow/SceneLighting.cs`, 날씨 그리기 코드, `Dollcov/Surface` 셰이더 | `claude/task-27-sky-weather` |
| 28 | 인형 그리기 가볍게: 한 인형의 조각들을 합쳐 그리는 횟수 줄이기 | `Actors/DollVisual*.cs`, `Actors/` 의 인형 만드는 코드 | `claude/task-28-doll-draws` |
| 29 | 큰 건물의 벽 장식과 불 켜진 창: 간판, 배관, 차양, 계단, 벽보, 밤의 실내 불빛 | 새 파일 `World/RaidFacades.cs`, 새 규칙 파일 | `claude/task-29-facades` |
| 30 | 출격 중 지도 화면 다듬기: 땅 모양과 물과 길, 장소 이름, 가 본 곳, 표시 남기기 | `UI/RaidHud*.cs` 의 지도 부분, 새 파일 | `claude/task-30-map-screen` |
| 31 | 장소의 이야기: 주워 읽는 쪽지와 기록장 | 새 파일 `Data/Notes`, `Rules/Progress` 의 새 규칙, 새 화면 파일 | `claude/task-31-notes` |
| 32 | 24~29번으로 새로 들어온 것의 버그 찾기, 앞머리 끝의 검은 점 | `Actors/EnemyAI.Life.cs`, `World/RaidImpacts.cs`, `World/SkyFx.cs`, `World/RaidFacades.cs`, `Actors/Doll*.cs` | `claude/task-32-new-bugs` |
| 33 | 나무와 덤불과 바위의 모양 늘리기: 지도마다 다른 나무, 쓰러진 나무, 바람에 흔들림 | 나무 만드는 코드, 새 파일 | `claude/task-33-trees` |
| 34 | 탈것의 생김새: 승용차, 트럭, 버스, 구급차, 중장비, 배, 비행기 | `World/RaidPlan.Molds.cs`·`RaidWorld.cs` 의 탈것 부분, 새 파일 | `claude/task-34-vehicles` |
| 35 | 방 안 가구의 생김새: 책상, 침대, 소파, 진열대, 부엌, 병실, 실험실 | `World/RaidPlan.cs`·`RaidProps.cs` 의 가구 부분, 새 파일 | `claude/task-35-furniture` |
| 36 | 길과 바닥: 갈라진 찻길, 차선, 맨홀, 배수구, 보도블록, 바퀴 자국, 건물 안 바닥 | `World/RaidPlan.Streets.cs`, 바닥 만드는 코드, 새 파일 | `claude/task-36-roads` |
| 37 | 길가 물건과 뒤질 상자의 생김새: 가로등, 표지판, 벤치, 울타리, 드럼통, 상자 | `World/RaidProps.cs`·`RaidPlan*.cs` 의 그 부분, `World/LootContainer.cs`, 새 파일 | `claude/task-37-street-props` |
| 38 | 총과 손에 드는 물건의 생김새: 정조준할 때의 총, 인형이 든 총, 부착물, 칼과 수류탄 | `Actors/FirstPersonGun.cs`, `Actors/DollVisual.Gun.cs`, 새 파일 | `claude/task-38-guns` |
| 39 | 건물 안의 벽과 문과 창: 벽지, 걸레받이, 문틀과 문짝, 창틀과 커튼, 벽에 걸린 것, 천장 등 | 벽·문·창 만드는 코드, 새 파일 | `claude/task-39-inner-walls` |
| 40 | 30·33~36번으로 새로 들어온 것의 버그와 무게: 지도 화면, 나무, 탈것, 가구, 길과 바닥 | `UI/RaidMapScreen.cs`, `World/RaidGroves.cs`, `World/Vehicle*.cs`, `World/RaidFurniture.cs`, `World/RaidGround.cs` | `claude/task-40-new-bugs` |
| 41 | 지도의 불과 연기와 움직이는 것: 낮에도 살아 있는 모닥불, 굴뚝 연기, 깃발과 천, 물결, 작은 짐승 | `World/SmallFires` 둘레, `World/StreetLights.cs`, 새 파일 | `claude/task-41-living-map` |
| 42 | 적의 차림새: 지도와 편과 갈래마다 다른 옷과 장비(모자, 조끼, 주머니, 가방, 완장) | `Actors/` 의 적 옷 입히는 코드, 새 파일 | `claude/task-42-enemy-outfits` |
| 43 | 걷는 은신처의 벽과 바닥과 창, 무너진 방, 방 밖의 풍경 (지금은 까만 허공) | `World/HideoutWalk*.cs`, 새 파일 | `claude/task-43-hideout-walls` |
| 44 | 지도의 큰 건축물과 이정표: 기중기, 물탱크, 굴뚝, 관제탑, 종탑, 다리, 송전탑, 놀이 기구 | `World/RaidPlan.cs` 의 `Build…` 가운데 그 부분, 새 파일 | `claude/task-44-landmarks` |
| 45 | 출격 화면을 다시 빠르게: 22~41번으로 13~30% 느려진 것 되돌리기 (생김새는 그대로) | `World/*`, `Common/MeshBatch.cs`, 셰이더 | `claude/task-45-raid-fps` |
| 46 | 등에 멘 배낭과 입은 방어구와 머리 방어구의 생김새 (지금은 민무늬 상자) | `Actors/DollVisual*.cs` 의 그 부분, 새 파일 | `claude/task-46-worn-gear` |
| 47 | 37~44번으로 새로 들어온 것의 버그 찾기: 상자, 총, 안벽, 먼 모습 바꾸기, 불과 짐승, 적의 차림, 은신처 벽, 큰 건축물 | 그 코드들 | `claude/task-47-bug-hunt` |
| 48 | 보통 집과 작은 건물의 바깥: 현관, 처마, 창틀, 빗물받이, 벽의 재료와 낡음을 지도마다 다르게 | 바깥벽과 지붕 만드는 코드, 새 파일 | `claude/task-48-houses` |
| 49 | 물건 그림: 가방과 창고에서 보이는 총알, 약, 먹을 것, 재료, 유물의 작은 그림 | 물건 그림 그리는 코드, 새 파일 | `claude/task-49-item-icons` |
| 50 | 탈출 지점과 출발 자리의 생김새: 검문소, 지하철 입구, 배수관, 잔교의 배, 산길, 철로, 밀수꾼의 뒷길 (열림과 닫힘이 눈으로 보이게) | `World/ExtractionPoint.cs`, 새 파일 | `claude/task-50-exits` |
| 51 | 걷는 은신처의 생활: 물건과 창밖이 시각과 날씨를 따르고, 동료가 방에 맞는 일을 하며, 유물과 전리품이 방에 놓임 | `World/Hideout*.cs`, 새 파일 | `claude/task-51-hideout-life` |
| 52 | 주인공을 가리는 큰 건축물과 지붕과 나무: 통째로 사라지고 그림자만 남는 대신 가리는 곳만 비쳐 보이게, 집에 들고 날 때의 처마와 현관 | `World/RaidLandmarks.cs`, `World/RaidHouses.cs`, 가림 처리 | `claude/task-52-see-through` |
| 53 | 지도 가장자리 너머의 먼 풍경과 하늘: 산줄기, 먼 도시와 항만, 수평선의 배, 구름 (눈높이와 정조준에서 지평선이 텅 비어 보임) | 새 파일 `World/RaidHorizon.cs`, 하늘 셰이더 | `claude/task-53-horizon` |
| 54 | 45·46·48~50·52번으로 새로 들어온 것의 버그 찾기: 그리는 차례, 비쳐 보이기, 탈출 지점, 물건 그림, 걸친 장비 | `World/Veils.cs`, `Occluder.cs`, `RaidExits.cs`, `UI/ItemIcons.cs`, `Actors/DollVisual.Worn*.cs` | `claude/task-54-bug-hunt` |
| 55 | 싸움의 흔적: 벽의 탄흔과 그을음, 무너진 담 모서리, 포탄 구덩이와 탄피, 불탄 자리, 끌린 자국, 쓰러진 인형의 조각 (모든 지도) | 새 파일 `World/RaidScars.cs`, `Rules/Progress` 의 새 규칙 | `claude/task-55-battle-scars` |
| 56 | 지도의 건물 안 빛: 창으로 든 볕 자국, 깨진 천장과 문틈의 빛, 방의 등 아래 빛웅덩이, 밤과 날씨에 따라 달라짐 | 새 파일 `World/RaidInnerLight.cs`, `Rules/Progress` 의 새 규칙 | `claude/task-56-inner-light` |
| 57 | 지나간 자리: 걷는 동안 남는 발자국(눈, 진흙, 모래, 젖은 바닥), 밟혀 눕는 풀, 흔들리는 덤불, 얕은 물의 물결과 물 튀김 | 새 파일 `World/RaidTracks.cs`, 풀밭 셰이더 | `claude/task-57-tracks` |
| 58 | 나무의 잎 모양: 공처럼 둥근 가로수와 각진 잎 뭉치를 가지마다 나뉜 잎 무리로, 바닥의 얼룩진 그늘 | 33번의 나무 그물 (`Rules/Nature` 둘레) | `claude/task-58-foliage` |
| 59 | 넓은 포장 바닥의 무늬: 도심지·리조트·항만의 똑같은 판석이 끝없이 이어지는 것을 구역마다 다른 포장과 테두리와 표시로 | 36번의 바닥 그물과 칠 (`GroundPaint`, `RaidGround.cs`) | `claude/task-59-paving` |
| 60 | 낮은 담과 가림벽과 울타리의 생김새: 지도와 구역마다 다른 담, 기둥과 갓돌, 이 빠진 곳, 기댄 물건 | 담을 짓는 `World/` 와 그 규칙 | `claude/task-60-garden-walls` |
| 61 | 걷는 은신처의 마당과 이름표: 각진 공 같은 나무와 덤불, 민무늬 흙마당을 다듬고, 사람이 몰릴 때 이름표와 말풍선이 겹치지 않게 | `HideoutWalk.cs`, `HideoutShell.cs`, 58번의 잎 모양 | `claude/task-61-hideout-yard` |
| 62 | 55~58번과 60번으로 새로 들어온 것의 버그 찾기: 싸움의 흔적, 건물 안의 빛, 발자국과 눕는 풀, 잎, 담 | 그 작업들의 파일 | `claude/task-62-bugs` |
| 63 | 정조준할 때 멀리 보이는 나무: 48m 밖에서 둥근 알 몇 개로 보이는 먼 모양을 58번의 가까운 모양과 닮게 | `Rules/Nature/TreeShapes.cs` 의 먼 모양 | `claude/task-63-far-trees` |
| 64 | 땅과 땅의 경계: 포장과 풀밭이 톱니처럼 만나는 곳, 풀밭에서 뚝 끊기는 길 끝, 흙길의 어귀 | `GroundPaint*.cs`, `RaidGround.cs` | `claude/task-64-ground-edges` |
| 65 | 큰 공공 건물의 안: 도심지 박물관처럼 같은 진열대가 줄지어 선 넓은 방을 구역마다 다르게 | 12·35번의 살림과 안벽 | `claude/task-65-halls` |
| 66 | 큰 건물의 지붕: 어디서나 같은 잿빛 골판과 채광창 줄을 건물의 쓰임과 지도에 따라 다르게 (위에서 내려다보는 화면을 가장 넓게 차지한다) | `World/Roof.cs`, 19번의 지붕 꾸밈 | `claude/task-66-roofs` |
| 67 | 큰 방 둘째 묶음: 병원 대기실과 병동, 학교 교실과 강당, 지하철역, 창고와 공장의 안 | 65번의 `HallForms.cs`, `HallShow.cs`, `GroundPaint.Halls.cs`, `InnerWallPaint.Halls.cs` | `claude/task-67-halls2` |
| 68 | 걷는 동안의 끊김과 출격 준비 시간: 55·59·60·64번으로 늘어난 칸 짓는 계산을 같은 결과 그대로 빠르게 | `GroundPaint*.cs`, `RaidGround.cs`, `RaidClutter.cs` 의 나눠 짓기 | `claude/task-68-cell-speed` |
| 69 | 적이 머무는 자리: 무리의 진지와 정예의 은거지에 잠자리, 지도판, 무전기, 깃발, 모은 물건이 보이게 (지도와 편마다 다르게) | 새 파일, 24번의 생활 자리와 42번의 편 빛깔 | `claude/task-69-camps` |
| 70 | 59·61·63~66·68번으로 새로 들어온 것의 버그 찾기: 포장, 은신처 마당과 이름표, 먼 나무, 땅의 경계, 전시관, 지붕, 칸별 기억 | 그 작업들의 파일 | `claude/task-70-bugs` |
| 71 | 큰 방의 밝기: 한낮에도 박물관과 백화점 안이 어두워 꾸민 것이 잘 안 보인다. 채광창 밑의 넓은 밝음과 매달린 등 | 56번의 `InnerLight.cs`, `RaidInnerLight.cs` | `claude/task-71-hall-light` |
| 72 | 머리 위: 건물과 건물, 건물과 전봇대 사이를 잇는 전깃줄, 빨랫줄, 만국기, 현수막, 등 줄, 얼음 달린 줄 (지도마다 다르게) | 새 파일, 41번의 깃발과 44번의 전선 | `claude/task-72-overhead` |
| 73 | 맑은 날답게: 눈높이에서 뿌연 맑은 한낮의 하늘과 안개와 뭉게구름, 해 질 녘과 새벽의 하늘빛 결 | `DollcovHorizon.shader`, `HorizonShapes.cs` 의 하늘, `SceneLighting.cs` 의 안개 | `claude/task-73-clear-sky` |
| 74 | 적어 둔 작은 흠 고치기: 고장 난 가로등과 창 안의 빛, 허물어진 벽의 널을 맞힌 소리, 겹친 볕, 뒤에서 본 깃발, 이름표 겹침, 진지 자리 고르기를 나눠 하기 | 그 작업들의 파일 | `claude/task-74-small` |
| 75 | 코앞에 붙는 적: 주인공과 몸이 겹칠 만큼 다가와 서는 까닭을 찾아 고치기, 가까이에서 맞설 때의 거리와 몸짓 | `EnemyAI*.cs`, `EnemyTactics.cs` | `claude/task-75-close` |
| 76 | 67·69·71~73번으로 새로 들어온 것의 버그 찾기: 큰 방, 진지, 방의 밝기, 머리 위의 줄, 하늘과 안개 | 그 작업들의 파일 | `claude/task-76-bugs` |
| 77 | 밤의 작은 불빛: 머리 위의 등 줄과 등잔, 진지의 등불, 가게 간판의 남은 불이 밤에 빛나고 바닥에 번지게 | 17번의 벽과 바닥 밝히기, 41번의 불, 69번과 72번의 등 | `claude/task-77-night-glow` |
| 78 | 휑한 중간 방: 병실과 사무실과 작업장처럼 50~200제곱미터인 방의 빈 바닥과 벽 앞을 쓰임에 맞게 채우기 | 65번과 67번의 그물에 담는 방법, 새 파일 | `claude/task-78-rooms` |
| 79 | 새로 든 것의 소리: 바람에 우는 전선, 펄럭이는 빨래와 현수막, 지직거리는 간판과 고장 난 가로등, 삐걱대는 등잔, 큰 방의 물방울 | 22번의 바탕 소리와 6번의 위치감, `Sfx*.cs` | `claude/task-79-small-sounds` |

상태: 14~77번과 79번은 합쳤다.

사용자의 지시: 작업이 끝날 때마다 현재 시각을 보고 새 작업을 찾아 시작한다. 기한은 한국 시각 2027년 1월 4일 오전 10시. 그 전에 모두 합쳐 게시하고 확인까지 마치도록 마지막 묶음은 일찍 끊는다.

경로는 `GAME/Assets/Systems/` 아래다 (8번과, `Data/Maps` 라고 적은 것은 `GAME/Assets/Data/Maps/`).

## 모든 세션이 지킬 것
- 자기 가지에만 올린다. **모든 커밋 제목 끝에 `[skip ci]`** 를 붙이고 빌드를 손으로 걸지도 않는다. 어느 가지에서든 빌드가 돌면 공개된 브라우저판(`gh-pages`)을 덮어쓰기 때문이다.
- 병합 요청을 만들지 않고, 다른 가지에 올리거나 다른 가지를 지우지 않는다.
- 준비: `bash ETC/Tools/mapwork/unity_libs.sh` (한 번). 검사: `bash ETC/Tools/mapwork/check.sh` 가 "실패 0" 이어야 올린다. 새 파일을 `GAME/Assets` 에 더하면 `python3 ETC/Tools/gen_meta.py`.
- 맡은 곳 밖의 파일은 꼭 필요할 때만, 작게 고친다. 규칙 검사는 새 파일로 더하고 `CoreTests/Program.cs` 에는 부르는 한 줄만 넣는다.
- 이 문서, `quality-pass.md`, `map-handoff.md` 는 고치지 않는다 (서로 부딪친다). 기록할 내용은 마지막 보고에 적는다.
- 새 화면은 빌드한 뒤에만 볼 수 있다. 지금 게시된 판의 화면은 찍어 볼 수 있지만 고친 것은 들어 있지 않으니, 화면으로 확인하지 못한 것은 그렇게 적는다.

## 뒤로 미룬 것
- 동료 탭 가운데 판에 옅게 비치는 인형: 읽는 데 문제가 없어 나중에.
- 다른 플레이어의 은신처 방문: 온라인 기능이 먼저 있어야 한다.
- 세계관, 대원 수집 방식: 사용자가 정할 일이다.
