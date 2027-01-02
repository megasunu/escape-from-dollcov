// 브라우저판을 이 컴퓨터에서 띄워 게임 화면을 자동으로 찍는다.
// 준비:
//   git fetch origin gh-pages && mkdir -p /tmp/web && git archive FETCH_HEAD | tar -x -C /tmp/web
//   (cd /tmp/web && python3 -m http.server 8765 --bind 127.0.0.1) &   ← 따로 띄워 둔다
// 실행: node ETC/Tools/web_screenshot.js <저장 폴더> [looks|skin|hair|pose|walk|fight|ui]   (looks: 외형 꾸미기 화면만, skin: 피부 층 확대, hair: 무작위 머리 12번, pose: 캐릭터 자세, walk: 걸어 다니는 은신처, fight: 사격·교전, ui: 인터페이스 여러 화면, boom: 느린 화면의 폭발, impacts: 재질별 맞은 자리·깨지는 유리·흔들리는 물건, scopes: 조준경별 1인칭 정조준, aim: 긴 총 겨누는 팔, sound: 소리 점검, room: 은신처 방 배경, dress: 거처 등급·가구에 따른 배경, tactics: 적 엄폐·옆돌기·후퇴, perf: 지도·화질별 프레임 점검, perfx: 그리기 항목별 비용, load: 출격할 때 멈추는 시간, industry·factory·hospital·port·residential·woods·resort·downtown: 지도별 장소, day: 시각별 하늘과 불빛, horizon: 눈높이와 정조준에서 본 먼 풍경 (MAP=지도 번호, AT=x,z), tracks: 걸으며 남는 발자국과 물결과 누운 풀 (MAP, AT, SKY=날씨), perfh: 은신처 항목별 비용, faces: 상황별 표정, outfits: 적의 차림새, worn: 걸친 배낭과 방어구, guide: 처음 하는 사람의 길잡이, icons: 창고에 채운 모든 물건의 그림과 만든 시간, mapscreen: 출격 지도 화면, final: 시작 화면·은신처 탭·지도 다섯 곳 출격과 교전, furnish: 걷는 은신처 가구, stations: 걷는 은신처 시설과 유물, floors: 걷는 은신처의 층마다 무너진 모습과 되찾은 모습, hideday: 걷는 은신처의 시각과 날씨와 동료의 하루)
// 좌표는 찍힌 사진(가로 1600) 기준이다. 사진을 보고 단추 위치를 골라 STEPS 를 고치면 된다.
const { chromium } = require('playwright');
const out = (process.argv[2] || '/tmp/shots').replace(/\/?$/, '/');
require('fs').mkdirSync(out, { recursive: true });

// 지도 고르기 화면(세 칸씩 두 줄)의 출격 단추 자리: 0 공업 항만 지구, 1 주거 구역, 2 숲, 3 리조트, 4 도심지, 5 고원 비행장
// 지도가 다섯 곳이던 예전 판을 찍을 때는 OLD_MAPS=1
const mapAt = (i) => process.env.OLD_MAPS ? [[293, 547, 800, 1053, 1307][i], 731] : process.env.OLD_SIX ? [[539, 892, 1245][i % 3], i < 3 ? 556 : 775] : [363 + 352.5 * (i % 4), i < 4 ? 556 : 775];

const STEPS = [
  ['shot', '1_title'],
  ['click', 241, 376], ['wait', 4000], ['shot', '2_hideout'],   // 은신처로
  ['click', 883, 29], ['wait', 1500], ['shot', '2b_looks'],     // 외형 탭
  ['click', 965, 29], ['wait', 1500], ['shot', '2c_records'],   // 기록 탭
  ['click', 393, 29], ['wait', 1000],                           // 창고 탭으로 돌아가기
  ['click', 1475, 29], ['wait', 2000], ['shot', '3_maps'],      // 출격 ▶
  ['click', ...mapAt(0)], ['wait', 20000], ['shot', '4_raid'],     // 공업 항만 지구로 출격
  ['press', 'Tab'], ['wait', 2000], ['shot', '6_inventory'], ['press', 'Tab'], ['wait', 500],
  ['rhold', 1350, 300, 1500, '7_aim'],                          // 우클릭 정조준 (오른쪽 위를 겨눔)
  ['key', 'w', 4000], ['key', 'd', 2500], ['wheel', -1200], ['wait', 2000], ['shot', '5_move'],
];

// 외형 꾸미기 화면 (좌표는 위와 같이 가로 1600 기준. 화면 아래쪽 단추는 세로 1200 기준 위치)
const LOOKS_STEPS = [
  ['click', 241, 376], ['wait', 4000],                          // 은신처로
  ['click', 883, 29], ['wait', 1000], ['click', 138, 128], ['wait', 2500], ['shot', 'looks_1_head'], // 외형 탭 (머리)
  ['click', 737, 1114], ['wait', 2000], ['shot', 'looks_2_face'], // 얼굴 보기
  ['click', 132, 543], ['wait', 800],                           // 오드아이 켜기
  ['click', 1256, 366], ['wait', 2000], ['shot', 'looks_3_oddeye'], // 오른쪽 눈동자 황금
  ['click', 212, 128], ['wait', 2000], ['shot', 'looks_4_upper'], // 상체 탭
  ['click', 630, 1153], ['wait', 2000], ['shot', 'looks_5_bare'],  // 의상 벗기기
  ['click', 910, 1153], ['wait', 2000], ['shot', 'looks_5b_anatomy'],      // 세부 조각 보기 (개발용)
  ['click', 737, 1114], ['wait', 2500], ['shot', 'looks_5c_anatomy_face'], // 얼굴
  ['click', 433, 128], ['wait', 2500], ['shot', 'looks_5d_anatomy_hands'], // 손톱 탭 (손 보기)
  ['click', 910, 1153], ['wait', 1000],                                   // 세부 조각 보기 끄기
  ['click', 360, 128], ['wait', 2000], ['shot', 'looks_6_skin'],  // 피부·체형 탭
  ['click', 433, 128], ['wait', 1500],                          // 손톱 탭
  ['click', 1511, 364], ['wait', 2500], ['shot', 'looks_7_nails'], // 손톱 무작위
  ['click', 138, 128], ['wait', 800],                            // 머리 탭
  ['click', 1500, 1027], ['wait', 2500], ['shot', 'looks_8_random_face'], // 몸 전체 무작위
  ['click', 657, 1114], ['wait', 2500], ['shot', 'looks_9_random_full'],  // 전신 보기
  ['click', 887, 1115], ['wait', 3000], ['shot', 'looks_10_skeleton'],     // 뼈대 보기 (개발용)
  ['click', 701, 1149], ['wait', 2500], ['shot', 'looks_11_skeleton_head'],   // 뼈대 머리
  ['click', 756, 1149], ['wait', 2500], ['shot', 'looks_12_skeleton_hand'],   // 뼈대 손
  ['click', 811, 1149], ['wait', 2500], ['shot', 'looks_13_skeleton_foot'],   // 뼈대 발
  ['click', 866, 1149], ['wait', 2500], ['shot', 'looks_14_skeleton_pelvis'], // 뼈대 골반
  ['click', 921, 1149], ['wait', 4000], ['shot', 'looks_15_skeleton_side'],   // 뼈대 옆
  ['click', 646, 1149], ['click', 737, 1114], ['wait', 7000], ['shot', 'looks_16_muscle'],      // 층: 근육
  ['click', 921, 1149], ['wait', 4000], ['shot', 'looks_17_muscle_side'],                         // 근육 옆
  ['click', 646, 1149], ['click', 817, 1114], ['wait', 6000], ['shot', 'looks_18_skin'],        // 층: 피부
  ['click', 701, 1149], ['wait', 3000], ['shot', 'looks_19_skin_head'],                           // 피부 머리
  ['click', 921, 1149], ['wait', 4000], ['shot', 'looks_20_skin_side'],                           // 피부 옆
  ['click', 646, 1149], ['wait', 1500],                                                            // 전신으로
  ['click', 1371, 1028], ['wait', 3000], ['shot', 'looks_21_hair_a'],                             // 무작위 머리 → 머리카락
  ['click', 1371, 1028], ['wait', 3000], ['shot', 'looks_22_hair_b'],
  ['click', 1371, 1028], ['wait', 3000], ['shot', 'looks_23_hair_c'],
  ['click', 1371, 1028], ['wait', 3000], ['shot', 'looks_24_hair_d'],
  ['click', 701, 1149], ['wait', 3000], ['shot', 'looks_25_hair_head'],                           // 머리 가까이
];

// 캐릭터 고르기 (avatars): 외형 탭에서 자작 캐릭터와 무료 외형 9종을 하나씩 골라 전신·얼굴을 찍고, 골라 둔 외형으로 은신처를 걷는다.
const AVATAR_STEPS = [['click', 241, 376], ['wait', 4000], ['click', 883, 29], ['wait', 3000], ['shot', 'avatars_0_own']];
for (let i = 1; i <= 9; i++)
  AVATAR_STEPS.push(['click', i % 2 ? 404 : 152, 237 + Math.floor(i / 2) * 117], ['wait', 5000], ['shot', 'avatars_' + i + '_full'],
    ['click', 737, 1114], ['wait', 3000], ['shot', 'avatars_' + i + '_face'], ['click', 657, 1114], ['wait', 1500]);
AVATAR_STEPS.push(['click', 138, 128], ['wait', 1500], ['shot', 'avatars_x_note'], ['click', 393, 29], ['cclick', 1230, 160], ['wait', 2500], ['shot', 'avatars_y_rifle'],
  ['click', 1349, 29], ['wait', 6000], ['shot', 'avatars_z_idle'], ['kdown', 'w'], ['wait', 1200], ['shot', 'avatars_z_walk'], ['kup', 'w'],
  ['reload'], ['click', 241, 376], ['wait', 4000], ['click', 1475, 29], ['wait', 2000], ['click', ...mapAt(0)], ['wait', 20000], ['zoom', 10], ['wait', 2000], ['shot', 'avatars_zz_raid'],
  ['move', 1000, 420], ['rdown'], ['wait', 1500], ['shot', 'avatars_zz_aim'], ['rup'], ['kdown', 'w'], ['wait', 900], ['shot', 'avatars_zz_run'], ['kup', 'w']);

// 피부 확인 (skin): 뼈대 보기 → 피부 층에서 전신·골반·발·옆·머리. SCALE=2 를 주면 두 배 해상도로 찍는다.
const SKIN_STEPS = [
  ['click', 241, 376], ['wait', 4000],
  ['click', 883, 29], ['wait', 2500],
  ['click', 887, 1115], ['wait', 3000],
  ['click', 817, 1114], ['wait', 7000], ['shot', 'skin_1_full'],
  ['click', 866, 1149], ['wait', 3000], ['shot', 'skin_2_pelvis'],
  ['click', 811, 1149], ['wait', 3000], ['shot', 'skin_3_foot'],
  ['click', 921, 1149], ['wait', 4000], ['shot', 'skin_4_side'],
  ['click', 701, 1149], ['wait', 3000], ['shot', 'skin_5_head'],
  ['click', 646, 1149], ['wait', 3000], ['shot', 'skin_6_full'],
];

// 머리카락 (hair): 피부 층 전신 보기에서 무작위 머리를 여러 번 바꿔 찍는다 (SCALE=2 권장).
const HAIR_STEPS = [
  ['click', 241, 376], ['wait', 4000],
  ['click', 883, 29], ['wait', 2500],
  ['click', 887, 1115], ['wait', 3000],
  ['click', 817, 1114], ['wait', 7000],
];
for (let i = 1; i <= 12; i++) HAIR_STEPS.push(['click', 1371, 1028], ['wait', 3000], ['shot', 'hair_' + String(i).padStart(2, '0')]);

// 왼쪽 꾸미기 칸을 아래로 내리며 찍기 (단추 자리 찾기용)
const SCROLL_STEPS = [['click', 241, 376], ['wait', 4000], ['click', 883, 29], ['wait', 1000], ['click', 138, 128], ['wait', 2500], ['shot', 'scroll_0']];
for (let i = 1; i <= 6; i++) SCROLL_STEPS.push(['drag', 540, 200 + (i - 1) * 120, 120], ['wait', 800], ['shot', 'scroll_' + i]);

// 뒷머리 모양마다 (hairs): 왼쪽 칸 맨 아래 앞머리·옆머리·뒷머리 단추를 눌러 피부 층 정면·옆을 찍는다 (SCALE=2 권장).
// 단추 자리는 꾸미기 칸을 맨 아래로 내린 상태 기준 (scroll 모드로 확인). 뒷머리는 BaseBody.cs 순서대로 3열.
const FRONT = { '일자': [173, 555], '옆으로 넘긴': [280, 555], '갈라진': [386, 555], '삐친': [173, 583], '없음': [280, 583], '가운데로 모인': [386, 583], '흐트러진': [173, 612] };
const SIDE = { '짧은': [173, 682], '없음': [280, 682], '귀 덮는': [386, 682], '가슴까지': [173, 714], '얼굴 감싸는': [280, 714], '흐트러진': [386, 714] };
const BACKS = [['트윈테일', '일자', '없음'], ['포니테일', '없음', '없음'], ['단발', '옆으로 넘긴', '짧은'], ['롱헤어', '일자', '가슴까지'],
  ['똥머리', '일자', '없음'], ['롱헤어 스트레이트', '일자', '없음'], ['롱헤어 웨이브', '갈라진', '없음'], ['히메컷', '일자', '없음'],
  ['사이드 포니테일', '일자', '없음'], ['양갈래머리', '일자', '없음'], ['땋은머리', '일자', '없음'], ['옆으로 땋은머리', '일자', '없음'],
  ['하프업', '없음', '없음'], ['양쪽 똥머리', '일자', '귀 덮는'], ['숏컷', '흐트러진', '흐트러진'], ['짧은 트윈테일', '가운데로 모인', '얼굴 감싸는'],
  ['층진 단발', '갈라진', '없음'], ['울프컷', '삐친', '흐트러진'], ['낮게 묶은 머리', '없음', '없음'], ['옆가르마 단발', '없음', '없음'], ['중단발', '없음', '없음']];
const HAIRS_STEPS = [['click', 241, 376], ['wait', 4000], ['click', 883, 29], ['wait', 1000], ['click', 138, 128], ['wait', 2500]];
for (let i = 0; i < 6; i++) HAIRS_STEPS.push(['drag', 540, 200 + i * 120, 120], ['wait', 300]);
HAIRS_STEPS.push(['click', 887, 1115], ['wait', 3000], ['click', 817, 1114], ['wait', 7000]);
BACKS.forEach(([name, f, sd], i) => {
  const x = 173 + (i % 3) * 107, y = 786 + Math.floor(i / 3) * 30;
  const n = String(i + 1).padStart(2, '0');
  HAIRS_STEPS.push(['click', ...FRONT[f]], ['wait', 300], ['click', ...SIDE[sd]], ['wait', 300], ['click', x, y], ['wait', 3500], ['shot', 'hairs_' + n + '_front'],
    ['click', 921, 1149], ['wait', 3500], ['shot', 'hairs_' + n + '_side'], ['click', 646, 1149], ['wait', 2500]);
});

