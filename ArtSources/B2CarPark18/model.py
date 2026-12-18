"""Twin Wings B2 original environment authoring and indexed mesh exporter; metres."""
import bpy,math,sys,gzip,struct,collections,hashlib,json,random
from mathutils import Vector
from pathlib import Path
from math import pi,sin,cos
P=Path(__file__).resolve().parent;R=P.parent;D=R/'overlay/Assets/Resources/CarPark18'
LOW='--low' in sys.argv
bpy.ops.wm.read_factory_settings(use_empty=True);S=bpy.context.scene;S.unit_settings.system='METRIC'
random.seed(17); parts=[]; batches={};grp='Shell';pivots={};bd={}
def U(x,y,z):return Vector((x+22,y-25.5,z)) # world X/Z, height over slab
def group(n,origin=None):
 global grp;grp=n
 if n not in batches:
  c=bpy.data.collections.new(n);S.collection.children.link(c);batches[n]=c
 pivots[n]=U(*origin) if origin else Vector((0,0,0))
def obj(n,vs,faces,material,p=None,rad=0,explicit=0,smooth=()):
 me=bpy.data.meshes.new(n);me.from_pydata(vs,[],faces);me.update();o=bpy.data.objects.new(n,me);batches[grp].objects.link(o)
 if p is not None:o.location=p
 for i in smooth:me.polygons[i].use_smooth=True
 if rad>.0001:
  md=o.modifiers.new('Manufactured edge relief','BEVEL');md.width=rad;md.segments=1 if LOW else 2;md.limit_method='ANGLE';md=o.modifiers.new('Planar hard-surface normals','WEIGHTED_NORMAL');md.keep_sharp=True
 o['surface']=material;o['batch']=grp;o['mapping']=explicit;parts.append(o);return o
def box(n,x,y,h,dx,dy,dh,m,r=.003):
 a,b,c=dx/2,dy/2,dh/2
 return obj(n,[(-a,-b,-c),(a,-b,-c),(a,b,-c),(-a,b,-c),(-a,-b,c),(a,-b,c),(a,b,c),(-a,b,c)],[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],m,U(x,y,h),min(r,min(a,b,c)*.65))
def tube(n,a,b,rad,m,nn=16,r=0):
 a=U(*a);b=U(*b);v=b-a;axis=v.normalized();vx=axis.cross(Vector((0,0,1)) if abs(axis.z)<.8 else Vector((0,1,0))).normalized();vy=axis.cross(vx)
 N=max(5,int(nn*.62)) if LOW else nn
 vs=[tuple(rad*(cos(i*2*pi/N)*vx+sin(i*2*pi/N)*vy)+sg*v*.5) for sg in (-1,1) for i in range(N)]
 fs=[tuple(reversed(range(N))),tuple(range(N,2*N))]+[(i,(i+1)%N,(i+1)%N+N,i+N) for i in range(N)]
 return obj(n,vs,fs,m,(a+b)/2,r,smooth=range(2,N+2))
def cubebeam(n,a,b,w,depth,m,r=.002):
 av,bv=U(*a),U(*b);l=(bv-av).length;mid=(av+bv)/2
 o=box(n,mid.x-22,mid.y+25.5,mid.z,w,depth,l,m,r);o.rotation_euler=(bv-av).to_track_quat('Z','Y').to_euler();return o
def q(n,ps,m,exp=1):
 vs=[U(*p) for p in ps];return obj(n,vs,[tuple(range(len(vs)))],m,explicit=exp)
def sign(n,x,y,h,w,ht,m,dir='S'):
 # normals south -Y, north +Y, west -X, east +X. Left/right per sign reader.
 u={'S':(1,0),'N':(-1,0),'W':(0,-1),'E':(0,1)}[dir]
 return q(n,[(x+u[0]*a*w/2,y+u[1]*a*w/2,h+b*ht/2) for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]],m)
