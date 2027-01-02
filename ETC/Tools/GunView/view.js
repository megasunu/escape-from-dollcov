// gun_view.sh 가 뽑은 guns.json 을 게임의 만화풍 셰이더(Dollcov/Toon)와 같은 셈으로 그려 사진으로 남긴다.
// 실행: node view.js <폴더> <보기>   보기: fp (정조준 1인칭), reload (재장전 1인칭), side, left, top, angle, back
const { chromium } = require('playwright');
const fs = require('fs'), path = require('path');
const dir = process.argv[2], views = (process.argv[3] || 'side').split(',');
const W = +(process.env.W || 800), H = +(process.env.H || 600), COLS = +(process.env.COLS || 3);

function page(guns, view, W, H, COLS) {
  const rows = Math.ceil(guns.length / COLS);
  const cv = document.createElement('canvas'); cv.width = W * COLS; cv.height = H * rows; document.body.style.margin = 0; document.body.appendChild(cv);
  const gl = cv.getContext('webgl2', { antialias: true, preserveDrawingBuffer: true });
  const sh = (t, s) => { const o = gl.createShader(t); gl.shaderSource(o, s); gl.compileShader(o); if (!gl.getShaderParameter(o, gl.COMPILE_STATUS)) throw gl.getShaderInfoLog(o); return o; };
  const prog = (v, f) => { const p = gl.createProgram(); gl.attachShader(p, sh(gl.VERTEX_SHADER, '#version 300 es\n' + v)); gl.attachShader(p, sh(gl.FRAGMENT_SHADER, '#version 300 es\nprecision highp float;\n' + f)); gl.linkProgram(p); if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw gl.getProgramInfoLog(p); return p; };
  const head = `in vec3 P; in vec3 N; in vec4 C; in vec4 S; uniform mat4 M, V, Pr;`;
  const main = prog(head + `out vec3 n, wp, op; out vec4 vc, g; void main(){ vec4 w = M * vec4(P,1.); wp = w.xyz; op = P; n = mat3(M) * N; vc = C; g = S; gl_Position = Pr * V * w; }`,
    `in vec3 n, wp, op; in vec4 vc, g; out vec4 o; uniform vec3 Eye, L; uniform float Axis;
    void main(){
      vec3 N = normalize(n), l = normalize(L), v = normalize(Eye - wp), base = vc.rgb;
      float near = clamp(1.8 - length(Eye - wp), 0., 1.);
      vec3 q = Axis > 1.5 ? op.xzy : op;
      float grain = sin((q.y + q.x * .6) * 850. + sin(q.z * 36.) * 2.4 + sin(q.z * 13. + q.x * 70.) * 3.);
      base *= 1. - g.z * near * 0.26 * smoothstep(-0.3, 0.9, grain);
      base *= 1. + g.w * near * 0.3 * sin((q.y + q.x) * 2400.) * sin(q.z * 2400.);
      float halfL = dot(N, l) * .5 + .5, lit = smoothstep(.435, .485, halfL);
      vec3 col = mix(base * vec3(.75,.66,.78), base, lit);
      col += base * .45 * .3;
      float lum = 1.;
      float fres = 1. - clamp(dot(N, v), 0., 1.);
      col += smoothstep(.62, .78, fres) * .12 * (.35 + .65 * lit);
      vec3 h = normalize(l + v);
      col = min(col, max(base * 1.25, base + .12));
      vec3 r = reflect(-v, N);
      float env = smoothstep(-.2, .1, r.y) * .3 + smoothstep(.25, .6, r.y) * .7;
      col += (base * .9 + .1) * g.y * env * (.35 + .65 * lit) * (.25 + .45 * g.x) ;
      col += smoothstep(.93, .985, dot(N, h)) * g.x * lit * .3;
      o = vec4(col, 1.);
    }`);
  const line = prog(head + `uniform float A; void main(){ vec4 p = Pr * V * M * vec4(P,1.); vec2 f = (mat3(Pr) * mat3(V) * mat3(M) * N).xy; f = length(f) > 1e-5 ? normalize(f) : vec2(0); f.x /= A; p.xy += f * .0024 * C.a * p.w; gl_Position = p; }`, `out vec4 o; void main(){ o = vec4(.07,.07,.08,1.); }`);
  const persp = (f, a, n, z) => { const t = 1 / Math.tan(f * Math.PI / 360); return [t / a, 0, 0, 0, 0, t, 0, 0, 0, 0, (z + n) / (n - z), -1, 0, 0, 2 * z * n / (n - z), 0]; };
  const sub = (a, b) => a.map((x, i) => x - b[i]), dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]], unit = a => { const l = Math.hypot(...a); return a.map(x => x / l); };
  // 유니티는 왼손 좌표라 z 를 뒤집어 그린다
  const look = (e, t, up) => { const f = unit(sub(t, e)), s = unit(cross(f, up)), u = cross(s, f); return [s[0], u[0], -f[0], 0, s[1], u[1], -f[1], 0, s[2], u[2], -f[2], 0, -dot(s, e), -dot(u, e), dot(f, e), 1]; };
  const mul = (a, b) => { const r = Array(16).fill(0); for (let i = 0; i < 4; i++) for (let j = 0; j < 4; j++) for (let k = 0; k < 4; k++) r[j * 4 + i] += a[k * 4 + i] * b[j * 4 + k]; return r; };
  const rot = (ax, d) => { const c = Math.cos(d * Math.PI / 180), s = Math.sin(d * Math.PI / 180); return ax === 'x' ? [1, 0, 0, 0, 0, c, s, 0, 0, -s, c, 0, 0, 0, 0, 1] : ax === 'y' ? [c, 0, -s, 0, 0, 1, 0, 0, s, 0, c, 0, 0, 0, 0, 1] : [c, s, 0, 0, -s, c, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1]; };
  const move = p => [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, ...p, 1], flip = [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, -1, 0, 0, 0, 0, 1];
  gl.enable(gl.DEPTH_TEST); gl.enable(gl.CULL_FACE); gl.clearColor(.62, .68, .72, 1); gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
  guns.forEach((g, i) => {
    const x = (i % COLS) * W, y = (rows - 1 - Math.floor(i / COLS)) * H; gl.viewport(x, y, W, H);
    let lo = [9, 9, 9], hi = [-9, -9, -9]; for (let k = 0; k < g.v.length; k++) { lo[k % 3] = Math.min(lo[k % 3], g.v[k]); hi[k % 3] = Math.max(hi[k % 3], g.v[k]); }
    const mid = lo.map((a, k) => (a + hi[k]) / 2), size = Math.max(hi[0] - lo[0], hi[1] - lo[1], hi[2] - lo[2]);
    let M, eye, at, up = [0, 1, 0], fov = 24, near = .03;
    if (view === 'fp' || view === 'reload') {
      fov = 55; eye = [0, 0, 0]; at = [0, 0, -1];
      const low = view === 'reload' ? 1 : 0, R = window.RELOAD[g.long ? 0 : 1];
      const p = [R[0] * low, -g.sy + R[1] * low, (g.long ? .27 : .42) - g.sz + R[2] * low];
      M = mul(flip, mul(move(p), mul(rot('y', R[4] * low), mul(rot('x', R[3] * low), rot('z', R[5] * low)))));
    } else {
      M = mul(flip, move(mid.map(a => -a))); const d = size * 1.42 * Math.max(1, (H / W) * 1.33) + .05;
      const dir = { side: [1, 0, 0], left: [-1, 0, 0], top: [0.0, 1, .001], angle: [.75, .45, .75], back: [.55, .42, 1], front: [-.7, .35, -.8] }[view];
      eye = unit(dir).map(a => a * d * (view === 'side' || view === 'left' || view === 'top' ? 1.25 : 1.35)); at = [0, 0, 0];
      if (!g.gun && view !== 'angle') eye = [0, 0, d * 1.5];
    }
    const V = look(eye, at, up), Pr = persp(fov, W / H, near, 50);
    const buf = (p, n, a, s) => { const l = gl.getAttribLocation(p, n); if (l < 0) return; gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ARRAY_BUFFER, new Float32Array(a), gl.STATIC_DRAW); gl.enableVertexAttribArray(l); gl.vertexAttribPointer(l, s, gl.FLOAT, false, 0, 0); };
    gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, new Uint32Array(g.t), gl.STATIC_DRAW);
    for (const [p, cull] of [[main, gl.BACK], [line, gl.FRONT]]) {
      gl.bindVertexArray(gl.createVertexArray()); gl.useProgram(p); const e = gl.createBuffer(); gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, e); gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, new Uint32Array(g.t), gl.STATIC_DRAW);
      buf(p, 'P', g.v, 3); buf(p, 'N', g.n, 3); buf(p, 'C', g.c, 4); buf(p, 'S', g.s, 4);
      const u = (n, v) => gl.uniformMatrix4fv(gl.getUniformLocation(p, n), false, v); u('M', M); u('V', V); u('Pr', Pr);
      gl.uniform3fv(gl.getUniformLocation(p, 'Eye'), eye); gl.uniform3fv(gl.getUniformLocation(p, 'L'), view === 'left' ? [-.6, .9, .35] : [.55, .9, .5]); gl.uniform1f(gl.getUniformLocation(p, 'A'), W / H); gl.uniform1f(gl.getUniformLocation(p, 'Axis'), g.gun ? 1 : 2);
      gl.frontFace(gl.CW); gl.cullFace(cull); gl.drawElements(gl.TRIANGLES, g.t.length, gl.UNSIGNED_INT, 0);
    }
  });
}

(async () => {
  const guns = JSON.parse(fs.readFileSync(path.join(dir, 'guns.json'), 'utf8'));
  const b = await chromium.launch(), rows = Math.ceil(guns.length / COLS);
  for (const v of views) {
    const p = await b.newPage({ viewport: { width: W * COLS, height: H * rows } });
    p.on('pageerror', e => console.log('오류', e.message || e));
    // 재장전할 때 총을 드는 자리: FirstPersonGun.cs 의 값과 같게 둔다 (x, y, z, 숙임, 돌림, 기울임), 긴 총과 권총
    await p.evaluate(r => { window.RELOAD = r; }, JSON.parse(process.env.RELOAD || '[[0.07,-0.005,0.18,-22,-38,-28],[0.02,0.02,0,-20,-42,-18]]'));
    await p.evaluate(`(${page})(${JSON.stringify(guns)}, ${JSON.stringify(v)}, ${W}, ${H}, ${COLS})`).catch(e => console.log('오류', e.message.slice(0, 600)));
    await p.screenshot({ path: path.join(dir, (process.env.NAME || 'gun') + '_' + v + '.png') });
  }
  await b.close();
})();
