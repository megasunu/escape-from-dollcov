import pickle,sys,numpy as np
parts,G,land=pickle.load(open(sys.argv[1],"rb"))
p=[p for p in parts if p[0].endswith("_SKIN") and "Body" in p[0]][0]
V,N,F=p[3],p[4],p[6]
c=V[F].mean(1); fn=np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]]); fn/=np.linalg.norm(fn,axis=1,keepdims=True)+1e-12
d=(fn*N[F].mean(1)).sum(1)
for lo,hi in [(0,0.07),(0.07,0.13)]:
    m=(c[:,1]>=lo)&(c[:,1]<hi); print(lo,hi,"반대 면",(d[m]<0).sum(),"기운 면",(d[m]<0.5).sum())
bad=np.where((d<0)&(c[:,1]>0.07)&(c[:,1]<0.13))[0]
print("나쁜 면 번호", bad[:10], "면 수", len(F))