def textplate(n,x,y,h,w,ht,m,dir='S'):
 dx,dy=(w,.03) if dir in ['S','N'] else (.03,w);box(n+' / rolled mounting plate',x,y,h,dx,dy,ht,9,.008);vx,vy={'S':(0,-1),'N':(0,1),'W':(-1,0),'E':(1,0)}[dir];sign(n,x+vx*.019,y+vy*.019,h,w*.993,ht*.99,m,dir)
def grid(n,x,y,h,dx,dy,dz):
 for yy in [-1,1]:box(n+' guide lip',x,y+yy*dy/2,h,dx,.032,dz,7,.004)
 # Runs along X. Physical open drainage slots, simplified in Low.
 for k in range(int(dx/(.14 if LOW else .074))):
  xx=x-dx*.5+(k+.5)*(.14 if LOW else .074)
  t=box(n+' cast rib',xx,y,h,.025,dy,dz,23,0);t.rotation_euler[2]=.17
group('Floor')
q('Trowelled slab, scored joints, stencil bays, rain tracks',[(-34,13,.013),(-10,13,.013),(-10,38,.013),(-34,38,.013)],-1,2)
group('Structure')
# Full interior lining. Provide inset doorway with real width at south and visual reveal of exit ramp at north.
for cx,dx in [(-26.67,14.66),(-13.33,6.66)]:
 box('South cast leaf wall',cx,13.01,1.67,dx,.18,3.34,34,.01)
box('South pedestrian opening lintel',-18,13.01,2.99,2.72,.18,.70,34)
for xx in [-33.99,-10.01]:
 box('Cast perimeter, lift marks',xx,25.5,1.67,.16,25,3.34,34,.02)
 for k in range(10):
  zz=14.25+k*2.50;xp=xx+(.089 if xx< -20 else -.089);box('Poured wall work joint',xp,zz,1.66,.015,.022,3.3,1);box('Low satin wayfinding band',xp,zz,.80,.022,2.477,.26,40,.002)
for x,w in [(-30.1,7.8),(-15,10)]:
 box('Rear ramp wing',x,38,1.67,w,.20,3.34,34,.02)
# North ramp closure art has depth inside private exit plane but does not create an external playable volume.
box('Rear ramp air intake / shadow',-23,37.95,1.55,5.75,.15,3.06,9)
for k in range(14 if not LOW else 8):
 h=.21+k*(.202 if not LOW else .353);o=box('Perforated vent trailing edge',-23,37.835,h,5.67,.115,.033,35,.006);o.rotation_euler[0]=-.26
box('Top slab with hollow soffit',-22,25.50,3.49,24,25,.28,1,.013)
for zz in [14.75,21.70,27.80,34.62]:
 box('Exposed beam soffit',-22,zz,3.22,23.91,.52,.25,0,.017)
 for xx in [-33.6,-10.4]:box('Dropped capital',xx,zz,3.02,.72,.79,.28,0,.02)
for xx,side in [(-30,32),(-16,33)]:
 box('Column / concrete with chamfer',xx,23,1.65,.55,.55,3.3,2,.032)
 for dh,h,m in [(1.0,.52,40),(.048,1.05,12),(.21,.27,5)]:box('Column / duplex paint and warning',xx,23,h,.554,.554,dh,m,.019)
 for dr,yy in [('S',22.718),('N',23.282)]:sign('Column bay zone',xx,yy,1.64,.45,.65,side,dr)
 for k in [-1,1]:box('Column / impact corner angles',xx+k*.266,22.739,.48,.026,.036,.78,7,.003)
# Common services, pipes with gasket unions, overhead cable basket and hangers.
group('Services')
for idx,(xx,h,rad,m) in enumerate([(-32.15,2.97,.076,10),(-31.84,3.02,.048,10),(-11.45,3.0,.115,23)]):
 tube('Long sprinkler / rainwater main',(xx,13.15,h),(xx,37.85,h),rad,m,18)
 for zz in [14.5,18.4,22.4,26.4,30.4,34.4,37.4]:
  tube('Split-ring coupling',(xx,zz-.04,h),(xx,zz+.04,h),rad+.022,9,16);tube('Pipe clamp hanger',(xx,zz,h+rad),(xx,zz,3.34),.009,7,8)
 for zz in [18.4,26.4,34.4]:
  if idx<2:
   tube('Sprinkler drop',(xx,zz,h-rad),(xx,zz,h-.20),.023,11,10);tube('Sprinkler deflector',(xx,zz,h-.207),(xx,zz,h-.213),.046,11,12)
