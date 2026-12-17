"""Galeri Seri Service Lift 04. Original dimensioned shop drawings.
Front of the lift is +Z in Unity. Used unchanged for Blender and the player.
"""
from math import cos,sin,pi,tau
from collections import OrderedDict
import numpy as np

NAMES=('Landing','WestLead','WestReturn','EastLead','EastReturn','DigitG','Digit2','Digit1','Halo')
FINISHES=(
 ('West brushed leaf',(119,125,126),.79,.52),
 ('East brushed leaf',(130,137,135),.81,.53),
 ('West return',(108,118,120),.72,.47),
 ('East return',(112,122,121),.74,.47),
 ('Machined stainless',(153,157,151),.86,.61),
 ('Folded gunmetal',(63,72,74),.69,.44),
 ('Recessed graphite',(29,34,34),.38,.34),
 ('Pewter brass',(136,112,73),.69,.49),
 ('Smoked glass',(22,25,23),.16,.67),
 ('Cold rubber',(15,19,21),.00,.32),
 ('Amber ruby insert',(123,31,16),.05,.43),
 ('Slate-green marker',(52,122,88),.08,.40),
 ('Staff panel',(35,55,54),.11,.43),
 ('Four badge',(61,65,60),.28,.50),
 ('Track liner',(35,39,39),.43,.37),
 ('Bead blasted catch',(148,152,143),.61,.42),
)
DIGITS={
 'G':('01110','11001','10000','10111','10001','11001','01110'),
 '2':('01110','10001','00001','00010','00100','01000','11111'),
 '1':('00100','01100','00100','00100','00100','00100','01110'),
}
class Mesh:
 def __init__(self,name,high):
  self.name=name;self.high=high;self.faces=[]
 def face(self,slot,p,uv=(0,0,1,1)):
  assert len(p) in (3,4)
  self.faces.append((slot,tuple(p),uv))
 def q(self,slot,c,r,u,uv=(0,0,1,1)):
  p=lambda a,b:tuple(q+a*v+b*w for q,v,w in zip(c,r,u))
  self.face(slot,(p(-.5,-.5),p(-.5,.5),p(.5,.5),p(.5,-.5)),uv)
 def box(self,m,c,w,h,d,face=None):
  x,y,z=c
  self.q(m,(x,y,z-d*.5),(w,0,0),(0,h,0))
  self.q(m if face is None else face,(x,y,z+d*.5),(-w,0,0),(0,h,0))
  self.q(m,(x-w*.5,y,z),(0,0,-d),(0,h,0))
  self.q(m,(x+w*.5,y,z),(0,0,d),(0,h,0))
  self.q(m,(x,y+h*.5,z),(w,0,0),(0,0,d))
  self.q(m,(x,y-h*.5,z),(w,0,0),(0,0,-d))
 def rounded(self,x,y,profiles,side,front,back=None,sub=3):
  # Rows are (z, width, height, corner radius), ordered back to front.
  r=[]
  for z,w,h,a in profiles:
   assert min(w,h)>2*a and a>0
   r.append([(x+sx*(.5*w-a)+a*cos((i+j/sub)*pi*.5),
              y+sy*(.5*h-a)+a*sin((i+j/sub)*pi*.5),z)
              for i,(sx,sy) in enumerate(((1,1),(-1,1),(-1,-1),(1,-1)))
              for j in range(sub+1)])
  for p,q in zip(r,r[1:]):
   for i in range(len(p)):
    j=(i+1)%len(p)
    self.face(side,(p[i],p[j],q[j],q[i]))
  def cap(pts,dims,slot,rev):
   z,w,h,_=dims
   coord=lambda v:((.5-(v[0]-x)/w),(.5+(v[1]-y)/h))
   for i,p in enumerate(pts):
    packet=((x,y,z),p,pts[(i+1)%len(pts)])
    if rev:packet=packet[::-1]
    self.face(slot,packet,tuple(coord(v)for v in packet))
  if back is not None:cap(r[0],profiles[0],back,True)
  if front is not None:cap(r[-1],profiles[-1],front,False)
 def disc(self,x,y,rows,side,cap=None,inner=None,steps=None):
  n=steps or (24 if self.high else 12)
  pts=lambda row:[(x+row[1]*cos(i*tau/n),y+row[1]*sin(i*tau/n),row[0])for i in range(n)]
  arrays=[pts(row)for row in rows]
  for a,b in zip(arrays,arrays[1:]):
   for i in range(n):
    j=(i+1)%n
    self.face(side,(a[i],a[j],b[j],b[i]))
  if cap is not None:
   z,_=rows[-1]
   for i in range(n):
    j=(i+1)%n
    self.face(cap,((x,y,z),arrays[-1][i],arrays[-1][j]),((.5,.5),
      (.5+.5*cos(i*tau/n),.5+.5*sin(i*tau/n)),(.5+.5*cos(j*tau/n),.5+.5*sin(j*tau/n))))
  if inner is not None:
   z,_=rows[-1];b=pts((z,inner))
   for i in range(n):
    j=(i+1)%n
    self.face(side,(arrays[-1][i],arrays[-1][j],b[j],b[i]))
 def tri(self):
  for s,p,uv in self.faces:
   if len(uv)==4:
    a,b,c,d=uv
    uv=((a,b),(a,d),(c,d),(c,b)) if len(p)==4 else ((a,b),(a,d),(c,d))
   for j in range(1,len(p)-1):
    ix=(0,j,j+1)
    yield s,[p[i]for i in ix],[uv[i]for i in ix]

