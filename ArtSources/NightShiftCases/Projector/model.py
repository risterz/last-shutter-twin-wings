"""Author original CSG K-35 exhibition equipment and transferable, batched mesh packets."""
import bpy, math, sys, pathlib, mathutils, struct, gzip, collections, json, hashlib, os
from mathutils import Vector
from math import sin,cos,pi
P=pathlib.Path(__file__).resolve().parent; R=P.parent; ship=R/'ship/Assets/Resources/TwinQuestArt'; ship.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene; scene.unit_settings.system='METRIC'
LOW='--low' in sys.argv
asset='projector'; node='Chassis'; origins={}; parts=[]; coll=None; mats={}
def col(a):
 global asset,coll,node
 asset=a;coll=bpy.data.collections.new(a);scene.collection.children.link(coll);node=a.capitalize();origins[(a,node)]=(0,0,0)
def group(n,origin=(0,0,0)):
 global node
 node=n;origins[(asset,node)]=origin
def add(o,name,mat,uv=False):
 o.name=name;o['surface']=mat;o['explicitUV']=int(uv);o['asset']=asset;o['batch']=node
 for c in list(o.users_collection): c.objects.unlink(o)
 coll.objects.link(o);parts.append(o);return o
def mesh(n,vs,fs,m,uv=False):
 me=bpy.data.meshes.new(n);me.from_pydata(vs,[],fs);me.update();o=bpy.data.objects.new(n,me);return add(o,n,m,uv)
def bevel(o,r=0,seg=2):
 if not r:return o
 mod=o.modifiers.new('Rolled and machined edge','BEVEL');mod.width=r;mod.segments=(1 if LOW or r<.0022 else seg);mod.limit_method='ANGLE'
 mod=o.modifiers.new('Tool face normals','WEIGHTED_NORMAL');mod.keep_sharp=True
 return o
def box(n,p,sz,m,r=0,rot=0):
 x,y,z=[t/2 for t in sz];vs=[(-x,-y,-z),(x,-y,-z),(x,y,-z),(-x,y,-z),(-x,-y,z),(x,-y,z),(x,y,z),(-x,y,z)];fs=[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]
 o=mesh(n,vs,fs,m);o.location=p;o.rotation_euler[0]=rot;return bevel(o,min(r,min(sz)*.34),3 if r>.008 else 2)
def cyl(n,p,r,h,m,axis=(1,0,0),N=32,be=.001):
 N=max(6,int(N*.56)) if LOW else min(N,56);vs=[];fs=[];a=Vector(axis).normalized();b=a.cross(Vector((0,0,1)) if abs(a.z)<.8 else Vector((0,1,0))).normalized();c=a.cross(b)
 for s in [-1,1]:
  for i in range(N):
   t=2*pi*i/N;vs.append(tuple(a*(s*h/2)+r*(b*cos(t)+c*sin(t))))
 fs+=[tuple(reversed(range(N))),tuple(range(N,2*N))]
 for i in range(N):j=(i+1)%N;fs.append((i,j,j+N,i+N))
 o=mesh(n,vs,fs,m);o.location=p
 for f in list(o.data.polygons)[2:]: f.use_smooth=True
 return bevel(o,min(be,h*.22))
def beam(n,a,b,r,m,N=10):
 a=Vector(a);b=Vector(b);return cyl(n,(a+b)/2,r,(b-a).length,m,b-a,N,0)
def circ(n,p,r,t,m,axis='X',N=60,M=6):
 N=max(12,int(N*.55)) if LOW else N;M=4 if LOW else M;vs=[];fs=[]
 for j in range(N):
  for k in range(M):
   u=j*2*pi/N;v=k*2*pi/M;q=(t*sin(v),(r+t*cos(v))*cos(u),(r+t*cos(v))*sin(u))
   if axis=='Z':q=(q[1],q[2],q[0])
   if axis=='Y':q=(q[1],q[0],-q[2])
   vs.append(q)
 for j in range(N):
  for k in range(M):
   a=j*M+k;b=((j+1)%N)*M+k;c=((j+1)%N)*M+(k+1)%M;d=j*M+(k+1)%M
   fs.append((a,b,c,d))
 o=mesh(n,vs,fs,m);o.location=p
 for f in o.data.polygons:f.use_smooth=True
 return o