# Duct and sheetmetal seams plus actual fan belt grilles.
box('Ventilation / main rectangular duct',-32.9,25.5,3.02,.62,24.5,.36,23,.027)
for zz in [14.6,17.7,20.8,23.9,27,30.1,33.2,36.3]:
 box('Duct flange cleat',-32.9,zz,3.02,.655,.038,.395,7,.009)
for xx in [-12.4,-12.74]:
 tube('Cable tray return rail',(xx,13.14,2.90),(xx,37.86,2.90),.017,7,8)
for k in range(50 if not LOW else 25):
 zz=13.24+k*(.49 if not LOW else .98);box('Ladder tray rung',-12.57,zz,2.89,.34,.017,.024,7,0)
for k in [-.10,.015,.09]:tube('Conduit in tray',(-12.56+k,13.18,2.915),(-12.56+k,37.82,2.915),.025,9,8)
# Grated service drains, inside floor contact zones.
for xx,zz,dx in [(-23,32.45,7.45),(-18,13.94,2.05)]:
 box('Drained trench recess',xx,zz,.017,dx,.21,.015,6);grid('Storm channel',xx,zz,.030,dx,.20,.023)
# CCTV desk: screen is gameplay-owned. Supporting desk at agreed anchor, labels and useful abandoned-night-shift details.
group('DeskAndSigns')
box('Desk / stain-resistant laminate',-28,17.48,1.005,1.80,.73,.066,22,.023)
for xx in [-28.78,-27.22]:
 for yy in [17.20,17.75]:box('Desk tube frame',xx,yy,.495,.061,.061,.976,7,.008)
box('Cable-management modesty panel',-28,17.24,.68,1.53,.046,.43,23,.013)
box('Video console / rubber foot',-28,17.25,1.06,.48,.32,.041,9,.02);box('Video console / VESA upright',-28,17.25,1.21,.092,.092,.30,9,.009)
box('Desk / index log binder',-28.56,17.52,1.051,.34,.26,.036,21,.012);box('Desk / log register paper',-28.56,17.49,1.071,.31,.18,.004,12,0)
for k in range(7):box('Printed log form rule',-28.56,17.44+k*.017,1.074,.254,.0016,.001,9,0)
box('Stainless stamp stand',-27.43,17.55,1.072,.14,.12,.074,23,.011);tube('Orange rubber stamp grip',(-27.43,17.55,1.11),(-27.43,17.55,1.164),.029,10,16)
textplate('Sisi kawalan',-28,13.13,1.99,1.00,.63,26,'N')
for xx,yy,dr,m in [(-33.88,25,'E',32),(-10.12,25.4,'W',33),(-23.8,13.14,'N',24)]:
 textplate('Sector wayfinding',xx,yy,1.92,1.15,1.05,m,dr)
