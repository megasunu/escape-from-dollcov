import pickle,sys,numpy as np
parts,G,land=pickle.load(open(sys.argv[1],"rb"))
tot=0
for pi,p in enumerate(parts):
    if not(p[0].endswith("_SKIN") and "Body" in p[0]) or len(p[6])==0: continue
    V,N,F=p[3],p[4],p[6]
    c=V[F].mean(1); fn=np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]]); a=np.linalg.norm(fn,axis=1); fn/=a[:,None]+1e-12
    d=(fn*N[F].mean(1)).sum(1); bad=d<0
    g=np.asarray(G[pi])[F[:,0]]
    print(p[0],len(F),"반대",bad.sum(), "퇴화(넓이≈0)",(a<1e-10).sum())
    if bad.sum():
        ys=c[bad,1]; h,e=np.histogram(ys,bins=np.arange(0,1.7,0.1)); print("  높이별",dict((round(e[k],1),int(h[k])) for k in range(len(h)) if h[k]))
        u,cn=np.unique(g[bad],return_counts=True); print("  부위",dict(zip(u,cn)))