// 캐릭터 자세 (pose): 시작 화면·은신처(권총, 주무기), 출격해서 서기·걷기·달리기·겨누기·옆걸음·웅크리기·권총.
// 사람 근처를 잘라 보려면 SCALE=2 로 찍는다. 창고 첫 칸의 주무기(MK)를 Ctrl+클릭으로 장착한다.
const POSE_STEPS = [
  ['shot', 'pose_01_title'],
  ['click', 241, 376], ['wait', 4000], ['shot', 'pose_02_hideout_pistol'],
  ['cclick', 1230, 160], ['wait', 2500], ['shot', 'pose_03_hideout_rifle'],
  ['click', 1475, 29], ['wait', 2000], ['click', ...mapAt(0)], ['wait', 20000],
  ['shot', 'pose_04_raid_idle'],
  ['zoom', 4], ['wait', 1500], ['shot', 'pose_05_near_idle'],
  ['move', 1000, 420], ['rdown'], ['wait', 1000], ['shot', 'pose_08_aim'],
  ['kdown', 'a'], ['wait', 700], ['shot', 'pose_09_aim_strafe'], ['kup', 'a'],
  ['kdown', 's'], ['wait', 700], ['shot', 'pose_10_aim_back'], ['kup', 's'], ['rup'], ['wait', 600],
  ['kdown', 'w'], ['wait', 900], ['shot', 'pose_06_walk'],
  ['kdown', 'Shift'], ['wait', 900], ['shot', 'pose_07_sprint'], ['kup', 'Shift'], ['kup', 'w'], ['wait', 600],
  ['press', 'c'], ['wait', 1000], ['shot', 'pose_11_crouch'],
  ['kdown', 'd'], ['wait', 700], ['shot', 'pose_12_crouch_walk'], ['kup', 'd'], ['press', 'c'], ['wait', 600],
  ['press', '2'], ['wait', 1500], ['shot', 'pose_13_pistol'], // 권총은 2번 주무기 칸
  ['rdown'], ['wait', 1000], ['shot', 'pose_14_pistol_aim'], ['rup'],
  ['press', '1'], ['zoom', 10], ['wait', 2000], ['shot', 'pose_15_close_idle'],
  ['move', 1000, 500], ['rdown'], ['wait', 1000], ['shot', 'pose_16_close_aim'], ['rup'],
  ['kdown', 'w'], ['wait', 900], ['shot', 'pose_17_close_walk'], ['kup', 'w'],
];

// 걸어 다니는 은신처 (walk): 서 있기, 걷기, 달리기
const WALK_STEPS = [
  ['click', 241, 376], ['wait', 4000],
  ['click', 1349, 29], ['wait', 6000], ['shot', 'walk_1_idle'],
  ['kdown', 'w'], ['wait', 1200], ['shot', 'walk_2_move'],
  ['kdown', 'Shift'], ['wait', 900], ['shot', 'walk_3_sprint'], ['kup', 'Shift'], ['kup', 'w'],
  ['kdown', 's'], ['wait', 1500], ['kup', 's'], ['wait', 1200], ['shot', 'walk_4_stop'],
];

// 가구 옮기기 (movefurn): 1층 방에 가구를 놓고 들어가, 집기·들고 걷기·돌리기·놓기·그만두기를 차례로 찍는다.
const MOVEFURN_STEPS = [['click', 241, 376], ['wait', 4000], ['click', 1349, 29], ['wait', 6000], ['furnish', 0], ['wait', 3500], ['zoom', 4], ['wait', 1000],
  ['key', 'w', 900], ['wait', 1200], ['shot', 'move_1_near'], ['key', 'g', 300], ['wait', 1500], ['shot', 'move_2_lift'],
  ['key', 's', 700], ['wait', 1500], ['shot', 'move_3_carry'], ['key', 'r', 300], ['wait', 1500], ['shot', 'move_4_turn'],
  ['key', 'a', 600], ['wait', 1500], ['shot', 'move_5_side'], ['key', 'g', 300], ['wait', 1500], ['shot', 'move_6_drop'],
  ['key', 'd', 900], ['wait', 1200], ['key', 'w', 500], ['wait', 1200], ['key', 'g', 300], ['wait', 1500], ['shot', 'move_7_again'], ['key', 'Escape', 300], ['wait', 1500], ['shot', 'move_8_cancel']];
// 놓기까지 되는 순서 (dropfurn): 가구 넷만 둔 방에서 침대를 집어 빈자리에 돌려 놓고, 방을 나갔다 와도 남는지 본다.
const DROPFURN_STEPS = [['click', 241, 376], ['wait', 4000], ['click', 1349, 29], ['wait', 6000], ['furnish', '0,4'], ['wait', 3500], ['zoom', 4], ['wait', 1000],
  ['shot', 'drop_1_near'], ['key', 'w', 200], ['wait', 1200], ['key', 'g', 300], ['wait', 1500], ['shot', 'drop_2_lift'],
  ['key', 'd', 300], ['wait', 1500], ['shot', 'drop_3_right'], ['key', 'r', 300], ['wait', 1500], ['shot', 'drop_4_turn'], ['key', 'g', 300], ['wait', 1500], ['shot', 'drop_5_down'],
  ['key', 's', 300], ['wait', 1500], ['shot', 'drop_6_s'], ['key', 'g', 300], ['wait', 1500], ['shot', 'drop_7_s_g'],
  ['key', 'a', 500], ['wait', 1500], ['shot', 'drop_8_a'], ['key', 'g', 300], ['wait', 1500], ['shot', 'drop_9_a_g']];
// 은신처 가구 (furnish): 걸어 다니는 은신처에서 1층 방을 되찾고 가구를 놓은 뒤(개발용 TestFurnish) 방마다 문 안쪽에 서서 찍는다.
const FURNISH_STEPS = [['click', 241, 376], ['wait', 4000], ['click', 1349, 29], ['wait', 6000]];
for (let i = 0; i < 4; i++) FURNISH_STEPS.push(['furnish', i], ['wait', 3500], ['shot', 'furnish_' + i], ['zoom', 4], ['wait', 1200], ['shot', 'furnish_' + i + '_near'], ['zoom', -4], ['wait', 600]);

// 은신처 시설 (stations): 걸어 다니는 은신처에서 모든 시설을 STATION_LEVEL 단계(기본 5)로 하고(개발용 TestStation) 시설마다 앞에 서서 찍고, 전시실의 유물도 찍는다.
const STATION_STEPS = [['click', 241, 376], ['wait', 4000], ['click', 1349, 29], ['wait', 6000]];
for (const i of [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, -1]) STATION_STEPS.push(['station', (process.env.STATION_LEVEL || '5') + ',' + i], ['wait', 1800], ['zoom', 4], ['wait', 1200], ['shot', 'station_' + (i < 0 ? 'relics' : i)], ['zoom', -4], ['wait', 300]);

// 은신처의 층 (floors): 걸어 다니는 은신처의 층마다 복도와 방을, 무너진 채로 한 번 되찾고 한 번 찍는다(개발용 TestFloor). 가까이 당긴 모습과 돌린 모습도 본다. 저장 파일이 바뀐다.
const FLOOR_STEPS = [['click', 241, 376], ['wait', 4000], ['click', 1349, 29], ['wait', 6000]];
for (const done of [0, 1]) for (const f of [0, 1, 2, 3, 4]) {
  const n = `floors_${f}_${done ? 'restored' : 'ruined'}`;
  FLOOR_STEPS.push(['floor', `${f},-1,${done}`], ['wait', 3500], ['shot', n + '_hall'], ['floor', `${f},0,${done}`], ['wait', 3000], ['shot', n + '_room0'], ['floor', `${f},1,${done}`], ['wait', 3000], ['zoom', 4], ['wait', 1000], ['shot', n + '_room1_near'], ['zoom', -4], ['wait', 300]);
}

// 돌아다니는 동료 (roam): 모든 동료를 합류시키고 1층 작업 마당에 서서 몇 초 간격으로 찍는다 (걸음, 이름표, 겹침 확인).
const ROAM_STEPS = [['click', 241, 376], ['wait', 4000], ['mates'], ['wait', 500], ['click', 1349, 29], ['wait', 6000], ['station', '3,5'], ['wait', 5000]];
for (let i = 0; i < 5; i++) ROAM_STEPS.push(['shot', 'roam_' + i], ['wait', 3500]);

// 동료의 몸짓 (life): 소파·의자·침대에 앉기, 맡은 시설 만지기, 복도로 나가 거닐기를 시키고(개발용 TestLife) 찍는다.
// sit 의 번호는 (동료 둘) × 자리: 0~3 소파, 4·6 침대, 5 의자. 가까이 서 있으므로 앉은 동료는 이쪽을 돌아본다.
const LIFE_STEPS = [['click', 241, 376], ['wait', 4000], ['click', 1349, 29], ['wait', 6000]];
for (const i of [0, 3, 4, 5]) LIFE_STEPS.push(['life', 'sit,' + i], ['wait', 900], ['shot', 'life_sit_' + i + '_going'], ['wait', 2500], ['zoom', 4], ['wait', 1200], ['shot', 'life_sit_' + i], ['zoom', -4], ['wait', 300]);
for (const i of [0, 1, 2, 3, 4, 5, 6, 7, 8]) LIFE_STEPS.push(['life', 'work,' + i], ['wait', 2500], ['zoom', 3], ['wait', 900], ['shot', 'life_work_' + i + '_a'], ['wait', 700], ['shot', 'life_work_' + i + '_b'], ['zoom', -3], ['wait', 300]);
for (const i of [0, 1, 2]) { LIFE_STEPS.push(['life', 'out,' + i]); for (const s of 'abcdef') LIFE_STEPS.push(['wait', 900], ['shot', 'life_out_' + i + '_' + s]); }
// 앉은 의자를 집으면 일어나는지: 다시 앉힌 뒤 소파로 다가가 집는다
LIFE_STEPS.push(['life', 'sit,0'], ['wait', 3000], ['key', 'w', 700], ['wait', 900], ['shot', 'life_lift_1'], ['key', 'g', 300], ['wait', 500], ['shot', 'life_lift_2'], ['wait', 2000], ['shot', 'life_lift_3'], ['key', 'Escape', 300], ['wait', 1500], ['shot', 'life_lift_4']);

// 은신처의 하루 (hideday): 걸어 다니는 은신처를 시각과 날씨마다 다시 지어 거실과 작업 마당과 마당 밖을 찍고, 그때 하는 일(차·시설·이야기·잠)을 하는 동료 앞에 서서 찍는다.
// HOURS="7,13,19,23.5" 처럼 시각을, 마지막에는 비와 눈을 본다. 저장된 시각은 바뀌지 않는다 (동료와 가구는 바뀐다).
const HIDEDAY_STEPS = [['click', 241, 376], ['wait', 4000], ['click', 1349, 29], ['wait', 6000], ['life', 'sit,0'], ['wait', 1500]];
for (const h of (process.env.HOURS || '7,13,18.8,20,23.5').split(',')) {
  HIDEDAY_STEPS.push(['hour', h], ['wait', 1500], ['floor', '0,0,1'], ['wait', 3000], ['shot', `hideday_${h}_hall`], ['zoom', 4], ['wait', 1000], ['shot', `hideday_${h}_hall_near`], ['zoom', -4], ['wait', 300], ['station', '5,5'], ['wait', 2500], ['shot', `hideday_${h}_works`]);
  for (const i of [0, 1, 2, 5]) HIDEDAY_STEPS.push(['life', 'day,' + i], ['wait', 3500], ['zoom', 3], ['wait', 1000], ['shot', `hideday_${h}_life_${i}`], ['zoom', -3], ['wait', 300]);
}
for (const w of ['Rain', 'Blizzard', 'Fog']) HIDEDAY_STEPS.push(['hour', 15], ['weather', w], ['wait', 1500], ['floor', '0,0,1'], ['wait', 3000], ['shot', `hideday_${w}_hall`], ['zoom', -6], ['wait', 1200], ['shot', `hideday_${w}_far`], ['zoom', 6], ['wait', 300]);
HIDEDAY_STEPS.push(['weather', 'Clear'], ['hour', 13], ['station', '5,-1'], ['wait', 2500], ['shot', 'hideday_gallery'], ['floor', '2,0,1'], ['wait', 3000], ['shot', 'hideday_second'], ['floor', '4,0,1'], ['wait', 3000], ['shot', 'hideday_roof'], ['hour', 23], ['wait', 2500], ['shot', 'hideday_roof_night']);

// 동료 탭 긴 글 (mates): 모든 동료를 합류시키고 신뢰도를 끝까지 올린 뒤(개발용 TestCompanions) 동료 탭을 내려 가며 찍는다.
const MATES_STEPS = [['click', 241, 376], ['wait', 4000], ['mates'], ['click', 719, 29], ['wait', 2500], ['shot', 'mates_1'],
  ['wheelat', 820, 700, 1200], ['wait', 800], ['shot', 'mates_2'], ['wheelat', 820, 700, 1200], ['wait', 800], ['shot', 'mates_3'], ['click', 881, 29], ['wait', 2500], ['shot', 'mates_4_looks']];

// 적 응급 처치 동작 (heal): 출격해 주인공 가까이에 치료 동작만 하는 적(개발용 TestSpawnEnemy 의 "치료")을 세우고 가까이서 찍는다.
const HEAL_STEPS = [['click', 241, 376], ['wait', 4000], ['click', 1475, 29], ['wait', 2000], ['click', ...mapAt(0)], ['wait', 1500], ['click', 694, 658], ['wait', 20000],
  ['spawn', 0.56, 0.42, '치료'], ['zoom', 9], ['wait', 2500], ['shot', 'heal_1'], ['wait', 400], ['shot', 'heal_2'], ['wait', 400], ['shot', 'heal_3'],
  ['wait', 400], ['shot', 'heal_4'], ['wait', 400], ['shot', 'heal_5']];

// 길잡이 (guide): 새 저장으로 시작해 은신처의 두 단계를 실제로 밟고, 출격해서 줄마다 찍는다 (개발용 TestGuide 로 그 단계부터 보인다).
// 끝에는 저장을 다시 읽어 마친 단계가 남는지, 설정에서 끄고 처음부터 다시 볼 수 있는지 본다.
// 물건 그림 (icons): 창고를 모든 물건으로 채워 찍고, 상점과 출격 가방도 본 뒤 만든 시간을 적는다 (개발용 TestItems). SCALE=2 면 크게 본다.
const ICON_STEPS = [['click', 241, 376], ['wait', 4000], ['gap0'], ['items', '0'], ['wait', 2500], ['gap1'], ['shot', 'icons_1_stash'], ['items', '70'], ['wait', 2500], ['shot', 'icons_2_stash'], ['items', '130'], ['wait', 2500], ['shot', 'icons_3_stash'],
  ['move', 1230, 160], ['wait', 800], ['shot', 'icons_4_hover'], ['click', 475, 29], ['wait', 2500], ['shot', 'icons_5_trader'],
  ['click', 1475, 29], ['wait', 2000], ['click', ...mapAt(0)], ['wait', 20000], ['equip', 'wpn_ar_t2,att_hg_std,att_scope,att_suppressor,att_fg_vert'], ['press', 'Tab'], ['wait', 2500], ['shot', 'icons_6_raid'], ['items', '시간']];