# Pedestrian door reveals; A3 owns entrance interaction.
for xx in [-19.35,-16.65]:box('Entry jamb / industrial paint',xx,13.10,1.30,.075,.19,2.6,3,.009)
box('Entry head',-18,13.10,2.60,2.77,.19,.080,3,.009)
textplate('Basement entry',-18,13.13,2.91,1.70,.42,24,'N')
# Staff passage matches the actual B2 entry/retreat point of the Shopper.
for xx in [-32.58,-31.42]:box('Staff door / frame rebated jamb',xx,13.145,1.125,.083,.13,2.25,7,.006)
box('Staff door / steel frame head',-32,13.145,2.248,1.245,.13,.093,7,.006)
box('Staff door / dark reveal',-32,13.146,1.114,1.13,.076,2.19,9,.005)
box('Staff door / pressed leaf',-32,13.18,1.11,1.085,.064,2.15,45,.012)
box('Staff door / stainless kickplate',-32,13.215,.23,1.054,.018,.37,7,.002)
box('Staff door / safety glass bead',-32.25,13.222,1.58,.28,.027,.56,7,.005)
box('Staff door / wireglass inset',-32.25,13.242,1.58,.235,.012,.511,47,.002)
for k in range(5):box('Staff glass / wire mesh',-32.345+k*.047,13.251,1.58,.003,.002,.50,7,0)
for k in range(8):box('Staff glass / cross wire',-32.25,13.251,1.354+k*.063,.23,.002,.003,7,0)
box('Staff door / pushbar',-32,13.263,1.07,.76,.075,.058,7,.012)
sign('Door / staff permit',-31.88,13.216,1.61,.31,.38,30,'N')
textplate('Keluar / staff egress',-32,13.16,2.57,.74,.20,25,'N')
# Wall-mounted true emergency luminaires: opposite ends anchor low-cost warm / cool spill lights.
for xx,yy,dr in [(-18,13.15,1),(-23,37.81,-1)]:
 box('IP65 ramp / backplate',xx,yy,2.42,.67,.08,.20,9,.018)
 box('IP65 ramp / ribbed diffuser',xx,yy+dr*.078,2.42,.60,.085,.15,18,.023)
 for dx in [-.24,-.12,0,.12,.24]:
  box('Protective ramp cage',xx+dx,yy+dr*.13,2.42,.009,.019,.153,23,.002)
# Gate aisle safety, barrier body and low-headroom triple folding arm
group('GateHousing')
for side,(lo,hi) in enumerate([(-33.88,-26.53),(-19.66,-10.12)]):
 for x in [lo,(lo+hi)/2,hi]:
  box('Mesh fence post',x,33, .79,.085,.085,1.56,7,.006);box('Anchor plate',x,33,.064,.17,.15,.08,9,.011)
 box('Fence top rectangular rail',(lo+hi)*.5,33,1.49,hi-lo,.05,.055,23,.008)
 box('Fence lower rectangular rail',(lo+hi)*.5,33,.18,hi-lo,.05,.048,23,.005)
 # Real weld mesh. Stationary graphic only
 for j in range(1,int((hi-lo)/(.25 if LOW else .15))):x=lo+j*(.25 if LOW else .15);box('Galvanised fence / vertical wire',x,33,.82,.013,.012,1.29,23,0)
 for j in range(1,6 if LOW else 10):box('Galvanised fence / horizontal wire',(lo+hi)/2,33.010,.17+j*(.22 if LOW else .135),hi-lo,.012,.012,23,0)
box('Boom cabinet / neoprene edging',-26.32,33,.57,.47,.55,1.10,9,.046)
box('Boom cabinet / powdercoat',-26.34,32.99,.59,.435,.52,1.015,4,.041)
box('Boom cabinet / door seams',-26.34,32.72,.57,.36,.016,.82,22,.009);box('Boom cabinet / service door',-26.34,32.707,.59,.34,.012,.76,4,.009)
sign('Gate gear nameplate',-26.34,32.697,.62,.20,.19,28)
for k in range(5):box('Cabinet vent',-26.34,32.697,.29+k*.033,.23,.012,.008,9,0)
tube('Boom pivot axle',(-26.1,32.87,.80),(-26.1,33.14,.80),.092,7,24)
# Articulated in three sections so opening never intersects the 3.35 m soffit.
for i in range(3):
 x=-26.1+i*6.2/3;l=6.2/3;group('Boom'+str(i),(x,33,.80))
 box('Folding boom / extrusion',x+l/2,33,.80,l-.037,.104,.126,36,.026)
 box('Boom / anti-crush gasket',x+l/2,33,.734,l-.058,.088,.013,6,.004)
 for j in [0,l]:
  tube('Articulated boom / cross pin',(x+j,32.928,.80),(x+j,33.071,.80),.055,7,18)
  tube('Pin / retaining washer',(x+j,32.923,.80),(x+j,32.915,.80),.033,11,14)
 for j in [.19,.81,1.43]:
  box('Microprism night reflector',x+j,32.944,.81,.23,.009,.052,17,.002)
