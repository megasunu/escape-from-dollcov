// tree_view.sh 가 뽑은 trees.json 을 그려 사진으로 남긴다. 실행: node view.js <폴더> <보기,보기>
// 보기: game(게임처럼 위에서 25m) eye(눈높이) close(비스듬히 가까이)
const { chromium } = require('playwright');
const fs = require('fs'), path = require('path');
const dir = process.argv[2], views = (process.argv[3] || 'game').split(',');
const W = +(process.env.W || 1500), H = +(process.env.H || 850);
function page(g, view, W, H) {
  const cv = document.createElement('canvas'); cv.width = W; cv.height = H; document.body.style.margin = 0; document.body.appendChild(cv);
  const gl = cv.getContext('webgl2', { antialias: true, preserveDrawingBuffer: true });
  // 땅: 두 세모. 왼손 좌표의 z 를 뒤집어 오른손 좌표로 그린다
  const b = g.v.length / 3, S = 60; g.v.push(-S, 0, -S, S, 0, -S, -S, 0, S, S, 0, S); for (let i = 0; i < 4; i++) { g.n.push(0, 1, 0); g.c.push(.47, .46, .42); } g.t.push(b, b + 2, b + 1, b + 1, b + 2, b + 3);
  const sh = (t, s) => { const o = gl.createShader(t); gl.shaderSource(o, '#version 300 es\nprecision highp float; precision highp sampler2DShadow;\n' + s); gl.compileShader(o); if (!gl.getShaderParameter(o, gl.COMPILE_STATUS)) throw gl.getShaderInfoLog(o); return o; };
  const prog = (v, f) => { const p = gl.createProgram(); gl.attachShader(p, sh(gl.VERTEX_SHADER, v)); gl.attachShader(p, sh(gl.FRAGMENT_SHADER, f)); ['P', 'N', 'C'].forEach((n, i) => gl.bindAttribLocation(p, i, n)); gl.linkProgram(p); return p; };
  const vs = 'in vec3 P,N,C; uniform mat4 M,L; out vec3 n,c; out vec4 l; void main(){ vec3 p=vec3(P.xy,-P.z); n=vec3(N.xy,-N.z); c=C; l=L*vec4(p+n*.02,1.); gl_Position=M*vec4(p,1.); }';
  // 게임의 겉면 셰이더와 같은 셈: 해 · 하늘빛 · 잎에 비친 빛
  const main = prog(vs, 'in vec3 n,c; in vec4 l; uniform vec3 D; uniform sampler2DShadow S; out vec4 o; void main(){ vec3 m=normalize(n),b=pow(c,vec3(2.2)),q=l.xyz/l.w*.5+.5; float s=0.; for(int x=-1;x<2;x++)for(int y=-1;y<2;y++) s+=texture(S,vec3(q.xy+vec2(x,y)/3000.,q.z-.0012)); s/=9.; vec3 k=b*(vec3(1.5,1.42,1.25)*max(0.,dot(m,D))*s+vec3(.5,.55,.64)*(.72+.28*m.y)); if(c.g!=.46) k+=b*vec3(.66,.66,.3)*(.5-.5*m.y); o=vec4(pow(k,vec3(1./2.2)),1.); }'), depth = prog(vs, 'out vec4 o; void main(){ o=vec4(1); }');
  const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]], unit = a => { const l = Math.hypot(...a); return a.map(x => x / l); };
  const look = (e, at) => { const f = unit(at.map((a, k) => a - e[k])), s = unit(cross(f, [0, 1, 0])), u = cross(s, f); return [s[0], u[0], -f[0], 0, s[1], u[1], -f[1], 0, s[2], u[2], -f[2], 0, -dot(s, e), -dot(u, e), dot(f, e), 1]; };
  const mul = (P, V) => { const M = Array(16).fill(0); for (let a = 0; a < 4; a++) for (let b = 0; b < 4; b++) for (let c = 0; c < 4; c++) M[b * 4 + a] += P[c * 4 + a] * V[b * 4 + c]; return M; };
  [g.v, g.n, g.c].forEach((d, i) => { gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ARRAY_BUFFER, new Float32Array(d), gl.STATIC_DRAW); gl.enableVertexAttribArray(i); gl.vertexAttribPointer(i, 3, gl.FLOAT, false, 0, 0); });
  gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, new Uint32Array(g.t), gl.STATIC_DRAW);
  gl.enable(gl.DEPTH_TEST); gl.enable(gl.CULL_FACE); gl.frontFace(gl.CW);
  const N = 3000, sun = unit([-.5, .85, .35]), R = 24, L = mul([1 / R, 0, 0, 0, 0, 1 / R, 0, 0, 0, 0, -1 / 60, 0, 0, 0, -1, 1], look(sun.map(x => x * 60), [0, 0, 0]));
  const tex = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, tex); gl.texImage2D(gl.TEXTURE_2D, 0, gl.DEPTH_COMPONENT32F, N, N, 0, gl.DEPTH_COMPONENT, gl.FLOAT, null);
  for (const [k, v] of [[gl.TEXTURE_COMPARE_MODE, gl.COMPARE_REF_TO_TEXTURE], [gl.TEXTURE_MIN_FILTER, gl.LINEAR], [gl.TEXTURE_MAG_FILTER, gl.LINEAR], [gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE], [gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE]]) gl.texParameteri(gl.TEXTURE_2D, k, v);
  const fb = gl.createFramebuffer(); gl.bindFramebuffer(gl.FRAMEBUFFER, fb); gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.DEPTH_ATTACHMENT, gl.TEXTURE_2D, tex, 0);
  gl.viewport(0, 0, N, N); gl.clear(gl.DEPTH_BUFFER_BIT); gl.useProgram(depth); gl.uniformMatrix4fv(gl.getUniformLocation(depth, 'M'), false, L); gl.drawElements(gl.TRIANGLES, g.t.length, gl.UNSIGNED_INT, 0);
  gl.bindFramebuffer(gl.FRAMEBUFFER, null); gl.viewport(0, 0, W, H); gl.clearColor(.68, .76, .84, 1); gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
  const zoom = { game: 25, close: 14, eye: 0 }[view], a = (view == 'close' ? 38 : 58) * Math.PI / 180, e = view == 'eye' ? [-4, 1.6, 9 + g.rows * 3.1] : [0, Math.sin(a) * zoom + 2, Math.cos(a) * zoom], t = 1 / Math.tan((view == 'eye' ? 30 : 23) * Math.PI / 180), n = .1, z = 300;
  const M = mul([t * H / W, 0, 0, 0, 0, t, 0, 0, 0, 0, (z + n) / (n - z), -1, 0, 0, 2 * z * n / (n - z), 0], look(e, [0, view == 'eye' ? 2.6 : 2, 0]));
  gl.useProgram(main); gl.uniformMatrix4fv(gl.getUniformLocation(main, 'M'), false, M); gl.uniformMatrix4fv(gl.getUniformLocation(main, 'L'), false, L); gl.uniform3fv(gl.getUniformLocation(main, 'D'), sun); gl.drawElements(gl.TRIANGLES, g.t.length, gl.UNSIGNED_INT, 0);
}
(async () => {
  const g = fs.readFileSync(path.join(dir, 'trees.json'), 'utf8'), b = await chromium.launch();
  await Promise.all(views.map(async v => {
    const q = await b.newPage({ viewport: { width: W, height: H } });
    await q.evaluate(`(${page})(${g}, ${JSON.stringify(v)}, ${W}, ${H})`);
    await q.screenshot({ path: path.join(dir, (process.env.NAME || 'tree') + '_' + v + '.png') });
  }));
  await b.close();
})();
