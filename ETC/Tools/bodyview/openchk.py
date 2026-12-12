import pickle,sys,numpy as np
d=pickle.load(open(sys.argv[1],"rb")); parts=d[0] if isinstance(d,tuple) else d
body=[p for p in parts if p[0].endswith("_SKIN") and "Body" in p[0]]
allv=np.concatenate([p[3] for p in body]); gid=np.unique(np.round(allv/2e-4).astype(np.int64),axis=0,return_inverse=True)[1].reshape(-1)
off=0;E=[];pos=np.zeros((gid.max()+1,3))
for p in body:
    g=gid[off:off+len(p[3])]; off+=len(p[3]); pos[g]=p[3]; F=g[p[6]]; E.append(np.concatenate([F[:,[0,1]],F[:,[1,2]],F[:,[2,0]]]))
E=np.concatenate(E); u,c=np.unique(np.sort(E,1),axis=0,return_counts=True)
o=pos[u[c==1][:,0]]
h,e=np.histogram(o[:,1],bins=np.arange(0,1.8,0.1)); print(sys.argv[1].split('/')[-1],{round(e[k],1):int(h[k]) for k in range(len(h)) if h[k]})
