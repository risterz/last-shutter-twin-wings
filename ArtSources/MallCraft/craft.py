"""GS conservation fit-out, native Unity basis. SI units, outward winding.
000000..111111 = tiled finish; bit 6 = triangle; bit 7 = micro-detail.
Hand-modelled parametric kit - all surfaces native, no imported meshes.
"""
from __future__ import annotations
import io, math, struct, gzip, json, sys
from pathlib import Path
from math import sin,cos,pi,sqrt
from collections import Counter, defaultdict
from contextlib import contextmanager
import finish
X=(1.,0.,0.); Y=(0.,1.,0.); Z=(0.,0.,1.); O=(0.,0.,0.)
def v(a,b):return (a[0]+b[0],a[1]+b[1],a[2]+b[2])
def d(a,b):return (a[0]-b[0],a[1]-b[1],a[2]-b[2])
def m(a,k):return (a[0]*k,a[1]*k,a[2]*k)
def neg(a): return (-a[0],-a[1],-a[2])
def dot(a,b):return a[0]*b[0]+a[1]*b[1]+a[2]*b[2]
def cross(a,b):return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
def length(a):return sqrt(dot(a,a))
def unit(a):return m(a,1./length(a))
def rp(t,y=0.,r=1.):return (r*sin(t),y,r*cos(t))
def lerp(a,b,t):return v(a,m(d(b,a),t))
def orth(axis):
 unit1=unit(cross(Y if abs(axis[1])<.92 else X,axis))
 return unit1,cross(axis,unit1)
areas=defaultdict(list)
part=None
category=None
base=O; rgt=X; up=Y; fwd=Z; fine=False
def pos(a):
 x,y,z=a
 return (base[0]+x*rgt[0]+y*up[0]+z*fwd[0],
         base[1]+x*rgt[1]+y*up[1]+z*fwd[1],
         base[2]+x*rgt[2]+y*up[2]+z*fwd[2])
def rot(b): return v(m(rgt,b[0]),v(m(up,b[1]),m(fwd,b[2])))
@contextmanager
def place(origin=O,depth=Z,above=Y):
 global base,rgt,up,fwd
 old=base,rgt,up,fwd
 depth=unit(depth); right=unit(cross(above,depth)); above=unit(cross(depth,right))
 base,rgt,up,fwd=pos(origin),rot(right),rot(above),rot(depth)
 yield
 base,rgt,up,fwd=old
@contextmanager
def micro():
 global fine
 old=fine;fine=True
 yield
 fine=old
def sector(title,kind):
 global part,category
 part=title;category=kind
def face(t,*pts):
 assert len(pts) in [3,4] and part and t in finish.names,(part,t,pts)
 tp=tuple(tuple(int(round(k*2000)) for k in pos(pt)) for pt in pts)
 if len(set(tp))!=len(tp): raise ValueError((part,category,t,pts,tp))
 n=cross(d(tp[1],tp[0]),d(tp[2],tp[0]))
 if not dot(n,n): raise ValueError(('degenerate',part,t,tp))
 if len(tp)==4:
  b=cross(d(tp[2],tp[0]),d(tp[3],tp[0]))
  if dot(n,b)<=0: raise ValueError(('crossed',part,t,tp))
 areas[part].append((category,t,fine,tp))
def panel(t,c,right,above):
 # +right towards viewer right, +above up; front (−Z) points out of wall
 r=m(right,.5);u=m(above,.5)
 p=d(c,r);q=v(c,r)
 face(t,d(p,u),v(p,u),v(q,u),d(q,u))
def plane(t,x,y,z,w,h):panel(t,(x,y,z),m(X,w),m(Y,h))
def tile(t,x,y,z,w,h):panel(t,(x,y,z),m(X,w),m(Z,h))
def hull(t,c,r,u,a,back=True):
 panel(t,d(c,m(a,.5)),r,u)
 if back:panel(t,v(c,m(a,.5)),neg(r),u)
 panel(t,d(c,m(r,.5)),neg(a),u)
 panel(t,v(c,m(r,.5)),a,u)
 panel(t,v(c,m(u,.5)),r,a)
 panel(t,d(c,m(u,.5)),r,neg(a))
def box(t,x,y,z,w,h,b,back=True):
 assert min(w,h,b)>.001
 hull(t,(x,y,z),m(X,w),m(Y,h),m(Z,b),back)
def outline(t,poly,poly2,wrap=True):
 for i in range(len(poly) if wrap else len(poly)-1):
  j=(i+1)%len(poly)
  face(t,poly[i],poly2[i],poly2[j],poly[j])
def bevel(t,x,y,z,w,h,b,e=.008,edge=None,back=False):
 # 45 degree perimeter on the camera-facing panel.
 assert 0<e<min(w*.5,h*.5,b)
 def corners(u,v,a):
  return [(x-u,y-v,a),(x-u,y+v,a),(x+u,y+v,a),(x+u,y-v,a)]
 p=corners(w*.5-e,h*.5-e,z-b*.5)
 q=corners(w*.5,h*.5,z-b*.5+e)
 s=corners(w*.5,h*.5,z+b*.5)
 face(t,*p);outline(edge or t,p,q);outline(t,q,s)
 if back: face(t,*s[::-1])
def chamfer(t,x,y,z,w,h,b,e,edge=None,top=True,bot=False):
 # Chamfers along the full height of a pilaster.
 a=w*.5;c=b*.5
 assert 0<e<min(a,c)
 pp=[(-a+e,-c),(-a,-c+e),(-a,c-e),(-a+e,c),(a-e,c),(a,c-e),(a,-c+e),(a-e,-c)]
 low=[(x+dx,y-h*.5,z+dz) for dx,dz in pp]; high=[v(p,(0,h,0)) for p in low]
 for i in range(8):
  j=(i+1)%8;face(edge if (not i%2 and edge) else t,low[i],low[j],high[j],high[i])
 if top:
  for i in (0,2,4):face(t,high[0],high[i+1],high[i+2],high[i+3])
 if bot:
  for i in (0,2,4):face(t,low[i+3],low[i+2],low[i+1],low[0])
