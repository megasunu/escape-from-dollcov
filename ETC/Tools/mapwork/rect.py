# 사용: rect.py 지도 너비 깊이 x,z  그 둘레의 빈 네모 자리를 찾는다 (check.sh 를 먼저 돌린다)
import sys
import os
O=os.environ.get('MAP_OUT','/tmp/dollcov-map')+'/mapview/'
m,w,d,near=sys.argv[1],float(sys.argv[2]),float(sys.argv[3]),[float(v) for v in sys.argv[4].split(',')]
R=[];P=[]
for l in open(O+m+'.txt'):
    l=l.split()
    if l[0] in('road','path','rail','dirt','water','building','ice','paved'):
        if l[0]=='building' and '주유소' in l: continue
        x0,z0,x1,z1=map(float,l[1:5])
        if l[0]=='road' and (round(x1-x0),round(z1-z0))==(38,28): continue
        R.append((x0-1.5,z0-1.5,x1+1.5,z1+1.5))
    if l[0] in('exit','spawn'): P.append((float(l[1]),float(l[2])))
    if l[0]=='item' and l[7] in('Tank','Container','Boxcar','WatchTower','CoalBunker','Truck','Airliner','Generator','WaterTower'): P.append((float(l[1]),float(l[2])))
o=[]
for x in range(-325,326,3):
    for z in range(-320,321,3):
        a,b,c,e=x-w/2,z-d/2,x+w/2,z+d/2
        if a<-345 or c>345 or b<-345 or e>345: continue
        if any(r[0]<c and r[2]>a and r[1]<e and r[3]>b for r in R): continue
        if any(a-5<p<c+5 and b-5<q<e+5 for p,q in P): continue
        o.append((abs(x-near[0])+abs(z-near[1]),x,z))
print(m,sorted(o)[:4],len(o))