def plate(n,x,width,yz,m,edge=.002):
 L=len(yz);vs=[(x+s*width*.5,y,z) for s in [-1,1] for y,z in yz];fs=[tuple(reversed(range(L))),tuple(range(L,L*2))]
 for i in range(L):j=(i+1)%L;fs.append((i,j,j+L,i+L))
 # yz polygon CCW -> cap at +x has +x normal
 area=sum(yz[i][0]*yz[(i+1)%L][1]-yz[(i+1)%L][0]*yz[i][1] for i in range(L))
 if area<0:fs=[tuple(reversed(f)) for f in fs]
 return bevel(mesh(n,vs,fs,m),edge)
def signX(n,p,w,h,m):
 x,y,z=p;return mesh(n,[(x,y-w/2,z-h/2),(x,y+w/2,z-h/2),(x,y+w/2,z+h/2),(x,y-w/2,z+h/2)],[(0,1,2,3)],m,True)
def signZ(n,p,w,h,m):
 x,y,z=p;return mesh(n,[(x-w/2,y-h/2,z),(x+w/2,y-h/2,z),(x+w/2,y+h/2,z),(x-w/2,y+h/2,z)],[(0,1,2,3)],m,True)
def screw(n,x,y,z,rad=.008):
 cyl(n+' slotted head',(x,y,z),rad,.004,2,N=10,be=.0006);box(n+' slot',(x+.0022,y,z),(.00045,rad*1.35,rad*.19),1)
def tubing(n,pts,r,m):
 for k in range(len(pts)-1):beam(n+' '+str(k),pts[k],pts[k+1],r,m,8)
def ribbon(n,xc,path):
 # Real double-row perforations with open air between narrow edge rails.
 # The centre carries a tiny original photographic frame and optical-track stripe.
 xs=[-.0175,-.0159,-.0132,-.0118,.0118,.0132,.0159,.0175]
 for j,((ay,az),(by,bz)) in enumerate(zip(path,path[1:])):
  dy=by-ay;dz=bz-az;ln=math.hypot(dy,dz)
  if ln<.001:continue
  vs=[];fs=[];routes=max(1,round(ln/.00475))
  def q(xl,xr,t0,t1):
   i=len(vs);vs.extend([(xc+xl,ay+dy*t0,az+dz*t0),(xc+xr,ay+dy*t0,az+dz*t0),(xc+xr,ay+dy*t1,az+dz*t1),(xc+xl,ay+dy*t1,az+dz*t1)])
   fs.extend([(i,i+1,i+2,i+3),(i+3,i+2,i+1,i)])
  for lane in (0,2,4,6):q(xs[lane],xs[lane+1],0,1)
  for k in range(routes):
   for lane in (1,5):
    q(xs[lane],xs[lane+1],k/routes,(k+.32)/routes)
    q(xs[lane],xs[lane+1],(k+.71)/routes,(k+1)/routes)
  mesh(n+' perforated edge webs',vs,fs,7)
  frames=max(1,round(ln/.019))
  for k in range(frames):
   t0=k/frames;t1=(k+1)/frames
   v=[(xc-.0118,ay+dy*t0,az+dz*t0),(xc+.0118,ay+dy*t0,az+dz*t0),(xc+.0118,ay+dy*t1,az+dz*t1),(xc-.0118,ay+dy*t1,az+dz*t1)]
   o=mesh(n+' release print frame',v,[(0,1,2,3),(3,2,1,0)],20);o['frameUV']=1