def lathe(t,c,axis,profile,n=12,ends=(False,False),spin=0):
 # profile (offset,radius[,finish_for_band_leaving_this_ring]), increasing height
 axis=unit(axis); radial,side=orth(axis)
 vdir=[v(m(radial,cos(spin+i*2*pi/n)),m(side,sin(spin+i*2*pi/n))) for i in range(n)]
 prev=None
 for row in profile:
  b=v(c,m(axis,row[0]));pts=[v(b,m(u,row[1])) for u in vdir]
  if prev is not None:
   for i in range(n):
    j=(i+1)%n
    face(last,prev[i],prev[j],pts[j],pts[i])
  elif ends[0]:
   for i in range(n):
    face(t,b,pts[(i+1)%n],pts[i])
  prev=pts;last=row[2] if len(row)>2 else t
 if ends[1]:
  for i in range(n):
   face(last,b,prev[i],prev[(i+1)%n])
def pole(t,a,b,r1,n=8,r2=None,ends=(False,False)):
 av=d(b,a);lathe(t,a,av,[(0,r1),(length(av),r2 or r1)],n,ends)
def beam(t,a,b,width,depth,top=Y,back=True):
 r=d(b,a); q=unit(cross(r,top));u=cross(q,unit(r))
 hull(t,lerp(a,b,.5),r,m(u,width),m(q,depth),back)
def trim(t,a,b,w): # Flat floor inlay, true mitered join by caller where required
 r=d(b,a);panel(t,lerp(a,b,.5),r,m(unit(cross(r,Y)),w))
def ring(t,c,r1,r2,n=32,phase=0):
 for i in range(n):
  p=rp(i*2*pi/n+phase); q=rp((i+1)*2*pi/n+phase)
  face(t,v(c,m(p,r1)),v(c,m(p,r2)),v(c,m(q,r2)),v(c,m(q,r1)))
def label(t,x,y,z,w,h,frame="bronze"):
 if frame:bevel(frame,x,y,z+.009,w+.022,h+.022,.013,.004,'edge')
 plane(t,x,y,z,w,h)
def emboss(t,c,radius,steps=8,phase=0,inner=.58,width=.028):
 # Eight lobes made of solid inlay ribbons on a horizontal or wall plane.
 for i in range(steps*2):
  def p(k,offset):
   rad=(1 if k%2==0 else inner)*(radius-offset)
   return v(c,rp(phase+pi*k/steps,0,rad))
  face(t,p(i,width),p(i,0),p(i+1,0),p(i+1,width))
def package(directory,proof=None):
 directory=Path(directory)
 parts=[]
 knownfaces=defaultdict(list)
 counts=defaultdict(Counter)
 for name,faces in areas.items():
  # 16-bit indices; avoid tying material draw count to individual props.
  runs=defaultdict(list)
  for entry in faces:
   row,key,f,points=entry
   counts[row]['high']+=len(points)-2
   if not f:counts[row]['low']+=len(points)-2
   knownfaces[tuple(sorted(points))].append((name,row,key))
   runs[f].append(entry)
  pivot=tuple(round((max(row[axis] for _,_,_,points in faces for row in points)+min(row[axis] for _,_,_,points in faces for row in points))*.00025) for axis in range(3))
  packed=io.BytesIO(); encoded=name.encode('ascii')
  assert len(encoded)<120 and len(faces)*4<=64996,(name,len(faces))
  packed.write(struct.pack('<B',len(encoded))+encoded)
  packed.write(struct.pack('<3bHH',*pivot,len(runs[False]),len(runs[True])))
  for row,key,f,points in runs[False]+runs[True]:
   packed.write(struct.pack('<B',finish.names.index(key)+(64 if len(points)==3 else 0)+(128 if f else 0)))
   for point in points:packed.write(struct.pack('<3h',*(k-offset*2000 for k,offset in zip(point,pivot))))
  parts.append(packed.getvalue())
  print(name, len(faces),'faces',sum(len(x[3])-2 for x in faces),'tris',pivot)
 duplicates=[(k,v) for k,v in knownfaces.items() if len(v)>1]
 if duplicates:
  if proof: (proof/'duplicate-faces.json').write_text(json.dumps(duplicates))
  raise ValueError(('duplicate faces',len(duplicates),duplicates[:3]))
 mapping=finish.make(proof)
 print('Texture payloads',list(map(len,mapping)))
 packed=io.BytesIO()
 packed.write(b'GSM1')
 for bitmap in mapping:packed.write(struct.pack('<i',len(bitmap))+bitmap)
 packed.write(struct.pack('<B',len(parts)))
 for part in parts:packed.write(part)
 raw=packed.getvalue()
 data=gzip.compress(raw,compresslevel=9,mtime=0)
 directory.mkdir(parents=True,exist_ok=True); (directory/'MallCraft.bytes').write_bytes(data)
 stats={'batches':len(areas),'fileBytes':len(data),'unpackedBytes':len(raw),'images':list(map(len,mapping)),
        'highTriangles':sum(c['high'] for c in counts.values()),'lowTriangles':sum(c['low'] for c in counts.values()),'parts':counts}
 print(json.dumps(stats,indent=2))
 if proof:(proof/'stats.json').write_text(json.dumps(stats,indent=2))
 return stats