group('GateHousing')
for xx in [-28.4,-17.9]:
 box('Suspended barrier signage mount',xx,33,2.99,.065,.065,.69,7,.008)
textplate('Exit / KELUAR two-wayfinding',-23.10,33,2.79,2.85,.52,25,'S')
textplate('Headroom notice',-28.4,33,2.43,1.05,.47,27,'S')
textplate('End barrier sign',-19.1,32.97,.94,.66,.52,29,'S')
for i,(xx,zz) in enumerate([(-18,17),(-22,21),(-24,25),(-23,30)]):
 group('FixtureHousing')
 box('Weatherproof light / mounting shoe',xx,zz,3.208,1.15,.11,.285,23,.010)
 box('IP65 vapourtight housing',xx,zz,3.115,1.32,.24,.092,9,.035);box('Diffuser lip',xx,zz,3.069,1.27,.213,.040,7,.017)
 for off in [-.54,-.31,.31,.54]:box('Stainless diffuser latch',xx+off,zz,3.069,.030,.231,.044,7,.006)
 group('Glow'+str(i));box('Motion strip / sealed opal',xx,zz,3.048,1.23,.173,.052,44,.022)
 if not LOW:
  for k in range(17):box('Prismatic diffuser ribs',xx-.53+k*.065,zz,3.023,.010,.133,.006,44,.002)