const GUIDE_STEPS = [['click', 241, 376], ['wait', 4000], ['shot', 'guide_01_gear'],
  ['cclick', 1233, 163], ['wait', 1200], ['shot', 'guide_02_gun_only'], ['cclick', 1424, 182], ['wait', 1500], ['shot', 'guide_03_deploy'],
  ['click', 475, 29], ['wait', 1500], ['shot', 'guide_04_other_tab'], ['click', 393, 29], ['wait', 800],
  ['click', 1475, 29], ['wait', 2000], ['shot', 'guide_05_pick_map'], ['click', ...mapAt(0)], ['wait', 20000], ['tp', 'stay'], ['shot', 'guide_06_move'],
  ['key', 'w', 5000], ['wait', 300], ['shot', 'guide_07_move_done'], ['wait', 5000], ['shot', 'guide_08_aim'],
  ['rdown'], ['wait', 3000], ['rup'], ['wait', 5000], ['shot', 'guide_09_loot'],
  ['guide', 'Map'], ['wait', 5000], ['shot', 'guide_10_map'], ['press', 'm'], ['wait', 2000], ['shot', 'guide_11_map_open'], ['press', 'm'], ['wait', 5000], ['shot', 'guide_12_extract'],
  ['press', 'F1'], ['wait', 1000], ['shot', 'guide_13_with_help'], ['press', 'F1'], ['wait', 500],
  ['hurt'], ['wait', 3000], ['shot', 'guide_14_heal'], ['press', '4'], ['wait', 9000], ['shot', 'guide_15_healed'],
  ['squad', 0.62, 0.35, 1], ['wait', 2500], ['shot', 'guide_16_shoot'], ['move', 992, 420], ['burst', 3, 300, 'guide_17_fire'], ['wait', 4000], ['shot', 'guide_18_after'],
  ['press', 'Escape'], ['wait', 800], ['click', 925, 482], ['wait', 1000], ['shot', 'guide_19_settings'],
  ['click', 683, 785], ['wait', 600], ['shot', 'guide_20_off'], ['click', 908, 785], ['wait', 600], ['shot', 'guide_21_again'],
  ['press', 'Escape'], ['press', 'Escape'], ['wait', 5000], ['shot', 'guide_22_restarted'],
  ['reload'], ['click', 257, 455], ['wait', 1200], ['shot', 'guide_23_title_settings']];

// 쪽지 (notes): 지도(MAP=0~6)의 쪽지 일곱 장 앞에 차례로 서서 놓인 모습, 편 모습을 찍고, 첫 장에서는 걸으면 닫히고 흐려지는지 본다.
// 그다음 은신처의 기록장을 몇 장만 찾은 채로 펴 보고, 다시 불러와 기록이 남았는지 본다 (저장 파일이 바뀐다). 밤은 HOUR=22.
const notesSteps = () => [...PREP, ['click', 241, 376], ['wait', 4000], ['click', 1475, 29], ['wait', 2000], ['click', ...mapAt(+(process.env.MAP || 0))], ['wait', 1500], ['click', 694, 658], ['wait', 20000],
  ['tp', 'stay'], ['weather', process.env.WEATHER || 'Clear'], ['hour', process.env.HOUR || '12'], ['zoom', 6], ['wait', 1500],
  ...[0, 1, 2, 3, 4, 5, 6].flatMap(i => [['note', i], ['wait', 3500], ['shot', `notes_${i}_a_near`], ['press', 'f'], ['wait', 700], ['shot', `notes_${i}_b_open`],
    ...(i === 0 ? [['key', 's', 250], ['wait', 500], ['shot', 'notes_0_c_walked'], ['note', 0], ['wait', 1500], ['shot', 'notes_0_d_read'], ['press', 'f'], ['wait', 500], ['press', 'f'], ['wait', 500], ['shot', 'notes_0_e_closed']] : [])]),
  ['reload'], ['click', 241, 376], ['wait', 4000], ['note', 3], ['wait', 1500], ['shot', 'notes_journal_some'], ['note', 7], ['wait', 1000], ['shot', 'notes_journal_all'],
  ['reload'], ['click', 241, 376], ['wait', 4000], ['click', 965, 29], ['wait', 1500], ['shot', 'notes_records_tab']];

// 적의 차림새 (outfits): 지도 하나(MAP=0~6)에서 갈래마다 한 명씩 늘어세워(개발용 TestEnemyLife 차림) 가까이와 멀리, 웅크려 치료할 때, 쓰러진 뒤를 찍는다. 밤과 비에서도 한 장씩.
const OUTFIT_STEPS = [['click', 241, 376], ['wait', 4000], ['click', 1475, 29], ['wait', 2000], ['click', ...mapAt(+(process.env.MAP || 0))], ['wait', 1500], ['click', 694, 658], ['wait', 20000], ['tp', process.env.AT || 'stay'], ['hour', 12], ['weather', 'Clear'], ['zoom', 6],
  ['enemylife', '차림'], ['wait', 1500], ['shot', 'outfits_near'], ['wait', 4000], ['shot', 'outfits_near2'], ['zoom', -12], ['wait', 1200], ['shot', 'outfits_far'], ['zoom', 8], ['wait', 1000],
  ['spawn', 0.5, 0.62, '치료'], ['wait', 2500], ['shot', 'outfits_heal'], ['hurt', '적쓰러짐'], ['wait', 2500], ['shot', 'outfits_down'],
  ['hour', 22], ['wait', 1500], ['shot', 'outfits_night'], ['hour', 12], ['weather', 'Rain'], ['wait', 2500], ['shot', 'outfits_rain']];

// 걸친 장비 (worn): 은신처 화면과 출격 중에 등급마다 모두 걸치고 앞뒤와 자세를 찍는다 (개발용 TestWear). 모자를 쓰고 정조준했을 때 눈앞이 트이는지도 본다. SCALE=2 권장.
const WORN_SETS = [1, 2, 3].map(t => `${t === 1 ? 'bag_small' : 'bag_tactical'},arm_body_t${t},arm_head_t${t},arm_feet_t${t}`);
const WORN_STEPS = [['click', 241, 376], ['wait', 4000], ['cclick', 1230, 160], ['wait', 1500]];
WORN_SETS.forEach((w, i) => WORN_STEPS.push(['wear', w], ['wait', 2000], ['shot', `worn_${i + 1}_hideout`]));
WORN_STEPS.push(['click', 1475, 29], ['wait', 2000], ['click', ...mapAt(0)], ['wait', 20000], ['hour', 12], ['weather', 'Clear'], ['zoom', 8], ['wait', 1500]);
WORN_SETS.forEach((w, i) => {
  const n = 'worn_' + (i + 1);
  WORN_STEPS.push(['wear', w], ['move', 1000, 300], ['wait', 1800], ['shot', n + '_back'], ['move', 1000, 900], ['wait', 1800], ['shot', n + '_front'],
    ['kdown', 'w'], ['kdown', 'Shift'], ['wait', 900], ['shot', n + '_run'], ['kup', 'Shift'], ['kup', 'w'], ['press', 'c'], ['wait', 1000], ['shot', n + '_crouch'], ['press', 'c'],
    ['wait', 600], ['rdown'], ['wait', 1500], ['shot', n + '_aim'], ['rup'], ['wait', 800]);
});
WORN_STEPS.push(['wear', '벗기'], ['wait', 1500], ['shot', 'worn_off']);

// 적의 평소 생활 (enemylife): 장면을 하나씩 만들어(개발용 TestEnemyLife) 가까이서 찍는다. 적은 주인공을 못 알아보고, 머리 위에 하는 일이 적힌다.
// 밤의 불 곁(hour 22)과 빗속의 비 피하기(weather Rain)는 셋을 세워 두고 스스로 고르게 한다. 지도는 MAP=0~6 으로 바꾼다.
const ENEMYLIFE_STEPS = [['click', 241, 376], ['wait', 4000], ['click', 1475, 29], ['wait', 2000], ['click', ...mapAt(+(process.env.MAP || 0))], ['wait', 1500], ['click', 694, 658], ['wait', 20000], ['tp', 'stay'], ['hour', 12], ['weather', 'Clear'], ['zoom', 4]];
for (const [w, n] of [['앉기', 'sit'], ['불', 'fire'], ['책상', 'desk'], ['상자', 'crate'], ['이야기', 'talk']])
  ENEMYLIFE_STEPS.push(['enemylife', w], ['wait', 2500], ['shot', 'enemylife_' + n + '_going'], ['wait', 5000], ['shot', 'enemylife_' + n + '_a'], ['wait', 2500], ['shot', 'enemylife_' + n + '_b']);
ENEMYLIFE_STEPS.push(['enemylife', '앉기'], ['wait', 7000], ['slow', 0.12], ['hurt', '적'], ['wait', 1200], ['shot', 'enemylife_sit_hit'], ['slow', 1],   // 앉은 채 맞으면 곧바로 일어나는지
  ['enemylife', '앉기'], ['wait', 7000], ['hurt', '적쓰러짐'], ['wait', 3000], ['shot', 'enemylife_sit_down'], ['zoom', -2],
  ['enemylife', '소리'], ['wait', 1200], ['shot', 'enemylife_noise_a'], ['wait', 4000], ['shot', 'enemylife_noise_b'], ['wait', 20000], ['shot', 'enemylife_noise_wary'],
  ['enemylife', '시체'], ['wait', 900], ['shot', 'enemylife_body_a'], ['wait', 4000], ['shot', 'enemylife_body_b'],
  ['hour', 22], ['enemylife', '불'], ['wait', 1000], ['enemylife', '평소'], ['wait', 30000], ['shot', 'enemylife_night'], ['hour', 12],
  ['weather', 'Rain'], ['enemylife', '평소'], ['wait', 30000], ['shot', 'enemylife_rain']);

// 표정 (faces): 얼굴 가까이에서 상황 표정을 하나씩 지어 보고(개발용 TestFace), 완성형 외형도 보고, 동료의 대화·선물 웃음,
// 출격해서 사격·재장전·힘겨움·맞은 적·쓰러진 적을 실제 상황으로 찍는다 (SCALE=2 권장).
const MOODS = ['None', 'Weary', 'Smile', 'Joy', 'Focus', 'Reload', 'Treat', 'Pain', 'Down'];
const FACES_STEPS = [['click', 241, 376], ['wait', 4000], ['click', 883, 29], ['wait', 1500], ['click', 737, 1114], ['wait', 2500]];
MOODS.forEach((m, i) => FACES_STEPS.push(['face', m], ['wait', 900], ['shot', 'faces_1_own_' + i + m]));
FACES_STEPS.push(['face', ''], ['wait', 900], ['shot', 'faces_1_own_back'], ['click', 404, 237], ['wait', 5000], ['click', 737, 1114], ['wait', 2500]);
for (const m of ['None', 'Focus', 'Pain', 'Down']) FACES_STEPS.push(['face', m], ['wait', 900], ['shot', 'faces_2_avatar_' + m]);
FACES_STEPS.push(['face', ''], ['click', 152, 237], ['wait', 2500],
  ['mates', 'goun'], ['wait', 1500], ['shot', 'faces_3_mate_meet'], ['wait', 3500], ['shot', 'faces_3_mate_rest'],
  ['click', 782, 1138], ['wait', 1200], ['shot', 'faces_3_mate_talk'], ['click', 923, 1138], ['wait', 1200], ['shot', 'faces_3_mate_gift'], ['wait', 5500], ['shot', 'faces_3_mate_back'],
  ['click', 393, 29], ['wait', 1000], ['cclick', 1230, 160], ['wait', 2000], ['click', 1475, 29], ['wait', 2000], ['click', ...mapAt(0)], ['wait', 1500], ['click', 694, 658], ['wait', 20000],
  ['tp', 'stay'], ['zoom', 10], ['move', 800, 1050], ['wait', 2000], ['shot', 'faces_4_raid_idle'],   // 화면 아래를 보게 해 얼굴이 보인다
  ['slow', 0.12], ['burst', 2, 300, 'faces_4_raid_fire'], ['press', 'r'], ['wait', 2500], ['shot', 'faces_4_raid_reload'], ['slow', 1],   // 우클릭 조준은 1인칭이라 얼굴이 없어, 그냥 쏘는 모습으로 본다
  ['wait', 5000], ['hurt'], ['wait', 1500], ['shot', 'faces_4_raid_weary'],
  ['spawn', 0.56, 0.42, '치료'], ['wait', 2000], ['shot', 'faces_5_enemy_treat'], ['slow', 0.12], ['hurt', '적'], ['wait', 800], ['shot', 'faces_5_enemy_hit'], ['slow', 1], ['wait', 1000], ['hurt', '적쓰러짐'], ['wait', 3000], ['shot', 'faces_5_enemy_down']);

// 사격과 교전 (fight): 기관단총을 들고 출격해 화면 자리에 적 병사를 세워(개발용 TestSpawnEnemy) 맞히고 쓰러뜨리고,\n// 시험 벽(개발용 TestWall)을 세워 쏘고, 화면 위쪽 땅에 폭발을 일으키고(개발용 TestBlast), 가까이서 쏜다. 찍는 동안에도 게임 시간이 흐른다.
// 'burst' 는 왼쪽 단추를 누른 채 정한 간격으로 여러 장을 찍는다 (총구 불꽃·탄피·맞은 자리).
const FIGHT_STEPS = [
  ['click', 241, 376], ['wait', 4000],
  ['cclick', 1230, 160], ['wait', 2000],                         // 창고 첫 칸의 기관단총 장착
  ['click', 1475, 29], ['wait', 2000], ['click', ...mapAt(0)], ['wait', 20000],
  ['zoom', 3], ['wait', 800], ['shot', 'fight_01_ready'],
  ['slow', 0.12],                                                // 느리게 (찍는 사이에 짧은 효과가 지나가지 않게)
  ['spawn', 0.66, 0.4, '교전'], ['move', 1056, 470], ['wait', 4000], ['shot', 'fight_02_enemy'],
  ['burst', 8, 40, 'fight_03_fire'], ['shot', 'fight_04_fall_a'], ['wait', 1500], ['shot', 'fight_04_fall_b'], ['wait', 4000], ['shot', 'fight_05_dead'],
  ['wall', 0.3, 0.42], ['move', 480, 420], ['wait', 1500], ['burst', 4, 40, 'fight_06_wall'], ['shot', 'fight_07_wall_after'],
  ['blast', 0.5, 0.22], ['shot', 'fight_08_boom'], ['shot', 'fight_09_boom'], ['wait', 1500], ['shot', 'fight_10_smoke'], ['wait', 6000], ['shot', 'fight_11_smoke'],
  ['slow', 1], ['press', 'r'], ['zoom', 8], ['wait', 3000], ['slow', 0.12], ['move', 1000, 500], ['rdown'], ['wait', 1500], ['burst', 3, 40, 'fight_12_close'], ['rup'],
  ['slow', 1], ['zoom', -8], ['wait', 800], ['spawn', 0.62, 0.3, '교전'], ['move', 990, 350], ['wait', 2000], ['slow', 0.12], ['shot', 'fight_13_enemy2'],
  ['burst', 6, 40, 'fight_14_duel'], ['shot', 'fight_15_after'], ['slow', 1], ['wait', 2000], ['shot', 'fight_16_scorch'],
];

