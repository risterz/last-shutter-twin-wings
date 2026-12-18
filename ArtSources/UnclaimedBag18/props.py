"""Blender source for the original east-concourse overnight case, key fob, voicemail intercom, register and Dispatch bin.
Coordinates in metres; modelling X / forward / up, front is -Y. Five props exported as five batched material meshes."""
import bpy,math,struct,gzip,sys
from mathutils import Vector
from pathlib import Path
from math import sin,cos,pi
low='--low' in sys.argv;out=Path(__file__).resolve().parents[1]; asset=out/'overlay/Assets/Resources/Bag18'
bpy.ops.wm.read_factory_settings(use_empty=True)
colors=[(.06,.13,.12),(.25,.12,.067),(.67,.50,.27),(.036,.047,.047),(.64,.62,.52),(.70,.67,.55),(.12,.22,.20),(.32,.10,.066),(.09,.10,.11),(.70,.45,.24),(.23,.27,.29),(.81,.72,.48)]
mats=[]
for i,c in enumerate(colors):
    m=bpy.data.materials.new(['woven bottle green','oiled umber leather','antique brass','black binding','warm stainless','thermal paper','enamel marine','oxblood card','ebonite handset','clay tag','brushed frame','stitching'][i]);m.diffuse_color=(*c,1);mats.append(m)
parts={}
def col(name):
    global group, coll
    group=name;parts[name]=[];coll=bpy.data.collections.new(name);bpy.context.scene.collection.children.link(coll)
def finish(o,m,name):
    o.name=name
    for c in list(o.users_collection):c.objects.unlink(o)
    coll.objects.link(o);parts[group].append(o);o.data.materials.append(mats[m]);return o
def box(p,size,m,b=.008,name='casework'):
    bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.dimensions=size;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if b:
        mod=o.modifiers.new('Tool radius','BEVEL');mod.width=min(b,min(size)*.42);mod.segments=1 if low else 3;mod.harden_normals=True
    return finish(o,m,name)
def tube(points,r,m,name='stitched welt',closed=False,res=4):
    c=bpy.data.curves.new(name,'CURVE');c.dimensions='3D';c.resolution_u=1;c.bevel_resolution=0 if low else 2;c.bevel_depth=r
    s=c.splines.new('POLY');s.points.add(len(points)-1)
    for b,p in zip(s.points,points):b.co=(*p,1)
    s.use_cyclic_u=closed;o=bpy.data.objects.new(name,c);coll.objects.link(o);parts[group].append(o);c.materials.append(mats[m]);return o
def torus(p,r,t,m,rot=(0,0,0),name='brass ring'):
    bpy.ops.mesh.primitive_torus_add(major_segments=16 if low else 30,minor_segments=5 if low else 8,location=p,rotation=rot,major_radius=r,minor_radius=t);return finish(bpy.context.object,m,name)
def loft(rings,m,name,close=True):
    n=len(rings[0]);verts=[q for ring in rings for q in ring];f=[]
    for k in range(len(rings)-1):
        for j in range(n):f.append((k*n+j,k*n+(j+1)%n,(k+1)*n+(j+1)%n,(k+1)*n+j))
    if close:f.extend([tuple(range(n-1,-1,-1)),tuple((len(rings)-1)*n+j for j in range(n))])
    mesh=bpy.data.meshes.new(name);mesh.from_pydata(verts,[],f);mesh.update();o=bpy.data.objects.new(name,mesh);bpy.context.scene.collection.objects.link(o)
    for p in mesh.polygons:p.use_smooth=len(p.vertices)==4
    return finish(o,m,name)
def ring(z,rx,ry):
    pts=[]
    for j in range(64):
        a=2*pi*j/64;cx,sy=cos(a),sin(a)
        g=abs(sy)**4;w=1+.042*g*sin(5*a+z*11)+.024*g*cos(9*a-z*7)
        pts.append((math.copysign(abs(cx)**.69,cx)*rx,math.copysign(abs(sy)**.69,sy)*ry*w,z+(.006*sin(3*a+.3)+.003*cos(7*a))*min(z/.16,1)))
    return pts
col('bag')
rs=[ring(*v) for v in [(0,.205,.103),(.021,.235,.109),(.055,.252,.124),(.118,.264,.137),(.20,.263,.135),(.272,.256,.115),(.32,.243,.087),(.334,.228,.044)]]
loft(rs,0,'ripstop overnight bag');tube(rs[2],.0034,1,closed=True);tube(rs[-1],.0055,1,closed=True)
for side in [-1,1]:
    y=side*.088
    # a full leather handle with twin stitching lines following the same arc
    for dx,r,m in [(0,.010,1),(-.005,.0012,11),(.005,.0012,11)]:
        path=[(-.14*cos(t*pi)+dx,y+side*(.033*sin(t*pi)),.275+.214*sin(t*pi)**.74) for t in (i/40 for i in range(41))]
        tube(path,r,m,'creased saddle handle')
    for sx in [-.139,.139]:
        box((sx,y,.259),(.038,.016,.09),1,.007,'stitched anchor')
        torus((sx,y+side*.005,.316),.016,.0028,2,(pi/2,0,0))
tube([(x/1000,0,.335+.002*cos(x*.03)) for x in range(-211,212,3)],.003,2,'antique brass zip')
for n in range(37):
    x=(n-18)*.0107
    box((x,-.001,.337),(.003,.008,.003),2,.001,'individual zip tooth')