def spool(na,cy,cz,r,film_r):
 group(na,(.198,cy,cz));base=.198
 cyl(na+' wound acetate',(base,cy,cz),film_r,.034,7,N=72,be=.0009)
 for side in [-1,1]:
  xx=base+side*.023;circ('Spun aluminium flange',(xx,cy,cz),r,.0048,2,N=76);circ('Folded bead',(xx,cy,cz),r-.013,.0041,6,N=76)
  # lightweight stamped flange and six formed spokes with actual between-spoke apertures
  for i in range(6):
   angle=2*pi*i/6; pts=[]
   for radius,theta in [(.025,-.34),(r-.012,-.107),(r-.010,.11),(.037,.22)]:
    pts.append((cy+radius*cos(angle+theta),cz+radius*sin(angle+theta)))
   plate('Rolled flange spoke',xx,.005,pts,2,.001)
  circ('Film curl',(xx,cy,cz),film_r-.005,.0017,7,N=58);circ('Film curl',(xx,cy,cz),film_r-.017,.001,7,N=58)
 cyl('Round core',(base,cy,cz),.031,.068,6,N=28);cyl('Locknut',(base+.045,cy,cz),.016,.020,4,N=12);cyl('Spindle end',(base+.058,cy,cz),.009,.008,3,N=14)
col('projector');group('Chassis')
box('Plinth / cast steel',(0,-.01,.047),(.52,.70,.078),1,.029)
for x in [-.19,.19]:
 for y in [-.26,.24]:
  cyl('Adjustable neoprene foot',(x,y,.015),.028,.03,5,(0,0,1),20);cyl('Foot jamb nut',(x,y,.061),.023,.016,2,(0,0,1),6)
box('Toe kick',(0,-.014,.110),(.452,.596,.077),6,.015)
plate('Tapered main pedestal',-.022,.372,[(-.258,.115),(.253,.115),(.171,.689),(.124,.764),(-.155,.760),(-.190,.659)],0,.021)
box('Lateral service access',(.174,-.012,.416),(.015,.295,.411),1,.007)
box('Inset service door',(.184,-.012,.416),(.009,.279,.394),0,.004)
for j in range(7):box('Pedestal intake louvre',(.191,-.012,.282+j*.015),(.008,.182,.006),6,.002,-.11)
screw('Access lock',.192,-.115,.567,.009)
box('Lamphouse deck',(0,-.016,.755),(.485,.772,.058),1,.012)
box('Deck edge',(.016,-.013,.781),(.447,.739,.012),2,.003)
# body/lamp housing, stepped, rounded olive enamel and cast lower drive.
plate('Drive bed',-.012,.346,[(-.330,.782),(.305,.782),(.350,.889),(.288,1.028),(-.216,1.043),(-.327,.981)],1,.016)
plate('Lamp housing main',-.04,.325,[(-.354,.959),(.056,.959),(.102,1.098),(.065,1.281),(-.252,1.294),(-.352,1.217)],0,.021)
plate('Enamel lamp side inset',.127,.022,[(-.330,.998),(.041,.998),(.065,1.098),(.040,1.248),(-.244,1.262),(-.330,1.202)],6,.008)
plate('Lamp door lip',.142,.011,[(-.322,1.003),(.033,1.003),(.055,1.099),(.031,1.239),(-.242,1.249),(-.319,1.197)],0,.005)
for j in range(10):
 y=-.289+j*.026;box('Lamp top exhaust',(-.055,y,1.291),(.192,.009,.009),1,.002)
for j in range(6):
 for k in range(2):box('Side cooling slot',(.150,-.268+k*.060,1.045+j*.019),(.005,.045,.0046),1,.001)
for y,z in [(-.306,1.195),(-.299,1.021),(.027,1.065),(.022,1.212)]:screw('Lamp access',.151,y,z,.0054)
# Formed maker plaque on operator side
box('Enamel crest backing',(.152,-.094,1.140),(.007,.193,.108),4,.003);signX('CSG / maker crest',(.156,-.094,1.140),.187,.101,10)
# Projector gate, focus carriage + lens at +Y
plate('Lens movement casing',-.020,.200,[(.070,1.003),(.185,1.004),(.252,1.093),(.244,1.208),(.157,1.250),(.095,1.222)],0,.012)
for y,r,h,m in [(.257,.080,.039,1),(.289,.067,.048,2),(.312,.061,.046,1),(.345,.065,.040,6),(.370,.055,.030,1),(.393,.061,.030,2),(.407,.057,.032,1)]:
 cyl('Coaxial focus barrel',(-.027,y,1.147),r,h,m,(0,1,0),48)