// 적 행동 (tactics): 기관단총을 들고 출격해 화면 위쪽 땅에 적 병사 분대와 낮은 상자·높은 벽을 세우고(개발용 TestSquad,
// 적 머리 위에 지금 행동 글자가 뜬다) 주인공이 쏘고 옆으로 움직이는 동안 여러 장을 찍는다. 뒤이어 크게 다친 병사가 낀 분대로 후퇴·치료를 본다.
// 돌격 인형 (rush): 다치지 않는 주인공 둘레에 돌격 인형 셋을 세우고, 달려와 멈춘 자리에서 몸이 겹치는지 본다.
const RUSH_STEPS = [
  ['click', 241, 376], ['wait', 4000], ['cclick', 1230, 160], ['wait', 2000],
  ['click', 1475, 29], ['wait', 2000], ['click', ...mapAt(0)], ['wait', 20000], ['zoom', 1], ['wait', 800],
  ['spawn', 0.62, 0.3, '돌격'], ['spawn', 0.36, 0.36, '돌격'], ['spawn', 0.55, 0.72, '돌격'], ['wait', 4000], ['shot', 'rush_01'], ['wait', 1500], ['shot', 'rush_02'], ['wait', 1500], ['shot', 'rush_03']];
const TACTICS_STEPS = [
  ['click', 241, 376], ['wait', 4000],
  ['cclick', 1230, 160], ['wait', 2000],
  ['click', 1475, 29], ['wait', 2000], ['click', ...mapAt(0)], ['wait', 20000],
  ['zoom', -2], ['wait', 1000],
  ['slow', 0.35],                                                // 처음 몇 초는 느리게 (찍는 데 시간이 걸려 옆돌기를 놓치지 않게)
  ['squad', 0.62, 0.2, 4], ['move', 990, 260], ['wait', 300], ['shot', 'tactics_01_spawn'],
  ['shot', 'tactics_02_react'], ['shot', 'tactics_02b_react'], ['shot', 'tactics_02c_flank'], ['shot', 'tactics_02d_flank'], ['slow', 1],
  ['burst', 3, 400, 'tactics_03_fire'], ['wait', 1200], ['shot', 'tactics_04_cover'],
  ['wait', 1500], ['shot', 'tactics_05_cover'],
  ['key', 'a', 1500], ['shot', 'tactics_06_moved'],
  ['burst', 3, 400, 'tactics_07_fire'], ['wait', 1500], ['shot', 'tactics_08'],
  ['wait', 2000], ['shot', 'tactics_09'],
  ['wait', 2000], ['shot', 'tactics_10'],
  ['key', 'd', 2500], ['wait', 500], ['shot', 'tactics_11_moved'],
  ['wait', 2500], ['shot', 'tactics_12'],
  ['wait', 3000], ['shot', 'tactics_13'],
  ['squad', 0.3, 0.25, 3, '다침'], ['move', 1300, 900], ['wait', 400], ['shot', 'tactics_15_hurt_spawn'],
  ['wait', 400], ['shot', 'tactics_16_retreat'], ['wait', 400], ['shot', 'tactics_17_retreat'],
  ['wait', 1500], ['shot', 'tactics_18'], ['wait', 1500], ['shot', 'tactics_19'], ['wait', 2000], ['shot', 'tactics_20'], ['wait', 3000], ['shot', 'tactics_21'],
];

// 인터페이스 (ui): 시작 화면, 은신처 창고(물건 위에 올리기, Ctrl+클릭으로 창고→장비·주머니→창고·창고→주머니),
// 여러 탭과 탭 위에 올린 모습, 출격 화면(다친 상태: 개발용 TestHurt), 출격 중 가방과 주머니↔배낭 빠른 이동.
const UI_STEPS = [
  ['shot', 'ui_01_title'],
  ['move', 241, 376], ['wait', 600], ['shot', 'ui_01b_title_hover'],
  ['click', 241, 376], ['wait', 4000], ['shot', 'ui_02_stash'],
  ['move', 1310, 145], ['wait', 800], ['shot', 'ui_03_hover_item'],
  ['cclick', 1230, 160], ['wait', 1500], ['shot', 'ui_04_ctrl_equip'],
  ['cclick', 56, 379], ['wait', 1500], ['shot', 'ui_05_ctrl_pocket_to_stash'],
  ['cclick', 1310, 145], ['wait', 1500], ['shot', 'ui_06_ctrl_stash_to_pocket'],
  ['move', 638, 29], ['wait', 600], ['shot', 'ui_07_tab_hover'],
  ['click', 475, 29], ['wait', 1500], ['shot', 'ui_08_trader'],
  ['click', 557, 29], ['wait', 1500], ['shot', 'ui_09_quests'],
  ['click', 638, 29], ['wait', 1500], ['shot', 'ui_10_stations'],
  ['click', 720, 29], ['wait', 1500], ['shot', 'ui_11_companions'],
  ['click', 802, 29], ['wait', 1500], ['shot', 'ui_12_dwelling'],
  ['click', 965, 29], ['wait', 1500], ['shot', 'ui_13_records'],
  ['click', 393, 29], ['wait', 1000],
  ['click', 1475, 29], ['wait', 2000], ['shot', 'ui_14_maps'], ['click', ...mapAt(0)], ['wait', 20000],
  ['shot', 'ui_15_raid'],
  ['press', 'Tab'], ['wait', 2000], ['shot', 'ui_16_inventory'],
  ['cclick', 70, 355], ['wait', 1500], ['shot', 'ui_17_inventory_ctrl'], ['press', 'Tab'], ['wait', 800],
  ['hurt'], ['wait', 1000], ['shot', 'ui_18_raid_hurt'],
];

// 긴 총 겨누기 (aim): 기관단총을 들고 출격해 가까이 당긴 뒤 화면 아래(카메라 쪽)·왼쪽·오른쪽·위를 겨눠 팔 모양을 여러 방향에서 찍는다.
const AIM_STEPS = [
  ['click', 241, 376], ['wait', 4000],
  ['cclick', 1230, 160], ['wait', 2000],
  ['click', 1475, 29], ['wait', 2000], ['click', ...mapAt(0)], ['wait', 20000],
  ['zoom', 9], ['wait', 1500],
  // 오른쪽 단추를 누르면 1인칭이 되어 몸이 안 보인다. 쏘는 동안 겨눈 자세를 찍는다
  ['move', 800, 1150], ['wait', 800], ['burst', 2, 500, 'aim_1_front'],
  ['move', 150, 640], ['wait', 800], ['burst', 2, 500, 'aim_2_left'],
  ['move', 1450, 640], ['wait', 800], ['burst', 2, 500, 'aim_3_right'],
  ['press', 'c'], ['wait', 800], ['move', 800, 1150], ['wait', 800], ['burst', 2, 500, 'aim_4_crouch'],
];

// 조준경 (scopes): 총과 조준경을 바꿔 가며 정조준 1인칭 화면을 찍는다. 마우스를 묶은 채 돌리기·반동·원래 시점으로 돌아오기도 본다.
const SCOPES_STEPS = [
  ['click', 241, 376], ['wait', 4000], ['click', 1475, 29], ['wait', 2000], ['click', ...mapAt(0)], ['wait', 20000],
  ['shot', 'scopes_00_before'],
  // 적을 겨눠 맞히기: 주인공은 이때부터 다치지 않는다
  ['spawn', 0.6, 0.25, '교전'], ['equip', 'wpn_ar_t2,att_scope2'], ['wait', 500], ['rdown'], ['wait', 2500], ['burst', 4, 250, 'scopes_00_enemy'], ['rup'], ['wait', 1200],
];
for (const [n, g] of [['01_none', 'wpn_ar_t2'], ['02_iron', 'wpn_ar_t2,att_iron'], ['03_dot', 'wpn_ar_t2,att_dot'], ['04_holo', 'wpn_smg_t2,att_holo'], ['05_x2', 'wpn_smg_t2,att_scope2'],
  ['06_x4', 'wpn_ar_t2,att_scope'], ['07_x8', 'wpn_sr_t2,att_scope8'], ['08_x16', 'wpn_sr_t2,att_scope16'], ['09_pistol', 'wpn_hg_t2'], ['10_shotgun', 'wpn_sg_t2,att_dot']])
  SCOPES_STEPS.push(['equip', g], ['wait', 700], ['rdown'], ['wait', 3500], ['shot', 'scopes_' + n], ['rup'], ['wait', 1200]);
SCOPES_STEPS.push(['equip', 'wpn_ar_t2,att_dot'], ['wait', 500], ['rdown'], ['wait', 2500], ['burst', 3, 250, 'scopes_11_fire'], ['wait', 500], ['shot', 'scopes_12_after_fire'],
  ['move', 900, 640], ['wait', 300], ['move', 1000, 640], ['wait', 800], ['shot', 'scopes_13_turn'], ['rup'], ['wait', 1500], ['shot', 'scopes_14_back']);

// 총의 생김새 (guns): 갈래마다 가까이서 든 모습, 정조준, 쏘는 도중(느린 화면), 재장전 도중, 다 쏜 뒤를 찍는다 (SCALE=2 권장). GUNS=3 이면 3등급.
// 빌드 없이 모양만 보려면 ETC/Tools/gun_view.sh.
const GUNS_STEPS = [['click', 241, 376], ['wait', 4000], ['click', 1475, 29], ['wait', 2000], ['click', ...mapAt(0)], ['wait', 20000], ['spawn', 0.1, 0.1, '치료'], ['zoom', 10], ['wait', 1500]];
for (const k of ['ar', 'rf', 'smg', 'sg', 'sr', 'dmr', 'mg', 'hg']) {
  const n = 'guns_' + k, id = 'wpn_' + k + '_t' + (process.env.GUNS || 2);
  GUNS_STEPS.push(['equip', id], ['move', 1000, 500], ['wait', 1200], ['shot', n + '_1_held'], ['rdown'], ['wait', 2500], ['shot', n + '_2_aim'],
    ['slow', 0.1], ['burst', 2, 120, n + '_3_fire'], ['slow', 1], ['wait', 600], ['press', 'r'], ['wait', 700], ['shot', n + '_4_reload'], ['wait', 900], ['shot', n + '_5_reload'], ['rup'], ['wait', 5000]);
}
for (const [n, g] of [['full', 'wpn_ar_t3,att_holo,att_suppressor,att_hg_long,att_fg_vert,att_light,att_mag'], ['ugl', 'wpn_rf_t2,att_dot,att_comp,att_ugl'], ['scope', 'wpn_sr_t3,att_scope8,att_stock_cheek']])
  GUNS_STEPS.push(['equip', g], ['wait', 1500], ['shot', 'guns_x_' + n + '_held'], ['rdown'], ['wait', 2500], ['shot', 'guns_x_' + n + '_aim'], ['rup'], ['wait', 1000]);

// 폭발 (boom): 아주 느린 화면에서 폭발을 일으켜 불덩이가 커지고 연기로 바뀌는 모습을 여러 장 찍는다.
const BOOM_STEPS = [
  ['click', 241, 376], ['wait', 4000],
  ['click', 1475, 29], ['wait', 2000], ['click', ...mapAt(0)], ['wait', 20000],
  ['zoom', 3], ['wait', 800], ['slow', 0.02], ['blast', 0.36, 0.42],
];
for (let i = 1; i <= 8; i++) BOOM_STEPS.push(['shot', 'boom_' + String(i).padStart(2, '0')]);
BOOM_STEPS.push(['slow', 0.3], ['wait', 1500], ['shot', 'boom_09_smoke'], ['slow', 1], ['wait', 3000], ['shot', 'boom_10_after']);

// 맞은 물건의 반응 (impacts): IMPACT_MAP(기본 1 주거 구역)에 출격해 재질마다 세운 상자를 한꺼번에 때리고(개발용 TestImpact), 가까운 창문에
// 금을 내고 깨고 폭발로 부수고, 빨래·마네킹·표지판을 흔든다. 비행장의 눈은 IMPACT_MAP=5, 밤은 HOUR=22. 느린 화면으로 찍는다.
const impactSteps = () => {
  const s = [...PREP, ['click', 241, 376], ['wait', 4000], ['click', 1475, 29], ['wait', 2000], ['click', ...mapAt(Number(process.env.IMPACT_MAP || 1))], ['wait', 1500], ['click', 694, 658], ['wait', 20000],
    ['tp', process.env.IMPACT_AT || (Number(process.env.IMPACT_MAP || 1) === 1 ? '275,92' : 'stay')], ['tp', 'stay'], ['weather', process.env.WEATHER || 'Clear'], ['hour', process.env.HOUR || '11'], ['zoom', 5], ['wait', 3000],
    ['slow', 0.03], ['impact', '재질'], ['shot', 'impacts_01_row_a'], ['wait', 1500], ['shot', 'impacts_02_row_b'], ['wait', 4000], ['shot', 'impacts_03_row_c'], ['slow', 1], ['wait', 3000], ['shot', 'impacts_04_marks'],
    ['impact', '창문,0'], ['wait', 2500], ['shot', 'impacts_05_window'], ['slow', 0.05], ['impact', '창문,1'], ['wait', 300], ['shot', 'impacts_06_crack'], ['impact', '창문,1'], ['wait', 300], ['shot', 'impacts_07_break'],
    ['slow', 1], ['wait', 2500], ['shot', 'impacts_08_broken'], ['blast', 0.5, 0.45], ['wait', 5000], ['shot', 'impacts_09_blast_glass']];
  // 흔들림: 가만히 있을 때, 맞은 뒤 세 장, 멎은 뒤
  for (const [i, what] of ['빨래', '마네킹', '표지판', '허수아비'].entries()) {
    const n = 'impacts_' + (10 + i);
    s.push(['impact', what + ',0'], ['wait', 2500], ['shot', n + '_still'], ['slow', 0.05], ['impact', what + ',1']);
    for (const k of ['a', 'b', 'c']) s.push(['wait', 1500], ['shot', n + '_' + k]);
    s.push(['slow', 1], ['wait', 6000], ['shot', n + '_rest']);
  }
  return s;
};

