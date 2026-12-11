import numpy as np
from PIL import Image
def zrender(layers, path, view='front', box=(-0.45,0.45,-0.05,1.75), px=500):
    x0,x1,y0,y1=box; W=px; H=int(px*(y1-y0)/(x1-x0))
    zb=np.full((H,W),-1e9); img=np.zeros((H,W,3)); img[:]=(0.55,0.5,0.5)
    L=np.array([0.3,0.5,1.0]); L/=np.linalg.norm(L)
    for V,F,c in layers:
        if view=='front': P=V[:,[0,1]]; d=V[:,2]; nmap=lambda n:n
        elif view=='side': P=np.stack([V[:,2],V[:,1]],1); d=V[:,0]; nmap=lambda n:n[:,[2,1,0]]
        elif view=='back': P=np.stack([-V[:,0],V[:,1]],1); d=-V[:,2]; nmap=lambda n:n*np.array([-1,1,-1])
        sx=(P[:,0]-x0)/(x1-x0)*W; sy=(y1-P[:,1])/(y1-y0)*H
        T=V[F]; n=np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]); n/=np.linalg.norm(n,axis=1,keepdims=True)+1e-12
        sh=np.clip(np.abs(nmap(n)@L),0,1)*0.7+0.3
        X=sx[F]; Y=sy[F]; D=d[F]
        for i in range(len(F)):
            xs,ys,ds=X[i],Y[i],D[i]
            a=int(max(0,np.floor(xs.min()))); b=int(min(W-1,np.ceil(xs.max())))
            e=int(max(0,np.floor(ys.min()))); f=int(min(H-1,np.ceil(ys.max())))
            if a>b or e>f: continue
            gx,gy=np.meshgrid(np.arange(a,b+1)+0.5,np.arange(e,f+1)+0.5)
            den=(ys[1]-ys[2])*(xs[0]-xs[2])+(xs[2]-xs[1])*(ys[0]-ys[2])
            if abs(den)<1e-12: continue
            w0=((ys[1]-ys[2])*(gx-xs[2])+(xs[2]-xs[1])*(gy-ys[2]))/den
            w1=((ys[2]-ys[0])*(gx-xs[2])+(xs[0]-xs[2])*(gy-ys[2]))/den
            w2=1-w0-w1
            m=(w0>=0)&(w1>=0)&(w2>=0)
            if not m.any(): continue
            z=w0*ds[0]+w1*ds[1]+w2*ds[2]
            sub=zb[e:f+1,a:b+1]; m&=z>sub
            sub[m]=z[m]; img[e:f+1,a:b+1][m]=np.array(c)*sh[i]
    Image.fromarray((np.clip(img,0,1)*255).astype(np.uint8)).save(path)
