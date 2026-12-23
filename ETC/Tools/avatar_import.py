#!/usr/bin/env python3
"""완성형 외형(무료 배포 VRM) 가져오기: VRM 0.x 파일을 게임용 묶음 GAME/Assets/Art/Avatars/Resources/Avatar_<이름>.bytes 로 굽는다.
사용: python3 ETC/Tools/avatar_import.py <vrm-samples/vroid 폴더> [이름…]     (필요: numpy, pillow)
원본: https://github.com/madjin/vrm-samples 의 vroid 폴더 (VRoid 프로젝트 견본, 사용 조건은 ETC/Docs/Tech/asset-credits.md)

하는 일
- 왼손 좌표계(+z 가 앞)로 바꾸고 키를 게임 인형에 맞춘다 (비율은 그대로).
- 팔을 곧게 내리고 다리를 곧게 세운 게임 휴식 자세로 굽는다. 이 자세에서 모든 관절은 회전이 없다.
- 뼈 50여 개의 무게를 게임 관절(아래 BONES)로 옮긴다. 치마는 다리, 머리카락은 머리와 흔들리는 관절을 따른다.
- 재질을 피부·옷·머리카락·얼굴 그림(반투명) 네 묶음으로 합치고, 색과 빛 고리를 그림에 구워 묶음마다 그림 한 장으로 모은다.
- 완전히 투명한 삼각형(옷 속 살)은 버리고, 눈 깜빡임 변형만 남긴다.
파일 형식은 Systems/Actors/AvatarLibrary.cs 의 읽기와 짝이다.
"""
import io, os, struct, sys
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from vrm_read import VRM

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'GAME', 'Assets', 'Art', 'Avatars', 'Resources')
# 이름: (파일, 키 배율)
AVATARS = {
    'shino': ('beta/Sendagaya_Shino.vrm', 1.0), 'shibu': ('beta/Sendagaya_Shibu.vrm', 1.0),
    'darkness': ('beta/Darkness_Shibu.vrm', 1.0), 'victoria': ('beta/Victoria_Rubin.vrm', 1.0),
    'vita': ('beta/Vita.vrm', 1.0), 'vivi': ('beta/Vivi.vrm', 0.95),
    'neko': ('beta/HairSample_Female.vrm', 1.0), 'sample_a': ('stable/AvatarSample_A.vrm', 1.0),
    'sample_b': ('stable/AvatarSample_B.vrm', 1.0),
}
SKULL_TOP = 1.625          # 게임 인형 기본 체형의 정수리 높이 (머리카락 빼고, 미터)
FINGERS = ['Index', 'Middle', 'Ring', 'Little']
SEGS = ['Proximal', 'Intermediate', 'Distal']
BONES = ['hips', 'spine', 'head', 'armL', 'elbowL', 'wristL', 'armR', 'elbowR', 'wristR',
         'legL', 'kneeL', 'ankleL', 'legR', 'kneeR', 'ankleR', 'hair'] \
        + [f'{s}{f}{k}' for s in 'LR' for f in FINGERS for k in range(3)]
BI = {n: i for i, n in enumerate(BONES)}
GROUPS = ['skin', 'cloth', 'hair', 'face']
FLIP = np.array([1.0, 1.0, -1.0])


def between(a, b):
    """방향 a 를 b 로 옮기는 가장 짧은 회전."""
    a = a / np.linalg.norm(a); b = b / np.linalg.norm(b)
    v = np.cross(a, b); c = a @ b
    K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]])
    return np.eye(3) + K + K @ K / (1 + c)


def lin(x): return np.where(x <= 0.04045, x / 12.92, ((x + 0.055) / 1.055) ** 2.4)
def srgb(x):
    x = np.clip(x, 0, 1)
    return np.where(x <= 0.0031308, x * 12.92, 1.055 * x ** (1 / 2.4) - 0.055)


def group_of(name, blend):
    if 'HAIR' in name: return 'hair'
    if 'CLOTH' in name: return 'cloth'
    if any(k in name for k in ('Eyeline', 'Eyelash', 'Brow', 'EyeHighlight', 'EyeExtra')): return 'face'
    return 'skin'