// 은신처 방 배경 (room): 시작 화면, 은신처 각 탭, 외형 얼굴·손 보기, 걸어 다니기를 화질 높음·낮음으로 찍는다.
const ROOM_TABS = [['stash', 393], ['trader', 475], ['quests', 557], ['stations', 638], ['companions', 720], ['dwelling', 802], ['looks', 883], ['records', 965]];
const ROOM_STEPS = [];
for (const [g, n] of [[2, 'hi'], [0, 'lo']]) {
  if (g === 0) ROOM_STEPS.push(['reload']);
  ROOM_STEPS.push(['gfx', g], ['wait', 2500], ['shot', 'room_' + n + '_01_title'], ['click', 241, 376], ['wait', 4000]);
  ROOM_TABS.forEach(([t, x], i) => ROOM_STEPS.push(['click', x, 29], ['wait', 2500], ['shot', 'room_' + n + '_' + String(i + 2).padStart(2, '0') + '_' + t]));
  ROOM_STEPS.push(['click', 883, 29], ['wait', 1500], ['click', 737, 1114], ['wait', 2500], ['shot', 'room_' + n + '_10_looks_face'],
    ['click', 657, 1114], ['wait', 2000], ['click', 393, 29], ['wait', 1000],
    ['click', 1349, 29], ['wait', 6000], ['shot', 'room_' + n + '_11_walk'], ['key', 'w', 1500], ['wait', 500], ['shot', 'room_' + n + '_12_walk_move']);
}

// 거처 등급과 놓은 가구에 따른 배경 방 (dress): 시작 화면에서 1~5등급, 그다음 1층에 모든 가구를 놓고 시작 화면·창고·거처 탭.
// 방을 다시 짓는 동안의 가장 긴 멈춤도 적는다.
const DRESS_STEPS = [['gfx', 2], ['wait', 2500], ['gap0']];
for (let g = 1; g <= 5; g++) DRESS_STEPS.push(['dwelling', g], ['wait', 3000], ['shot', 'dress_' + g]);
DRESS_STEPS.push(['furnish', 0], ['wait', 3000], ['gap1'], ['shot', 'dress_6_furnished'], ['click', 241, 376], ['wait', 4000], ['shot', 'dress_7_stash'], ['click', 801, 29], ['wait', 2000], ['shot', 'dress_8_dwelling']);

// 소리 (sound): 화면이 아니라 소리를 점검한다. 웹 오디오의 소리 시작과 최종 출력 크기를 엿보아
// 단계마다 (시작한 소리 수, 표본 빈도·길이별 개수, 출력 최대 크기, 잘린 표본 수, 소리가 난 시간 비율) 을 적는다.
// 'mark' 단계가 그때까지의 기록을 출력하고 비운다.
const SOUND_STEPS = [
  ['mark', '시작 화면 (불러오기 중)'],
  ['move', 241, 300], ['wait', 300], ['move', 241, 376], ['wait', 600], ['move', 241, 450], ['wait', 600], ['mark', '시작 화면 단추 올림'],
  ['testtone'], ['wait', 500], ['mark', '엿보기 확인 (직접 튼 잡음, 최대 0.15 이어야 함)'],
  ['click', 241, 376], ['wait', 4000], ['mark', '은신처로 (누름)'],
  ['move', 638, 29], ['wait', 500], ['move', 883, 29], ['wait', 500], ['click', 883, 29], ['wait', 1500], ['click', 393, 29], ['wait', 1500], ['mark', '탭 올림·바꾸기'],
  ['cclick', 1230, 160], ['wait', 1500], ['mark', '물건 빠른 장착'],
  ['click', 1475, 29], ['wait', 2000], ['click', ...mapAt(0)], ['wait', 20000], ['mark', '출격 + 환경음 20초'],
  ['wait', 8000], ['mark', '환경음만 8초'],
  ['testtone'], ['wait', 500], ['mark', '엿보기 확인 2 (환경음 + 직접 튼 잡음)'],
  ['spawn', 0.66, 0.4, '교전'], ['move', 1056, 470], ['wait', 3000], ['burst', 6, 150, 'sound_fire'], ['wait', 3000], ['mark', '사격·맞음·쓰러짐'],
  ['press', 'r'], ['wait', 3500], ['mark', '재장전'],
  ['wall', 0.3, 0.42], ['move', 480, 420], ['wait', 1000], ['burst', 3, 150, 'sound_wall'], ['wait', 1500], ['mark', '벽 사격'],
  ['blast', 0.5, 0.22], ['wait', 3500], ['mark', '가까운 폭발'],
  ['key', 'w', 2500], ['mark', '걷기'],
  ['kdown', 'Shift'], ['key', 'd', 2000], ['kup', 'Shift'], ['mark', '달리기'],
  ['shot', 'sound_end'],
];

// 프레임 점검 (perf): 지도마다 출격해 화질 낮음·보통·높음에서 프레임 간격(requestAnimationFrame)을 잰다.
// 처음 한 번 공장으로 출격해(출격할 때 저장된다) 저장 파일을 만든 뒤 경험치를 크게 올려(모든 지도 열림) 다시 불러온다. 지도마다 처음부터 다시 불러온다.
// 소프트웨어 그리기라 절대값보다 같은 조건끼리의 비교가 중요하다. 'fps' 단계가 [이름, 잴 시간(ms)] 결과를 출력한다.
const PERF_CARDS = [[0, '공업 항만'], [1, '주거'], [2, '숲'], [3, '리조트'], [4, '도심지'], [5, '고원 비행장'], [6, '습지']];
const PERF_STEPS = [['fps', '시작 화면 (보통)', 8000], ['click', 241, 376], ['wait', 4000]];
for (const [g, gn] of [[0, '낮음'], [1, '보통'], [2, '높음']]) PERF_STEPS.push(['gfx', g], ['wait', 3000], ['fps', '은신처 ' + gn, 10000]);
PERF_STEPS.push(['gfx', 1], ['click', 1475, 29], ['wait', 2000], ['click', ...mapAt(0)], ['wait', 4000], ['xp'], ['reload']);
for (const [c, n] of (process.env.PERF_MAPS ? PERF_CARDS.filter(([c]) => process.env.PERF_MAPS.split(',').includes(String(c))) : PERF_CARDS)) {
  PERF_STEPS.push(['click', 241, 376], ['wait', 4000], ['gfx', 1], ['click', 1475, 29], ['wait', 2000],
    ['click', ...mapAt(c)], ['wait', 1500], ['click', 694, 658], ['wait', 22000], ['shot', 'perf_' + c]);   // '무기 없이 출격할까요?' 가 뜨면 그래도 출격 (출격 중 다시 읽으면 장비를 잃는다)
  for (const [g, gn] of [[0, '낮음'], [1, '보통'], [2, '높음']]) PERF_STEPS.push(['gfx', g], ['wait', 3000], ['fps', n + ' ' + gn, 10000]);
  PERF_STEPS.push(['gfx', 1], ['kdown', 'w'], ['fps', n + ' 보통 걷기', 6000], ['kup', 'w'], ['reload']);
}

// 출격 멈춤 (load): LOAD_MAP 번호(기본 0)의 지도로 출격하며 화면이 멈춘 시간을 잰다. 준비 화면도 한 장 찍는다 (load_screen).
// 0번은 처음부터 열려 있어 바로 재고, 나머지는 경험치를 올려 다시 불러온 뒤 잰다.
const LOAD_MAP = Number(process.env.LOAD_MAP || 0);
const LOAD_STEPS = [...(LOAD_MAP ? [['click', 241, 376], ['wait', 4000], ['click', 1475, 29], ['wait', 2000], ['click', ...mapAt(0)], ['wait', 12000], ['xp'], ['reload']] : []),
  ['click', 241, 376], ['wait', 4000], ['click', 1475, 29], ['wait', 3000], ['gap0'], ['click', ...mapAt(LOAD_MAP)], ...(LOAD_MAP ? [['wait', 1500], ['click', 694, 658]] : []),
  ['wait', 1500], ['shot', 'load_screen'], ['wait', 14000], ['gap1'], ['shot', 'load_done']];

// 모든 지도를 여는 준비: 한 번 출격해 저장 파일을 만든 뒤 경험치를 올리고 다시 불러온다.
// SAVE=<파일>: 모든 지도를 연 저장을 그 파일에 떠 두고, 파일이 있으면 게임을 열기 전에 심어 이 준비(불러오기 한 번)를 건너뛴다. 주소(포트)마다 따로 둔다.
const SAVE = process.env.SAVE || '', SAVED = SAVE && require('fs').existsSync(SAVE);
const PREP = SAVED ? [] : [['click', 241, 376], ['wait', 4000], ['click', 1475, 29], ['wait', 2000], ['click', ...mapAt(0)], ['wait', 4000], ['xp'], ...(SAVE ? [['dump']] : []), ['reload']];
// 구역 조각의 좌표(HospitalPlan.cs 등)를 큰 지도 좌표로 옮긴다.
const moved = (dx, dz, spots) => spots.map(([n, at]) => { const [x, z] = at.split(',').map(Number); return [n, `${x + dx},${z + dz}`]; });
// 인형 병원 (공업 항만 지구 북동쪽)
const HOSPITAL_SPOTS = moved(200, 190, [['entrance', '-14,9'], ['lobby', '-14,18'], ['corridor', '-22,30'], ['ward', '-35,39'], ['surgery', '-7,36'], ['storage', '8,42'], ['parking', '-14,-6'],
  ['dorm', '45,13'], ['boiler', '44,55'], ['garage', '-55,27'], ['laundry', '-56,-40'], ['chapel', '49,-50'], ['garden', '-57,-4'], ['quarantine', '52,-6'], ['crossroad', '22,-22'], ['north', '22,62'], ['drain', '-63,47']]);

// 공장지대 (공업 항만 지구 북서쪽, 좌표는 FactoryPlan.cs 와 같다).
const FACTORY_SPOTS = moved(-190, 150, [['assembly', '4,-6'], ['packing', '4,10'], ['workshop', '-11,9'], ['paint', '16,9'], ['office', '-12,-10'], ['store1', '-37,41'], ['store2', '-7,42'], ['kiln', '50,14'], ['admin', '50,-8'],
  ['canteen', '-39,-6'], ['power', '50,41'], ['garage', '-12,-46'], ['guard', '23,-62'], ['yard', '57,-45'], ['scrap', '-41,-45'], ['rails', '-57,16'], ['crossroad', '32,-20'], ['dock', '25,-2']]);
// 폐쇄 주거 구역 (residential): 좌표는 ResidentialPlan.cs 와 같다.
const TOWN_SPOTS = [['manor_hall', '-2,20'], ['manor_safe', '1,28'], ['manor_gate', '-2,8'], ['apartment', '-25,-23'], ['shop', '21,-13'], ['kinder', '-56,-18'], ['hall', '53,-20'], ['garage', '1,-56'],
  ['playground', '-3,-23'], ['house_a', '-29,14.5'], ['house_b', '24,13.5'], ['houses_w', '-49,25'], ['houses_e', '42,25'], ['bus', '-22,1'], ['north', '12,49'], ['south', '-14,-48']];
// 항구 (공업 항만 지구 남쪽, 좌표는 PortPlan.cs 와 같다).
const PORT_SPOTS = moved(0, -275, [['control', '-17,11'], ['lobby', '-13,2.5'], ['store1', '20,6'], ['store2', '-46,6'], ['cold', '49,8'], ['substation', '-60,33'], ['arcade', '25,60'], ['dorm', '-25,52'],
  ['quay', '-5,-46'], ['crane', '10,-40'], ['pier', '36,-60'], ['yard_s', '1,-26.5'], ['yard_n', '33,33'], ['guard', '-61,-18'], ['road', '4,-10'], ['north', '4,50']]);
// 공업 항만 지구의 새 구역
const INDUSTRY_SPOTS = [['cars', '179,111'], ['scraps', '193,-49'], ['dump', '119,245'], ['drydock', '285,-208'], ['trucks', '-109,292'], ['siding', '-267,-155'], ['purify', '293,235.6'], ['coal', '-300,247'], ['yard', '-240,-180'], ['smelter', '-300,0'], ['tanks', '-190,60'], ['quarter', '-90,-25'], ['terminal', '170,-150'], ['shipyard', '285,-240'], ['coast', '-200,-318'], ['bank', '165,30'], ['bridge_road', '4,100'], ['pharma', '290,60'], ['north', '-60,240'], ['engine', '-246,-161'], ['lighthouse', '325,-299'], ['bunker', '-257,193']];
// 폐쇄 주거 구역의 새 구역 (SuburbPlan.cs)
const SUBURB_SPOTS = [['feast', '-121,-183'], ['gym_in', '-1,279'], ['store_in', '305,-318'], ['mall', '-130,-35'], ['mart_in', '-279,-45'], ['police_in', '275,-92'], ['puppet', '-1,-187'], ['terminal', '-9,-101'], ['creek', '-120,181'], ['wash', '-318,166'], ['swim', '-266,-178'], ['ballpark', '-232,252'], ['fishing', '-272,-281'], ['fuel', '-236,86'], ['under', '-229,103'], ['fire', '-134,66'], ['drivein', '128,92'], ['stadium', '275,92'], ['band', '0,315'], ['police', '275,-108'], ['houses', '-180,122'], ['apts', '-125,285'], ['school', '120,305'], ['mart', '-270,-45'], ['market', '-130,-285'], ['hotel', '270,40'], ['church', '-270,285'], ['green', '165,-285'], ['windmill', '130,-276'], ['merry', '150,-73']];
// 산속 리조트 (ResortPlan.cs)
const RESORT_SPOTS = [['theater', '-188,301'], ['archery', '252,226'], ['formal', '0,-55'], ['roses', '-22,-37'], ['tea', '-24,-68'], ['maze', '119.7,22'], ['altar', '-229,245'], ['golfpond', '230,-119'], ['spring', '-298,-289'], ['wedding', '-298,12'], ['helipad', '198,316'], ['labyard', '-59,270'], ['riding', '-229,-303'], ['prom', '-180,-140'], ['path', '-300,155'], ['jetty', '-181.5,48'], ['green', '188,-160'], ['villas', '-160,-140'], ['dome', '-285,272'], ['ridge', '285,280'], ['gate', '0,-245'], ['lobby', '-3,-227'], ['pool', '0,-155'], ['banquet', '0,-118'], ['wing', '-54,-165'], ['villa', '-195,-178'], ['spa', '120,-198'], ['casino', '255,-220'], ['tennis', '122,-150'], ['golf', '205,-115'], ['garden', '0,-52'],
  ['forest', '-40,60'], ['trail', '62,150'], ['lake', '-150,90'], ['labgate', '-59,208'], ['lab', '-15,250'], ['labeast', '40,280'], ['testing', '-95,245'], ['greenhouse', '-5,305'], ['wheel', '262,-172'], ['slide', '0,-209'], ['tennis2', '105,-160']];