# Three original vehicles with shaped haunches, inset glazing, door shut lines and alloy wheels.
def vehicle(n,xc,yc,L,W,H,body,reg,flip):
 group(n)
 def cv(a,b,h):return (xc+flip*a*L,yc+flip*b*W,h*H)
 def vb(name,a,b,h,dx,dy,dz,m,r=.007):return box(n+' '+name,*cv(a,b,h),L*dx,W*dy,H*dz,m,r)
 def vt(name,a,b,r,m,N=14):return tube(n+' '+name,cv(*a),cv(*b),r,m,N)
 # Local loft: widths decrease at ends; lower body and roof have unlike shoulder-width sections.
 xs=[-.485,-.425,-.29,.06,.28,.42,.485];ww=[.375,.465,.481,.486,.478,.44,.35];tops=[.44,.54,.565,.56,.545,.478,.41]
 vv=[];fs=[]
 for a,w,h in zip(xs,ww,tops):
  for b,z in [(-w*.84,.18),(-w,.245),(-w,.395),(-w*.94,h),(w*.94,h),(w,.395),(w,.245),(w*.84,.18)]:vv.append(U(*cv(a,b,z)))
 for j in range(len(xs)-1):
  for k in range(8):fs.append((j*8+k,j*8+(k+1)%8,(j+1)*8+(k+1)%8,(j+1)*8+k))
 fs+=[tuple(reversed(range(8))),tuple((len(xs)-1)*8+k for k in range(8))]
 o=obj(n+' / pressed body panels',vv,fs,body,rad=.009);fixnorm(o)
 rear=(-.422 if n=='Hatch' else -.393 if n=='MPV' else -.30);fr=.235;roof1=rear+.059;roof2=.008 if n=='Hatch' else .040;roofh=.91 if n=='MPV' else .89
 cs=[(rear,.435,.555),(roof1,.352,roofh-.025),((roof1+roof2)/2,.354,roofh+.012),(roof2,.343,roofh), (fr,.425,.551)]
 cw=[]
 for a,w,h in cs:cw.extend([U(*cv(a,-w,h)),U(*cv(a,w,h))])
 cb=obj(n+' / roofline pressing',cw,[(j*2,j*2+2,j*2+3,j*2+1) for j in range(4)],body,rad=.009);fixnorm(cb)
 def pane(name,pts,mat):
  p=[cv(*v) for v in pts];o=q(n+' '+name,p,mat,0);return o
 def double(name,pts,mat):
  pane(name,pts,mat);pane(name+' inner',list(reversed(pts)),mat)
 double('windscreen',[(roof2+.013,-.323,roofh-.008),(.217,-.396,.568),(.217,.396,.568),(roof2+.013,.323,roofh-.008)],14)
 double('rear glass',[(rear+.010,-.386,.584),(roof1-.014,-.314,roofh-.037),(roof1-.014,.314,roofh-.037),(rear+.010,.386,.584)],47)
 for side in [-1,1]:
  w=lambda b:side*b
  double('cab door surround',[(rear,w(.437),.551),(roof1,w(.354),roofh-.027),(roof2,w(.345),roofh), (fr,w(.428),.551)],body)
  for tag,a,b,h1,c,d,h2 in [('rear-quarter',rear+.019,roof1+.015,roofh-.047,-.124,-.120,roofh-.027),('front',-.106,-.107,roofh-.028,.218,roof2-.011,roofh-.024)]:
   double(tag+' tinted side window',[(a,w(.440),.573),(b,w(.358),h1),(d,w(.352),h2),(c,w(.435),.573)],47)
  for a in [-.21,.095]:
   vb('recessed handle',a,w(.474),.50,.060,.017,.018,7,.003);vt('door edging',(a+.069,w(.477),.25),(a+.081,w(.48),.50),.006,9,6)
  vb('rocker trim',0,w(.485),.245,.76,.018,.038,9,.008)
  for a in [-.302,.308]:
   # Wheels have outer face normal along y, within A3's colliders.
   dir=side*flip;p=cv(a,side*.438,.202);px,py,pz=p;rad=.200*H
   tube(n+' tyre sidewall',(px,py-dir*.048,pz),(px,py+dir*.048,pz),rad,15,32,.012)
   tube(n+' rim recess',(px,py+dir*.049,pz),(px,py+dir*.059,pz),rad*.73,9,26)
   for j in range(7 if not LOW else 5):
    an=2*pi*j/(7 if not LOW else 5);end=(px+rad*.65*cos(an),py+dir*.064,pz+rad*.65*sin(an))
    cubebeam(n+' wheel forged spoke',(px+rad*.17*cos(an+.3),py+dir*.064,pz+rad*.17*sin(an+.3)),end,.023,.018,16)
   tube(n+' wheel hub',(px,py+dir*.06,pz),(px,py+dir*.075,pz),rad*.23,16,16)
  vb('mirror housing',.09,side*.476,.62,.06,.043,.052,body,.015)
  vb('headlamp',.449,side*.32,.441,.059,.16,.073,18,.016);vb('rear tail lens',-.451,side*.324,.443,.064,.176,.092,17,.016)
 vb('front of radiator',.48,0,.313,.012,.52,.123,9,.007);vb('lower grille slot',.483,0,.26,.010,.48,.018,6,.002)
 for j in [-.16,-.08,0,.08,.16]:vb('grille vertical fin',.488,j,.269,.003,.009,.064,22)
 for e in [-1,1]:
  x,y,h=cv(.49*e,0,.35);dr='E' if flip*e==1 else 'W';sign(n+' / local plate',x,y,h,.35,.105,reg,dr)
def fixnorm(o):
 import bmesh
 bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(o.data);bm.free()
vehicle('Hatch',-31.495,25.79,3.85,1.74,1.41,13,41,1)
vehicle('MPV',-12.65,20.55,4.26,1.86,1.66,19,42,-1)
vehicle('Sedan',-31.34,30.165,4.40,1.83,1.43,20,43,1)


