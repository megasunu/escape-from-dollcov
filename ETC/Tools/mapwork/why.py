# 규칙 검사의 실패 줄을 받아, 그 자리를 막은 물건과 가까운 곳 이름을 보인다 (check.sh 가 부른다)
import sys,re,math,collections
O=sys.argv[1]; R={}
def load(n):
    if n not in R: R[n]=[l.split() for l in open(f'{O}/{n}.txt')]
    return R[n]
c=collections.Counter()
for l in sys.stdin:
    q=re.match(r'실패: (\w+) (.*)\((\S+), (\S+)\)',l)
    if not q: print(l.strip()); continue
    x,z=float(q[3]),float(q[4]); rows=load(q[1])
    lab=min((r for r in rows if r[0]=='label'),key=lambda r:(float(r[1])-x)**2+(float(r[2])-z)**2)
    hit=[]
    for r in rows:
        if r[0]!='item' or float(r[6])<=0: continue
        dx,dz=x-float(r[1]),z-float(r[2]); a=math.radians(float(r[3])); u=dx*math.cos(a)-dz*math.sin(a); v=dx*math.sin(a)+dz*math.cos(a)
        g=max(abs(u)-float(r[4])/2,abs(v)-float(r[5])/2)
        if g<.5: hit.append(f'{r[7]}{g:.2f}')
    c[(q[2].strip(),' '.join(lab[4:]),' '.join(hit))]+=1
for k,v in c.most_common(): print(v,*k,sep=' | ')
