"""Verify packet data, modeled clearances and the original staged lift movie.
This is geometry, not a replacement for a Unity runtime test.
Option --ray-library accepts the optional exact raster/ray audit test engine.
"""
from pathlib import Path
from collections import Counter
from ctypes import CDLL,c_int,c_void_p
from math import pi,tan,radians,cos,sin
from hashlib import sha256
import argparse,gzip,io,json,struct
import numpy as np
from model import model,NAMES,audit,Mesh

def unit(a):
 a=np.asarray(a,dtype=np.float64)
 return a/np.linalg.norm(a)
def ease(t,a,b):
 s=np.clip((t-a)/(b-a),0,1)
 return s*s*(3-2*s)
def mix(a,b,t):return np.array(a)*(1-t)+np.array(b)*t
def rise(t):return ease(t,.42,1.6)-ease(t,3.95,5.20)
def shift(t):
 p=rise(t)
 return (0.,-1.04*p,-.52*p,1.34*p,.67*p,0.,0.,0.,1.34*p)
def record(t,reduced=False):
 root=np.array([11.,0.,11.4])
 bend=1.15*pi*.5;travel=2.95+bend+1.85
 step=travel/11;u=max(0.,min(12.,(t-1.18)/.33))
 r=.5*step*u*u if u<1 else travel-.5*step*(12-u)**2 if u>11 else step*(u-.5)
 if r<2.95:root[2]+=r
 elif r<2.95+bend:
  a=(r-2.95)/1.15;root=np.array([9.85+1.15*cos(a),0.,14.35+1.15*sin(a)])
 else:root=np.array([8.+max(0.,travel-r),0.,15.5])
 if t<1.58:
  u=ease(t,0,1.58)
  if reduced:return np.array([11.,1.412,16.78]),np.array([11.,1.443,12.92]),44.,root
  return (mix([11.27,1.348,16.97],[10.985,1.536,16.14],u),
          mix([11.,1.376,12.94],[11.,1.521,11.76],ease(t,.91,1.58)),44-6.5*u,root)
 if t<3.86:
  u=ease(t,1.58,3.86)
  if reduced:return np.array([8.13,.978,18.51]),np.array([10.463,1.105,13.955]),47.,root
  return mix([10.316,.602,16.961],[7.024,.907,18.507],u),root+[-.074*u,1.086+.089*u,.077],43+2.4*u,root
 u=ease(t,3.86,5.80)
 return (np.array([6.136,1.618,16.59]) if reduced else
         mix([6.08,1.495,17.113],[6.425,1.739,16.384],u),root+[-.113,1.62,.020],36.,root)

def project(p,eye,look,f,w=768,h=432):
 z=unit(look-eye);x=unit(np.cross([0,1,0],z));y=np.cross(z,x)
 v=np.array(p)-eye
 sf=h*.5/tan(radians(f*.5))
 return np.stack((w*.5+(v@x)*sf/(v@z),h*.5-(v@y)*sf/(v@z)),axis=-1)

def parse(path):
 b=path.read_bytes();r=io.BytesIO(gzip.decompress(b))
 def get(m):return struct.unpack(m,r.read(struct.calcsize(m)))[0]
 assert r.read(4)==b'SL41'
 for _ in range(3):
  m=r.read(get('<I'))
  assert m[:4]==b'\x89PNG' and struct.unpack('>II',m[16:24])==(1024,1024)
 data={}
 for high in (False,True):
  assert get('<B')==len(NAMES)
  c={}
  for k in NAMES:
   assert r.read(get('<B')).decode('ascii')==k
   n=get('<I')
   v=np.frombuffer(r.read(20*n),dtype='<f4').reshape((-1,3,5)).astype(np.float64)
   assert len(v)*3==n and np.isfinite(v).all() and (v[:,:,3:]<1).all() and (v[:,:,3:]>0).all()
   c[k]=np.ascontiguousarray(v[:,:,:3])
   source=np.array([p for _,p,_ in model(high)[k].tri()],np.float32)
   assert np.array_equal(source,c[k].astype('float32'))
  data[high]=c
 assert not r.read(1)
 print('packet',sha256(b).hexdigest(),len(b),'bytes; mesh bytes match editable source')
 return data

def traces(lib,T,lines):
 U=np.ascontiguousarray(T,np.float64);V=np.ascontiguousarray(lines,np.float64)
 idx=np.full(len(V),-1,np.int32);depth=np.zeros(len(V),np.float64)
 lib.trace(U.ctypes.data,len(U),V.ctypes.data,len(V),idx.ctypes.data,depth.ctypes.data)
 return idx,depth