for j in range(6):circ('Fine focus grip groove',(-.027,.334+j*.004,1.147),.064,.0018,5,'Y',48,5)
circ('Retainer ring',(-.027,.423,1.147),.053,.0033,2,'Y',56)
cyl('Concave blue coated lens',(-.027,.422,1.147),.050,.004,8,(0,1,0),48,.0008);circ('Antireflection annulus',(-.027,.425,1.147),.042,.0016,8,'Y',56)
# Distinct top rails, arm mount, forward feed and rear take-up spools
for yz in [[(-.011,1.235),(.052,1.234),(.306,1.546),(.284,1.577)], [(-.101,1.240),(-.042,1.240),(-.242,1.540),(-.286,1.541)]]:
 plate('Forged reel arm',.061,.033,yz,6,.005)
for y,z in [(.285,1.553),(-.267,1.526)]:
 cyl('Spindle boss',(.106,y,z),.038,.110,1,N=24);cyl('Drive shaft',(.155,y,z),.012,.074,2,N=20)
spool('Supply',.285,1.553,.189,.133);spool('Takeup',-.267,1.526,.181,.088);group('Chassis')
# Film path: feed across guide, over upper roller, gate, lower sprocket then up takeup
for y,z,r in [(.222,1.337,.030),(.193,1.240,.023),(.171,1.081,.024),(.099,.989,.032),(-.203,1.036,.025),(-.218,1.244,.021)]:
 cyl('Sprocket backing',(.132,y,z),r*.76,.128,6,N=24);cyl('Acetate roller',(.198,y,z),r,.034,2,N=24)
 for side in [-1,1]:cyl('Roller flange',(.198+side*.019,y,z),r*1.10,.003,4,N=26,be=.0004)
 cyl('Centre screw',(.223,y,z),r*.25,.009,1,N=8)
box('Chrome gate plate',(.198,.181,1.160),(.043,.010,.137),2,.003);box('Intermittent housing',(.171,.154,1.138),(.034,.038,.088),1,.005)
ribbon('Thirty five mm print',.198,[(.391,1.473),(.243,1.349),(.246,1.331),(.213,1.240),(.192,1.216),(.192,1.080),(.181,1.059),(.123,.978),(.099,.960),(.075,.969),(-.214,1.015),(-.227,1.032),(-.238,1.236),(-.238,1.252),(-.181,1.507)])
# controls, service codes and brackets
box('Service control rail',(.168,-.023,.893),(.021,.456,.137),6,.006);signX('Control panel lithograph',(.179,-.024,.893),.433,.121,11)
for y,z in [(.127,.927),(.127,.893),(.127,.859)]:
 cyl('Switch ferrule',(.185,y,z),.010,.010,2,N=16)
 beam('Bakelite switch lever',(.188,y,z),(.211,y,z+.005),.0045,3,10);cyl('Toggle cap',(.213,y,z+.005),.005,.008,5,N=12)
for y in [-.227,.183]:
 for z in [.837,.947]:screw('Panel retaining screw',.182,y,z,.005)
signX('Wiring nameplate',(.189,.010,.482),.119,.083,12)
for j in range(2):beam('Lid hinge',(.148,-.336,1.050+j*.090),(.148,-.336,1.092+j*.090),.007,3)
for y,z in [(.231,.992),(-.22,.940)]:cyl('Lockout red telltale',(.172,y,z),.011,.009,19,N=20)
tubing('Black mains cable', [(-.161,-.264,.210),(-.181,-.302,.170),(-.199,-.314,.098),(-.248,-.323,.041),(-.241,-.320,.018),(-.218,-.284,.012)],.0085,22)
group('HotLens',(-.027,.426,1.147));cyl('Illuminated inner optical disc',(-.027,.426,1.147),.042,.001,9,(0,1,0),48,0)
# Free reel: embossed protective two-piece steel can with slip-on lid
col('reel');group('Can')
cyl('Rolled film vault can',(0,0,.030),.152,.055,13,(0,0,1),68,.006)
for z,r,m in [(.008,.146,6),(.019,.150,2),(.050,.151,6),(.054,.151,2),(.061,.145,2)]:
 circ('Can seam',(0,0,z),r,.0024,m,'Z',70)
