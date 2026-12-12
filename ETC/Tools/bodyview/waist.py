import struct,numpy as np,sys
sys.path.insert(0,'.')
from zr import zrender
from PIL import Image
def skin(path):
    b=open(path,'rb').read(); o=[4]
    def rd(f):
        r=struct.unpack_from(f,b,o[0]); o[0]+=struct.calcsize(f); return r
    def rs():
        n=rd('<i')[0]; s=b[o[0]:o[0]+n].decode(); o[0]+=n; return s
    for _ in range(rd('<i')[0]):
        rs(); vc,ic=rd('<ii'); o[0]+=vc*12+ic*2
    out=[]
    for _ in range(rd('<i')[0]):
        nm=rs(); rs(); bl,vc,ic=rd('<iii'); V=np.frombuffer(b,'<f4',vc*3,o[0]).reshape(-1,3); o[0]+=vc*32
        F=np.frombuffer(b,'<u2',ic,o[0]).reshape(-1,3).astype(int); o[0]+=ic*2
        if nm.endswith('SKIN'): out.append((V,F,(1,.82,.76)))
    return out
box=(-0.45,0.45,-0.05,1.75); px=900
S=skin('/home/user/escape-from-dollcov/GAME/Assets/Art/Body/Resources/HumanBody.bytes')
zrender(S,'w_new.png','front',box=box,px=px)
im=np.array(Image.open('w_new.png')).astype(int); H=im.shape[0]; bg=np.array([140,127,127]); best=9
for y in np.arange(0.95,1.12,0.005):
    r=int((box[3]-y)/(box[3]-box[2])*H); row=(np.abs(im[r]-bg).sum(1)>20); c=px//2
    if not row[c]: continue
    l=c
    while l>0 and row[l]: l-=1
    rr=c
    while rr<px-1 and row[rr]: rr+=1
    best=min(best,(rr-l)/px*(box[1]-box[0]))
print('narrowest torso width %.1fcm'%(best*100))
for vw in ('side','back'): zrender(S,f'w_{vw}.png',vw,box=box,px=450)
a=Image.open('w_old.png').resize((450,900)); b=Image.open('w_new.png').resize((450,900))
W=Image.new('RGB',(1800,900)); W.paste(a,(0,0)); W.paste(b,(450,0)); W.paste(Image.open('w_side.png'),(900,0)); W.paste(Image.open('w_back.png'),(1350,0)); W.save('w_cmp.png')