def rigid(mesh,x,y,z,w,h,d,m=4,cap=None,corner=.013):
 n=3 if mesh.high else 2
 a=min(corner,min(w,h)*.225)
 bevel=min(a*.46,d*.22)
 rows=((z-d*.5,w-2*bevel,h-2*bevel,a-bevel),
       (z-d*.5+bevel,w,h,a),
       (z+d*.5-bevel,w,h,a),
       (z+d*.5,w-2*bevel,h-2*bevel,a-bevel))
 if not mesh.high:rows=(rows[0],rows[2],rows[3])
 mesh.rounded(x,y,rows,m,cap if cap is not None else m,m,n)

def glass_panel(mesh):
 x=11.
 # The new display is intentionally beneath the existing letterbox crop.
 # Its backing is above the 2.43m validated moving aperture.
 rigid(mesh,x,2.539,12.913,.838,.182,.066,4,5,.030)
 rigid(mesh,x,2.539,12.948,.768,.165,.016,6,8,.022)
 rigid(mesh,x,2.539,12.959,.720,.148,.007,9,8,.017)
 for s in (-1,1):
  mesh.disc(x+s*.389,2.539,((12.942,.011),(12.949,.010),(12.952,.0075)),15,5,steps=12 if mesh.high else 8)
  rigid(mesh,x+s*.303,2.539,12.964,.010,.051,.004,5,6,.004)
  if mesh.high:
   for iy in (-1,1):
    rigid(mesh,x+s*.210,2.504+.062*(iy>0),12.963,.014,.0034,.002,5,7,.001)
 # Retain the closed height of the existing canopy.
 rigid(mesh,11.,2.866,12.870,.839,.253,.037,5,13,.025)
 if mesh.high:
  for s in (-1,1):
   mesh.disc(11.+.383*s,2.866,((12.889,.008),(12.895,.006)),15,6,steps=10)
 # Landing rails with wear shoulders. Nothing intrudes into the keyframed
 # >14mm clearance aperture and no collider is authored.
 for z in (12.565,12.654):
  mesh.box(14,(11.,.0037,z),2.365,.0074,.039)
  for s in (-1,1):
   mesh.box(4,(11.,.0079,z+.021*s),2.343,.0050,.0085)
   if mesh.high:mesh.box(15,(11.,.0109,z+.021*s),2.335,.0013,.0057)
  for q in (9.887,10.375,10.877,11.374,11.875,12.109):
   if not mesh.high and q in (10.375,10.877,11.374,11.875):continue
   mesh.q(9,(q,.0081,z),(.012,0,0),(0,0,.016))
 mesh.box(5,(11.,.0070,12.738),2.348,.0104,.105)
 if mesh.high:
  for i in range(6):mesh.box(4,(11.,.01275,12.6978+.0165*i),2.315,.0019,.0029)
 mesh.box(7,(11.,.0072,12.801),2.348,.011,.012)

def call_station(mesh):
 # Existing action x11/y1.35 and the original B1 permission route.
 # These are visual-only forms, not new interaction objects.
 x,y=11.,1.350
 rigid(mesh,x,y,12.715,.242,.466,.044,5,4,.027)
 rigid(mesh,x,y,12.747,.199,.408,.028,7,8,.020)
 rigid(mesh,x,1.463,12.763,.148,.070,.008,6,12,.010)
 rigid(mesh,x,1.363,12.769,.145,.040,.008,9,6,.008)
 for s in (-1,1):
  for v in (-1,1):
   mesh.disc(x+.094*s,y+.185*v,((12.750,.0051),(12.756,.0048)),4,15,steps=10 if mesh.high else 8)
 # Bezel, gasket, ball button and the removable access cover.
 mesh.disc(x,1.278,((12.759,.043),(12.774,.039),(12.781,.033)),5,None,.029)
 mesh.disc(x,1.278,((12.772,.030),(12.783,.030),(12.786,.0265)),7,None,.024)
 mesh.disc(x,1.278,((12.779,.0235),(12.791,.0227),(12.796,.0202),(12.798,.0168)),5,4,steps=28 if mesh.high else 16)
 rigid(mesh,x,1.207,12.758,.099,.010,.010,6,11,.0035)
 yc=1.278
 mesh.face(6,((x-.010,yc+.004,12.7986),(x,yc-.0061,12.7986),(x+.010,yc+.004,12.7986)))
 def halo(group):
  group.disc(x,1.278,((12.786,.0292),(12.7878,.0292)),10,None,.0254,steps=28 if mesh.high else 16)
 return halo

