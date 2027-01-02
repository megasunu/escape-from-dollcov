// 그리기 세기: 게시된 판으로 출격해 자리마다 프레임 시간, 게임 셈 시간, 단계·셰이더마다 그리기 횟수와 세모 수를 적는다 (gl_probe.js 를 심는다).
// 사용: GAME_URL=http://127.0.0.1:8790/index.html SAVE=<저장 파일> node ETC/Tools/web_draws.js <지도 번호> <x,z> [x,z …]   (QUALITY=0·1·2, 기본 1)
// 저장 파일은 모든 지도를 연 것이어야 한다: SAVE 를 주고 web_screenshot.js 를 한 번 돌리면 생긴다.
const { chromium } = require('playwright'); const fs = require('fs');
const probe = require('./gl_probe.js');
const drive = async (map, body) => {
  const browser = await chromium.launch({ args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist', '--autoplay-policy=no-user-gesture-required'] });
  const page = await browser.newPage({ viewport: { width: 1600, height: 1200 } });
  await page.addInitScript(probe);
  await page.route(/index\.html$/, async r => { const res = await r.fetch(); await r.fulfill({ response: res, body: (await res.text()).replace('.then((unityInstance) => {', '.then((unityInstance) => { window.__unity = unityInstance;') }); });
  const logs = []; page.on('console', m => { if (m.type() === 'error' || /Exception|돌코프/.test(m.text())) logs.push(m.text().slice(0, 600)); });
  const url = process.env.GAME_URL || 'http://127.0.0.1:8765/index.html';
  const rows = fs.readFileSync(process.env.SAVE, 'utf8');
  await page.route(/seed-save$/, r => r.fulfill({ contentType: 'text/html', body: '<title>s</title>' }));
  await page.goto(new URL('seed-save', url).href);
  await page.evaluate((rows) => new Promise((ok, no) => { const q = indexedDB.open('/idbfs', 21);
    q.onupgradeneeded = () => q.result.createObjectStore('FILE_DATA').createIndex('timestamp', 'timestamp', { unique: false });
    q.onsuccess = () => { const t = q.result.transaction('FILE_DATA', 'readwrite'), s = t.objectStore('FILE_DATA');
      for (const r of rows) { const v = { timestamp: new Date(r.time), mode: r.mode }; if (r.data !== null) v.contents = Uint8Array.from(atob(r.data), c => c.charCodeAt(0)); s.put(v, r.key); }
      t.oncomplete = () => { q.result.close(); ok(); }; }; }), JSON.parse(rows));
  await page.goto(url);
  for (let i = 0; i < 60; i++) { await page.waitForTimeout(1000); if (await page.evaluate(() => { const b = document.querySelector('#unity-loading-bar'); return window.__unity && (!b || b.style.display === 'none'); })) break; }
  await page.waitForTimeout(3000);
  let b, k; const box = async () => { await page.evaluate(() => window.scrollTo(0, 0)); b = await page.locator('#unity-canvas').boundingBox(); k = b.width / 1600; }; await box();
  const h = { page, logs, wait: (ms) => page.waitForTimeout(ms),
    send: (m, a) => page.evaluate(([m, a]) => window.__unity.SendMessage('돌코프 게임', m, a), [m, String(a)]),
    click: async (x, y) => { await box(); await page.mouse.move(b.x + x * k, b.y + y * k); await page.waitForTimeout(150); await page.mouse.down(); await page.waitForTimeout(150); await page.mouse.up(); },
    shot: async (n) => { await box(); return page.screenshot({ path: n + '.png', clip: b }); },
    fps: (ms = 6000) => page.evaluate((ms) => new Promise(ok => { const t = []; let t0 = 0; const f = (n) => { t0 = t0 || n; t.push(n); if (n - t0 < ms) __raf(f); else { const d = t.slice(1).map((v, i) => v - t[i]).sort((a, b) => a - b); ok({ n: d.length, avg: +(d.reduce((a, b) => a + b, 0) / d.length).toFixed(1), med: +d[d.length >> 1].toFixed(1) }); } }; __raf(f); }), ms),
    draws: async (ms = 3000, keep = false) => { await page.evaluate((k) => { __gl.read(); __gl.keep = k; __gl.on = true; }, keep); await page.waitForTimeout(ms); return page.evaluate(() => { __gl.on = false; return __gl.read(); }); } };
  await h.send('TestGraphics', process.env.QUALITY || 1);
  await h.click(241, 376); await h.wait(3000); await h.click(1475, 29); await h.wait(2000);
  const mapAt = (i) => [363 + 352.5 * (i % 4), i < 4 ? 556 : 775];
  await h.click(...mapAt(map)); await h.wait(1500); await h.click(694, 658);
  for (let i = 0; i < 80; i++) { await h.wait(500); if (logs.some(l => l.includes('출격 준비'))) break; }
  if (!logs.some(l => l.includes('출격 준비'))) { console.log('출격 못 함', JSON.stringify(b)); return browser.close(); }
  await h.wait(3000);
  await h.send('TestTeleport', 'stay'); await h.send('TestHour', 12); await h.send('TestWeather', 'Clear');
  try { await body(h); } catch (e) { console.log('ERR', e.message, logs.slice(-5)); }
  await browser.close();
};

drive(+process.argv[2], async h => {
  for (const at of process.argv.slice(3)) {
    await h.send('TestTeleport', at); await h.wait(8000);
    const f = await h.fps(5000), r = await h.draws(2500), per = (v, d = 0) => (v / r.frames).toFixed(d);
    console.log(`${at}: 평균 ${f.avg}ms (가운데 ${f.med}), 게임 셈 ${per(r.js, 1)}ms, 올린 자료 ${per(r.up / 1024)}KB`);
    for (const [k, n, t] of r.calls.sort((a, b) => b[2] - a[2])) if (n / r.frames > 0.3) console.log('   ', k.padEnd(44), per(n).padStart(5) + '번', per(t / 1000, 1).padStart(8) + '천 세모');
  }
  await h.send('TestToggle', 'views'); await h.wait(500); console.log(h.logs.filter(l => l.includes('화면에 드는 것')).join('\n'));
}).then(() => process.exit());