// 도심지 (DowntownPlan.cs)
const CITY_SPOTS = [['elm', '15,-141'], ['fountain', '17,-101.5'], ['modelpond', '101,-81'], ['tea', '89,230'], ['circle', '-105,-227'], ['opera', '-209,-139'], ['aid', '3,190'], ['library_in', '-209,190'], ['hall_in', '36,262'], ['siege', '-316,-231'], ['fair', '-52,-214'], ['metro', '-180,-146'], ['plaza', '-209,-236'], ['alley', '-225,-328'], ['tents', '-267,-333'], ['causeway', '0,84'], ['lakepath', '-39,-52'], ['south_st', '0,-262'], ['pond', '85,-201'], ['rink', '28,-211'], ['carousel', '-14,-205'], ['meadow', '-70,-140'], ['mall', '17,-145'], ['terrace', '17,-101'], ['bridge', '-39,-75'], ['ramble', '45,-55'], ['castle', '-14,-7'], ['lawn', '-5,15'],
  ['museum', '88,3'], ['reservoir', '0,51'], ['north_field', '-20,195'], ['garden', '89,243'], ['north_wood', '-60,250'], ['jam', '50,-256'], ['west_ave', '-144,60'], ['east_ave', '144,-140'], ['bank', '162,-150'], ['nat_museum', '-209,3'], ['station', '-300,-305'], ['south_hotel', '75,-285'], ['wheel', '-80,-214'], ['obelisk', '62,4'], ['field', '-18,196']];
// 안개 숲 연구소 (woods): 좌표는 WoodsPlan.cs 와 같다.
const AIRFIELD_SPOTS = [['memorial', '-182,-5'], ['antenna', '191,313'], ['fair', '191,-298'], ['weather', '-201,300'], ['skid', '188,76'], ['plows', '-148,74'], ['nest', '0,76'], ['bones', '-241,2'], ['range', '-174,190'], ['drill', '-335,198'], ['icelake', '30,-292'], ['snowpath', '-262,325'], ['apron', '-20,-14'], ['terminal', '0,-84'], ['terminal_front', '0,-106'], ['tower', '-122,-30'], ['runway', '0,76'], ['runway_end', '-295,76'], ['hangar', '-112,120'], ['crash', '-230,-36'], ['cargo', '250,-56'],
  ['barracks', '-290,207'], ['armory', '-222,200'], ['command', '-105,205'], ['heli', '-112,296'], ['radar', '-285,310'], ['glacier', '105,200'], ['observatory', '262,190'], ['town', '-90,-170'], ['school', '-105,-212'],
  ['miners', '-283,-160'], ['mine', '-270,-300'], ['lake', '-50,-296'], ['lodge', '190,-282'], ['wild', '-100,330'], ['lift', '262,-322']];
const MARSH_SPOTS = [['flood', '24.5,-13'], ['fishmarket', '30,16.5'], ['queue', '1,16'], ['laundry', '1,-14'], ['lanterns', '15,18'], ['scarecrow', '-257,-119'], ['pavilion', '283,-140'], ['altar', '15,36'], ['train', '143,-262'], ['boatyard', '293,-264'], ['graves', '71,-279'], ['ship', '-34,192'], ['signlamp', '-229,3'], ['paddy', '62,205'], ['deadtree', '-200,18'], ['church', '15,48'], ['square', '15,-2'], ['bridge', '-67.5,-148'], ['plank', '15,-156'], ['manor', '15,286'], ['ballroom', '15,300'], ['ward', '15,-285'], ['sawmill', '-290,10'], ['plant', '300,0'],
  ['yard', '270,22'], ['lab', '-290,300'], ['pump', '300,-290'], ['pond', '-169,214'], ['wild', '-110,-200'], ['cross', '102.5,92.5'], ['huts', '215,90'], ['path', '-218,-60'], ['stilts', '-111,-2'], ['airboat', '-168,8'], ['plankpath', '181,-2'], ['float', '-150,8'], ['floathall', '-150,33.5'], ['floatshore', '-215,7.5']];
const WOODS_SPOTS = [['balloon', '-171,-268'], ['rangers', '-160,317'], ['guardian', '140,97'], ['den2', '137,-283'], ['well2', '-169,-333'], ['den', '96,-300'], ['trench', '218,-243'], ['oldwell', '-141,-140'], ['mush', '83,-69'], ['ranch', '281,-322'], ['mill', '150,231'], ['circus', '-64,121.5'], ['circus_in', '-60.5,135'], ['mine', '-286,-50'], ['giant', '-127,-314'], ['signlamp', '-197,20.5'], ['halt', '272,-44'], ['path', '-128,50'], ['path2', '112,20'], ['isle', '114.5,-135'], ['pier', '119,-104'], ['abbey', '2,268'], ['chapel', '2,318'], ['retreat', '105,-270'], ['lodge', '-268,286'], ['lab', '-7,10.5'], ['isolation', '0,11'], ['specimen', '9,12'], ['lobby', '0,2.2'], ['greenhouse', '24,8'], ['carpenter', '-53,26'], ['hunter', '-57,56'], ['pump', '53,-18'],
  ['yard', '0,-4'], ['camp', '-15.5,-49.5'], ['tower', '-41,-22'], ['pond', '40.5,-36'], ['logs', '47,38'], ['trail', '6.5,-30'], ['north', '0,38'], ['west', '-31.5,20'], ['sawmill', '-120,150'], ['pit', '-272,-268'], ['river', '-84,-174'], ['bridge', '6.5,-172'], ['village', '155,185'], ['radio', '-270,58'], ['lakeside', '120,-90'], ['campsite', '-110,-140'], ['quarry', '-270,-275'], ['bunker', '270,-245']];
const spotSteps = (name, map, spots) => [...PREP, ['click', 241, 376], ['wait', 4000], ['click', 1475, 29], ['wait', 2000],
  ['click', ...mapAt(map)], ['wait', 1500], ['click', 694, 658], ['wait', 22000], ['tp', 'stay'], ['shot', name + '_01_spawn'], ['press', 'm'], ['wait', 1500], ['shot', name + '_02_map'], ['move', 800, 600], ['zoom', 5], ['wait', 1500], ['shot', name + '_03_map_near'], ['press', 'm'], ['zoom', -6], ...(process.env.NEAR ? [['zoom', Number(process.env.NEAR)]] : []),   // NEAR=8: 가까이 당겨 찍는다 (작은 살림 보기)
  // SPOTS 에 @94_-325 처럼 적으면 이름 없는 자리 (x, z) 도 찍는다
  ...[...spots, ...(process.env.SPOTS || '').split(',').filter(s => s[0] === '@').map(s => [s, s.slice(1).replace('_', ',')])].filter(([n]) => !process.env.SPOTS || process.env.SPOTS.split(',').includes(n)).flatMap(([n, at]) => [['tp', at], ...(process.env.WEATHER ? [['weather', process.env.WEATHER]] : []), ...(process.env.HOUR ? [['hour', process.env.HOUR]] : []), ['wait', 3500], ['shot', name + '_' + n],
    // AIM=1: 같은 자리에서 우클릭 정조준 화면도 찍는다 (먼 곳의 안개 보기)
    ...(process.env.AIM ? [['move', 800, 300], ['rdown'], ['wait', 1500], ['shot', name + '_' + n + '_aim'], ['rup'], ['wait', 600]] : [])])];

// 출격 지도 화면 (mapscreen): MAPSCREEN=0..6 (지도 번호, 쉼표로 여럿, 기본 0), VIEW=가로x세로 로 출격한 뒤 창 크기를 바꿔 본다 (예: VIEW=800x600, VIEW=900x1400).
// 처음 펼 때의 멈춤도 잰다. HOUR=22 이면 밤 지도. 자리는 MapTable.cs 의 MapSpread.Fit 과 같은 셈이다 (EXITS: 그 지도의 탈출구 수).
const VIEW = (process.env.VIEW || '1600x1200').split('x').map(Number);
const MAP_EXITS = [11, 8, 8, 8, 8, 11, 8];
const mapSpread = (exits) => {
  const s = Math.min(VIEW[0] / 1920, VIEW[1] / 1080), w = VIEW[0] / s, h = VIEW[1] / s, top = 68 + exits * 30;
  const between = Math.min(h - 200, w - 1030), below = Math.min(w - 386, h - top - 428), tall = below > between * 1.05, side = tall ? below : between;
  const x = tall ? (w - side - 346) / 2 + 336 : (w - side) / 2, y = tall ? top + 68 : (h - side) / 2 + 10;
  const px = x - 336, py = tall ? top : Math.max(102, Math.min(y - 68, h - 894)), k = 1600 / w;
  return { at: (u, v) => [(x + side * u) * k, (y + side * v) * k], panel: (a, b) => [(px + a) * k, (py + b) * k], drag: (v) => side * v * k };
};
const mapScreenSteps = () => {
  const list = [...PREP];
  (process.env.MAPSCREEN || '0').split(',').map(Number).forEach((m, i) => {
    const s = mapSpread(MAP_EXITS[m]), n = 'mapscreen_' + m + '_';
    list.push(...(i ? [...(process.env.VIEW ? [['view', 1600, 1200]] : []), ['reload']] : []), ['click', 241, 376], ['wait', 4000], ['click', 1475, 29], ['wait', 2000], ['click', ...mapAt(m)], ['wait', 1500], ['click', 694, 658], ['wait', 22000],
      ['tp', 'stay'], ...(process.env.VIEW ? [['view', ...VIEW], ['wait', 2000]] : []), ...(process.env.HOUR ? [['hour', process.env.HOUR], ['wait', 1500]] : []),
      ['gap0'], ['press', 'm'], ['wait', 2500], ['gap1'], ['shot', n + '1_whole'],                                           // 처음 펴기
      ['click', ...s.panel(252, 318)], ['click', ...s.at(0.3, 0.3)], ['wait', 300], ['click', ...s.panel(46, 318)], ['click', ...s.at(0.62, 0.55)], ['wait', 300],
      ['click', ...s.panel(114, 318)], ['click', ...s.at(0.45, 0.72)], ['wait', 300], ['click', ...s.panel(183, 318)], ['click', ...s.at(0.72, 0.28)], ['wait', 600], ['shot', n + '2_marks'],   // 표시 네 가지
      ['click', ...s.at(0.3, 0.3)], ['move', ...s.at(0.62, 0.55)], ['wait', 800], ['shot', n + '3_erase_hover'],             // 하나 지우고 다른 하나에 마우스 대기
      ['zoom', 4], ['wait', 1000], ['shot', n + '4_near'],                                                                // 내 둘레
      ['drag', ...s.at(0.5, 0.75), -s.drag(0.5)], ['wait', 800], ['shot', n + '5_moved'],                                  // 끌어 옮기기
      ['click', ...s.panel(228, 425)], ['wait', 800], ['zoom', -9], ['wait', 500], ['press', 'm'],
      ['tp', '60,40'], ['wait', 1500], ['tp', '100,40'], ['wait', 1500], ['tp', '140,60'], ['wait', 1500], ['press', 'm'], ['wait', 1000], ['shot', n + '6_seen'], ['press', 'm'], ['wait', 300]);   // 가 본 곳
  });
  return list;
};

// 까마귀와 번개 (nature): 주거 구역 풀밭에서 까마귀 떼를 앉히고 날리고, 비 오는 날 번개가 번쩍인 순간을 찍는다.
const NATURE_STEPS = [...PREP, ['click', 241, 376], ['wait', 4000], ['click', 1475, 29], ['wait', 2000], ['click', ...mapAt(1)], ['wait', 1500], ['click', 694, 658], ['wait', 20000],
  ['tp', '275,92'], ['weather', 'Clear'], ['zoom', 2], ['wait', 2500], ['crows', 0.62, 0.12], ['crows', 0.34, 0.12], ['wait', 600], ['shot', 'nature_01_crows'], ['blast', 0.9, 0.3], ['wait', 900], ['shot', 'nature_02_flush'],
  ['zoom', -6], ['tp', '275,-108'], ['weather', 'Rain'], ['wait', 3000], ['shot', 'nature_03_rain'], ['flash', '0.6'], ['wait', 300], ['shot', 'nature_04_bolt']];

// 낮밤 (day): 고른 지도(DAY_MAP, 기본 0)의 한 자리(DAY_AT, 기본 병원 앞 네거리)에 서서 시각만 바꿔 가며 찍는다.
const DAY_STEPS = [...PREP, ['click', 241, 376], ['wait', 4000], ['click', 1475, 29], ['wait', 2000], ['shot', 'day_00_maps'],
  ['click', ...mapAt(Number(process.env.DAY_MAP || 0))], ['wait', 1500], ['click', 694, 658], ['wait', 15000], ['tp', process.env.DAY_AT || '222,168'], ['zoom', -4], ['wait', 2000],
  ...(process.env.HOURS || '5.2,6.5,9,13,17.5,18.8,19.4,19.8,21,1').split(',').flatMap((h, i) => [['hour', h], ['wait', 3000], ['shot', `day_${String(i + 1).padStart(2, '0')}_${h}`]])];

// 먼 풍경 (horizon): MAP 번호의 지도(0 공업 항만 … 6 늪지)에서 눈높이와 정조준으로 지평선을 시각과 날씨마다 찍는다.
// AT 은 설 자리 "x,z" (담장 가까이가 잘 보인다). 안개와 눈보라에서는 먼 풍경이 보이지 않아야 한다.
const HORIZON_STEPS = [...(Number(process.env.MAP || 0) > 0 ? PREP : []), ['click', 241, 376], ['wait', 4000], ['click', 1475, 29], ['wait', 2000],
  ['click', ...mapAt(Number(process.env.MAP || 0))], ['wait', 1500], ['click', 694, 658], ['wait', 20000], ['tp', process.env.AT || '0,-160'], ['weather', 'Clear'], ['hour', 12], ['wait', 2000], ['shot', 'horizon_00_top'],
  ['wheel', -4000], ['wait', 3000], ['shot', 'horizon_01_shoulder'],
  ...[['02_noon', 12, 'Clear'], ['03_dusk', 18.9, 'Clear'], ['04_night', 1, 'Clear'], ['05_dawn', 5.8, 'Clear'], ['06_cloudy', 12, 'Cloudy'], ['07_rain', 12, 'Rain'], ['08_fog', 12, 'Fog']].flatMap(([n, h, w]) =>
    [['weather', w], ['hour', h], ['wait', 1500], ['move', 800, 300], ['rdown'], ['wait', 2500], ['shot', 'horizon_' + n], ['rup'], ['wait', 1200]])];

// 지나간 자리 (tracks): MAP 번호의 지도에서 AT 자리부터 위로 걷고 달리며 발자국, 누운 풀, 물결, 먼지를 찍는다. SKY 는 날씨.
// 좋은 자리: 눈 MAP=5 AT=-330,-320.8 · 진흙 MAP=6 AT=-330,-279.4 · 얕은 물 MAP=6 AT=-206,-125.3 · 모래 MAP=3 AT=-243.2,-309.3 · 흙길 MAP=0 AT=-317.6,95.5
const TRACK_STEPS = [...(Number(process.env.MAP || 0) > 0 ? PREP : []), ['click', 241, 376], ['wait', 4000], ['click', 1475, 29], ['wait', 2000],
  ['click', ...mapAt(Number(process.env.MAP || 0))], ['wait', 1500], ['click', 694, 658], ['wait', 20000], ['tp', process.env.AT || '-317.6,95.5'], ['weather', process.env.SKY || 'Clear'], ['hour', 12], ['zoom', 6], ['wait', 2000],
  ['kdown', 'w'], ['wait', 1600], ['shot', 'tracks_1_walk'], ['kdown', 'Shift'], ['wait', 900], ['shot', 'tracks_2_run'], ['kup', 'Shift'], ['kup', 'w'], ['wait', 400], ['shot', 'tracks_3_behind'],
  ['wait', 5000], ['shot', 'tracks_4_grass_up'], ['kdown', 'd'], ['wait', 1500], ['shot', 'tracks_5_side'], ['kup', 'd'], ['wait', 30000], ['shot', 'tracks_6_faded'],
  ['gfx', 0], ['kdown', 'a'], ['wait', 1500], ['shot', 'tracks_7_low'], ['kup', 'a']];