def demo(lib,K,high):
 def moved(t,keys=NAMES[:5]):
  return np.concatenate([K[k]+[shift(t)[NAMES.index(k)],0,0]for k in keys])
 existing=Mesh("unchanged collar",high)
 for sign in (-1,1):
  existing.box(0,(11.+1.25*sign,1.225,12.381),.16,2.45,.237)
  existing.box(0,(11.+1.563*sign,1.56,12.78),.786,3.12,.039)
  existing.box(0,(11.+1.18*sign,1.243,12.80),.024,2.486,.026)
 t0=np.concatenate([moved(0.),np.array([p for _,p,_ in existing.tri()])])
 def sample(eye,x,y,z):
  return [eye,[x,y,z]]
 holes=[]
 # Interior centre rays only. This is the nominal clear opening, not anything
 # a player can reach (the original player collider stays unmodified).
 for cx,cy,cz in [(11,1.644,16.1),(9.82,1.644,15.89),(12.11,1.644,15.91),(12.3,.85,15.4),(10.1,2.2,15.4)]:
  lines=[sample((cx,cy,cz),x,y,12.663)
    for x in np.r_[np.linspace(9.858,12.142,21),[10.835,10.85,10.865,10.32,10.33,10.34,11.51,11.52,11.53]]
    for y in (.155,.63,1.11,1.33,1.87,2.232)]
  # Extend each ray past the two original staggered track planes.
  L=np.asarray(lines)
  L[:,1]=L[:,0]+(L[:,1]-L[:,0])*1.14
  idx,d=traces(lib,t0,L)
  holes.extend((L[i,0].tolist(),L[i,1].tolist()) for i in np.flatnonzero(idx<0))
 print('closed view core rays with no contact',len(holes),'of',5*len(lines))
 assert not holes,holes[:7]
 count=hits=0;frames=[]
 for reduced in (False,True):
  for i in range(79,349):
   t=i/60.;eye,look,_,root=record(t,reduced)
   facing=root-eye;facing[1]=0;side=unit(np.cross([0,1,0],facing))
   lines=[(eye,root+[0,1.44,.021]+u*side+[0,v,0])
          for u in (-.20,0,.20)for v in (-.31,0,.31)]
   count+=len(lines)
   idx,d=traces(lib,moved(t),lines)
   n=int((idx>=0).sum());hits+=n
   if n:frames.append((t,reduced,n))
  for t,k in ((.075,'Digit2'),(.211,'Digit1'),(.365,'DigitG'),(.409,'DigitG')):
   eye,look,f,_=record(t,reduced)
   g=K[k].reshape(-1,3);q=project(g,eye,look,f)
   print(('reduced' if reduced else 'standard'),k,'screen extents',
       q.min(axis=0).round(2).tolist(),q.max(axis=0).round(2).tolist())
   assert q[:,1].min()>42 and q[:,1].max()<362
   # Each emissive pixel is in front of the plate but behind no static trim.
   lines=[(eye,p+[0,0,-.0006])for p in K[k].mean(axis=1) if p[2]>12.9658]
   idx,_=traces(lib,moved(t),lines)
   assert (idx<0).all(),(t,k,int((idx>=0).sum()))
 print('actor after first slow shutter opening',count,'rays',hits,'intrusions',frames[:12])
 assert hits==0
 return dict(cinematicRays=count,actorOcclusion=hits,closedClearRays=len(holes))
def main(args):
 data=parse(args.packet)
 if args.ray_library:
  lib=CDLL(str(args.ray_library.resolve()))
  lib.trace.argtypes=[c_void_p,c_int,c_void_p,c_int,c_void_p,c_void_p]
  lib.trace.restype=None
  for h,K in data.items():
   print('high',h,demo(lib,K,h))
 for h in (False,True):
  q=audit(model(h));print('high',h,'triangles',sum(p['tris']for p in q.values()))
 # The same absolute clock seeks and skips without accumulating state.
 slot=lambda t: 0 if t<=.0001 else 1 if t<.142 else 2 if t<.284 else 0
 for t,s in [(0.,0),(.03,1),(.164,2),(.348,0),(1.52,0),(5.8,0),(.118,1),(0.,0)]:
  assert slot(t)==s
 assert all(rise(t)==0 for t in (0.,.14,.284,.42,5.20,5.80))

if __name__=='__main__':
 p=argparse.ArgumentParser()
 p.add_argument('packet',type=Path)
 p.add_argument('--ray-library',type=Path)
 main(p.parse_args())

