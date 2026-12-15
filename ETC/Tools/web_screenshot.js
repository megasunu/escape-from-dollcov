// 브라우저판을 이 컴퓨터에서 띄워 게임 화면을 자동으로 찍는다.
// 준비:
//   git fetch origin gh-pages && mkdir -p /tmp/web && git archive FETCH_HEAD | tar -x -C /tmp/web
//   (cd /tmp/web && python3 -m http.server 8765 --bind 127.0.0.1) &   ← 따로 띄워 둔다
// 실행: node ETC/Tools/web_screenshot.js <저장 폴더> [looks|skin|hair|pose|walk|fight|ui]   (looks: 외형 꾸미기 화면만, skin: 피부 층 확대, hair: 무작위 머리 12번, pose: 캐릭터 자세, walk: 걸어 다니는 은신처, fight: 사격·교전, ui: 인터페이스 여러 화면, boom: 느린 화면의 폭발, aim: 긴 총 겨누는 팔)
// 좌표는 찍힌 사진(가로 1600) 기준이다. 사진을 보고 단추 위치를 골라 STEPS 를 고치면 된다.
const { chromium } = require('playwright');
const out = (process.argv[2] || '/tmp/shots').replace(/\/?$/, '/');
require('fs').mkdirSync(out, { recursive: true });

const STEPS = [
  ['shot', '1_title'],
  ['click', 241, 376], ['wait', 4000], ['shot', '2_hideout'],   // 은신처로
  ['click', 883, 29], ['wait', 1500], ['shot', '2b_looks'],     // 외형 탭
  ['click', 965, 29], ['wait', 1500], ['shot', '2c_records'],   // 기록 탭
  ['click', 393, 29], ['wait', 1000],                           // 창고 탭으로 돌아가기
  ['click', 1475, 29], ['wait', 2000], ['shot', '3_maps'],      // 출격 ▶
  ['click', 293, 731], ['wait', 20000], ['shot', '4_raid'],     // 외곽 공장지대로 출격
  ['press', 'Tab'], ['wait', 2000], ['shot', '6_inventory'], ['press', 'Tab'], ['wait', 500],
  ['rhold', 1350, 300, 1500, '7_aim'],                          // 우클릭 정조준 (오른쪽 위를 겨눔)
  ['key', 'w', 4000], ['key', 'd', 2500], ['wheel', -1200], ['wait', 2000], ['shot', '5_move'],
];

