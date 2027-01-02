// 게시된 판을 고치지 않고 그리기를 들여다보는 엿보기 (web_screenshot.js 의 draws 순서가 쪽에 심는다).
// 웹 그리기 함수를 감싸, 한 프레임에 어떤 셰이더가 어느 단계(그림자 지도·화면 깊이·본 그림)에서 몇 번, 세모 몇 개를 그렸는지 센다.
// 그물 하나를 그리는 횟수와 세모 수를 재는 것이라 기계의 빠르기와 상관없이 전후를 견줄 수 있다.
// window.__gl.skip(설명) 으로 골라 그리지 않게 하면 그 몫의 시간을, window.__gl.js 로 게임 셈(자바스크립트 실)의 시간을 잴 수 있다.
module.exports = function probe() {
  const P = WebGL2RenderingContext.prototype, G = window.__gl = { on: false, calls: new Map(), frames: 0, js: 0, skip: null, up: 0, ups: 0 };
  const src = new WeakMap(), type = new WeakMap(), info = new WeakMap(), depthOnly = new WeakMap(), size = new WeakMap();
  let prog = null, fb = null, mask = true, vp = [0, 0], ib = null, serial = 0;
  const wrap = (name, f) => { const o = P[name]; P[name] = function (...a) { return f.call(this, o, a); }; };
  // 셰이더는 쓰는 값의 이름으로 알아본다
  const NAMES = [['겉면', /_MacroAmt|_SnowMask/], ['풀밭', /_Meadow|_Blades|_GrassTex/], ['인형', /_Rim|_Ramp|_ShadeCol/], ['굴뚝·불', /_Plume/], ['물결', /_Wave/], ['잎', /_TreeWind/], ['빛 웅덩이', /_Glow/]];
  const label = (vs, fs) => { for (const [n, re] of NAMES) if (re.test(fs)) return n; for (const [n, re] of NAMES) if (re.test(vs)) return n; return '그 밖'; };
  wrap('shaderSource', function (o, [s, t]) { if (G.edit) t = G.edit(t); src.set(s, t); return o.call(this, s, t); });
  wrap('attachShader', function (o, [p, s]) {
    const i = info.get(p) || { id: ++serial, vs: '', fs: '' };
    if (this.getShaderParameter(s, this.SHADER_TYPE) === this.VERTEX_SHADER) i.vs = src.get(s) || ''; else i.fs = src.get(s) || '';
    i.name = null; info.set(p, i); return o.call(this, p, s);
  });
  wrap('useProgram', function (o, [p]) { prog = p; return o.call(this, p); });
  wrap('bindFramebuffer', function (o, [t, f]) { if (t !== this.READ_FRAMEBUFFER) fb = f; return o.call(this, t, f); });
  wrap('framebufferTexture2D', function (o, a) { if (fb && a[1] === this.COLOR_ATTACHMENT0) depthOnly.set(fb, !a[3]); return o.apply(this, a); });
  wrap('colorMask', function (o, a) { mask = a[0] || a[1] || a[2] || a[3]; return o.apply(this, a); });
  wrap('viewport', function (o, a) { vp = [a[2], a[3]]; return o.apply(this, a); });
  wrap('bufferData', function (o, a) { const n = typeof a[1] === 'number' ? a[1] : a[4] || (a[1] ? a[1].byteLength : 0); if (G.on) { G.up += n; G.ups++; } return o.apply(this, a); });
  wrap('bufferSubData', function (o, a) { if (G.on) { G.up += a[4] || (a[2] ? a[2].byteLength : 0); G.ups++; } return o.apply(this, a); });
  const count = (ctx, mode, n, inst) => {
    const i = info.get(prog); if (!i) return false;
    if (!i.name) i.name = label(i.vs, i.fs) + '#' + i.id;
    const pass = (fb ? (vp[0] === vp[1] ? '정사각 ' : '따로 ') : '화면 ') + vp[0] + 'x' + vp[1] + (mask ? '' : ' 깊이만');
    if (G.skip && G.skip(i.name, pass, n, i)) return true;
    if (!G.on) return false;
    const k = pass + ' | ' + i.name, c = G.calls.get(k) || { n: 0, t: 0, big: [] };
    const tri = (mode === 4 ? n / 3 : mode === 5 ? n - 2 : n) * (inst || 1);
    c.n++; c.t += tri; if (G.keep) c.big.push(tri); G.calls.set(k, c); return false;
  };
  wrap('drawElements', function (o, a) { if (!count(this, a[0], a[1])) return o.apply(this, a); });
  wrap('drawArrays', function (o, a) { if (!count(this, a[0], a[2])) return o.apply(this, a); });
  wrap('drawElementsInstanced', function (o, a) { if (!count(this, a[0], a[1], a[4])) return o.apply(this, a); });
  wrap('drawArraysInstanced', function (o, a) { if (!count(this, a[0], a[2], a[3])) return o.apply(this, a); });
  const raf = window.requestAnimationFrame.bind(window);
  window.__raf = raf;
  window.requestAnimationFrame = (f) => raf((t) => { const s = performance.now(); try { f(t); } finally { if (G.on) { G.js += performance.now() - s; G.frames++; } } });
  G.read = () => { const r = { frames: G.frames, js: G.js, up: G.up, ups: G.ups, calls: [...G.calls].map(([k, v]) => [k, v.n, v.t, v.big]) }; G.calls.clear(); G.frames = G.js = G.up = G.ups = 0; return r; };
  G.programs = () => { const s = {}; for (const [k] of G.calls) s[k] = 1; return s; };
  G.source = (id) => { for (const p of G.list || []) if (info.get(p) && info.get(p).id === id) return info.get(p); return null; };
  const mk = P.createProgram; G.list = []; P.createProgram = function () { const p = mk.call(this); G.list.push(p); return p; };
};
