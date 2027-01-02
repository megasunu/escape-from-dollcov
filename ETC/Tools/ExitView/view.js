// exit_view.sh 가 뽑은 exits.json 을 그려 사진으로 남긴다. 실행: node view.js <폴더> <보기,보기>
// 보기: top(게임처럼 위에서, 밖을 본다) skew(게임의 비스듬한 방향) eye(사람 눈높이) back(담장 밖에서)   NIGHT=1 이면 밤
const { chromium } = require('playwright');
const fs = require('fs'), path = require('path');
const dir = process.argv[2], views = (process.argv[3] || 'top').split(',');
const W = +(process.env.W || 640), H = +(process.env.H || 480), COLS = +(process.env.COLS || 3), NIGHT = !!process.env.NIGHT;
function page(list, view, W, H, COLS, NIGHT) {
  const rows = Math.ceil(list.length / COLS), cv = document.createElement('canvas'); cv.width = W * COLS; cv.height = H * rows; document.body.style.margin = 0; document.body.appendChild(cv);
  const gl = cv.getContext('webgl2', { antialias: true, preserveDrawingBuffer: true });
  const sh = (t, s) => { const o = gl.createShader(t); gl.shaderSource(o, '#version 300 es\nprecision highp float;\n' + s); gl.compileShader(o); if (!gl.getShaderParameter(o, gl.COMPILE_STATUS)) throw gl.getShaderInfoLog(o); return o; };
  const prog = (v, f) => { const p = gl.createProgram(); gl.attachShader(p, sh(gl.VERTEX_SHADER, v)); gl.attachShader(p, sh(gl.FRAGMENT_SHADER, f)); gl.linkProgram(p); return p; };
  const sky = NIGHT ? '.06,.08,.12' : '.66,.72,.76', amb = NIGHT ? '.12,.15,.22' : '.5,.53,.6', sun = NIGHT ? '.05,.06,.1' : '.75,.7,.6';
  const p = prog('in vec3 P,N,C; uniform mat4 M; out vec3 n,c; out float d; void main(){ n=N; c=C; gl_Position=M*vec4(P.x,P.y,-P.z,1.); d=gl_Position.w; }',
    `in vec3 n,c; in float d; out vec4 o; void main(){ vec3 m=normalize(n); float k=max(0.,dot(m,normalize(vec3(-.5,.8,-.55)))); vec3 r=c*(vec3(${amb})*(.75+.25*m.y)+vec3(${sun})*k); o=vec4(mix(r,vec3(${sky}),clamp((d-30.)/90.,0.,1.)),1.); }`);
  const g2 = prog('in vec3 P,C; in vec2 U; uniform mat4 M; out vec3 c; out vec2 u; void main(){ c=C; u=U; gl_Position=M*vec4(P.x,P.y,-P.z,1.); }', `in vec3 c; in vec2 u; out vec4 o; void main(){ float f=max(0.,1.-dot(u,u)); o=vec4(c*f*f*${NIGHT ? '.9' : '.35'},1.); }`);
  gl.enable(gl.DEPTH_TEST); gl.frontFace(gl.CW); gl.clearColor(...sky.split(',').map(Number), 1); gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
  const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]], unit = a => { const l = Math.hypot(...a); return a.map(x => x / l); };
  const buf = (q, n, d, s) => { const l = gl.getAttribLocation(q, n); gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ARRAY_BUFFER, new Float32Array(d), gl.STATIC_DRAW); gl.enableVertexAttribArray(l); gl.vertexAttribPointer(l, s, gl.FLOAT, false, 0, 0); };
  list.forEach((g, i) => {
    gl.viewport(i % COLS * W, (rows - 1 - Math.floor(i / COLS)) * H, W, H);
    // 땅과 담장, 탈출 고리를 곁들인다
    const quad = (a, b, c, d, n, k) => { const at = g.v.length / 3; for (const q of [a, b, c, d]) { g.v.push(...q); g.n.push(...n); g.c.push(...k); } g.t.push(at, at + 1, at + 2, at, at + 2, at + 3); };
    const box = (x0, x1, y1, z0, z1, k) => { quad([x0, 0, z0], [x0, y1, z0], [x1, y1, z0], [x1, 0, z0], [0, 0, -1], k); quad([x1, 0, z1], [x1, y1, z1], [x0, y1, z1], [x0, 0, z1], [0, 0, 1], k); quad([x0, y1, z0], [x0, y1, z1], [x1, y1, z1], [x1, y1, z0], [0, 1, 0], k); quad([x1, 0, z0], [x1, y1, z0], [x1, y1, z1], [x1, 0, z1], [1, 0, 0], k); quad([x0, 0, z1], [x0, y1, z1], [x0, y1, z0], [x0, 0, z0], [-1, 0, 0], k); };
    quad([-90, 0, -60], [-90, 0, 120], [90, 0, 120], [90, 0, -60], [0, 1, 0], g.ground);
    if (g.gap > 0) for (const [a, b] of [[-60, -g.gap], [g.gap, 60]]) box(a, b, 4, g.wall, g.wall + 1, [.5, .5, .47]);
    for (let k = 0; k < 16; k++) { const a = k * Math.PI / 8, b = a + .25, q = (t, r) => [Math.cos(t) * r, .05, Math.sin(t) * r]; quad(q(a, 3.3), q(b, 3.3), q(b, 3.5), q(a, 3.5), [0, 1, 0], [.2, .6, .3]); }
    box(-.2, .2, 1.6, -5.2, -4.8, [.85, .45, .6]);
    const w = g.wall;
    const [e, at, fov] = { top: [[0, 21, -9], [0, 0, 5], 25], skew: [[-11, 21, -11], [0, .6, 3], 25], eye: [[-.8, 1.55, -5], [0, 1.9, w], 32], gate: [[-2, 2.2, w - 8.5], [0, 2, w], 34], back: [[7, 9, w + 16], [0, 1, w - 4], 27] }[view].map(x => x);
    const E = [e[0], e[1], -e[2]], A = [at[0], at[1], -at[2]];
    const f = unit(A.map((a, k) => a - E[k])), s = unit(cross(f, [0, 1, 0])), u = cross(s, f), t = 1 / Math.tan(fov * Math.PI / 180), n = .1, z = 300;
    const V = [s[0], u[0], -f[0], 0, s[1], u[1], -f[1], 0, s[2], u[2], -f[2], 0, -dot(s, E), -dot(u, E), dot(f, E), 1], Q = [t * H / W, 0, 0, 0, 0, t, 0, 0, 0, 0, (z + n) / (n - z), -1, 0, 0, 2 * z * n / (n - z), 0], M = Array(16).fill(0);
    for (let a = 0; a < 4; a++) for (let b = 0; b < 4; b++) for (let c = 0; c < 4; c++) M[b * 4 + a] += Q[c * 4 + a] * V[b * 4 + c];
    gl.useProgram(p); gl.enable(gl.CULL_FACE); gl.depthMask(true); gl.disable(gl.BLEND);
    gl.bindVertexArray(gl.createVertexArray()); buf(p, 'P', g.v, 3); buf(p, 'N', g.n, 3); buf(p, 'C', g.c, 3);
    gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, new Uint32Array(g.t), gl.STATIC_DRAW);
    gl.uniformMatrix4fv(gl.getUniformLocation(p, 'M'), false, M); gl.drawElements(gl.TRIANGLES, g.t.length, gl.UNSIGNED_INT, 0);
    if (!g.lamps.length) return;
    const P = [], C = [], U = []; for (const [x, y, zz, r, a, b, c] of g.lamps) for (const d of [[0, 2], [0, 1], [2, 1]]) for (const [q, v] of [[-1, -1], [-1, 1], [1, 1], [-1, -1], [1, 1], [1, -1]]) { const o = [x, y, zz]; o[d[0]] += q * r; o[d[1]] += v * r; P.push(...o); C.push(a, b, c); U.push(q, v); }
    gl.useProgram(g2); gl.disable(gl.CULL_FACE); gl.enable(gl.BLEND); gl.blendFunc(gl.ONE, gl.ONE); gl.depthMask(false);
    gl.bindVertexArray(gl.createVertexArray()); buf(g2, 'P', P, 3); buf(g2, 'C', C, 3); buf(g2, 'U', U, 2); gl.uniformMatrix4fv(gl.getUniformLocation(g2, 'M'), false, M); gl.drawArrays(gl.TRIANGLES, 0, P.length / 3); gl.depthMask(true);
  });
}
(async () => {
  const list = JSON.parse(fs.readFileSync(path.join(dir, 'exits.json'), 'utf8')), b = await chromium.launch(), rows = Math.ceil(list.length / COLS);
  for (const v of views) {
    const q = await b.newPage({ viewport: { width: W * COLS, height: H * rows } });
    await q.evaluate(`(${page})(${JSON.stringify(list)}, ${JSON.stringify(v)}, ${W}, ${H}, ${COLS}, ${NIGHT})`);
    await q.screenshot({ path: path.join(dir, (process.env.NAME || 'exit') + '_' + v + '.png') });
  }
  await b.close();
})();
