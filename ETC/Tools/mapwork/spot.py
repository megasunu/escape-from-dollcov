# 사용: spot.py 지도,x,z,반지름 …  그 둘레의 빈 자리를 찾는다 (check.sh 를 먼저 돌린다)
import sys,math
import os
O=os.environ.get('MAP_OUT','/tmp/dollcov-map')+'/mapview/'
def load(m):
    L=[l.split() for l in open(O+m+'.txt')]
    R=[];P=[]
    for l in L:
        if l[0] in('road','rail','path','dirt','water','building','ice','lawn') : R.append((l[0],)+tuple(map(float,l[1:5])))
        if l[0] in('exit','spawn'): P.append((float(l[1]),float(l[2]),6))
        if l[0] in('lamp',): P.append((float(l[1]),float(l[2]),.6))
        if l[0]=='item' and l[7] in ('Statue','Grave','Hedge','Bench','Swing','Slide','Boxcar','WatchTower','Chimney','Fountain','Crane','GardenWall','Container','Tent','Pillar'): P.append((float(l[1]),float(l[2]),1.5))
    return R,P
def find(m,x,z,r,skip=('lawn',)):
    R,P=load(m);best=None
    for i in range(-40,41):
        for k in range(-40,41):
            a,b=x+i*2,z+k*2
            d=math.hypot(a-x,b-z)
            if best and d>=best[0]: continue
            if max(abs(a),abs(b))>345-r: continue
            if any(t not in skip and a>x0-r and a<x1+r and b>z0-r and b<z1+r for t,x0,z0,x1,z1 in R): continue
            if any(math.hypot(a-p,b-q)<r+s for p,q,s in P): continue
            best=(d,a,b)
    return best
for a in sys.argv[1:]:
    m,x,z,r=a.split(','); print(a,find(m,float(x),float(z),float(r)))
