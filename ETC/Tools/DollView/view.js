// doll_view.sh 가 뽑은 dolls.json 을 게임의 만화풍 셰이더(Dollcov/Doll)와 같은 셈으로 그려 한 장에 늘어놓는다.
// 실행: node view.js <폴더> <보기,보기>   보기: front, back, left, right, angle, game(게임 카메라처럼 위에서), head, headback, headside, chest, chestback, chestside, feet, feetback, close, closeback
const { chromium } = require('playwright');
const fs = require('fs'), path = require('path');
const dir = process.argv[2], views = (process.argv[3] || 'angle').split(',');
const W = +(process.env.W || 320), H = +(process.env.H || 440), COLS = +(process.env.COLS || 5), DIST = +(process.env.DIST || 1);

function draw([dolls, view, W, H, COLS, DIST]) {
  const rows = Math.ceil(dolls.length / COLS), cv = document.getElementById('c'); cv.width = W * COLS; cv.height = H * rows;
  const gl = cv.getContext('webgl2', { antialias: true, preserveDrawingBuffer: true });
  const sh = (t, s) => { const o = gl.createShader(t); gl.shaderSource(o, '#version 300 es\nprecision highp float;\n' + s); gl.compileShader(o); if (!gl.getShaderParameter(o, gl.COMPILE_STATUS)) throw gl.getShaderInfoLog(o); return o; };
  const prog = (v, f) => { const p = gl.createProgram(); gl.attachShader(p, sh(gl.VERTEX_SHADER, v)); gl.attachShader(p, sh(gl.FRAGMENT_SHADER, f)); gl.linkProgram(p); return p; };
  const head = 'in vec3 P, N; in vec4 C, L; uniform mat4 VP; ';
  const main = prog(head + 'out vec3 n, wp; out vec4 c; out float k; void main(){ wp = P; n = N; c = C; k = L.w; gl_Position = VP * vec4(P,1.); }',
    `in vec3 n, wp; in vec4 c; in float k; out vec4 o; uniform vec3 Eye, Sun;
     void main(){ vec3 base = c.rgb; if (k > 50.) { o = vec4(base, 1.); return; }
       float kind = floor(k * .25 + .01), gloss = k - kind * 4.; bool skin = kind > .5 && kind < 1.5;
       vec3 shade = skin ? vec3(.97,.8,.78) : kind > 1.5 ? vec3(.7,.62,.78) : vec3(.72,.66,.8);
       vec3 N = normalize(n), v = normalize(Eye - wp), l = normalize(Sun); float st = skin ? .34 : .46;
       float lit = smoothstep(st - .025, st + .025, dot(N, l) * .5 + .5);
       vec3 col = mix(base * shade, base, lit) + base * .14;
       col += smoothstep(.62, .78, 1. - clamp(dot(N, v), 0., 1.)) * .3 * (skin ? .45 : 1.) * (.35 + .65 * lit);
       col += smoothstep(.955, .97, dot(N, normalize(l + v))) * gloss * lit * .55;
       o = vec4(min(col, max(base * 1.25, base + .12)), 1.); }`);
  const line = prog(head + 'uniform float A; out vec3 c; void main(){ vec4 p = VP * vec4(P,1.); vec2 f = (VP * vec4(N,0.)).xy; f.x *= A; f = length(f) > 1e-5 ? normalize(f) : vec2(0); f.x /= A; p.xy += f * C.w * p.w; gl_Position = p; c = L.rgb; }', 'in vec3 c; out vec4 o; void main(){ o = vec4(c, 1.); }');
  const unit = a => { const l = Math.hypot(...a); return a.map(x => x / l); }, dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
  gl.enable(gl.DEPTH_TEST); gl.enable(gl.CULL_FACE); gl.enable(gl.SCISSOR_TEST);
  dolls.forEach((g, i) => {
    const x = (i % COLS) * W, y = (rows - 1 - Math.floor(i / COLS)) * H; gl.viewport(x, y, W, H); gl.scissor(x, y, W, H);
    gl.clearColor(...((i + Math.floor(i / COLS)) % 2 ? [.60, .64, .62] : [.66, .69, .67]), 1); gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
    const lying = g.name.includes('fall'), tall = /boss|elite/.test(g.name), close = view.startsWith('head'), chest = view.startsWith('chest'), feet = view.startsWith('feet');
    const V = { front: [0, .12, 1], back: [0, .12, -1], left: [-1, .1, 0], right: [1, .1, 0], angle: [.62, .3, .85], angleback: [-.62, .3, -.85], game: [.25, 1.25, 1], gameback: [.25, 1.25, -1], head: [.5, .2, 1], headback: [-.5, .35, -1], headside: [1, .1, .1], chest: [.55, .15, 1], chestback: [-.55, .3, -1], chestside: [1, .1, .05], feet: [.8, .35, 1], feetback: [-.8, .3, -1], close: [.3, .9, 1], closeback: [.35, .75, -1] }[view];
    const at = chest ? [0, 1.08, 0] : feet ? [0, .18, 0] : close ? [0, 1.45, 0] : lying ? [0, .3, 0] : [0, tall ? 1.08 : .86, 0], d = (chest ? 1.35 : feet ? 1.15 : close ? 1.5 : lying ? 5.2 : tall ? 5.3 : 4.3) * DIST, f = unit(V.map(a => -a)), eye = at.map((a, k) => a - f[k] * d);
    // 유니티는 왼손 좌표라 오른쪽 벡터를 거꾸로 셈한다
    const r = unit(cross([0, 1, 0], f)), u = cross(f, r), t = 1 / Math.tan(13 * Math.PI / 180), A = W / H, n = .1, z = 400;
    const VP = [], row = [[...r.map(a => a * t / A), -dot(r, eye) * t / A], [...u.map(a => a * t), -dot(u, eye) * t], [...f.map(a => a * (z + n) / (z - n)), -dot(f, eye) * (z + n) / (z - n) - 2 * z * n / (z - n)], [...f, -dot(f, eye)]];
    for (let c = 0; c < 4; c++) for (let k = 0; k < 4; k++) VP.push(row[k][c]);
    for (const [p, cull] of [[main, gl.BACK], [line, gl.FRONT]]) {
      gl.bindVertexArray(gl.createVertexArray()); gl.useProgram(p);
      for (const [a, b, s] of [['P', g.v, 3], ['N', g.n, 3], ['C', g.c, 4], ['L', g.l, 4]]) { const l = gl.getAttribLocation(p, a); if (l < 0) continue; gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ARRAY_BUFFER, new Float32Array(b), gl.STATIC_DRAW); gl.enableVertexAttribArray(l); gl.vertexAttribPointer(l, s, gl.FLOAT, false, 0, 0); }
      gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, new Uint32Array(g.t), gl.STATIC_DRAW);
      gl.uniformMatrix4fv(gl.getUniformLocation(p, 'VP'), false, VP); gl.uniform3fv(gl.getUniformLocation(p, 'Eye'), eye); gl.uniform3fv(gl.getUniformLocation(p, 'Sun'), view.includes('back') ? [-.5, .9, -.6] : [.5, .9, .6]); gl.uniform1f(gl.getUniformLocation(p, 'A'), A);
      gl.frontFace(gl.CW); gl.cullFace(cull); gl.drawElements(gl.TRIANGLES, g.t.length, gl.UNSIGNED_INT, 0);
    }
    const e = document.createElement('div'); e.textContent = g.name; e.style.cssText = `position:absolute;left:${x + 4}px;top:${Math.floor(i / COLS) * H + 2}px;font:12px sans-serif;color:#111`; document.body.appendChild(e);
  });
}

(async () => {
  const dolls = JSON.parse(fs.readFileSync(path.join(dir, 'dolls.json'), 'utf8')), rows = Math.ceil(dolls.length / COLS), b = await chromium.launch();
  for (const v of views) {
    const p = await b.newPage({ viewport: { width: W * COLS, height: H * rows } });
    await p.setContent('<body style="margin:0"><canvas id="c" style="display:block"></canvas></body>');
    await p.evaluate(draw, [dolls, v, W, H, COLS, DIST]);
    await p.screenshot({ path: path.join(dir, v + '.png') }); await p.close();
  }
  await b.close();
})();
