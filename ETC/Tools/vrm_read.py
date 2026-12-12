#!/usr/bin/env python3
"""VRM(glTF 이진) 파일 읽기: 마디 세계 위치, 자료 배열, 그림. body_import.py 가 쓴다."""
import json, struct
import numpy as np
CT={5120:np.int8,5121:np.uint8,5122:np.int16,5123:np.uint16,5125:np.uint32,5126:np.float32}
NC={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4,'MAT4':16}
class VRM:
    def __init__(s,p):
        b=open(p,'rb').read(); n=struct.unpack('<I',b[12:16])[0]
        s.j=json.loads(b[20:20+n]); off=20+n
        bl=struct.unpack('<I',b[off:off+4])[0]; s.bin=b[off+8:off+8+bl]
        s.world=[None]*len(s.j['nodes']); s.parent={}
        for i,nd in enumerate(s.j['nodes']):
            for c in nd.get('children',[]): s.parent[c]=i
        for i in range(len(s.j['nodes'])): s._w(i)
        s.hb={h['bone']:h['node'] for h in s.j['extensions']['VRM']['humanoid']['humanBones']}
    def local(s,i):
        nd=s.j['nodes'][i]
        if 'matrix' in nd: return np.array(nd['matrix']).reshape(4,4).T
        t=nd.get('translation',[0,0,0]); r=nd.get('rotation',[0,0,0,1]); sc=nd.get('scale',[1,1,1])
        x,y,z,w=r
        R=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
        M=np.eye(4); M[:3,:3]=R*np.array(sc); M[:3,3]=t; return M
    def _w(s,i):
        if s.world[i] is not None: return s.world[i]
        M=s.local(i)
        if i in s.parent: M=s._w(s.parent[i])@M
        s.world[i]=M; return M
    def pos(s,i): return s.world[i][:3,3]
    def acc(s,k):
        a=s.j['accessors'][k]; bv=s.j['bufferViews'][a['bufferView']]
        dt=np.dtype(CT[a['componentType']]); nc=NC[a['type']]
        o=bv.get('byteOffset',0)+a.get('byteOffset',0); st=bv.get('byteStride',0)
        if st and st!=dt.itemsize*nc:
            raw=np.frombuffer(s.bin,dtype=np.uint8,count=st*a['count'],offset=o).reshape(a['count'],st)
            arr=raw[:,:dt.itemsize*nc].copy().view(dt).reshape(a['count'],nc)
        else: arr=np.frombuffer(s.bin,dtype=dt,count=a['count']*nc,offset=o).reshape(a['count'],nc)
        if a.get('normalized'): arr=arr.astype(np.float32)/np.iinfo(dt).max
        return arr.copy()
    def image(s,k):
        bv=s.j['bufferViews'][s.j['images'][k]['bufferView']]; o=bv.get('byteOffset',0)
        return s.bin[o:o+bv['byteLength']]