// 항목별 비용 (perfx): 공장(또는 PERF_MAP 번호의 지도)에 출격해 화질 보통에서 그리기 항목을 하나씩 끄며 잰다 (개발용 TestToggle).
// 저장 파일이 없으면 공장만 열려 있으므로 PERF_MAP 을 쓰려면 먼저 perf 를 한 번 돌려 둔다 (같은 브라우저 저장소가 아니면 다시 열어야 함).
const PERFX_STEPS = [...(Number(process.env.PERF_MAP || 0) > 0 ? PREP : []), ['click', 241, 376], ['wait', 4000], ['gfx', 1], ['click', 1475, 29], ['wait', 2000],
  ['click', ...mapAt(Number(process.env.PERF_MAP || 0))], ['wait', 22000], ['fps', '그대로', 10000]];
for (const t of ['shadow', 'aa', 'lights', 'props', 'actors', 'fx', 'hud', 'world'])
  PERFX_STEPS.push(['toggle', t + '=0'], ['wait', 1500], ['fps', t + ' 끔', 10000], ['toggle', 'reset'], ['wait', 1500]);
PERFX_STEPS.push(['toggle', 'shadow=0,aa=0,lights=0'], ['wait', 1500], ['fps', '그림자·다중 표본·조명 끔', 10000], ['toggle', 'reset']);

// 해 그림자 손보기 비용 (perfs): perfx 처럼 출격해 화질 보통에서 해 그림자의 단계 나눔·지도 크기·부드러움·거리를 바꿔 가며 잰다.
const PERFS_STEPS = [...PERFX_STEPS.slice(0, PERFX_STEPS.findIndex((s) => s[0] === 'fps') + 1), ['toggle', 'casters']];
for (const [t, n] of [['shadow=0', '해 그림자 끔'], ['cascades=1', '단계 나눔 1'], ['sres=1024', '지도 1024'], ['shard', '딱딱한 그림자'], ['sdist=30', '거리 30m'],
  ['cascades=1,sres=1024', '단계 1·지도 1024'], ['cascades=1,shard', '단계 1·딱딱'], ['cascades=1,sres=1024,shard', '단계 1·1024·딱딱'], ['cast:소품=0,cast:나무=0', '소품·나무 그림자 끔'], ['cast:actors=0', '인형 그림자 끔']])
  PERFS_STEPS.push(['toggle', t], ['wait', 1500], ['fps', n, 10000], ['toggle', 'reset'], ['wait', 1500]);
PERFS_STEPS.push(['fps', '되돌림', 10000]);

// 은신처 항목별 비용 (perfh): 시작 화면과 은신처 창고 탭을 화질 보통에서 재고, 그리기 항목을 하나씩 끈다.
const PERFH_STEPS = [['gfx', 1], ['wait', 2000], ['fps', '시작 화면', 8000], ['click', 241, 376], ['wait', 4000], ['fps', '은신처 그대로', 8000]];
for (const t of ['hud', 'room', 'doll', 'pointshadow', 'shadow', 'aa', 'lights'])
  PERFH_STEPS.push(['toggle', t + '=0'], ['wait', 1500], ['fps', t + ' 끔', 8000], ['toggle', 'reset'], ['wait', 1500]);
PERFH_STEPS.push(['gfx', 0], ['wait', 2000], ['fps', '은신처 낮음', 8000], ['gfx', 2], ['wait', 2000], ['fps', '은신처 높음', 8000]);

// 마무리 점검 (final): 시작 화면, 은신처 탭 8개, 출격 지도 고르기, 지도 다섯 곳마다 출격 장면과 짧은 교전(개발용 TestSpawnEnemy)을 찍는다.
// 공장에 한 번 출격해 저장 파일을 만든 뒤 경험치를 올려(모든 지도 열림) 지도마다 처음부터 다시 불러온다. 출격 전에 창고 첫 칸 무기를 Ctrl+클릭으로 장착한다.
const FINAL_STEPS = [['shot', 'final_01_title'], ['click', 241, 376], ['wait', 4000]];
ROOM_TABS.forEach(([t, x], i) => FINAL_STEPS.push(['click', x, 29], ['wait', 2500], ['shot', 'final_' + String(i + 2).padStart(2, '0') + '_' + t]));
FINAL_STEPS.push(['click', 393, 29], ['wait', 1500], ['cclick', 1230, 160], ['wait', 1500], ['click', 1475, 29], ['wait', 2000], ['shot', 'final_10_maps']);
PERF_CARDS.forEach(([c], i) => {
  if (i > 0) FINAL_STEPS.push(['click', 241, 376], ['wait', 4000], ['cclick', 1230, 160], ['wait', 1500], ['click', 1475, 29], ['wait', 2000]);
  FINAL_STEPS.push(['click', ...mapAt(c)], ['wait', 1500], ['click', 694, 658], ['wait', 22000], ['shot', 'final_map' + c + '_1_raid'],
    ['zoom', -3], ['wait', 1500], ['shot', 'final_map' + c + '_2_far'], ['zoom', 3], ['wait', 800],
    ['spawn', 0.66, 0.4, '교전'], ['move', 1056, 470], ['wait', 3000], ['slow', 0.15], ['burst', 3, 60, 'final_map' + c + '_3_fight'], ['slow', 1], ['wait', 2500], ['shot', 'final_map' + c + '_4_after']);
  FINAL_STEPS.push(...(i === 0 ? [['xp'], ['reload']] : [['reload']]));
});