cyl('Spun film tin lid',(0,0,.057),.150,.010,13,(0,0,1),68,.004)
for rad in [.128,.137,.062]:circ('Pressed annular rib',(0,0,.063),rad,.00125,6,'Z',70)
box('Depository label',(0,-.003,.063),(.134,.087,.0015),9,.0005);signZ('Archive label',(0,-.003,.0639),.133,.086,14)
box('Narrow cloth seal',(.109,.009,.062),(.015,.064,.002),23,.0005)
# Badge with distinct punched slot, formed spring clip, laminate and sealed edges
col('badge');group('Badge')
box('Badge holder / leather backing',(0,0,.0037),(.100,.140,.006),1,.0025)
box('Clear laminate edge',(0,-.003,.0077),(.094,.126,.0026),6,.001)
box('Laminated ID substrate',(0,-.004,.0094),(.089,.121,.0013),9,.0006)
signZ('Staff pass face',(0,-.004,.01015),.0885,.1205,15)
box('Woven suspension ribbon',(0,.077,.0045),(.019,.033,.004),23,.0013)
box('Bright spring clip',(0,.095,.005),(.035,.013,.006),2,.0018);box('Clip dark opening',(0,.095,.0083),(.020,.003,.0008),1)
# Manila pocket, flap edge piping, fibre/string and red chain-of-custody seals
col('evidence');group('Envelope')
box('Worn document pocket',(0,0,.0048),(.205,.153,.0088),16,.002)
box('Clasp flap',(0,.044,.0097),(.195,.052,.003),16,.0009)
for j in [-1,1]:beam('Folded flap diagonal',(j*.097,.024,.0104),(0,-.005,.0104),.0008,4,6)
for y in [-.013,.021]:cyl('Red fibre button',(0,y,.0124),.009,.002,19,(0,0,1),22,.0004);cyl('Eyelet rivet',(0,y,.014),.002,.0018,4,(0,0,1),12,.0003)
tubing('Tied brown twine',[(.006,.019,.014),(.006,.003,.014),(-.005,-.010,.014),(-.006,-.017,.014),(.003,-.021,.014),(.006,-.013,.014),(-.006,.019,.014)],.00075,9)
signZ('Registry envelope label',(-.042,-.019,.0100),.085,.060,17);box('Red security tape',(.079,.011,.0104),(.009,.046,.0015),19,.0004)
# VHS shell with hub windows, winding spindles, label recess and moulded ribs
col('tape');group('Cassette')
box('VHS cassette',(0,0,.0148),(.187,.104,.027),1,.004)
box('Hinged dust guard',(0,.043,.018),(.181,.019,.020),5,.003)
for x in [-.058,.058]:
 box('Hub window frame',(x,.000,.0275),(.046,.035,.0035),6,.0012);box('Smoked window',(x,0,.0296),(.041,.031,.0015),8,.0005)
 cyl('Visible cassette hub',(x,0,.0305),.012,.0008,9,(0,0,1),28,.0002);cyl('Hub central opening',(x,0,.031),.005,.001,1,(0,0,1),10,.0002)
 for q in [-1,1]:
  for k in range(3):box('Overmould deck rib',(x+q*.022,-.019-k*.005,.0285),(.027,.0012,.0012),6)