# Mesh UV authoring: physical finish/swatch normals preserved in packed downloadable scene and runtime packets.
def mat(n,base,ms,normal):
 m=bpy.data.materials.new(n);m.use_nodes=True;nt=m.node_tree;bs=nt.nodes.get('Principled BSDF')
 def tex(fname,linear=False):
  im=bpy.data.images.load(str(P/fname),check_existing=True);im.colorspace_settings.name='Non-Color' if linear else 'sRGB';im.alpha_mode='CHANNEL_PACKED';im.pack();v=nt.nodes.new('ShaderNodeTexImage');v.image=im;v.extension='EXTEND';return v
 c=tex(base);metal=tex(ms,True);nr=tex(normal,True)
 nt.links.new(c.outputs['Color'],bs.inputs['Base Color']);sep=nt.nodes.new('ShaderNodeSeparateColor');nt.links.new(metal.outputs['Color'],sep.inputs['Color']);nt.links.new(sep.outputs['Red'],bs.inputs['Metallic']);sub=nt.nodes.new('ShaderNodeMath');sub.operation='SUBTRACT';sub.inputs[0].default_value=1;nt.links.new(metal.outputs['Alpha'],sub.inputs[1]);nt.links.new(sub.outputs[0],bs.inputs['Roughness']);bn=nt.nodes.new('ShaderNodeNormalMap');bn.inputs['Strength'].default_value=.47;nt.links.new(nr.outputs['Color'],bn.inputs['Color']);nt.links.new(bn.outputs['Normal'],bs.inputs['Normal']);return m
