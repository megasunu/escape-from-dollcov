import sys,numpy as np
sys.path.insert(0,'.')
exec(open('waist.py').read().split("box=(")[0])
for p in ['../prev_body.bytes','/home/user/escape-from-dollcov/GAME/Assets/Art/Body/Resources/HumanBody.bytes']:
    V=np.concatenate([v for v,f,c in skin(p)])
    def width(y0,y1):
        s=V[(V[:,1]>y0)&(V[:,1]<y1)]; s=s[np.abs(s[:,0])<0.2]; return (s[:,0].max()-s[:,0].min())*100
    th=V[(abs(V[:,1]-0.6)<0.01)&(V[:,0]>0.0)&(V[:,0]<0.2)]
    print(p.split('/')[-1],'hip %.1f  thigh(y0.6) %.1f  chest(y1.15) %.1f'%(width(0.8,0.9),(th[:,0].max()-th[:,0].min())*100,width(1.13,1.17)))