box('Write-on archive label',(0,0,.029),(.058,.060,.0016),9,.0007);signZ('Archive cassette label',(0,0,.0300),.056,.058,18)
# Atlas each face into a named swatch. Explicit authored labels have stable right-reading UVs.
for o in parts:
 me=o.data;uv=me.uv_layers.new(name='K35atlas');mat=int(o['surface']);colU=mat%5;rowV=4-mat//5
 dims=[(min(v.co[k] for v in me.vertices),max(v.co[k] for v in me.vertices)) for k in range(3)]
 for face in me.polygons:
  norm=face.normal; major=max(range(3),key=lambda k:abs(norm[k]));U,V=[(1,2),(0,2),(0,1)][major]
  for j,L in enumerate(face.loop_indices):
   co=me.vertices[me.loops[L].vertex_index].co
   u=(co[U]-dims[U][0])/max(1e-8,dims[U][1]-dims[U][0]);v=(co[V]-dims[V][0])/max(1e-8,dims[V][1]-dims[V][0])
   if not o['explicitUV'] and (norm[major]<0) != (major==1):u=1-u
   if o.get('frameUV'):u,v=[(0,0),(1,0),(1,1),(0,1)][me.loops[L].vertex_index]
   margin=.012;uv.data[L].uv=((colU+margin+(1-2*margin)*u)/5,(rowV+margin+(1-2*margin)*v)/5)
m=bpy.data.materials.new('K35 / micro scratched painted alloy and film registry atlas');m.use_nodes=True
nt=m.node_tree;bs=nt.nodes.get('Principled BSDF');defs={}
def img(file,space):
 im=bpy.data.images.load(str(P/file));im.colorspace_settings.name=space;tex=nt.nodes.new('ShaderNodeTexImage');tex.image=im;im.pack();return tex
color=img('coatings.jpg','sRGB');pbr=img('metal_smooth.png','Non-Color');grain=img('grain.png','Non-Color')
nt.links.new(color.outputs['Color'],bs.inputs['Base Color']);sep=nt.nodes.new('ShaderNodeSeparateColor');nt.links.new(pbr.outputs['Color'],sep.inputs['Color']);nt.links.new(sep.outputs['Red'],bs.inputs['Metallic']);invert=nt.nodes.new('ShaderNodeMath');invert.operation='SUBTRACT';invert.inputs[0].default_value=1;nt.links.new(pbr.outputs['Alpha'],invert.inputs[1]);nt.links.new(invert.outputs[0],bs.inputs['Roughness'])
nb=nt.nodes.new('ShaderNodeNormalMap');nb.inputs['Strength'].default_value=.35;nt.links.new(grain.outputs['Color'],nb.inputs['Color']);nt.links.new(nb.outputs['Normal'],bs.inputs['Normal'])
for o in parts:o.data.materials.append(m)
# Convert to compressed indexed Unity mesh data. World-space vertices minus rigid-node pivot;
# (Blender X,Y,Z)->(Unity X,Z,Y); swap triangle winding to preserve normals under reflection.
deps=bpy.context.evaluated_depsgraph_get(); rawNodes=collections.defaultdict(lambda: [[],{},[]]);triCount=collections.Counter(); bounds={}
for o in parts:
 name=(o['asset'],o['batch']);vs,indices,tris=rawNodes[name];ev=o.evaluated_get(deps);mm=ev.to_mesh();mm.calc_loop_triangles();mx=ev.matrix_world;nx=mx.to_3x3().inverted().transposed()
 ori=Vector(origins[name]);uv=mm.uv_layers.active.data
 for tr in mm.loop_triangles:
  ii=[]
  for l in tr.loops:
   loop=mm.loops[l];v=mx@mm.vertices[loop.vertex_index].co-ori;n=(nx@mm.corner_normals[l].vector).normalized();t=uv[l].uv
   data=tuple(round(k*10000) for k in (v.x,v.z,v.y))+tuple(round(k*32767) for k in (n.x,n.z,n.y))+tuple(round(max(0,min(1,k))*65535) for k in (t.x,t.y))
   if data not in indices:indices[data]=len(vs);vs.append(data)
   ii.append(indices[data])
  if len(set(ii))==3:tris.extend((ii[0],ii[2],ii[1]))
 ev.to_mesh_clear()
packet=bytearray(b'CSG2')+struct.pack('<I',len(rawNodes))
def txt(st):
 b=st.encode('ascii');return struct.pack('<B',len(b))+b
