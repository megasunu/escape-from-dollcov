#!/usr/bin/env python3
"""map_sheet.sh 가 부른다: 밑그림에 가 본 곳, 이름, 기호를 얹어 게임과 비슷한 지도 화면 그림을 만든다."""
import sys, os
from PIL import Image, ImageDraw, ImageFont
d, out = sys.argv[1], sys.argv[2]
font_path = os.path.join(os.path.dirname(__file__), '../../GAME/Assets/Art/Fonts/Resources/NanumGothic.ttf')
raw = lambda n, w, h: Image.frombytes('RGBA', (w, h), open(os.path.join(d, n), 'rb').read()).transpose(Image.FLIP_TOP_BOTTOM)
icons, arrows = raw('icons.rgba', 256, 192), raw('arrows.rgba', 768, 384)
rgb = lambda c: (c >> 16 & 255, c >> 8 & 255, c & 255)
cell = lambda im, k, s, cols, rows: im.crop((k % cols * s, (rows - 1 - k // cols) * s, k % cols * s + s, (rows - 1 - k // cols) * s + s))
for f in sorted(os.listdir(d)):
    if not f.endswith('.names'): continue
    m = f[:-6]
    rows = [l.rstrip('\n').split('\t') for l in open(os.path.join(d, f), encoding='utf-8')]
    side, zoom, paper, ink, size = float(rows[0][0]), float(rows[0][1]), int(rows[0][2]), int(rows[0][3]), float(rows[0][4])
    whole = int(side * zoom); half = 350.0
    sheet = raw(m + '.rgba', 1400, 1400)
    me = (-60.0, 40.0)
    view = half / zoom
    cx, cz = [max(view - half, min(half - view, v)) for v in me]
    left, top = (cx - view + half) / 700 * whole, (half - cz - view) / 700 * whole
    im = sheet.resize((whole, whole), Image.LANCZOS if whole < 1400 else Image.BILINEAR).crop((int(left), int(top), int(left) + int(side), int(top) + int(side)))
    veil = Image.new('L', (100, 100), 255)
    for y in range(100):
        for x in range(100):
            wx, wz = (x + .5) * 7 - 350, 350 - (y + .5) * 7
            q = min(((wx - me[0] - t * 5) ** 2 + (wz - me[1] - (t % 9) * 4) ** 2) ** .5 for t in range(0, 30))
            veil.putpixel((x, y), int(255 * max(0, min(1, (q - 23) / 14))))
    veil = veil.resize((whole, whole), Image.BILINEAR).crop((int(left), int(top), int(left) + int(side), int(top) + int(side)))
    shade = Image.new('RGBA', im.size, tuple(int(c * .7) for c in rgb(ink)) + (0,)); shade.putalpha(veil.point(lambda v: int(v * .3)))
    im = Image.alpha_composite(im.convert('RGBA'), shade)
    over = Image.new('RGBA', im.size); dr = ImageDraw.Draw(over)
    lost = []
    for t, x, z, l, tp, w, h, icon, rank, shown in rows[1:]:
        x, z, l, tp, w, h, icon, rank = float(x), float(z), float(l) - left, float(tp) - top, float(w), float(h), int(icon), int(rank)
        if icon >= 0:
            s = 34; ic = cell(icons, icon, 64, 4, 3).resize((s, s), Image.LANCZOS)
            over.alpha_composite(ic, (max(0, min(int(side) - s, int((x + half) / 700 * whole - left - s / 2))), max(0, min(int(side) - s, int((half - z) / 700 * whole - top - s / 2)))))
        if shown != '1': lost.append(t); continue
        dr.rounded_rectangle((l, tp, l + w, tp + h), 5, fill=tuple(rgb(paper)) + (205,))
        fnt = ImageFont.truetype(font_path, int(size * (.9 if rank == 6 else 1)))
        dr.text((l + w / 2, tp + h / 2), t, font=fnt, fill=tuple(rgb(ink)) + (255,), anchor='mm')
    s = 72; over.alpha_composite(cell(arrows, 4, 96, 8, 4).resize((s, s), Image.LANCZOS), (int((me[0] + half) / 700 * whole - left - s / 2), int((half - me[1]) / 700 * whole - top - s / 2)))
    Image.alpha_composite(im, over).convert('RGB').save(os.path.join(out, 'sheet_%s.png' % m))
    print(m, '적지 못한 이름:', ', '.join(lost) or '없음')
big = Image.new('RGB', (64 * 12 + 96 * 8, 96 * 4), (120, 130, 110))
for k in range(12): ic = cell(icons, k, 64, 4, 3); big.paste(ic, (k * 64, 0), ic)
big.paste(arrows, (768, 0), arrows); big.save(os.path.join(out, 'sheet_icons.png'))