floor=mat('Trowelled mineral slab / wet dry variation','Slab.jpg','SlabS.png','SlabN.png');atlas=mat('48 original PBR finishes and wayfinding faces','Finishes.jpg','FinishS.png','FinishN.png')
em=bpy.data.materials.new('Switched IP65 opal / glow state');em.use_nodes=True;bs=em.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(.7,.80,.75,1);bs.inputs['Emission Color'].default_value=(.80,.9,.80,1);bs.inputs['Emission Strength'].default_value=4
for o in parts:
 me=o.data;uv=me.uv_layers.new();tile=o['surface'];ex=o['mapping']
 mm=[(min(v.co[i] for v in me.vertices),max(v.co[i] for v in me.vertices)) for i in range(3)]
 for f in me.polygons:
  axis=max(range(3),key=lambda i:abs(f.normal[i]));axes=[(1,2),(0,2),(0,1)][axis]
  for j,li in enumerate(f.loop_indices):
   co=me.vertices[me.loops[li].vertex_index].co
   if ex==2:u,v=(co.x+12)/24,(co.y+12.5)/25
   elif ex==1:u,v=[(0,0),(1,0),(1,1),(0,1)][j]
   else:
    a,b=axes;u=(co[a]-mm[a][0])/max(1e-7,mm[a][1]-mm[a][0]);v=(co[b]-mm[b][0])/max(1e-7,mm[b][1]-mm[b][0])
    if (f.normal[axis]<0)!=(axis==1):u=1-u
   if tile>=0:
    u=(tile%8+.009+.982*u)/8;v=(5-tile//8+.009+.982*v)/6
   uv.data[li].uv=(u,v)
 o.data.materials.append(floor if tile<0 else em if o['batch'].startswith('Glow') else atlas)
deps=bpy.context.evaluated_depsgraph_get();raw=collections.defaultdict(lambda:[[],{},[]]);stats={}
for o in parts:
 nm=o['batch'];vv,idx,tri=raw[nm];ev=o.evaluated_get(deps);me=ev.to_mesh();mx=ev.matrix_world;nx=mx.to_3x3().inverted().transposed();me.calc_loop_triangles();uv=me.uv_layers.active.data;pv=pivots[nm]
 for t in me.loop_triangles:
  ii=[]
  for li in t.loops:
   co=mx@me.vertices[me.loops[li].vertex_index].co-pv;nr=(nx@me.corner_normals[li].vector).normalized();uvv=uv[li].uv
   val=tuple(round(k*2000) for k in (co.x,co.z,co.y))+tuple(round(k*32767) for k in (nr.x,nr.z,nr.y))+tuple(round(max(0,min(1,k))*65535) for k in (uvv.x,uvv.y))
   if val not in idx:idx[val]=len(vv);vv.append(val)
   ii.append(idx[val])
  if len(set(ii))==3:tri.extend([ii[0],ii[2],ii[1]])
 ev.to_mesh_clear()
rawb=bytearray(b'B218')+struct.pack('<i',len(raw))
for n,(vv,idx,tri) in raw.items():
 assert len(vv)<65535;ofs=pivots[n];buf=n.encode('ascii');rawb+=struct.pack('<B',len(buf))+buf+struct.pack('<fffii',ofs.x,ofs.z,ofs.y,len(vv),len(tri))
 for val in vv:rawb+=struct.pack('<hhhhhhHH',*val)
 rawb+=struct.pack('<'+'H'*len(tri),*tri);stats[n]={'v':len(vv),'t':len(tri)//3}
asset=D/('Low.bytes' if LOW else 'High.bytes');asset.write_bytes(gzip.compress(bytes(rawb),9,mtime=0));total=sum(v['t'] for v in stats.values());(P/('low.json' if LOW else 'high.json')).write_text(json.dumps({'objects':len(parts),'batches':stats,'totalTris':total,'bytes':asset.stat().st_size,'sha256':hashlib.sha256(asset.read_bytes()).hexdigest()},indent=2));print('B2_PACK',len(raw),len(parts),total,asset.stat().st_size,flush=True)
if LOW:sys.exit(0)
S.render.engine='CYCLES';S.cycles.samples=44;S.cycles.use_denoising=False;S.render.resolution_percentage=100;S.render.threads_mode='FIXED';S.render.threads=3;S.world=bpy.data.worlds.new('Storm behind mall');S.world.use_nodes=True
S.world.node_tree.nodes.get('Background').inputs[0].default_value=(.18,.24,.29,1);S.world.node_tree.nodes.get('Background').inputs[1].default_value=.30
def area(n,p,t,pow,w,color,w2=None):
 dt=bpy.data.lights.new(n,'AREA');dt.energy=pow;dt.color=color;dt.shape='RECTANGLE';dt.size=w;dt.size_y=w2 or w;ob=bpy.data.objects.new(n,dt);S.collection.objects.link(ob);ob.location=U(*p);ob.rotation_euler=(U(*t)-ob.location).to_track_quat('-Z','Y').to_euler()
for i,(x,z) in enumerate([(-18,17),(-22,21),(-24,25),(-23,30)]):area('IP65 practical '+str(i),(x,z,2.98),(x,z,0),155 if i!=2 else 112,1.24,(.77,.89,.86),.21)
area('Rain daylight / entrance',(-18,13.38,1.92),(-21,25,.5),330,2.25,(.63,.78,.90));area('Exit ramp sodium bounce',(-23,37.67,2.42),(-22.4,29,.3),235,2.55,(1,.65,.36))
area('Spare side practical at A bays',(-31.8,25.6,2.86),(-28.5,25,0),95,2.1,(.68,.82,.88),.25);area('Spare side practical at B bays',(-12.6,26.3,2.86),(-16,25,0),75,1.8,(.63,.76,.82),.25)
cd=bpy.data.cameras.new('Guard POV study');cam=bpy.data.objects.new('Guard POV study',cd);S.collection.objects.link(cam);S.camera=cam;cd.lens=25;cd.clip_start=.05
def pose(p,t,l):cam.location=U(*p);cam.rotation_euler=(U(*t)-cam.location).to_track_quat('-Z','Y').to_euler();cd.lens=l
pose((-17.35,15.13,1.56),(-22.8,27.3,1.26),23);S.render.resolution_x=1000;S.render.resolution_y=580
bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(P/'Galeri-Seri-B2.blend'),compress=True)
if '--preview' in sys.argv:
 for name,p,t,l in [('entrance',(-17.35,15.13,1.56),(-23.2,25.7,1.08),22),('barrier',(-26.6,27.7,1.47),(-24.5,32.8,1.14),29)]:
  pose(p,t,l);S.render.filepath=str(R/'proof'/(name+'.jpg'));S.render.image_settings.file_format='JPEG';S.render.image_settings.quality=91;bpy.ops.render.render(write_still=True)

