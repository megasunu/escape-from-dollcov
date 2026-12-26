# 사용: gaps.py [지도 …]  지도마다 가장 넓은 빈 네모 (한 변 m, x, z) 를 큰 것부터 보인다. 건물·길·물뿐 아니라 놓인 물건과 오솔길까지 센다 (check.sh 를 먼저 돌린다)
import sys,math,os
O=os.environ.get('MAP_OUT','/tmp/dollcov-map')+'/mapview/'; n=175   # 4m 칸
for m in sys.argv[1:] or 'factory residential woods resort downtown airfield marsh'.split():
    g=[[0]*n for _ in range(n)]
    c=lambda v:int((v+350)//4)
    def fill(x0,z0,x1,z1):
        for a in range(max(0,c(x0)),min(n-1,c(x1))+1):
            for b in range(max(0,c(z0)),min(n-1,c(z1))+1): g[a][b]=1
    for l in open(O+m+'.txt'):
        l=l.split()
        if l[0] in('building','water','ice','road','rail','dirt','path'): fill(*map(float,l[1:5]))
        elif l[0]=='item':
            x,z,w,d=float(l[1]),float(l[2]),float(l[4]),float(l[5]); r=max(w,d)/2
            if w*d>1.2: fill(x-r,z-r,x+r,z+r)
        elif l[0]=='step': fill(*(float(l[1]),float(l[2]))*2)
        elif l[0] in('exit','spawn'): x,z=float(l[1]),float(l[2]); fill(x-8,z-8,x+8,z+8)
    D=[[0]*n for _ in range(n)]; best=[]
    for a in range(n):
        for b in range(n):
            if not g[a][b]: D[a][b]=1+(min(D[a-1][b],D[a][b-1],D[a-1][b-1]) if a and b else 0); best.append((D[a][b],a,b))
    best.sort(reverse=True); o=[]
    for s,a,b in best:
        x,z=(a-s/2+.5)*4-350,(b-s/2+.5)*4-350
        if all(math.hypot(x-p,z-q)>45 for _,p,q in o): o.append((s*4,round(x),round(z)))
        if len(o)>=8: break
    print(m,o)
