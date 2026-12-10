// 브라우저판을 이 컴퓨터에서 띄워 게임 화면을 자동으로 찍는다.
// 준비:
//   git fetch origin gh-pages && mkdir -p /tmp/web && git archive FETCH_HEAD | tar -x -C /tmp/web
//   (cd /tmp/web && python3 -m http.server 8765 --bind 127.0.0.1) &   ← 따로 띄워 둔다
// 실행: node ETC/Tools/web_screenshot.js <저장 폴더>
// 좌표는 찍힌 사진(가로 1600) 기준이다. 사진을 보고 단추 위치를 골라 STEPS 를 고치면 된다.
const { chromium } = require('playwright');
const out = (process.argv[2] || '/tmp/shots').replace(/\/?$/, '/');
require('fs').mkdirSync(out, { recursive: true });

const STEPS = [
  ['shot', '1_title'],
  ['click', 241, 376], ['wait', 4000], ['shot', '2_hideout'],   // 은신처로
  ['click', 828, 29], ['wait', 1500], ['shot', '2b_looks'],     // 외형 탭
  ['click', 931, 29], ['wait', 1500], ['shot', '2c_records'],   // 기록 탭
  ['click', 415, 29], ['wait', 1000],                           // 창고 탭으로 돌아가기
  ['click', 1475, 29], ['wait', 2000], ['shot', '3_maps'],      // 출격 ▶
  ['click', 293, 731], ['wait', 20000], ['shot', '4_raid'],     // 외곽 공장지대로 출격
  ['press', 'Tab'], ['wait', 2000], ['shot', '6_inventory'], ['press', 'Tab'], ['wait', 500],
  ['rhold', 1350, 300, 1500, '7_aim'],                          // 우클릭 정조준 (오른쪽 위를 겨눔)
  ['key', 'w', 4000], ['key', 'd', 2500], ['wheel', -1200], ['wait', 2000], ['shot', '5_move'],
];

(async () => {
  const browser = await chromium.launch({ args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  const page = await browser.newPage({ viewport: { width: 1600, height: 1200 } });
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
  for (const st of STEPS) {
    const b = await box();
    const k = b.width / 1600;
    if (st[0] === 'shot') await page.screenshot({ path: out + st[1] + '.png', clip: b });
    else if (st[0] === 'click') { await page.mouse.move(b.x + st[1] * k, b.y + st[2] * k); await page.mouse.down(); await page.waitForTimeout(80); await page.mouse.up(); }
    else if (st[0] === 'wait') await page.waitForTimeout(st[1]);
    else if (st[0] === 'key') { await page.keyboard.down(st[1]); await page.waitForTimeout(st[2]); await page.keyboard.up(st[1]); }
    else if (st[0] === 'press') await page.keyboard.press(st[1]);
    else if (st[0] === 'rhold') {   // 마우스를 옮겨 우클릭을 누른 채 기다렸다가 찍고 놓는다
      await page.mouse.move(b.x + st[1] * k, b.y + st[2] * k);
      await page.mouse.down({ button: 'right' }); await page.waitForTimeout(st[3]);
      await page.screenshot({ path: out + st[4] + '.png', clip: b }); await page.mouse.up({ button: 'right' });
    }
    else if (st[0] === 'wheel') { await page.mouse.move(b.x + b.width / 2, b.y + b.height / 2); for (let i = 0; i < 6; i++) { await page.mouse.wheel(0, st[1] / 6); await page.waitForTimeout(150); } }
  }
  console.log(logs.length ? logs.join('\n') : '게임 오류 기록 없음');
  await browser.close();
})();
