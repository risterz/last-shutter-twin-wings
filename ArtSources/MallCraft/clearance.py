"""Independent packet readback and no-dressing volumes checked against v9 coordinates.
These are physical data checks, not a substitute for the two-client WebGL playtest.
The protected envelope tests use AABB-vs-quad boxes conservatively (no false negatives).
"""
from pathlib import Path
import io,gzip,struct,sys,json
import numpy as np
def load(path):
 raw=io.BytesIO(gzip.decompress(path.read_bytes()))
 assert raw.read(4)==b'GSM1'
 def get(s):return struct.unpack(s,raw.read(struct.calcsize(s)))
 for k in range(3):
  n,=get('<i'); raw.read(n)
 areas=[];low=[];mins=[];maxs=[];count=get('<B')[0]
 for i in range(count):
  name=raw.read(get('<B')[0]).decode('ascii')
  x,y,z,n1,n2=get('<3bHH')
  for j in range(n1+n2):
   h=get('<B')[0];n=3 if h&64 else 4
   f=get('<'+str(n*3)+'h');pos=[]
   for k in range(3):
    u=(x,y,z)[k]
    pos.append((min(f[k::3])*.0005+u,max(f[k::3])*.0005+u))
   areas.append((name,j,h&63));low.append(j<n1)
   mins.append([q[0] for q in pos]);maxs.append([q[1] for q in pos])
 assert not raw.read(1)
 return areas,np.asarray(low),np.asarray(mins),np.asarray(maxs)
def check(path):
 area,low,a,b=load(path)
 # A high-mesh pass also guarantees Low because that geometry is a subset.
 counts={};faults=[]
 ax,ay,az=a.T;bx,by,bz=b.T
 def clear(name,x1,x2,z1,z2,floor=.025,top=2.14):
  assert x1<x2 and z1<z2 and floor<top
  found=np.flatnonzero((ax<x2)&(az<z2)&(ay<top)&(bx>x1)&(bz>z1)&(by>floor))
  counts[name]=counts.get(name,0)+1
  if len(found):
   for k in found[:3]:faults.append((name,area[k],a[k].tolist(),b[k].tolist()))
 # Doors and co-op access: check the real stock offset and both moving-leaf envelopes.
 for name,x,z,half in [('POPULAR',-6,-7.575,.80),('Watsons',-6,1.23,.8),
                       ('FamilyMart',6,-1.225,.80),('MR.DIY',6,7.575,.80),
                       ('GSC',-33,30.64,.80),('Machines',33,21.53,.71)]:
  clear(name,x-.626,x+.626,z-half+.03,z+half-.03)
 for name,x,z in [('POPULAR',-6,-9.375),('FamilyMart',6,-3.125),('MR.DIY',6,9.375),('GSC',-33,29)]:
  direction=1 if x>0 else -1
  clear(name+' rear',*sorted((x+direction*.66,x+direction*3.38)),z-2.368,z+2.368)
 clear('Staff rear',-9.97,-8.877,2.19,4.02)
 clear('Staff return',-15,-13.2,11.93,13.5)
 clear('Main portal',-3.15,3.15,11.83,13.08,top=3.0)
 clear('South shutter',-1.306,1.306,-12.184,-10.636,top=2.395)
 for side in (-1,1):
  for x,width in [(12,6),(27.5,5)]:
   clear('Wing thresholds',side*x-width*.5+.07,side*x+width*.5-.07,19.465,20.524,top=2.812)
 for x in (14.5,30):
  clear('Food Court',x-1.261,x+1.261,12,13.02,top=2.968)
 clear('L04 car',9.881,12.119,11.02,13.15,top=2.291)
 clear('L04 log',12.316,12.744,12.855,13.448,.966,1.787)
 for x,z in [(5,-3.5),(-27,25),(27,25)]:
  sign=-1 if x>0 else 1
  clear('Lockers',*sorted((x-.26*sign,x+1.231*sign)),z-.426,z+.426,top=2.068)
 # Check every 5 cm along the actual eased flight centre and both sides.
 def profile(z):
  if z>24.75:return 4.-profile(49.5-z)
  q=z-20.5
  rise=4./(8.5-1.56)
  return 0 if q<=.52 else rise*(q-.52)**2/1.04 if q<1.04 else rise*(q-.78)
 for sign in (-1,1):
  for j in range(171):
   x=sign*5;z=20.5+j*.05;floor=profile(z)
   clear('Escalator pitch',x-1.078,x+1.078,z-.025,z+.025,floor+.051,floor+2.01)
  clear('Landing',sign*5-1.075,sign*5+1.075,29,30.04,4.04,6.0)
  clear('Approach',sign*5-1.075,sign*5+1.075,19.811,20.499,.033,2.086)
 clear('L2 opening',-6.298,6.298,37.71,38.77,4.024,6.189)
 clear('Stores entry',10.108,12.892,48.354,49.548,4.04,6.311)
 clear('Stores aisle',8.391,14.609,50.209,54.435,4.041,6.978)
 for name,x,y,z in [('Pass',-3,5.21,35.63),('Order',-4.65,5.32,35.73),('Fuse',11.5,5.22,54.69),
                     ('Relay',-20.94,1.23,29.78),('Breaker',-22,1.23,30),('Keycard',22,1.1,30)]:
  clear(name,x-.338,x+.338,z-1.587,z+.127,y-.513,y+.58)
 # All lower court brand marks use the same exact image aspect ratio.
 for s in (-1,1):
  for j in range(4):
   z=(j-1.5)*6.25
   clear('Central brand',*sorted((s*5.33,s*5.721)),z-2.015,z+2.015,2.965,3.823)
  for i in range(5):
   x=s*(10+5*i)
   clear('North brand',x-2.015,x+2.015,37.56,37.761,2.951,3.809)
  for j in range(3):
   z=23.3+j*5.70
   clear('Outer brand',*sorted((s*32.59,s*32.761)),z-2.015,z+2.015,2.951,3.809)
 print('Faces:',len(area),'(low:',int(low.sum()),'); checked',sum(counts.values()),'reserved envelopes')
 if faults:
  print('Faults:',len(faults))
  for hit in faults[:12]:print(hit)
  raise AssertionError('Protected area occupied')
 print('Clear:',json.dumps(counts,sort_keys=True))
if __name__=='__main__':
 check(Path(sys.argv[1]) if len(sys.argv)>1 else Path(__file__).resolve().parents[2]/'Assets'/'Resources'/'MallCraft.bytes')
