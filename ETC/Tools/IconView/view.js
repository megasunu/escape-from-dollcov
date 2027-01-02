// icon_view.sh 가 만든 그림을 게임의 칸과 같은 배치(InventoryUI.DrawItem)로 늘어놓아 사진으로 남긴다.
// 실행: node view.js <폴더> [배율]   sheet.png: 배율만큼 키운 것(기본 3), actual.png: 기준 화면(1920×1080)의 실제 크기
const { chromium } = require('playwright');
const fs = require('fs'), path = require('path');
const dir = process.argv[2], zoom = +(process.argv[3] || 3);

function page({ items, data, S, width }) {
  const raw = atob(data), all = new Uint8Array(raw.length);
  for (let i = 0; i < raw.length; i++) all[i] = raw.charCodeAt(i);
  document.body.style.cssText = 'margin:0;background:#14161a';
  const cv = document.createElement('canvas'), g = cv.getContext('2d');
  const C = 46, tier = ['', '#b8bcc4', '#5cc870', '#5c98f0'];
  // 자리 잡기: 갈래마다 새 줄
  let x = 4, y = 18, row = 0, cat = null, at = 0;
  const pos = items.map(it => {
    const w = it.w * C, h = it.h * C;
    if (it.cat !== cat || x + w > width) { if (cat !== null) y += row + (it.cat !== cat ? 20 : 4); x = 4; row = 0; }
    const p = { x, y, w, h, head: it.cat !== cat ? it.cat : null, at }; cat = it.cat; x += w + 3; row = Math.max(row, h); at += it.iw * it.ih * 4; return p;
  });
  cv.width = width * S; cv.height = (y + row + 6) * S; document.body.appendChild(cv);
  g.scale(S, S); g.imageSmoothingQuality = 'high'; g.fillStyle = '#1c1e24'; g.fillRect(0, 0, width, y + row + 6);
  items.forEach((it, i) => {
    const p = pos[i], r = { x: p.x + 2, y: p.y + 2, w: p.w - 4, h: p.h - 4 };
    if (p.head) { g.fillStyle = '#9ab'; g.font = '11px sans-serif'; g.fillText(p.head, p.x, p.y - 4); }
    const ch = [it.c >> 16 & 255, it.c >> 8 & 255, it.c & 255], dark = [24, 26, 31];
    g.fillStyle = `rgb(${ch.map((v, k) => v * 0.26 + dark[k] * 0.74)})`; g.fillRect(r.x, r.y, r.w, r.h);
    g.fillStyle = tier[it.tier]; g.fillRect(r.x, r.y, r.w, 3);
    g.font = '11px sans-serif'; let name = it.name; while (g.measureText(name).width > r.w - 5) name = name.slice(0, -1);
    const nw = g.measureText(name).width, lw = it.low ? g.measureText(it.low).width : 0, big = r.h >= 60 && r.w >= 60;
    let beside = false;
    if (it.iw) {
      const im = new ImageData(it.iw, it.ih);
      for (let yy = 0; yy < it.ih; yy++) im.data.set(all.subarray(p.at + (it.ih - 1 - yy) * it.iw * 4, p.at + (it.ih - yy) * it.iw * 4), yy * it.iw * 4);
      const t = document.createElement('canvas'); t.width = it.iw; t.height = it.ih; t.getContext('2d').putImageData(im, 0, 0);
      const iw = it.rot ? it.ih : it.iw, ih = it.rot ? it.iw : it.ih;
      const fit = (b, side = 0.5) => { const s = Math.min(b.w / iw, b.h / ih); return { x: b.x + (b.w - iw * s) * side, y: b.y + (b.h - ih * s) / 2, w: iw * s, h: ih * s }; };
      let f = fit({ x: r.x + 2, y: r.y + 17, w: r.w - 4, h: r.h - 18 - (lw && big ? 13 : 0) }, lw && !big ? 0.12 : 0.5);
      if (r.h < 60 && r.w >= 60) { const x = Math.max(nw, lw) + 7, q = fit({ x: r.x + x, y: r.y + 4, w: r.w - x - 2, h: r.h - 5 }); if (r.w - x - 2 > 12 && q.w > f.w) { f = q; beside = true; } }
      g.save();
      if (it.rot) { g.translate(f.x + f.w / 2, f.y + f.h / 2); g.rotate(-Math.PI / 2); g.drawImage(t, -f.h / 2, -f.w / 2, f.h, f.w); }
      else g.drawImage(t, f.x, f.y, f.w, f.h);
      g.restore();
    }
    g.fillStyle = '#000'; g.fillText(name, r.x + 4, r.y + 15); g.fillStyle = '#f4f4f6'; g.fillText(name, r.x + 3, r.y + 14);
    if (lw) {
      const x = beside ? r.x + 2 : r.x + r.w - lw - 4, y = r.y + r.h - 14;
      if (!big && !beside) { g.fillStyle = 'rgba(0,0,0,.62)'; g.fillRect(x, y, lw + 3, 13); }
      g.fillStyle = '#f4f4f6'; g.fillText(it.low, x + 1, y + 10.5);
    }
  });
}

(async () => {
  const items = JSON.parse(fs.readFileSync(path.join(dir, 'icons.json')));
  // 돌려 놓은 칸도 몇 개 본다 (점 자료는 뒤에 한 번 더 붙인다)
  const raw = fs.readFileSync(path.join(dir, 'icons.bin')), extra = [raw]; let at = 0;
  for (const it of items.slice()) { const n = it.iw * it.ih * 4; if (['wpn_hg_t1', 'wpn_sr_t2', 'wpn_ar_t1', 'mel_katana', 'med_kit', 'drink_water', 'val_camera'].includes(it.id)) { items.push({ ...it, w: it.h, h: it.w, rot: 1, cat: 'Rotated' }); extra.push(raw.subarray(at, at + n)); } at += n; }
  const data = Buffer.concat(extra).toString('base64');
  const b = await chromium.launch();
  for (const [name, S] of [['sheet', zoom], ['actual', 1]]) {
    const p = await b.newPage(); await p.evaluate(page, { items, data, S, width: 700 });
    await p.locator('canvas').screenshot({ path: path.join(dir, name + '.png') });
  }
  await b.close();
})();