def door(mesh,config):
 s,lead=config
 left=s<0;w=.52 if left else .67
 x=10.85+s*(.5 if lead else 1.5)*w
 zb=12.650 if lead else 12.563
 col=(0 if left else 1) if lead else (2 if left else 3)
 rows=[
  (zb-.031,w,2.419,.006),(zb+.017,w,2.419,.006),
  (zb+.025,w-.008,2.409,.009),(zb+.031,w-.014,2.399,.010),
  (zb+.036,w-.023,2.392,.013),
 ]
 if not mesh.high:rows=[rows[i]for i in (0,1,4)]
 mesh.rounded(x,1.223,rows,5,col,6,3 if mesh.high else 2)
 zf=zb+.036
 if lead:
  # Behind the narrow meeting seam, a flexible brush closes the old gap.
  # Faces end at x10.85 and remain tied to the original leaf transforms.
  mesh.box(9,(10.85+s*.0079,1.223,zb+.0176+s*.0006),.015,2.407,.014)
  rigid(mesh,10.85+s*.018,1.226,zf-.002,.010,2.359,.011,6,9,.005)
 else:
  mesh.box(9,(x-s*(w*.5-.0055),1.223,12.6065),.010,2.413,.026)
 for side in (-1,1):
  rigid(mesh,x+side*(w*.5-.031),1.238,zf+.003,.016,2.176,.011,5,4,.005)
 if lead:
  mesh.box(5,(x,.344,zf+.001),w-.084,.009,.005)
  rigid(mesh,x,.188,zf+.0045,w-.061,.222,.012,5,15,.015)
  if left:rigid(mesh,x,1.232,zf+.010,w-.107,.212,.020,5,12,.022)
  else:rigid(mesh,x+.105,1.958,zf+.007,w-.312,.249,.014,6,13,.018)
 else:
  rigid(mesh,x,.186,zf+.003,w-.088,.222,.013,5,15,.012)
  if mesh.high:
   for i in range(5):
    rigid(mesh,x,2.042+.057*i,zf+.003,w-.166,.025,.018,5,6,.007)
    mesh.q(9,(x,2.046+.057*i,zf+.0132),(-(w-.202),0,0),(0,.006,0))
  else:
   rigid(mesh,x,2.155,zf+.006,w-.169,.118,.014,6,6,.015)
 for st in (-1,1):
  for y in ((.092,.284,2.283) if mesh.high else (.130,2.25)):
   mesh.disc(x+st*(w*.5-.064),y,((zf+.007,.007),(zf+.014,.0051)),4,6,steps=10 if mesh.high else 8)
 if lead and not left:return call_station(mesh)

def led(mesh,letter):
 x0,y0=11.,2.539
 spacing=.0174
 for row,line in enumerate(DIGITS[letter]):
  for col,bit in enumerate(line):
   if bit=='1':
    mesh.disc(x0+spacing*(2-col),y0+spacing*(3-row),((12.9645,.0064),(12.966,.0058)),
              10,10,steps=10 if mesh.high else 8)
 if letter!='G':
  # Fixed down arrow while in transit. There is no flickering glow or strobe.
  for cy,cx in ((-2,0),(-1,-1),(-1,0),(-1,1),(0,-2),(0,0),(0,2),(1,0),(2,0)):
   mesh.disc(x0+.174+cx*.0142,y0+cy*.0142,((12.9645,.0049),(12.966,.0048)),10,10,steps=8)

def model(high):
 chunks=OrderedDict((k,Mesh(k,high))for k in NAMES)
 glass_panel(chunks['Landing'])
 made=None
 for k,cfg in zip(NAMES[1:5],[(-1,True),(-1,False),(1,True),(1,False)]):
  call=door(chunks[k],cfg)
  if call:made=call
 assert made
 made(chunks['Halo'])
 for k,v in zip(NAMES[5:8],('G','2','1')):led(chunks[k],v)
 return chunks

def audit(chunks):
 result={}
 for name,m in chunks.items():
  p=[];seen=set()
  for s,t,u in m.tri():
   t=np.asarray(t,np.float32)
   u=np.asarray(u,np.float32)
   assert 0<=s<len(FINISHES) and np.isfinite(t).all() and np.isfinite(u).all()
   a=np.linalg.norm(np.cross(t[1]-t[0],t[2]-t[0]))*.5
   assert a>1e-9,(name,t,a)
   key=tuple(sorted(tuple(round(float(v),7)for v in x)for x in t))
   assert key not in seen,(name,key)
   seen.add(key);p.extend(t)
   d=np.linalg.det(np.stack((u[1]-u[0],u[2]-u[0])))
   assert abs(d)>1e-6,(name,s,u)
  arr=np.array(p);lo,hi=arr.min(axis=0),arr.max(axis=0)
  if name in NAMES[1:5]:assert lo[1]>=.0134 and hi[1]<2.433 and hi[2]<12.801,(name,lo,hi)
  elif name=='Landing':assert lo[1]>-.0001 and hi[2]<12.971,(name,lo,hi)
  result[name]=dict(tris=len(arr)//3,minXYZ=lo.tolist(),maxXYZ=hi.tolist())
 assert sum(row['tris']for row in result.values())<14000
 return result