torus((.18,-.015,.339),.014,.0027,2)
box((0,-.133,.17),(.143,.012,.096),1,.015,'makers patch')
for x in [-.06,-.03,0,.03,.06]:box((x,-.141,.199),(.015,.002,.002),11,.0005,'patch stitches')
# A curling receipt protrudes from the carry handle into view.
rec=box((.101,-.127,.251),(.071,.006,.113),5,.002,'original faded thermal slip');rec.rotation_euler.y=.13
for j in range(8): box((.10,-.131,.277-j*.008),(.049 if j%3 else .033,.001,.0024),8,.0003,'receipt ink')
col('tag')
# Hinged key-return tray and leather fob; the printed locker number is localised in UI.
box((0,0,.027),(.24,.15,.054),6,.012,'shallow enameled tray')
box((0,0,.053),(.208,.128,.014),3,.009,'flocked tray insert')
fob=loft([[(.042*cos(a*2*pi/20),.056*sin(a*2*pi/20),z) for a in range(20)]for z in [.068,.078]],9,'leather locker fob')
torus((.005,.062,.082),.026,.0032,2);torus((-.039,.066,.080),.017,.0024,4)
box((-.050,.07,.075),(.065,.012,.008),4,.002,'nickel key blade')
for j in range(3):box((-.072+.009*j,.078,.075),(.005,.011,.008),4,.001,'key cut')
col('phone')
box((0,-.035,0),(.277,.067,.49),10,.023,'cast intercom housing')
box((0,-.076,0),(.247,.025,.447),6,.015,'enamel face')
box((0,-.094,.115),(.183,.014,.098),3,.010,'speaker grille')
for j in range(8):box((0,-.105,.079+j*.011),(.147,.008,.004),10,.0016,'slotted grille')
box((0,-.096,.001),(.165,.012,.055),5,.003,'paper call label')
for j in range(3):
    for k in range(3):box((-.054+k*.054,-.104,-.065-j*.037),(.039,.02,.023),4,.003,'steel key')
for sx in [-.107,.107]:
    for z in [-.190,.190]:box((sx,-.089,z),(.009,.005,.009),2,.003,'face screw')
col('register')
box((0,-.04,0),(.585,.080,.55),1,.027,'claim pigeonhole cabinet');box((0,-.089,0),(.535,.03,.503),3,.012,'file liner')
for i in range(4):
    x=-.137+.274*(i%2);z=.048-.19*(i//2)
    box((x,-.11,z),(.241,.019,.156),5,.004,'cream original claim card')
    box((x,-.125,z-.052),(.252,.022,.077),6,.010,'file pocket')
    box((x,-.14,z-.055),(.111,.009,.03),2,.004,'brass label window')
    for k in range(3):box((x,-.123,z+.045-k*.016),(.176-k*.025,.002,.003),8,.001,'ruled stock')
box((0,-.102,.188),(.45,.013,.061),2,.004,'engraved register heading')
col('deposit')
box((0,-.08,0),(.48,.16,.37),10,.025,'cast collection box')
box((0,-.167,0),(.438,.023,.32),6,.015,'lockable front')
box((0,-.190,.068),(.319,.019,.069),3,.018,'intake throat');box((0,-.204,.099),(.381,.045,.025),4,.010,'slot weather lip')
box((0,-.184,-.068),(.229,.014,.058),5,.004,'dispatch label')
torus((.155,-.188,-.102),.014,.004,2,(pi/2,0,0),'barrel lock')
bpy.context.view_layer.update()
# The Blender source is intentionally split into the five named, editable collections.
if not low:bpy.ops.wm.save_as_mainfile(filepath=str(out/'author/UnclaimedBag18.blend'),compress=True)
dep=bpy.context.evaluated_depsgraph_get();raw=bytearray(b'BAG8'+struct.pack('<i',len(parts)));stats={}
for name,objs in parts.items():
    raw+=bytes([len(name)])+name.encode();vert=[];ix=[];cache={}
    for ob in objs:
        matidx=mats.index(ob.data.materials[0]);o=ob.evaluated_get(dep);m=o.to_mesh();m.calc_loop_triangles()
        for tri in m.loop_triangles:
            triIx=[]
            for li in tri.loops:
                loop=m.loops[li];p=o.matrix_world@m.vertices[loop.vertex_index].co
                nr=(o.matrix_world.to_3x3().inverted().transposed()@m.corner_normals[li].vector).normalized()
                # local physical grain units; atlas inside colour family only.
                if abs(nr.z)>.77:u,v=p.x,p.y
                elif abs(nr.y)>.67:u,v=p.x,p.z
                else:u,v=p.y,p.z
                uv=[(matidx%4+.04+.92*((u*1.3+.5)%1))/4,1-(matidx//4+.04+.92*((v*1.3+.5)%1))/3]
                rec=struct.pack('<hhhhhhHH',*[round(val*10000) for val in [p.x,p.z,-p.y]],*[round(val*32767) for val in [nr.x,nr.z,-nr.y]],*[round(val*65535) for val in uv])
                if rec not in cache:cache[rec]=len(vert);vert.append(rec)
                triIx.append(cache[rec])
            ix+=triIx[::-1]
        o.to_mesh_clear()
    stats[name]=(len(vert),len(ix)//3);assert len(vert)<65536
    raw+=struct.pack('<ii',len(vert),len(ix))+b''.join(vert)+struct.pack('<'+'H'*len(ix),*ix)
asset.joinpath('PropsLow.bytes' if low else 'Props.bytes').write_bytes(gzip.compress(raw,9,mtime=0));print('PROP_STATS',stats)
