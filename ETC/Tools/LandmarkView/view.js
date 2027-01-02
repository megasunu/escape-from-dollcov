// landmark_view.sh 가 뽑은 landmarks.json 을 그려 사진으로 남긴다. 실행: node view.js <폴더> <보기,보기>
// 보기: front(비스듬한 앞) back top(게임처럼 위에서) near(사람 눈높이)
const { chromium } = require('playwright');
const fs = require('fs'), path = require('path');
const dir = process.argv[2], views = (process.argv[3] || 'front').split(',');
const W = +(process.env.W || 640), H = +(process.env.H || 640), COLS = +(process.env.COLS || 3);
function page(list, view, W, H, COLS, ZOOM) {
  const rows = Math.ceil(list.length / COLS), cv = document.createElement('canvas'); cv.width = W * COLS; cv.height = H * rows; document.body.style.margin = 0; document.body.appendChild(cv);
  const gl = cv.getContext('webgl2', { antialias: true, preserveDrawingBuffer: true });
  const sh = (t, s) => { const o = gl.createShader(t); gl.shaderSource(o, '#version 300 es\nprecision highp float;\n' + s); gl.compileShader(o); if (!gl.getShaderParameter(o, gl.COMPILE_STATUS)) throw gl.getShaderInfoLog(o); return o; };
  const p = gl.createProgram();
  gl.attachShader(p, sh(gl.VERTEX_SHADER, 'in vec3 P,N,C; uniform mat4 M; out vec3 n,c; void main(){ n=N; c=C; gl_Position=M*vec4(P.x,P.y,-P.z,1.); }'));
  gl.attachShader(p, sh(gl.FRAGMENT_SHADER, 'in vec3 n,c; out vec4 o; void main(){ vec3 m=normalize(n); float d=max(0.,dot(m,normalize(vec3(-.5,.8,-.55)))); o=vec4(c*(vec3(.5,.53,.6)*(.75+.25*m.y)+vec3(.75,.7,.6)*d),1.); }'));
  gl.linkProgram(p); gl.useProgram(p);
  gl.enable(gl.DEPTH_TEST); gl.enable(gl.CULL_FACE); gl.frontFace(gl.CW); gl.clearColor(.66, .72, .76, 1); gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
  const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]], unit = a => { const l = Math.hypot(...a); return a.map(x => x / l); };
  list.forEach((g, i) => {
    gl.viewport(i % COLS * W, (rows - 1 - Math.floor(i / COLS)) * H, W, H);
    const lo = [1e9, 1e9, 1e9], hi = [-1e9, -1e9, -1e9]; g.v.forEach((x, k) => { const q = k % 3 == 2 ? -x : x; lo[k % 3] = Math.min(lo[k % 3], q); hi[k % 3] = Math.max(hi[k % 3], q); });
    let at = lo.map((a, k) => (a + hi[k]) / 2); const size = Math.hypot(hi[0] - lo[0], hi[1] - lo[1], hi[2] - lo[2]);
    const d = unit({ front: [-.55, .28, 1], back: [.6, .35, -1], top: [-.15, 1, .55], over: [0, 1, .35], near: [-.5, .02, 1] }[view]); let r = size * (+ZOOM || 1.5); if (view == 'near') { at = [at[0], 1.5, at[2]]; r = Math.max(hi[0] - lo[0], 3) * .9 + 2; }
    const e = at.map((a, k) => a + d[k] * r), f = unit(at.map((a, k) => a - e[k])), s = unit(cross(f, [0, 1, 0])), u = cross(s, f), t = 1 / Math.tan((view == 'near' ? 30 : 20) * Math.PI / 180), n = Math.max(.1, r * .2), z = Math.max(300, r * 3);
    const V = [s[0], u[0], -f[0], 0, s[1], u[1], -f[1], 0, s[2], u[2], -f[2], 0, -dot(s, e), -dot(u, e), dot(f, e), 1], P = [t * H / W, 0, 0, 0, 0, t, 0, 0, 0, 0, (z + n) / (n - z), -1, 0, 0, 2 * z * n / (n - z), 0], M = Array(16).fill(0);
    for (let a = 0; a < 4; a++) for (let b = 0; b < 4; b++) for (let c = 0; c < 4; c++) M[b * 4 + a] += P[c * 4 + a] * V[b * 4 + c];
    gl.bindVertexArray(gl.createVertexArray());
    for (const [name, data] of [['P', g.v], ['N', g.n], ['C', g.c]]) { const l = gl.getAttribLocation(p, name); gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ARRAY_BUFFER, new Float32Array(data), gl.STATIC_DRAW); gl.enableVertexAttribArray(l); gl.vertexAttribPointer(l, 3, gl.FLOAT, false, 0, 0); }
    gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, new Uint32Array(g.t), gl.STATIC_DRAW);
    // z 를 뒤집어 그리므로 세모의 도는 쪽도 뒤집힌다 (여기서도 시계 방향이 겉)
    gl.uniformMatrix4fv(gl.getUniformLocation(p, 'M'), false, M); gl.drawElements(gl.TRIANGLES, g.t.length, gl.UNSIGNED_INT, 0);
  });
}
(async () => {
  const list = JSON.parse(fs.readFileSync(path.join(dir, 'landmarks.json'), 'utf8')), b = await chromium.launch(), rows = Math.ceil(list.length / COLS);
  for (const v of views) {
    const q = await b.newPage({ viewport: { width: W * COLS, height: H * rows } });
    await q.evaluate(`(${page})(${JSON.stringify(list)}, ${JSON.stringify(v)}, ${W}, ${H}, ${COLS}, ${+(process.env.ZOOM || 0)})`);
    await q.screenshot({ path: path.join(dir, (process.env.NAME || 'landmark') + '_' + v + '.png') });
  }
  await b.close();
})();
