# 사용: crop.py 결과.png 지도:x,z,폭 …  지도 그림에서 가운데 (x, z) 와 폭(m) 만큼 잘라 두 줄로 모은다 (check.sh 를 먼저 돌린다)
import sys, os
from PIL import Image
D = os.environ.get('MAP_OUT', '/tmp/dollcov-map') + '/mapview/'; a = sys.argv[2:]
o = Image.new('RGB', (1600, 560 * ((len(a) + 1) // 2)))
for i, t in enumerate(a):
    n, r = t.split(':'); x, z, w = map(float, r.split(',')); f = 1500 / 700; cx, cy = 750 + x * f, 750 - z * f; hw = w * f / 2; hh = hw * 0.7
    o.paste(Image.open(D + n + '.png').convert('RGB').crop((int(cx - hw), int(cy - hh), int(cx + hw), int(cy + hh))).resize((800, 560)), (i % 2 * 800, i // 2 * 560))
o.save(sys.argv[1])
