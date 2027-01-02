# 두 판의 지붕 무게(roof_view.sh 가 남긴 roofs.txt)를 견준다. 실행: roof_weight.py <앞> <뒤>
import sys
a, b = ({tuple(l.split('|')[:2]): l.strip().split('|') for l in open(p, encoding='utf8')} for p in sys.argv[1:3])
for m in dict.fromkeys(k[0] for k in a):
    t = lambda d, i: sum(int(v[i]) for k, v in d.items() if k[0] == m)
    print(f'{m}: 면 {t(a, 5)} → {t(b, 5)}, 그리기 {t(a, 6)} → {t(b, 6)}')
r = sorted(((int(b[k][5]) / int(a[k][5]), a[k][5], b[k][5], *k, b[k][2]) for k in a), reverse=True)
print('가장 많이 는 지붕', r[:5]); print('그리기가 는 지붕', [k for k in a if int(b[k][6]) > int(a[k][6])])