// 외형 꾸미기 화면 (좌표는 위와 같이 가로 1600 기준. 화면 아래쪽 단추는 세로 1200 기준 위치)
const LOOKS_STEPS = [
  ['click', 241, 376], ['wait', 4000],                          // 은신처로
  ['click', 883, 29], ['wait', 2500], ['shot', 'looks_1_head'], // 외형 탭 (머리)
  ['click', 737, 1114], ['wait', 2000], ['shot', 'looks_2_face'], // 얼굴 보기
  ['click', 132, 543], ['wait', 800],                           // 오드아이 켜기
  ['click', 1256, 366], ['wait', 2000], ['shot', 'looks_3_oddeye'], // 오른쪽 눈동자 황금
  ['click', 157, 128], ['wait', 2000], ['shot', 'looks_4_upper'], // 상체 탭
  ['click', 630, 1153], ['wait', 2000], ['shot', 'looks_5_bare'],  // 의상 벗기기
  ['click', 910, 1153], ['wait', 2000], ['shot', 'looks_5b_anatomy'],      // 세부 조각 보기 (개발용)
  ['click', 737, 1114], ['wait', 2500], ['shot', 'looks_5c_anatomy_face'], // 얼굴
  ['click', 416, 128], ['wait', 2500], ['shot', 'looks_5d_anatomy_hands'], // 손톱 탭 (손 보기)
  ['click', 910, 1153], ['wait', 1000],                                   // 세부 조각 보기 끄기
  ['click', 330, 128], ['wait', 2000], ['shot', 'looks_6_skin'],  // 피부·체형 탭
  ['click', 416, 128], ['wait', 1500],                          // 손톱 탭
  ['click', 1511, 364], ['wait', 2500], ['shot', 'looks_7_nails'], // 손톱 무작위
  ['click', 71, 128], ['wait', 800],                            // 머리 탭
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
const SCROLL_STEPS = [['click', 241, 376], ['wait', 4000], ['click', 883, 29], ['wait', 2500], ['shot', 'scroll_0']];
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
const HAIRS_STEPS = [['click', 241, 376], ['wait', 4000], ['click', 883, 29], ['wait', 2500]];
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
  ['click', 1475, 29], ['wait', 2000], ['click', 293, 731], ['wait', 20000],
  ['shot', 'pose_04_raid_idle'],
  ['zoom', 4], ['wait', 1500], ['shot', 'pose_05_near_idle'],
  ['move', 1000, 420], ['rdown'], ['wait', 1000], ['shot', 'pose_08_aim'],
  ['kdown', 'a'], ['wait', 700], ['shot', 'pose_09_aim_strafe'], ['kup', 'a'],
  ['kdown', 's'], ['wait', 700], ['shot', 'pose_10_aim_back'], ['kup', 's'], ['rup'], ['wait', 600],
  ['kdown', 'w'], ['wait', 900], ['shot', 'pose_06_walk'],
  ['kdown', 'Shift'], ['wait', 900], ['shot', 'pose_07_sprint'], ['kup', 'Shift'], ['kup', 'w'], ['wait', 600],
  ['press', 'c'], ['wait', 1000], ['shot', 'pose_11_crouch'],
  ['kdown', 'd'], ['wait', 700], ['shot', 'pose_12_crouch_walk'], ['kup', 'd'], ['press', 'c'], ['wait', 600],
  ['press', '2'], ['wait', 1500], ['shot', 'pose_13_pistol'],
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

// 사격과 교전 (fight): 기관단총을 들고 출격해 화면 자리에 적 병사를 세워(개발용 TestSpawnEnemy) 맞히고 쓰러뜨리고,\n// 시험 벽(개발용 TestWall)을 세워 쏘고, 화면 위쪽 땅에 폭발을 일으키고(개발용 TestBlast), 가까이서 쏜다. 찍는 동안에도 게임 시간이 흐른다.
// 'burst' 는 왼쪽 단추를 누른 채 정한 간격으로 여러 장을 찍는다 (총구 불꽃·탄피·맞은 자리).
const FIGHT_STEPS = [
  ['click', 241, 376], ['wait', 4000],
  ['cclick', 1230, 160], ['wait', 2000],                         // 창고 첫 칸의 기관단총 장착
  ['click', 1475, 29], ['wait', 2000], ['click', 293, 731], ['wait', 20000],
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
  ['click', 1475, 29], ['wait', 2000], ['shot', 'ui_14_maps'], ['click', 293, 731], ['wait', 20000],
  ['shot', 'ui_15_raid'],
  ['press', 'Tab'], ['wait', 2000], ['shot', 'ui_16_inventory'],
  ['cclick', 70, 355], ['wait', 1500], ['shot', 'ui_17_inventory_ctrl'], ['press', 'Tab'], ['wait', 800],
  ['hurt'], ['wait', 1000], ['shot', 'ui_18_raid_hurt'],
];

// 긴 총 겨누기 (aim): 기관단총을 들고 출격해 가까이 당긴 뒤 화면 아래(카메라 쪽)·왼쪽·오른쪽·위를 겨눠 팔 모양을 여러 방향에서 찍는다.
const AIM_STEPS = [
  ['click', 241, 376], ['wait', 4000],
  ['cclick', 1230, 160], ['wait', 2000],
  ['click', 1475, 29], ['wait', 2000], ['click', 293, 731], ['wait', 20000],
  ['hurt'], ['zoom', 9], ['wait', 1500],
  ['move', 800, 1150], ['rdown'], ['wait', 1200], ['shot', 'aim_1_front'],
  ['move', 150, 640], ['wait', 1200], ['shot', 'aim_2_left'],
  ['move', 1450, 640], ['wait', 1200], ['shot', 'aim_3_right'],
  ['move', 800, 150], ['wait', 1200], ['shot', 'aim_4_back'], ['rup'],
  ['move', 800, 1150], ['wait', 1500], ['shot', 'aim_5_front_rest'],
];

// 폭발 (boom): 아주 느린 화면에서 폭발을 일으켜 불덩이가 커지고 연기로 바뀌는 모습을 여러 장 찍는다.
const BOOM_STEPS = [
  ['click', 241, 376], ['wait', 4000],
  ['click', 1475, 29], ['wait', 2000], ['click', 293, 731], ['wait', 20000],
  ['zoom', 3], ['wait', 800], ['slow', 0.02], ['blast', 0.36, 0.42],
];
for (let i = 1; i <= 8; i++) BOOM_STEPS.push(['shot', 'boom_' + String(i).padStart(2, '0')]);
BOOM_STEPS.push(['slow', 0.3], ['wait', 1500], ['shot', 'boom_09_smoke'], ['slow', 1], ['wait', 3000], ['shot', 'boom_10_after']);

(async () => {
  const browser = await chromium.launch({ args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  const page = await browser.newPage({ viewport: { width: 1600, height: 1200 }, deviceScaleFactor: Number(process.env.SCALE || 1) });
  // 개발용 SendMessage 를 쓰려고 첫 화면 문서를 고쳐 유니티 인스턴스를 window.__unity 에 붙잡아 둔다
  await page.route(/index\.html$/, async route => {
    const res = await route.fetch();
    const body = (await res.text()).replace('.then((unityInstance) => {', '.then((unityInstance) => { window.__unity = unityInstance;');
    await route.fulfill({ response: res, body });
  });
  const logs = [];
  page.on('console', m => { if (m.type() === 'error' || /Exception|돌코프/.test(m.text())) logs.push(m.type() + ': ' + m.text().slice(0, 300)); });
  page.on('pageerror', e => logs.push('pageerror: ' + e.message));
  await page.goto(process.env.GAME_URL || 'http://127.0.0.1:8765/index.html');
  for (let i = 0; i < 30; i++) {
    await page.waitForTimeout(4000);
    if (await page.evaluate(() => { const b = document.querySelector('#unity-loading-bar'); return !b || b.style.display === 'none'; })) break;
  }
  await page.waitForTimeout(6000);
  const box = async () => { await page.evaluate(() => window.scrollTo(0, 0)); return page.locator('#unity-canvas').boundingBox(); };
  for (const st of (process.argv[3] === 'looks' ? LOOKS_STEPS : process.argv[3] === 'skin' ? SKIN_STEPS : process.argv[3] === 'hair' ? HAIR_STEPS : process.argv[3] === 'scroll' ? SCROLL_STEPS : process.argv[3] === 'hairs' ? HAIRS_STEPS : process.argv[3] === 'pose' ? POSE_STEPS : process.argv[3] === 'walk' ? WALK_STEPS : process.argv[3] === 'fight' ? FIGHT_STEPS : process.argv[3] === 'ui' ? UI_STEPS : process.argv[3] === 'boom' ? BOOM_STEPS : process.argv[3] === 'aim' ? AIM_STEPS : STEPS)) {
    const b = await box();
    const k = b.width / 1600;
    if (st[0] === 'shot') await page.screenshot({ path: out + st[1] + '.png', clip: b });
    else if (st[0] === 'click') { await page.mouse.move(b.x + st[1] * k, b.y + st[2] * k); await page.mouse.down(); await page.waitForTimeout(80); await page.mouse.up(); }
    else if (st[0] === 'wait') await page.waitForTimeout(st[1]);
    else if (st[0] === 'key') { await page.keyboard.down(st[1]); await page.waitForTimeout(st[2]); await page.keyboard.up(st[1]); }
    else if (st[0] === 'press') await page.keyboard.press(st[1]);
    else if (st[0] === 'cclick') { await page.keyboard.down('Control'); await page.mouse.move(b.x + st[1] * k, b.y + st[2] * k); await page.mouse.down(); await page.waitForTimeout(80); await page.mouse.up(); await page.keyboard.up('Control'); }
    else if (st[0] === 'zoom')   // 휠 이벤트를 화면에 직접 보낸다 (playwright 의 휠은 게임에 닿지 않음). 양수: 가까이
      await page.evaluate((n) => { const c = document.querySelector('#unity-canvas'); const r = c.getBoundingClientRect(); for (let i = 0; i < Math.abs(n); i++) c.dispatchEvent(new WheelEvent('wheel', { deltaY: n > 0 ? -100 : 100, bubbles: true, cancelable: true, clientX: r.x + r.width / 2, clientY: r.y + r.height / 2 })); }, st[1]);
    else if (st[0] === 'kdown') await page.keyboard.down(st[1]);
    else if (st[0] === 'kup') await page.keyboard.up(st[1]);
    else if (st[0] === 'move') await page.mouse.move(b.x + st[1] * k, b.y + st[2] * k);
    else if (st[0] === 'spawn') await page.evaluate(([x, y, f]) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestSpawnEnemy', x + ',' + y + (f ? ',' + f : '')), [st[1], st[2], st[3] || '']);
    else if (st[0] === 'hurt') await page.evaluate(() => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestHurt', ''));
    else if (st[0] === 'tp') await page.evaluate((a) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestTeleport', a), st[1]);   // 주인공을 "x,z" 로
    else if (st[0] === 'gfx') await page.evaluate((g) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestGraphics', String(g)), st[1]);   // 화질 0·1·2
    else if (st[0] === 'slow') await page.evaluate((k) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestTimeScale', String(k)), st[1]);
    else if (st[0] === 'wall') await page.evaluate(([x, y]) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestWall', x + ',' + y), [st[1], st[2]]);
    else if (st[0] === 'blast') await page.evaluate(([x, y]) => window.__unity && window.__unity.SendMessage('돌코프 게임', 'TestBlast', x + ',' + y), [st[1], st[2]]);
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
