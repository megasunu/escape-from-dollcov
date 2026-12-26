#!/usr/bin/env python3
"""고정 지도 설계도를 위에서 본 그림으로 그린다 (게임을 빌드하지 않고 배치를 확인하는 용도).
사용법: map_view.py <뽑은 글 폴더> <그림 폴더> [지도이름[:x0,z0,x1,z1] ...]"""
import sys, math, os
from PIL import Image, ImageDraw, ImageFont
src, out = sys.argv[1:3]
want = sys.argv[3:] or [f[:-4] for f in sorted(os.listdir(src)) if f.endswith('.txt')]
FONTS = [p for p in ('/usr/share/fonts/truetype/nanum/NanumGothic.ttf', '/usr/share/fonts/opentype/noto/NotoSansCJK-Regular.ttc',
         '/usr/share/fonts/truetype/wqy/wqy-zenhei.ttc') if os.path.exists(p)]
fnt = lambda s: ImageFont.truetype(FONTS[0], s) if FONTS else ImageFont.load_default()
AREA = {'paved': (160, 158, 150), 'lawn': (118, 158, 92), 'road': (84, 86, 92), 'path': (176, 172, 160), 'dirt': (150, 122, 88), 'rail': (110, 96, 84), 'water': (62, 118, 150), 'ice': (168, 200, 214)}
ROOF = {'Brick': (190, 130, 110), 'Metal': (150, 170, 175), 'Factory': (170, 160, 140), 'Hospital': (215, 228, 222), 'Glass': (140, 165, 190), 'Stone': (205, 198, 182), 'Hotel': (232, 214, 176)}
ITEM = {'Car': (200, 90, 70), 'Rock': (120, 120, 118), 'Hedge': (50, 110, 50), 'FallenTree': (110, 80, 50), 'LogPile': (130, 92, 56)}
for spec in want:
    name, _, box = spec.partition(':')
    rows = [l.rstrip('\n').split(' ') for l in open(os.path.join(src, name + '.txt'), encoding='utf-8')]
    half = float(rows[0][1])
    x0, z0, x1, z1 = map(float, box.split(',')) if box else (-half, -half, half, half)
    k = 1500 / max(x1 - x0, z1 - z0)
    im = Image.new('RGB', (int((x1 - x0) * k), int((z1 - z0) * k)), (98, 134, 80)); d = ImageDraw.Draw(im)
    P = lambda x, z: ((float(x) - x0) * k, (z1 - float(z)) * k)
    def rect(r, c, **q): a, b = P(r[1], r[4]), P(r[3], r[2]); d.rectangle([a, b], fill=c, **q)
    def dot(r, s, c): x, y = P(r[1], r[2]); s = max(1.5, s * k); d.ellipse([x - s, y - s, x + s, y + s], fill=c)
    flat = [r for r in rows if r[0] == 'item' and float(r[6]) <= 0]   # 깔개는 물건 밑에
    first = next((i for i, r in enumerate(rows) if r[0] == 'item'), len(rows))
    rows = rows[:first] + flat + [r for r in rows[first:] if r not in flat]
    for r in rows:
        if r[0] in AREA: rect(r, AREA[r[0]])
        elif r[0] == 'building': rect(r, ROOF.get(r[5], (214, 200, 172)))
        elif r[0] == 'wall': d.line([P(r[1], r[2]), P(r[3], r[4])], fill=(40, 34, 32), width=max(1, int((.5 if r[5] == '1' else .35) * k)))
        elif r[0] == 'item':
            x, z, yaw, w, dp = map(float, r[1:6]); a = math.radians(yaw)
            pts = [P(x + u * w / 2 * math.cos(a) + v * dp / 2 * math.sin(a), z - u * w / 2 * math.sin(a) + v * dp / 2 * math.cos(a)) for u, v in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
            d.polygon(pts, fill=ITEM.get(r[7], (120, 88, 140)) if float(r[6]) > 0 else (190, 150, 140))
        elif r[0] == 'step': dot(r, .75, (170, 138, 96))
        elif r[0] == 'tree': dot(r, 1.6, (44, 92, 44))
        elif r[0] == 'crate': dot(r, .7, (250, 200, 40))
        elif r[0] == 'lamp': dot(r, .5, (255, 245, 170))
        elif r[0] == 'enemy': dot(r, .6, (240, 60, 50))
        elif r[0] == 'elite': dot(r, 1.2, (200, 0, 160))
        elif r[0] == 'exit': dot(r, 4, (60, 230, 120))
        elif r[0] == 'spawn': dot(r, 4, (70, 140, 255))
    for r in rows:
        if r[0] == 'label' and (r[3] == '1' or box):
            d.text(P(r[1], r[2]), ' '.join(r[4:]), font=fnt(22 if r[3] == '1' else 15), fill=(255, 255, 255), stroke_width=3, stroke_fill=(20, 20, 20), anchor='mm')
    f = os.path.join(out, name + ('' if not box else '_' + box.replace(',', '_')) + '.png'); im.save(f); print(f)