(async () => {
  const browser = await chromium.launch({ args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist', '--autoplay-policy=no-user-gesture-required'] });
  const page = await browser.newPage({ viewport: { width: 1600, height: 1200 }, deviceScaleFactor: Number(process.env.SCALE || 1) });
  if (process.argv[3] === 'sound') await page.addInitScript(() => {
    // 웹 오디오 엿보기: 소리 시작 횟수와 최종 출력(스피커로 가는 소리) 크기
    const S = window.__snd = { starts: 0, kinds: {}, peak: 0, clip: 0, active: 0, ticks: 0, silent: 0, bufPeak: new WeakMap() };
    const start = AudioBufferSourceNode.prototype.start;
    const stop = AudioBufferSourceNode.prototype.stop;
    AudioBufferSourceNode.prototype.stop = function (...a) {
      // 막 시작한 소리를 곧바로 멈추면 (0.02초 안) 들리지 않는다
      if (this.__startAt !== undefined && (a[0] || 0) - this.__startAt < 0.02) S.killed = (S.killed || 0) + 1;
      return stop.apply(this, a);
    };
    AudioBufferSourceNode.prototype.start = function (...a) {
      S.starts++;
      this.__startAt = a[0] || this.context.currentTime;
      const b = this.buffer, k = b ? b.sampleRate + 'Hz/' + (b.duration < 0.2 ? '~0.1' : b.duration < 1 ? '~0.5' : b.duration < 3 ? '~2' : 'loop') + 's' : '?';
      S.kinds[k] = (S.kinds[k] || 0) + 1;
      // 소리 자료 자체가 비었는지 (모두 0 이면 '빈 자료')
      if (b) {
        let m = S.bufPeak.get(b);
        if (m === undefined) { m = 0; const d = b.getChannelData(0); for (let i = 0; i < d.length; i += 7) { const v = Math.abs(d[i]); if (v > m) m = v; } S.bufPeak.set(b, m); }
        if (m < 1e-4) S.silent++;
      }
      return start.apply(this, a);
    };
    const connect = AudioNode.prototype.connect;
    const taps = new Map();
    AudioNode.prototype.connect = function (dst, ...a) {
      if (dst instanceof AudioDestinationNode) {
        // 스피커로 가는 모든 소리를 오디오 스레드(AudioWorklet)에서 표본 하나하나 본다 (화면 그리기가 느려도 놓치지 않게)
        let sp = taps.get(dst.context);
        if (!sp) {
          const ctx = dst.context;
          sp = ctx.createGain(); taps.set(ctx, sp); S.ctx = ctx;
          const code = `registerProcessor('tap', class extends AudioWorkletProcessor {
            constructor() { super(); this.m = 0; this.c = 0; this.n = 0; this.a = 0; }
            process(ins) {
              let m = 0;
              for (const ch of ins[0] || []) for (let i = 0; i < ch.length; i++) { const v = ch[i] < 0 ? -ch[i] : ch[i]; if (v > m) m = v; if (v >= 0.999) this.c++; }
              this.m = Math.max(this.m, m); if (m > 0.01) this.a++; this.n++;
              if (this.n >= 16) { this.port.postMessage([this.m, this.c, this.a, this.n]); this.m = 0; this.c = 0; this.a = 0; this.n = 0; }
              return true;
            }
          });`;
          ctx.audioWorklet.addModule(URL.createObjectURL(new Blob([code], { type: 'application/javascript' }))).then(() => {
            const w = new AudioWorkletNode(ctx, 'tap', { numberOfInputs: 1, numberOfOutputs: 1, outputChannelCount: [1] });
            w.port.onmessage = (e) => { const [m, c, a, n] = e.data; S.peak = Math.max(S.peak, m); S.clip += c; S.active += a; S.ticks += n; };
            const mute = ctx.createGain(); mute.gain.value = 0;
            connect.call(sp, w); connect.call(w, mute); connect.call(mute, dst);
          });
        }
        S.taps = (S.taps || 0) + 1;
        connect.call(this, sp);
      }
      return connect.call(this, dst, ...a);
    };
  });
  // 개발용 SendMessage 를 쓰려고 첫 화면 문서를 고쳐 유니티 인스턴스를 window.__unity 에 붙잡아 둔다
  await page.route(/index\.html$/, async route => {
    const res = await route.fetch();
    const body = (await res.text()).replace('.then((unityInstance) => {', '.then((unityInstance) => { window.__unity = unityInstance;');
    await route.fulfill({ response: res, body });
  });
  const logs = [];
  page.on('console', m => { if (m.type() === 'error' || /Exception|돌코프/.test(m.text())) logs.push(m.type() + ': ' + m.text().slice(0, 900)); });
  page.on('pageerror', e => logs.push('pageerror: ' + e.message));
  const url = process.env.GAME_URL || 'http://127.0.0.1:8765/index.html';
  if (SAVED) {
    // 같은 주소의 빈 쪽에서 저장소를 먼저 만들어 둔다 (모양은 유니티 IDBFS 와 같다: 21판, FILE_DATA, timestamp 색인)
    await page.route(/seed-save$/, r => r.fulfill({ contentType: 'text/html', body: '<title>seed</title>' }));
    await page.goto(new URL('seed-save', url).href);
    await page.evaluate((rows) => new Promise((ok, no) => {
      const q = indexedDB.open('/idbfs', 21);
      q.onupgradeneeded = () => q.result.createObjectStore('FILE_DATA').createIndex('timestamp', 'timestamp', { unique: false });
      q.onerror = () => no(q.error);
      q.onsuccess = () => {
        const t = q.result.transaction('FILE_DATA', 'readwrite'), s = t.objectStore('FILE_DATA');
        for (const r of rows) { const v = { timestamp: new Date(r.time), mode: r.mode }; if (r.data !== null) v.contents = Uint8Array.from(atob(r.data), c => c.charCodeAt(0)); s.put(v, r.key); }
        t.oncomplete = () => { q.result.close(); ok(); }; t.onerror = () => no(t.error);
      };
    }), JSON.parse(require('fs').readFileSync(SAVE, 'utf8')));
  }
  await page.goto(url);
  for (let i = 0; i < 30; i++) {
    await page.waitForTimeout(4000);
    if (await page.evaluate(() => { const b = document.querySelector('#unity-loading-bar'); return !b || b.style.display === 'none'; })) break;
  }
  await page.waitForTimeout(6000);
  const box = async () => { await page.evaluate(() => window.scrollTo(0, 0)); return page.locator('#unity-canvas').boundingBox(); };
for (const st of (process.argv[3] === 'mapscreen' ? mapScreenSteps() : process.argv[3] === 'notes' ? notesSteps() : process.argv[3] === 'guide' ? GUIDE_STEPS : process.argv[3] === 'icons' ? ICON_STEPS : process.argv[3] === 'impacts' ? impactSteps() : process.argv[3] === 'worn' ? WORN_STEPS : process.argv[3] === 'outfits' ? [...PREP, ...OUTFIT_STEPS] : process.argv[3] === 'enemylife' ? [...PREP, ...ENEMYLIFE_STEPS] : process.argv[3] === 'hideday' ? HIDEDAY_STEPS : process.argv[3] === 'floors' ? FLOOR_STEPS : process.argv[3] === 'roam' ? ROAM_STEPS : process.argv[3] === 'life' ? LIFE_STEPS : process.argv[3] === 'dropfurn' ? DROPFURN_STEPS : process.argv[3] === 'movefurn' ? MOVEFURN_STEPS : process.argv[3] === 'hospital' ? spotSteps('hospital', 0, HOSPITAL_SPOTS) : process.argv[3] === 'factory' ? spotSteps('factory', 0, FACTORY_SPOTS) : process.argv[3] === 'port' ? spotSteps('port', 0, PORT_SPOTS) : process.argv[3] === 'industry' ? spotSteps('industry', 0, INDUSTRY_SPOTS) : process.argv[3] === 'residential' ? spotSteps('residential', 1, [...TOWN_SPOTS, ...SUBURB_SPOTS]) : process.argv[3] === 'woods' ? spotSteps('woods', 2, WOODS_SPOTS) : process.argv[3] === 'resort' ? spotSteps('resort', 3, RESORT_SPOTS) : process.argv[3] === 'downtown' ? spotSteps('downtown', 4, CITY_SPOTS) : process.argv[3] === 'nature' ? NATURE_STEPS : process.argv[3] === 'marsh' ? spotSteps('marsh', 6, MARSH_SPOTS) : process.argv[3] === 'airfield' ? spotSteps('airfield', 5, AIRFIELD_SPOTS) : process.argv[3] === 'scopes' ? SCOPES_STEPS : process.argv[3] === 'guns' ? GUNS_STEPS : process.argv[3] === 'avatars' ? AVATAR_STEPS : process.argv[3] === 'looks' ? LOOKS_STEPS : process.argv[3] === 'skin' ? SKIN_STEPS : process.argv[3] === 'hair' ? HAIR_STEPS : process.argv[3] === 'scroll' ? SCROLL_STEPS : process.argv[3] === 'hairs' ? HAIRS_STEPS : process.argv[3] === 'pose' ? POSE_STEPS : process.argv[3] === 'walk' ? WALK_STEPS : process.argv[3] === 'fight' ? FIGHT_STEPS : process.argv[3] === 'ui' ? UI_STEPS : process.argv[3] === 'boom' ? BOOM_STEPS : process.argv[3] === 'aim' ? AIM_STEPS : process.argv[3] === 'sound' ? SOUND_STEPS : process.argv[3] === 'room' ? ROOM_STEPS : process.argv[3] === 'dress' ? DRESS_STEPS : process.argv[3] === 'rush' ? RUSH_STEPS : process.argv[3] === 'tactics' ? TACTICS_STEPS : process.argv[3] === 'perf' ? PERF_STEPS : process.argv[3] === 'load' ? LOAD_STEPS : process.argv[3] === 'perfx' ? PERFX_STEPS : process.argv[3] === 'tracks' ? TRACK_STEPS : process.argv[3] === 'horizon' ? HORIZON_STEPS : process.argv[3] === 'day' ? DAY_STEPS : process.argv[3] === 'perfh' ? PERFH_STEPS : process.argv[3] === 'final' ? FINAL_STEPS : process.argv[3] === 'stations' ? STATION_STEPS : process.argv[3] === 'furnish' ? FURNISH_STEPS : process.argv[3] === 'perfs' ? PERFS_STEPS : process.argv[3] === 'mates' ? MATES_STEPS : process.argv[3] === 'heal' ? HEAL_STEPS : process.argv[3] === 'faces' ? FACES_STEPS : STEPS).slice(0, Number(process.argv[4]) || 9999)) {   // 넷째 값: 앞에서 몇 단계만
    const b = await box();
    const k = b.width / 1600;
    if (st[0] === 'gap0') { await page.evaluate(() => { let l = performance.now(); window.__g = []; const f = () => { const n = performance.now(); window.__g.push(Math.round(n - l)); l = n; requestAnimationFrame(f); }; requestAnimationFrame(f); }); continue; }
    if (st[0] === 'gap1') { console.log('가장 긴 멈춤(ms): ' + await page.evaluate(() => window.__g.slice().sort((a, b) => b - a).slice(0, 8).join(', '))); continue; }
    if (st[0] === 'shot') await page.screenshot({ path: out + st[1] + '.png', clip: b });
    else if (st[0] === 'testtone') await page.evaluate(() => {   // 엿보기 확인용: 짧은 잡음을 직접 틀어 본다
      const S = window.__snd; if (!S || !S.ctx) return;
      const c = S.ctx, b = c.createBuffer(1, 1600, 32000), d = b.getChannelData(0);
      for (let i = 0; i < d.length; i++) d[i] = (Math.random() * 2 - 1) * 0.3;
      const src = c.createBufferSource(), g = c.createGain(); src.buffer = b; g.gain.value = 0.5; src.connect(g); g.connect(c.destination); src.start();
    });
    else if (st[0] === 'mark') console.log(st[1] + ': ' + await page.evaluate(() => {
      const S = window.__snd; if (!S) return '엿보기 없음';
      const ctx = S.ctx ? S.ctx.state : '연결 전';
      let r = `소리 시작 ${S.starts}번 (빈 자료 ${S.silent}) [${Object.entries(S.kinds).map(([k, v]) => k + ' ×' + v).join(', ')}] 출력 최대 ${S.peak.toFixed(3)} 잘림 ${S.clip} 소리 난 시간 ${S.ticks ? Math.round(100 * S.active / S.ticks) : 0}% (오디오 ${ctx})`;
      r += ' 시작 직후 멈춤 ' + (S.killed || 0) + '번';
      S.starts = 0; S.silent = 0; S.killed = 0; S.kinds = {}; S.peak = 0; S.clip = 0; S.active = 0; S.ticks = 0;
      return r;
    }));
    else if (st[0] === 'fps') console.log(st[1] + ': ' + await page.evaluate((ms) => new Promise((res) => {   // 프레임 간격 재기
      const t = []; const t0 = performance.now();
      const f = (now) => { t.push(now); if (now - t0 < ms) requestAnimationFrame(f); else {
        const d = []; for (let i = 1; i < t.length; i++) d.push(t[i] - t[i - 1]);
        const s = [...d].sort((a, b) => a - b), q = (p) => s[Math.min(s.length - 1, Math.floor(p * s.length))] || 0;
        const avg = d.reduce((a, b) => a + b, 0) / Math.max(1, d.length);
        res(`프레임 ${d.length}개, 평균 ${avg.toFixed(1)}ms (${(1000 / Math.max(1, avg)).toFixed(1)}fps), 중간 ${q(0.5).toFixed(1)}, 95% ${q(0.95).toFixed(1)}, 최대 ${q(1).toFixed(1)}ms`);
      } };
      requestAnimationFrame(f);
    }), st[2]));
    else if (st[0] === 'xp') console.log('경험치 올리기: ' + await page.evaluate(() => new Promise((res) => {   // 저장 파일의 경험치를 크게 (모든 지도 열기)
      const req = indexedDB.open('/idbfs');
      req.onerror = () => res('열기 실패');
      req.onsuccess = () => {
        const st = req.result.transaction('FILE_DATA', 'readwrite').objectStore('FILE_DATA');
        const kr = st.getAllKeys();
        kr.onsuccess = () => {
          const key = kr.result.find(k => String(k).endsWith('profile.json'));
          if (!key) return res('저장 파일 없음');
          const g = st.get(key);
          g.onsuccess = () => { const v = g.result; v.contents = new TextEncoder().encode(new TextDecoder().decode(v.contents).replace(/"xp":\s*\d+/, '"xp": 50000000')); v.timestamp = new Date(); st.put(v, key).onsuccess = () => res('됨'); };
        };
      };
    })));
    else if (st[0] === 'dump') {   // 저장소를 파일로 떠 둔다 (다음 촬영이 심어 쓴다)
      const rows = await page.evaluate(() => new Promise((ok, no) => {
        const q = indexedDB.open('/idbfs'); q.onerror = () => no(q.error);
        q.onsuccess = () => {
          const s = q.result.transaction('FILE_DATA').objectStore('FILE_DATA'), out = [], c = s.openCursor();
          c.onsuccess = () => {
            const n = c.result; if (!n) { q.result.close(); return ok(out); }
            const d = n.value.contents; out.push({ key: n.key, time: +n.value.timestamp, mode: n.value.mode, data: d ? btoa(Array.from(d, x => String.fromCharCode(x)).join('')) : null }); n.continue();
          };
        };
      }));
      if (rows.some(r => r.key.endsWith('profile.json'))) { const fs = require('fs'), tmp = SAVE + '.' + process.pid; fs.writeFileSync(tmp, JSON.stringify(rows)); fs.renameSync(tmp, SAVE); }
    }
    else if (st[0] === 'reload') {   // 처음부터 다시 불러오기 (시작 화면으로)
      await page.reload();
      for (let i = 0; i < 30; i++) { await page.waitForTimeout(4000); if (await page.evaluate(() => { const b = document.querySelector('#unity-loading-bar'); return !b || b.style.display === 'none'; })) break; }
      await page.waitForTimeout(6000);
    }
    else if (st[0] === 'click') { await page.mouse.move(b.x + st[1] * k, b.y + st[2] * k); await page.mouse.down(); await page.waitForTimeout(80); await page.mouse.up(); }
    else if (st[0] === 'wait') await page.waitForTimeout(st[1]);
    else if (st[0] === 'key') { await page.keyboard.down(st[1]); await page.waitForTimeout(st[2]); await page.keyboard.up(st[1]); }
    else if (st[0] === 'press') await page.keyboard.press(st[1]);
    else if (st[0] === 'cclick') { await page.keyboard.down('Control'); await page.mouse.move(b.x + st[1] * k, b.y + st[2] * k); await page.mouse.down(); await page.waitForTimeout(80); await page.mouse.up(); await page.keyboard.up('Control'); }
    else if (st[0] === 'zoom')   // 휠 이벤트를 화면에 직접 보낸다 (playwright 의 휠은 게임에 닿지 않음). 양수: 가까이
      await page.evaluate((n) => { const c = document.querySelector('#unity-canvas'); const r = c.getBoundingClientRect(); for (let i = 0; i < Math.abs(n); i++) c.dispatchEvent(new WheelEvent('wheel', { deltaY: n > 0 ? -100 : 100, bubbles: true, cancelable: true, clientX: r.x + r.width / 2, clientY: r.y + r.height / 2 })); }, st[1]);
    else if (st[0] === 'view') {   // 창 크기 바꾸기 (게임이 전체 화면을 켜 두므로 먼저 끄고 그림판 크기를 바꾼다)
      await page.evaluate(async ([w, h]) => { if (document.fullscreenElement) await document.exitFullscreen(); const c = document.querySelector('#unity-canvas'); c.style.width = w + 'px'; c.style.height = h + 'px'; }, [st[1], st[2]]);
      await page.waitForTimeout(500);
    }
    else if (st[0] === 'kdown') await page.keyboard.down(st[1]);
    else if (st[0] === 'kup') await page.keyboard.up(st[1]);
    else if (st[0] === 'move') await page.mouse.move(b.x + st[1] * k, b.y + st[2] * k);
    else if (st[0] === 'spawn') await page.evaluate(([x, y, f]) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestSpawnEnemy', x + ',' + y + (f ? ',' + f : '')), [st[1], st[2], st[3] || '']);
    else if (st[0] === 'squad') await page.evaluate(([x, y, n, f]) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestSquad', x + ',' + y + ',' + n + (f ? ',' + f : '')), [st[1], st[2], st[3], st[4] || '']);
    else if (st[0] === 'station') await page.evaluate((a) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestStation', String(a)), st[1]);   // 걷는 은신처 시설 앞에 서기
    else if (st[0] === 'furnish') await page.evaluate((a) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestFurnish', String(a)), st[1]);   // 걷는 은신처 방에 가구 놓기
    else if (st[0] === 'floor') await page.evaluate((a) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestFloor', String(a)), st[1]);   // 걷는 은신처의 층과 방
    else if (st[0] === 'life') await page.evaluate((a) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestLife', String(a)), st[1]);   // 동료에게 몸짓 시키기
    else if (st[0] === 'enemylife') await page.evaluate((a) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestEnemyLife', a), st[1]);   // 적의 생활 장면
    else if (st[0] === 'dwelling') await page.evaluate((a) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestDwelling', String(a)), st[1]);   // 거처 등급 올리기
    else if (st[0] === 'mates') await page.evaluate((a) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestCompanions', a), st[1] || '');   // 모든 동료 합류 (이름표를 주면 그 동료를 마주 세운다)
    else if (st[0] === 'face') await page.evaluate((a) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestFace', a), st[1]);   // 모든 인형의 표정 (빈 값: 원래대로)
    else if (st[0] === 'guide') await page.evaluate((a) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestGuide', a), st[1]);   // 길잡이를 이 단계부터
    else if (st[0] === 'note') await page.evaluate((a) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestNote', String(a)), st[1]);   // 출격 중: 번째 쪽지 앞에 서기, 은신처: 지도마다 그 수만큼 읽고 기록장 펴기
    else if (st[0] === 'items') await page.evaluate((a) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestItems', a), st[1]);   // 창고를 이 번째 물건부터 채운다
    else if (st[0] === 'wear') await page.evaluate((a) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestWear', a), st[1]);   // "물건,물건…" 을 맞는 칸에 걸친다
    else if (st[0] === 'equip') await page.evaluate((a) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestEquip', a), st[1]);   // 1번 칸에 "총,부착물…"
    else if (st[0] === 'hurt') await page.evaluate((a) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestHurt', a), st[1] || '');   // 주인공을 다치게 (적: 가까운 적을 한 대, 적쓰러짐: 쓰러뜨림)
    else if (st[0] === 'tp') await page.evaluate((a) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestTeleport', a), st[1]);   // 주인공을 "x,z" 로
    else if (st[0] === 'hour') await page.evaluate((h) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestHour', String(h)), st[1]);   // 출격 지역의 시각 (0~24)
    else if (st[0] === 'weather') await page.evaluate((w) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestWeather', w), st[1]);   // 날씨 (Clear·Cloudy·Fog·Rain·Blizzard)
    else if (st[0] === 'gfx') await page.evaluate((g) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestGraphics', String(g)), st[1]);   // 화질 0·1·2
    else if (st[0] === 'toggle') await page.evaluate((a) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestToggle', a), st[1]);   // 그리기 항목 끄고 켜기
    else if (st[0] === 'slow') await page.evaluate((k) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestTimeScale', String(k)), st[1]);
    else if (st[0] === 'wall') await page.evaluate(([x, y]) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestWall', x + ',' + y), [st[1], st[2]]);
    else if (st[0] === 'crows') await page.evaluate(([x, y]) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestCrows', x + ',' + y), [st[1], st[2]]);
    else if (st[0] === 'flash') await page.evaluate((k) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestFlash', k), st[1]);
    else if (st[0] === 'blast') await page.evaluate(([x, y]) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestBlast', x + ',' + y), [st[1], st[2]]);
    else if (st[0] === 'impact') await page.evaluate((a) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestImpact', a), st[1]);   // "재질" 또는 "창문·빨래·마네킹·표지판·허수아비,발 수"
    else if (st[0] === 'burst') {   // 왼쪽 단추를 누른 채 여러 장 찍기
      await page.mouse.down();
      for (let i = 1; i <= st[1]; i++) { await page.waitForTimeout(st[2]); await page.screenshot({ path: out + st[3] + '_' + i + '.png', clip: b }); }
      await page.mouse.up();
    }
    else if (st[0] === 'rdown') await page.mouse.down({ button: 'right' });
    else if (st[0] === 'rup') await page.mouse.up({ button: 'right' });
    else if (st[0] === 'rhold') {   // 마우스를 옮겨 우클릭을 누른 채 기다렸다가 찍고 놓는다
      await page.mouse.move(b.x + st[1] * k, b.y + st[2] * k);
      await page.mouse.down({ button: 'right' }); await page.waitForTimeout(st[3]);
      await page.screenshot({ path: out + st[4] + '.png', clip: b }); await page.mouse.up({ button: 'right' });
    }
    else if (st[0] === 'drag') { await page.mouse.move(b.x + st[1] * k, b.y + st[2] * k); await page.mouse.down(); for (let i = 1; i <= 10; i++) { await page.mouse.move(b.x + st[1] * k, b.y + (st[2] + st[3] * i / 10) * k); await page.waitForTimeout(50); } await page.mouse.up(); }
    else if (st[0] === 'wheelat') { await page.mouse.move(b.x + st[1] * k, b.y + st[2] * k); for (let i = 0; i < 5; i++) { await page.mouse.wheel(0, st[3] / 5); await page.waitForTimeout(100); } }
    else if (st[0] === 'wheel') { await page.mouse.move(b.x + b.width / 2, b.y + b.height / 2); for (let i = 0; i < 6; i++) { await page.mouse.wheel(0, st[1] / 6); await page.waitForTimeout(150); } }
  }
  console.log(logs.length ? logs.join('\n') : '게임 오류 기록 없음');
  await browser.close();
})();