def target_size(name, w, h):
    """그림을 모을 때의 크기."""
    lim = 1024
    if 'EyeIris' in name or 'EyeWhite' in name or 'Eyel' in name or 'Brow' in name or 'EyeHigh' in name: lim = 512
    if 'Mouth' in name or 'EyeExtra' in name: lim = 256
    if 'HAIR' in name: lim = 512
    k = min(1.0, lim / max(w, h))
    return max(4, int(w * k)), max(4, int(h * k))


def pack(items, pad=4):
    """(키, 너비, 높이) 를 선반 방식으로 네모 판에 모은다. 판 너비, 높이, 자리를 돌려준다."""
    items = sorted(items, key=lambda t: (-t[2], -t[1]))
    best = None
    slack = 48                 # 여백 몫으로 넘치는 것은 봐준다 (나중에 판 크기로 살짝 줄인다)
    for W in (512, 1024, 1536, 2048):
        x = y = sh = 0; at = {}; ok = True
        for k, w, h in items:
            w += pad * 2; h += pad * 2
            if w > W + slack: ok = False; break
            if x and x + w > W + slack: x = 0; y += sh; sh = 0
            at[k] = (x, y); x += w; sh = max(sh, h)
        if not ok: continue
        H = y + sh
        P = max(4, (H + 3) // 4 * 4)
        if P <= 2048 + slack and (best is None or W * P < best[0]): best = (W * P, W, min(P, 2048), at)
    return best[1:]


def bake(name, src, scale_k):
    v = VRM(src); j = v.j; hb = v.hb
    vm = j['extensions']['VRM']
    pos = {b: v.pos(n) * FLIP for b, n in hb.items()}

    # ── 뼈 → 게임 관절 무게 ──
    node_w = {}
    def setw(b, *pairs):
        if b in hb: node_w[hb[b]] = [(BI[n], w) for n, w in pairs]
    setw('hips', ('hips', 1)); setw('spine', ('hips', .5), ('spine', .5))
    for b in ('chest', 'upperChest', 'leftShoulder', 'rightShoulder'): setw(b, ('spine', 1))
    setw('neck', ('spine', .5), ('head', .5))
    for b in ('head', 'leftEye', 'rightEye', 'jaw'): setw(b, ('head', 1))
    for s, S in (('left', 'L'), ('right', 'R')):
        setw(s + 'UpperArm', ('arm' + S, 1)); setw(s + 'LowerArm', ('elbow' + S, 1)); setw(s + 'Hand', ('wrist' + S, 1))
        setw(s + 'UpperLeg', ('leg' + S, 1)); setw(s + 'LowerLeg', ('knee' + S, 1))
        setw(s + 'Foot', ('ankle' + S, 1)); setw(s + 'Toes', ('ankle' + S, 1))
        for k in SEGS: setw(s + 'Thumb' + k, ('wrist' + S, 1))
        for f in FINGERS:
            for i, k in enumerate(SEGS): setw(f'{s}{f}{k}', (f'{S}{f}{i}', 1))
    def weights_of(n):
        nm = j['nodes'][n].get('name', '')
        if 'CoatSkirt' in nm: # 겉옷 자락: 원본은 종아리에 달려 있어 무릎을 굽히면 접힌다 → 골반과 허벅지에 나눠 단다
            return [(BI['hips'], .5), (BI['legL' if '_L_' in nm else 'legR'], .5)]
        while n not in node_w:
            if n not in v.parent: return [(BI['hips'], 1)]
            n = v.parent[n]
        return node_w[n]

    # ── 휴식 자세: 게임 관절마다 (회전, 원래 자리, 새 자리) ──
    down = np.array([0., -1, 0]); I = np.eye(3)
    hipz = (pos['leftUpperLeg'][2] + pos['rightUpperLeg'][2]) / 2
    sh0 = np.array([0, 0, -hipz])
    X = {'hips': (I, pos['hips'], pos['hips'] + sh0), 'spine': (I, pos['spine'], pos['spine'] + sh0),
         'head': (I, pos['head'], pos['head'] + sh0), 'hair': (I, pos['head'], pos['head'] + sh0)}
    m = {}   # 좌우 평균 길이
    def seg(a, b): return (np.linalg.norm(pos['left' + b] - pos['left' + a]) + np.linalg.norm(pos['right' + b] - pos['right' + a])) / 2
    m['thigh'] = seg('UpperLeg', 'LowerLeg'); m['calf'] = seg('LowerLeg', 'Foot')
    m['upper'] = seg('UpperArm', 'LowerArm'); m['fore'] = seg('LowerArm', 'Hand')
    for s, S, sg in (('left', 'L', -1), ('right', 'R', 1)):
        def P(b): return pos[s + b]
        hip = np.array([sg * abs(P('UpperLeg')[0]), P('UpperLeg')[1], 0.])
        knee = hip + down * m['thigh']; ank = knee + down * m['calf']
        X['leg' + S] = (between(P('LowerLeg') - P('UpperLeg'), down), P('UpperLeg'), hip)
        X['knee' + S] = (between(P('Foot') - P('LowerLeg'), down), P('LowerLeg'), knee)
        X['ankle' + S] = (I, P('Foot'), ank)
        sh = P('UpperArm') + sh0; el = sh + down * m['upper']; wr = el + down * m['fore']
        X['arm' + S] = (between(P('LowerArm') - P('UpperArm'), down), P('UpperArm'), sh)
        X['elbow' + S] = (between(P('Hand') - P('LowerArm'), down), P('LowerArm'), el)
        Rh = between(P('MiddleProximal') - P('Hand'), down)
        X['wrist' + S] = (Rh, P('Hand'), wr)
        for f in FINGERS:
            for i, k in enumerate(SEGS):
                p0 = P(f + k); X[f'{S}{f}{i}'] = (Rh, p0, wr + Rh @ (p0 - P('Hand')))
    RR = np.stack([X[b][0] for b in BONES]); TT = np.stack([X[b][2] - X[b][0] @ X[b][1] for b in BONES])

    # ── 그물 모으기 ──
    blink = next(g for g in vm['blendShapeMaster']['blendShapeGroups'] if g['presetName'] == 'blink')
    blink = {(b['mesh']): b['index'] for b in blink['binds']}
    tris = []   # 재질마다 (정점 자료, 삼각형)
    for ni, nd in enumerate(j['nodes']):
        if 'mesh' not in nd: continue
        me = j['meshes'][nd['mesh']]; joints = j['skins'][nd['skin']]['joints']
        IB = v.acc(j['skins'][nd['skin']]['inverseBindMatrices']).reshape(-1, 4, 4).transpose(0, 2, 1)
        JM = np.stack([v.world[n] for n in joints]) @ IB
        for pr in me['primitives']:
            A = pr['attributes']; idx = v.acc(pr['indices']).reshape(-1).astype(np.int64)
            used, inv = np.unique(idx, return_inverse=True)
            p = v.acc(A['POSITION'])[used].astype(float); n = v.acc(A['NORMAL'])[used].astype(float)
            uv = v.acc(A['TEXCOORD_0'])[used].astype(float); jo = v.acc(A['JOINTS_0'])[used].astype(int); w = v.acc(A['WEIGHTS_0'])[used].astype(float)
            w /= np.maximum(w.sum(1, keepdims=True), 1e-9)
            d = np.zeros_like(p)
            if nd['mesh'] in blink and 'targets' in pr: d = v.acc(pr['targets'][blink[nd['mesh']]]['POSITION'])[used].astype(float)
            M = np.einsum('vk,vkab->vab', w, JM[jo])          # 원래 놓인 자세 (대개 변화 없음)
            p = np.einsum('vab,vb->va', M[:, :3, :3], p) + M[:, :3, 3]
            n = np.einsum('vab,vb->va', M[:, :3, :3], n); d = np.einsum('vab,vb->va', M[:, :3, :3], d)
            p *= FLIP; n *= FLIP; d *= FLIP
            G = np.zeros((len(p), len(BONES)))
            nw = [weights_of(x) for x in joints]
            for k in range(4):
                for q, lst in enumerate(nw):
                    sel = jo[:, k] == q
                    if sel.any():
                        for b, bw in lst: G[sel, b] += w[sel, k] * bw
            tris.append(dict(mat=pr['material'], p=p, n=n, uv=uv, d=d, g=G, t=inv.reshape(-1, 3)[:, ::-1]))

    # ── 그림 ──
    mats = {}
    for mi, mt in enumerate(j['materials']):
        mp = vm['materialProperties'][mi]; tp = mp['textureProperties']; vp = mp['vectorProperties']; fp = mp['floatProperties']
        def img(key):
            if key not in tp: return None
            return Image.open(io.BytesIO(v.image(j['textures'][tp[key]]['source']))).convert('RGBA')
        im = img('_MainTex')
        if im is None: im = Image.new('RGBA', (8, 8), (255,) * 4)
        gr = group_of(mt['name'], fp.get('_BlendMode', 0))
        full = np.asarray(im)[:, :, 3] / 255.
        sz = target_size(mt['name'], *im.size)
        a = np.asarray(im.resize(sz, Image.LANCZOS)).astype(float) / 255.
        rgb = lin(a[:, :, :3]) * lin(np.clip(np.array(vp.get('_Color', [1] * 4)[:3], float), 0, 1))
        em = img('_EmissionMap'); ec = np.array(vp.get('_EmissionColor', [0] * 4)[:3], float)
        if em is not None and ec.max() > 0:
            rgb = rgb + lin(np.asarray(em.convert('RGB').resize(sz, Image.LANCZOS)).astype(float) / 255.) * lin(np.clip(ec, 0, 1))
        alpha = a[:, :, 3] if fp.get('_BlendMode', 0) >= 1 else np.ones(a.shape[:2])
        mats[mi] = dict(group=gr, name=mt['name'], size=sz, rgb=srgb(rgb), a=alpha, full=full if fp.get('_BlendMode', 0) >= 1 else None)

    parts = {}; dropped = 0
    for t in tris:
        M = mats[t['mat']]
        if M['full'] is not None and M['group'] in ('skin', 'cloth'):
            H, W = M['full'].shape; u = t['uv'][t['t']]; mx = np.zeros(len(u))
            for a in np.linspace(0, 1, 9):
                for b in np.linspace(0, 1 - a, 9):
                    q = u[:, 0] * (1 - a - b) + u[:, 1] * a + u[:, 2] * b
                    mx = np.maximum(mx, M['full'][np.floor(q[:, 1] * H).astype(int) % H, np.floor(q[:, 0] * W).astype(int) % W])
            dropped += int((mx < .1).sum()); t['t'] = t['t'][mx >= .1]
        if len(t['t']): parts.setdefault(M['group'], []).append(t)

    # ── 묶음마다 그림 모으기와 정점 합치기 ──
    V = {k: [] for k in ('p', 'n', 'uv', 'd', 'g')}; subs = []; texs = []; off = 0
    for gi, gr in enumerate(GROUPS):
        ts = parts.get(gr, [])
        if not ts: continue
        used = sorted({t['mat'] for t in ts}); pad = 4
        # 쓰는 구간만 잘라 낸다. 그림이 되풀이되는 구간(머리카락)은 펴서 넣는다
        for k in used:
            u = np.concatenate([t['uv'][np.unique(t['t'])] for t in ts if t['mat'] == k]); w, h = mats[k]['size']
            x0, y0 = np.floor(u.min(0) * [w, h]).astype(int); x1, y1 = np.ceil(u.max(0) * [w, h]).astype(int)
            x1 = max(x1, x0 + 4); y1 = max(y1, y0 + 4); ix = np.arange(x0, x1) % w; iy = np.arange(y0, y1) % h
            mats[k].update(rgb=mats[k]['rgb'][iy][:, ix], a=mats[k]['a'][iy][:, ix], src=(w, h), at0=(x0, y0), size=(int(x1 - x0), int(y1 - y0)))
        W, H, at = pack([(k,) + mats[k]['size'] for k in used], pad)
        # 판 가장자리에 여백이 넘칠 수 있으므로 그 몫만큼 판 안에서 줄여 넣는다
        needW = max(at[k][0] + mats[k]['size'][0] + 2 * pad for k in used); needH = max(at[k][1] + mats[k]['size'][1] + 2 * pad for k in used)
        A = np.zeros((needH, needW, 4)); A[:, :, :3] = .5
        for k in used:
            x, y = at[k]; w, h = mats[k]['size']; tile = np.dstack([mats[k]['rgb'], mats[k]['a']])
            # 투명한 곳의 색을 불투명한 곳의 평균색으로 채워 가장자리 번짐을 막는다
            al = tile[:, :, 3:]; 
            if al.min() < .02 and al.max() > .5:
                im = Image.fromarray((np.dstack([tile[:, :, :3] * al, al]) * 255).astype(np.uint8), 'RGBA'); fill = np.zeros_like(tile[:, :, :3]); got = np.zeros(al.shape)
                for s in (2, 4, 8, 16, 64, 512):
                    q = np.asarray(im.resize((max(1, w // s), max(1, h // s)), Image.BOX).resize((w, h), Image.BILINEAR)).astype(float) / 255.
                    ok = (q[:, :, 3:] > .02) & (got == 0); fill = np.where(ok, q[:, :, :3] / np.maximum(q[:, :, 3:], 1e-3), fill); got = np.where(ok, 1, got)
                tile[:, :, :3] = np.where(al > .5, tile[:, :, :3], np.clip(fill, 0, 1)) if gr != 'face' else np.where(al > .02, tile[:, :, :3], np.clip(fill, 0, 1))
            A[y:y + h + 2 * pad, x:x + w + 2 * pad] = np.pad(tile, ((pad, pad), (pad, pad), (0, 0)), 'edge')
        im = Image.fromarray((np.clip(A, 0, 1) * 255 + .5).astype(np.uint8), 'RGBA').resize((W, H), Image.LANCZOS)
        b = io.BytesIO(); im.convert('RGB').save(b, 'JPEG', quality=88, subsampling=0); jpg = b.getvalue()
        mask = b''
        if np.asarray(im)[:, :, 3].min() < 250:
            b = io.BytesIO(); im.getchannel('A').save(b, 'PNG', optimize=True); mask = b.getvalue()
        texs.append((jpg, mask)); T = []
        for t in ts:
            x, y = at[t['mat']]
            u = (t['uv'] * mats[t['mat']]['src'] - mats[t['mat']]['at0'] + [x + pad, y + pad]) / [needW, needH]; u[:, 1] = 1 - u[:, 1]
            keep, inv = np.unique(t['t'], return_inverse=True)
            for k in ('p', 'n', 'd', 'g'): V[k].append(t[k][keep])
            V['uv'].append(u[keep]); T.append(inv.reshape(-1, 3) + off); off += len(keep)
        subs.append((gi, np.concatenate(T)))
        if gr == 'hair': hair_range = (off - sum(len(np.unique(t['t'])) for t in ts), off)
        if gr == 'skin': skin_n = off
    V = {k: np.concatenate(a) for k, a in V.items()}

    # 긴 머리카락은 목덜미 아래로 갈수록 흔들리는 관절을 따른다
    a, b = hair_range; nape = pos['head'][1]
    k = np.clip((nape - .01 - V['p'][a:b, 1]) / .3, 0, 1) * .9
    hw = V['g'][a:b, BI['head']]; V['g'][a:b, BI['hair']] = hw * k; V['g'][a:b, BI['head']] = hw * (1 - k)
    long_hair = float((nape - V['p'][a:b, 1]).max())

    # 휴식 자세로 굽기
    p = np.einsum('vb,bij,vj->vi', V['g'], RR, V['p']) + V['g'] @ TT
    n = np.einsum('vb,bij,vj->vi', V['g'], RR, V['n']); n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
    d = V['d']
    J = np.stack([X[b][2] for b in BONES])
    floor = p[:, 1].min()
    face_top = max(t['p'][np.unique(t['t']), 1].max() for t in tris if 'Face_00_SKIN' in mats[t['mat']]['name'])
    S = SKULL_TOP * scale_k / (face_top - floor)
    base = np.array([0, floor, 0]); p = (p - base) * S; J = (J - base) * S; d = d * S
    m = {k: x * S for k, x in m.items()}

    # 뼈대 수치 (DollVisual.Skeleton 과 같은 뜻)
    hipY = J[BI['legL']][1]; shY = J[BI['armL']][1]
    chin = min(t['p'][np.unique(t['t']), 1].min() for t in tris if 'Face_00_SKIN' in mats[t['mat']]['name'])
    headC = (max(chin, pos['head'][1]) * .35 + face_top * .65 - floor) * S - .02
    def front(x, y, r):
        s = (abs(p[:, 0] - x) < r) & (abs(p[:, 1] - y) < r); return float(p[s, 2].max()) if s.any() else .1
    H = (shY - hipY) / .48
    Ty = lambda y: hipY + (y - .78) * H
    hand = np.linalg.norm(J[BI['LMiddle0']] - J[BI['wristL']])
    nums = dict(hipY=hipY, hipX=abs(J[BI['legL']][0]), thigh=m['thigh'], calf=m['calf'], shoulderX=abs(J[BI['armL']][0]), shoulderZ=J[BI['armL']][2],
                upper=m['upper'], fore=m['fore'], height=H, headY=headC, neckY=J[BI['head']][1], headZ=J[BI['head']][2],
                hand=hand * .62 / .032, top=float(p[:, 1].max()),
                fHead=front(.05, headC + .04, .02), fChest=front(.04, Ty(1.12), .03), fStomach=front(-.03, Ty(.93), .03),
                fArm=front(J[BI['armL']][0], J[BI['elbowL']][1] - .06, .03), fLeg=front(J[BI['legL']][0], hipY - .2, .03))

    # ── 쓰기 ──
    o = np.argsort(-V['g'], axis=1)[:, :4]; w = np.take_along_axis(V['g'], o, 1); w /= w.sum(1, keepdims=True)
    q = np.floor(w * 255 + .5).astype(int); q[:, 0] += 255 - q.sum(1)
    lo, hi = p.min(0), p.max(0); f = io.BytesIO(); wr = f.write
    wr(b'DCAV'); wr(struct.pack('<ii', 1, len(nums))); wr(struct.pack(f'<{len(nums)}f', *nums.values()))
    wr(struct.pack('<i', len(BONES))); wr(J.astype('<f4').tobytes())
    wr(struct.pack('<i', len(p))); wr(np.concatenate([lo, hi]).astype('<f4').tobytes())
    wr(np.round((p - lo) / (hi - lo) * 65535).astype('<u2').tobytes()); wr(np.round(n * 127).astype(np.int8).tobytes())
    wr(np.round(np.clip(V['uv'], 0, 1) * 65535).astype('<u2').tobytes()); wr(o.astype(np.uint8).tobytes()); wr(q.astype(np.uint8).tobytes())
    bi = np.nonzero(np.abs(d).max(1) > 1e-5)[0]; bs = float(np.abs(d).max()) or 1.
    wr(struct.pack('<if', len(bi), bs)); wr(bi.astype('<u2').tobytes()); wr(np.round(d[bi] / bs * 32767).astype('<i2').tobytes())
    assert len(p) < 65536
    wr(struct.pack('<i', len(subs)))
    for (gi, t), (jpg, mask) in zip(subs, texs):
        wr(struct.pack('<ii', gi, t.size)); wr(t.astype('<u2').tobytes())
        wr(struct.pack('<i', len(jpg))); wr(jpg); wr(struct.pack('<i', len(mask))); wr(mask)
    os.makedirs(OUT, exist_ok=True); open(os.path.join(OUT, f'Avatar_{name}.bytes'), 'wb').write(f.getvalue())
    print(f"{name}: {len(f.getvalue()) / 1e6:.2f}MB 정점 {len(p)} 삼각형 {sum(len(t) for _, t in subs)} (버림 {dropped}) 배율 {S:.3f} 그림 {[(len(a) // 1024, len(b) // 1024) for a, b in texs]} 깜빡임 {len(bi)}")
    print('   ', {k: round(float(x), 3) for k, x in nums.items()}, '긴머리', round(long_hair, 2))


if __name__ == '__main__':
    root = sys.argv[1]
    for n in sys.argv[2:] or AVATARS: bake(n, os.path.join(root, AVATARS[n][0]), AVATARS[n][1])