for (a,n),(vs,_,tris) in rawNodes.items():
 oo=origins[(a,n)];packet+=txt(a)+txt(n)+struct.pack('<fffii',oo[0],oo[2],oo[1],len(vs),len(tris))
 for v in vs:packet+=struct.pack('<hhhhhhHH',*v)
 assert len(vs)<65535;packet+=struct.pack('<'+'H'*len(tris),*tris);triCount[a]+=len(tris)//3
for a in triCount:
 vworld=[o.matrix_world@v.co for o in parts if o['asset']==a for v in o.data.vertices]
 bounds[a]=[list(map(lambda x:round(x,5),[min(v[k] for v in vworld) for k in [0,2,1]])),list(map(lambda x:round(x,5),[max(v[k] for v in vworld) for k in [0,2,1]]))]
p=ship/('K35MeshLow.bytes' if LOW else 'K35Mesh.bytes');p.write_bytes(gzip.compress(bytes(packet),compresslevel=9,mtime=0))
(P/('stats-low.json' if LOW else 'stats.json')).write_text(json.dumps({'nodes':{a+':'+k:{'vertices':len(vs),'triangles':len(tris)//3} for (a,k),(vs,_,tris) in rawNodes.items()},'triangles':dict(triCount),'bounds':bounds,'rawBytes':len(packet),'packetBytes':p.stat().st_size,'sha256':hashlib.sha256(p.read_bytes()).hexdigest()},indent=2))
print('ART_COMPILED',triCount,len(packet),p.stat().st_size,flush=True)
if LOW:sys.exit(0)
for o in parts:
 if o['batch']=='HotLens':o.hide_render=True;o.hide_viewport=True
# Editable source contains all five model collections, atlas + untouched modifiers, no mesh duplicates.
for c in bpy.data.collections:
 if c.name in ['badge','reel','tape','evidence']:
  c.hide_viewport=True;c.hide_render=True
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(P/'CSG-K35-assets.blend'),compress=True)
# Separate studio validation only. Not represented as in-game proof.
if '--preview' not in sys.argv:sys.exit(0)
scene.render.engine='CYCLES';scene.cycles.samples=40;scene.cycles.use_denoising=False;scene.render.resolution_percentage=100;scene.render.threads_mode='FIXED';scene.render.threads=4
scene.world=bpy.data.worlds.new('Studio');scene.world.use_nodes=True;scene.world.node_tree.nodes.get('Background').inputs[0].default_value=(.25,.29,.31,1);scene.world.node_tree.nodes.get('Background').inputs[1].default_value=.50
def light(n,p,pow,size,color,target):
 data=bpy.data.lights.new(n,'AREA');ob=bpy.data.objects.new(n,data);scene.collection.objects.link(ob);ob.location=p;ob.rotation_euler=(Vector(target)-ob.location).to_track_quat('-Z','Y').to_euler();data.energy=pow;data.shape='DISK';data.size=size;data.color=color
for n,p,e,s,c in [('Doorway', (2,-2.4,3.6),260,2.7,(.87,.92,1)),('Booth ceiling',(-1.6,1.4,3.0),340,1.5,(1,.81,.57)),('Room bounce',(1,2.8,1.4),115,2,(.82,.91,.90))]:light(n,p,e,s,c,(0,0,.85))
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.001));floor=bpy.context.object;mf=bpy.data.materials.new('Neutral floor');mf.diffuse_color=(.059,.063,.062,1);floor.data.materials.append(mf)
cd=bpy.data.cameras.new('Camera');cam=bpy.data.objects.new('Camera',cd);scene.collection.objects.link(cam);scene.camera=cam;cd.lens=46
def render(n,p,t,res):
 cam.location=p;cam.rotation_euler=(Vector(t)-cam.location).to_track_quat('-Z','Y').to_euler();scene.render.resolution_x,scene.render.resolution_y=res;scene.render.filepath=str(R/'proof'/n);bpy.ops.render.render(write_still=True)
render('operator-study.png',(2.61,1.50,1.72),(0,.015,.91),(840,840))
render('gate-study.png',(.86,.56,1.49),(.120,.088,1.208),(900,610))
