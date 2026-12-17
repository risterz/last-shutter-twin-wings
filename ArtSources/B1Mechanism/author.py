"""Original B1 dock winch, slat and guide geometry. Blender 4.3+, metres.
Author space matches Unity (X across, Y up, Z toward the street). Blender
preview uses (X,Z,Y); exported Unity vertices reverse Blender face winding.
No vendor geometry, trademarks, pasted photos, or external textures.
"""
import sys, json, struct, math, gzip, hashlib
from pathlib import Path
import bpy,bmesh
from mathutils import Vector
from math import sin,cos,pi,tau,sqrt
from collections import defaultdict

# Five assembly groups.  Gear/pawl crank timing belongs exclusively to Unity.
TRACKS, WHEEL, SLEEVE, FOOT, BLADE = range(5)
POWDER, GALVA, POLYMER, YELLOW, DARK = range(5)
STRIDE={0:"powder",1:"galva",2:"polymer",3:"yellow",4:"dark"}
LABELS=["fixed guides","cast handwheel","free-running sleeve","leading edge","rolled interlock"]
PITCH=.110
WIDTH=2.28
DRUM=.44
SPRING=2.84
C=(0.,0.,0.)
DEFAULTS=[("Slate powder coat","55574f",.18,.40),("Satin galvanised steel","90948f",.74,.43),
          ("Moulded black polymer","31342e",.02,.27),("Scuffed hazard amber","c39c63",.03,.33),
          ("Deep oxide steel","535750",.35,.35)]
BASE=Path(__file__).resolve().parents[2]
ASSETS=BASE/'Assets/Resources/B1Mechanism'
OUT=Path(sys.argv[sys.argv.index("--")+1]).resolve() if "--" in sys.argv else ASSETS
if __name__=="__main__":OUT.mkdir(parents=True,exist_ok=True)

def rgb(tag):
 raw=[int(tag[i:i+2],16)/255. for i in (0,2,4)]
 return tuple(c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4 for c in raw)

def material(role):
    label,col,metal,smooth=DEFAULTS[role]
    m=bpy.data.materials.get(label)
    if m:return m
    m=bpy.data.materials.new(label);m.use_nodes=True
    p=m.node_tree.nodes["Principled BSDF"]
    m.diffuse_color=(*rgb(col),1)
    p.inputs['Base Color'].default_value=m.diffuse_color
    p.inputs['Metallic'].default_value=metal;p.inputs['Roughness'].default_value=1-smooth
    # Pack the exact original game swatches into the editable Blender file.
    family=STRIDE[role].capitalize()
    maps={t:ASSETS/(family+t+'.png')for t in ('Base','Normal','Finish')}
    if all(f.exists() for f in maps.values()):
        n=m.node_tree.nodes;link=m.node_tree.links.new
        def sample(t):
            nd=n.new('ShaderNodeTexImage');nd.label=family+'/'+t
            im=bpy.data.images.load(str(maps[t]),check_existing=True)
            im.colorspace_settings.name='sRGB' if t=='Base' else 'Non-Color'
            if t=='Finish':im.alpha_mode='CHANNEL_PACKED'
            if not im.packed_file: im.pack()
            for row in im.packed_files: row.filepath='//'+im.name
            im.filepath_raw='//'+im.name
            nd.image=im;return nd
        b,nn,f=map(sample,('Base','Normal','Finish'))
        combine=n.new('ShaderNodeMixRGB');combine.blend_type='MULTIPLY'
        combine.inputs[0].default_value=1;combine.inputs[2].default_value=m.diffuse_color
        link(b.outputs['Color'],combine.inputs[1]);link(combine.outputs[0],p.inputs['Base Color'])
        bump=n.new('ShaderNodeNormalMap');bump.inputs['Strength'].default_value=.42 if role==1 else .66
        link(nn.outputs['Color'],bump.inputs['Color']);link(bump.outputs['Normal'],p.inputs['Normal'])
        sep=n.new('ShaderNodeSeparateColor');link(f.outputs['Color'],sep.inputs[0]);link(sep.outputs[0],p.inputs['Metallic'])
        rough=n.new('ShaderNodeMath');rough.operation='MULTIPLY_ADD'
        rough.inputs[1].default_value=-(.89,.87,.85,.93,.88)[role];rough.inputs[2].default_value=1
        link(f.outputs['Alpha'],rough.inputs[0]);link(rough.outputs[0],p.inputs['Roughness'])
    return m

def world(x,y,z):return (x,z,y)
def local(p):return (p.x,p.z,p.y)
def pp2(v):return (float(v[0]),float(v[1]))
def norm(v):
    v=Vector(v)
    if v.length<1e-9:raise ValueError(v)
    return v.normalized()

def mat_uv(point,n,group,role):
    x,y,z=point
    ax=max(range(3), key=lambda i: abs(n[i]))
    if group==BLADE:
        # Metre-scale axial grain, and enough spread through each rolled seam.
        return (((z*2.4) if ax==0 else x*.93),y*4.8+z*.67)
    if group==FOOT:
        if role==YELLOW:return (x/4.48+.5,y*1.121)
        return x*.93,(y+.3*z)*4.8
    if group==TRACKS:
        return ((x if ax!=0 else z)*2.4,y*.76 if ax!=1 else z*.76)
    # Powder coat grain within a handspan rather than a repeating decal.
    return ((y if ax==0 else x)*4.2,(z if ax==1 else y)*4.2)

class Assembly:
    def __init__(self,hero):
        self.hero=hero;self.pieces=defaultdict(list)
        self.angles=64 if hero else 40
        self.rounds=16 if hero else 10
    def solid(self,group,role,label,vertices,faces, smooth=True):
        assert len(vertices)>3 and all(len(tuple(f))>=3 for f in faces)
        self.pieces[group,role].append((label,[Vector(v) for v in vertices],faces,smooth))
    def sweep(self,g,r,label,rings,smooth=True,caps=True):
        n=len(rings[0]); assert len(rings)>=2 and all(len(a)==n for a in rings)
        idx=[(i*n+j,i*n+((j+1)%n),(i+1)*n+((j+1)%n),(i+1)*n+j) for i in range(len(rings)-1) for j in range(n)]
        if caps:idx.extend((tuple(reversed(range(n))),tuple(range((len(rings)-1)*n,len(rings)*n))))
        self.solid(g,r,label,[p for q in rings for p in q],idx,smooth)
    def closed(self,g,r,label,rings):
        # Closed ring or tube, not a mesh with boundary ends/duplicate seam.
        n=len(rings[0]); count=len(rings)
        f=[(j*n+i,((j+1)%count)*n+i,((j+1)%count)*n+(i+1)%n,j*n+(i+1)%n) for j in range(count) for i in range(n)]
        self.solid(g,r,label,[p for q in rings for p in q],f)
    def rounded(self,g,r,label,x,y,z,wx,hy,dz,b,segs=None):
        assert min(wx,hy,dz)>0
        b=min(b,.23*min(wx,hy,dz))
        segs=segs or (3 if self.hero else 2)
        def contour(z,margin):
            w,h=(wx*.5-margin,hy*.5-margin); k=max(.000065,b-margin)
            o=[]
            for i,(cx,cy) in enumerate(((1,1),(-1,1),(-1,-1),(1,-1))):
                for j in range(segs+1):
                    a=i*pi*.5+j/segs*pi*.5
                    o.append((x+cx*(w-k)+k*cos(a),y+cy*(h-k)+k*sin(a),z))
            return o
        self.sweep(g,r,label,[contour(z-dz*.5,b*.88),contour(z-dz*.5+b,0),
                              contour(z+dz*.5-b,0),contour(z+dz*.5,b*.88)])
    def lathe(self,g,r,label,origin,axis,profile,n=None):
        n=n or self.rounds; d=norm(axis); u=norm(Vector((0,1,0) if abs(d.y)<.9 else (1,0,0)).cross(d));v=d.cross(u)
        p=Vector(origin)
        pts=[[p+d*a+(u*cos(i*tau/n)+v*sin(i*tau/n))*s for i in range(n)] for a,s in profile]
        self.sweep(g,r,label,pts)
    def lip(self,g,r,label,x0,x1,section,smooth=True):
        self.sweep(g,r,label,[[(x,y,z) for y,z in section] for x in (x0,x1)],smooth)
    def web_spoke(self,a):
        # Four original sand-cast spokes, narrowing toward the hub and
        # flaring into the rim. Smooth compound section, not beam-cross boxes.
        prof=[(.063,.036,-.009,.022),(.096,.031,-.011,.022),(.151,.023,-.003,.017),
              (.218,.023,.003,.015),(.269,.027,.002,.014),(.305,.036,-.002,.015)]
        sides=12 if self.hero else 8
        rings=[]
        for dist,w,z,t in prof:
            ph=a+.085*sin((dist-.063)/.255*pi)
            x,y=cos(ph),sin(ph); tx,ty=-y,x
            rings.append([(x*dist+tx*w*cos(k*tau/sides),y*dist+ty*w*cos(k*tau/sides),z+t*sin(k*tau/sides))
                          for k in range(sides)])
        self.sweep(WHEEL,POWDER,"tapered web",rings)
    def rotor(self):
        # Shaped rim with a very shallow concave finger bead in the back.
        # Great enough frontal axial contrast to read in Low in the dark.
        prof=[(.281,.003),(.284,-.011),(.292,-.025),(.304,-.033),(.322,-.033),(.336,-.025),
              (.345,-.010),(.347,.003),(.342,.018),(.332,.028),(.317,.034),(.303,.032),(.293,.027),(.286,.017)]
        if not self.hero:prof=[prof[i] for i in [0,2,3,5,7,8,10,12]]
        self.closed(WHEEL,POWDER,"formed touch rim",[
            [(r*cos(k*tau/self.angles),r*sin(k*tau/self.angles),z) for r,z in prof] for k in range(self.angles)])
        for i in range(4):self.web_spoke(i*pi*.5)
        self.lathe(WHEEL,POWDER,"cast boss",C,(0,0,1),[(-.044,.076),(-.039,.101),(-.018,.107),(.027,.104),(.038,.093),(.041,.082)],24)
        self.lathe(WHEEL,GALVA,"retaining nut",C,(0,0,1),[(-.060,.048),(-.057,.057),(-.046,.057),(-.041,.048)],12)
        self.lathe(WHEEL,DARK,"hub oil plug",C,(0,0,1),[(-.064,.028),(-.061,.032),(-.055,.032)],10)
        self.rounded(WHEEL,GALVA,"key across hub",.001,0,-.064,.045,.007,.004,.001)
        # Fixed axle and mount. Sleeve drawn separately and can counterturn
        # about this axis while its position orbits with the cast wheel.
        self.lathe(WHEEL,POWDER,"reinforced sleeve mounting ear",(.259,0,0),(0,0,1),
                   [(-.046,.046),(-.039,.054),(-.002,.056),(.010,.044)],18)
        self.lathe(WHEEL,GALVA,"sleeve spindle",(.259,0,0),(0,0,1),
                   [(-.189,.014),(-.186,.016),(-.046,.019),(-.033,.018)],12)
        self.lathe(WHEEL,YELLOW,"alignment nib",(-.304,0,0),(0,0,1),[(-.034,.013),(-.030,.016),(-.027,.015)],12)
        self.lathe(SLEEVE,POLYMER,"rounded polyamide grip",C,(0,0,1),
                   [(-.069,.022),(-.066,.027),(-.059,.030),(-.050,.031),(-.033,.030),
                    (-.018,.0296),(0,.030),(.018,.030),(.035,.031),(.052,.029),(.063,.025),(.065,.021)],24 if self.hero else 16)
        self.lathe(SLEEVE,GALVA,"plain bearing inner spacer",C,(0,0,1),[(.061,.019),(.066,.023),(.073,.023),(.075,.019)],16)
        self.lathe(SLEEVE,GALVA,"spindle-end washer",C,(0,0,1),[(-.078,.013),(-.076,.019),(-.069,.019),(-.066,.013)],16)
        self.lathe(SLEEVE,DARK,"retained pin",C,(0,0,1),[(-.081,.009),(-.077,.011),(-.075,.011)],10)
    def tracks(self):
        for sign in (-1,1):
            x=2.25*sign
            def position(a,y,z):return (x+a*sign,y,z)
            # Genuine deep C guides with a mostly hidden rear return. Their
            # minimum visible inside edge does not narrow the 4.50m opening.
            profile=[(0,.701),(.031,.701),(.031,.775),(.088,.775),(.088,.843),
                     (.031,.843),(.031,.867),(0,.867),(0,.894),(.155,.894),
                     (.155,.637),(.116,.637),(.116,.663),(0,.663)]
            self.sweep(TRACKS,POWDER,"pressed C guide",[[position(a,h,31+d)for a,d in profile]for h in (.018,2.87)],False)
            self.rounded(TRACKS,GALVA,"rolled bearing edge",sign*2.279,1.443,31.692,.050,2.876,.040,.009)
            self.rounded(TRACKS,DARK,"mount plate",sign*2.417,1.433,31.657,.115,2.848,.068,.010)
            # Curved top track, visible through the header opening. One
            # continuous formed solid per side with no floating hinge links.
            arc=[i*(pi/2)/(12 if self.hero else 8) for i in range((12 if self.hero else 8)+1)]
            sections=[]
            for ang in arc:
                sections.append([position(a,SPRING+(DRUM+rad)*sin(ang),31.8+DRUM-(DRUM+rad)*cos(ang))
                                 for a,rad in ((.029,-.068),(.115,-.068),(.124,-.053),(.124,.053),
                                               (.105,.066),(.031,.066),(.031,.041),(.098,.041),
                                               (.098,-.042),(.031,-.042))])
            self.sweep(TRACKS,POWDER,"continuous upper return",sections)
            anchors=[.21,.48,.84,1.145,1.56,1.89,2.26,2.57] if self.hero else [.21,.64,1.16,1.88,2.56]
            for j,yy in enumerate(anchors):
                self.rounded(TRACKS,POWDER,"formed mounting tab",sign*2.442,yy,31.654,.137,.112,.059,.011)
                self.lathe(TRACKS,GALVA,"shielded bolt",position(.214,yy,31.623),(0,0,1),
                     [(-.017,.010),(-.015,.016),(-.006,.016),(-.002,.010),(.007,.010)],6)
            # Narrow retained caution facets. Outside the aperture and behind
            # the established signal lights, no screen-filling neon.
            for j in range(5):
                y=.20+.188*j
                x=sign*2.359
                z=31.624
                points=[(x-.047,y-.026,z),(x+.047,y-.026+.056*sign,z),
                        (x+.047,y+.042+.056*sign,z),(x-.047,y+.042,z)]
                self.sweep(TRACKS,YELLOW,"painted guide warning",[[p for p in points],[(x,y,z+.0017) for x,y,z in points]],False)
    def shoe(self):
        # Weighted inverted-T bottom edge plus a captured hollow rubber seal.
        # At progress=1 the visual height stays below the unchanged lintel.
        self.lip(FOOT,POWDER,"bevelled steel apron",-2.244,2.244,[
            (.041,31.737),(.061,31.715),(.158,31.715),(.177,31.723),
            (.190,31.759),(.212,31.774),(.215,31.820),(.201,31.841),
            (.176,31.845),(.155,31.866),(.060,31.868),(.041,31.853)])
        self.lip(FOOT,GALVA,"turned weatherbead",-2.222,2.222,[
            (.174,31.728),(.181,31.719),(.189,31.729),(.192,31.744),(.188,31.754),(.178,31.749)])
        self.lip(FOOT,POLYMER,"compressed seal",-2.237,2.237,[
            (.004,31.774),(.004,31.828),(.010,31.849),(.022,31.851),
            (.041,31.834),(.056,31.832),(.056,31.775),(.045,31.772),
            (.027,31.748),(.012,31.752)])
        # Folded multi-strike plates. The bevel and tactile grooves remain on
        # Low; scuffed black-and-amber laminate is a trim, not a giant decal.
        for s in (-1,1):
            self.rounded(FOOT,GALVA,"steel end shoe",s*2.182,.114,31.719,.102,.116,.043,.012)
            self.lathe(FOOT,DARK,"single shear nut",(s*2.198,.119,31.694),(0,0,1),
                [(-.004,.012),(0,.014),(.008,.014),(.012,.011)],8)
        self.rounded(FOOT,YELLOW,"tall anti-trip reflective stripe",0,.108,31.713,4.224,.116,.0033,.0012)
    def blade(self):
        # Hems curl into one another. The central formed plate bows subtly
        # through +Z, with the male bead set closer to the aisle than the
        # adjacent receiving hook. Constant .0026m sheet thickness.
        # Coordinates are millimetres converted below.
        front=[
           (3.5,-13.5),(1.5,-13.6),(-1.4,-12.2),(-2.1,-9.8),(-.4,-7.25),
           (2.8,-6.1),(6.3,-7.2),(8.7,-9.5),
           (11.7,-11.7),(16.5,-12.7),(23.2,-12.9),(33.6,-12.2),
           (46.4,-10.6),(60.4,-8.7),(73.5,-7.0),(85.0,-7.1),(93.0,-8.8),(98.2,-10.8),
           (101.1,-13.4),(103.2,-16.1),(105.7,-17.8),(108.5,-17.6),
           (110.5,-15.6),(110.4,-13.0),(108.6,-11.0),(106.3,-10.7)]
        if not self.hero:front=[front[i] for i in [0,2,3,5,7,9,11,13,15,17,19,20,22,24,25]]
        points=[Vector((a*.001,b*.001)) for a,b in front]
        back=[]
        for i,p in enumerate(points):
            t=norm(points[min(i+1,len(points)-1)]-points[max(0,i-1)])
            q=Vector((-t.y,t.x))*.0026
            back.append(p+q)
        self.lip(BLADE,GALVA,"rolled complete slat",-WIDTH,WIDTH,[tuple(v)for v in points+back[::-1]])
    def fit(self,group,role):
        verts=[];faces=[];ranges=[]
        for label,vertices,ff,smooth in self.pieces[group,role]:
            count=len(verts);start=len(faces)
            verts.extend(world(*p)for p in vertices)
            faces.extend(tuple(count+i for i in f)for f in ff)
            ranges.append((label,start,len(faces),smooth))
        m=bpy.data.meshes.new(f'B1_{group}_{role}')
        m.from_pydata(verts,[],faces);m.update()
        for _,start,stop,smooth in ranges:
            for q in m.polygons[start:stop]:q.use_smooth=smooth
        bm=bmesh.new();bm.from_mesh(m)
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        assert all(e.is_manifold for e in bm.edges),(group,role,[e.index for e in bm.edges if not e.is_manifold][:8])
        assert bm.calc_volume(signed=True)>0,(group,role)
        bm.to_mesh(m);bm.free();m.update()
        uv=m.uv_layers.new(name="B1 • metric UV")
        for poly in m.polygons:
            for loop in poly.loop_indices:
                uv.data[loop].uv=mat_uv(local(m.vertices[m.loops[loop].vertex_index].co),local(poly.normal),group,role)
        m.materials.append(material(role))
        return m
    def build(self):
        self.tracks();self.rotor();self.shoe();self.blade()
        return {(group,role):self.fit(group,role) for group,role in sorted(self.pieces)}
    def serial(self,meshes,tag,base):
        records=[]; counts={}
        for (g,r),m in meshes.items():
            normals=m.corner_normals;m.calc_loop_triangles()
            data=bytearray(); idx=[]; lookup={}
            for tri in m.loop_triangles:
                for i in reversed(tri.loops):
                    point=local(m.vertices[m.loops[i].vertex_index].co)
                    normal=local(normals[i].vector)
                    uv=tuple(m.uv_layers.active.data[i].uv)
                    key=tuple(round(float(x),7)for x in (*point,*normal,*uv))
                    if key not in lookup:lookup[key]=len(lookup);data.extend(struct.pack('<8f',*key))
                    idx.append(lookup[key])
            assert len(lookup)<65535 and len(idx)<65535
            records.append(struct.pack('<BBHH',g,r,len(lookup),len(idx))+data+struct.pack('<%dH'%len(idx),*idx))
            counts[f'{g}:{STRIDE[r]}']={'vertices':len(lookup),'triangles':len(idx)//3}
        buf=b'B1M2'+struct.pack('<H',len(records))+b''.join(records)
        file=base/('B1Mechanism'+tag+'.bytes')
        with open(file,'wb') as io:
            with gzip.GzipFile(fileobj=io, mode='wb',filename='',mtime=0,compresslevel=9) as gz:gz.write(buf)
        print(tag,file.stat().st_size,hashlib.sha256(file.read_bytes()).hexdigest(),json.dumps(counts))
        return counts

def attach(name,mesh,at,collection):
    ob=bpy.data.objects.new(name,mesh)
    ob.location=world(*at)
    collection.objects.link(ob)
    return ob

def build_scene(meshes,variant):
    c=bpy.data.collections.new(variant);bpy.context.scene.collection.children.link(c)
    for (g,r),m in meshes.items():
        if g==BLADE:
            for j in range(28):
                z=PITCH*j
                attach(f'Formed slat {j+1:02d}',m,(0,z,31.8),c)
        else:
            at={TRACKS:C,WHEEL:(-2.83,1.22,31.312),SLEEVE:(-2.571,1.22,31.2),FOOT:C}[g]
            attach(LABELS[g].capitalize()+' • '+STRIDE[r],m,at,c)
    return c

if __name__=="__main__":
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene;scene.name="B1 / Original shutter and crank fabrication"
    scene.unit_settings.system='METRIC';scene.unit_settings.scale_length=1
    index={}
    for hero in (True,False):
        a=Assembly(hero);geo=a.build();tag="High" if hero else "Low"
        index[tag]=a.serial(geo,tag,OUT)
        c=build_scene(geo,tag)
        if not hero:c.hide_render=c.hide_viewport=True
    scene.cursor.location=world(-2.1,1.84,31.22)
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type=='VIEW_3D':
                area.spaces.active.region_3d.view_location=scene.cursor.location
                area.spaces.active.region_3d.view_distance=7.5
    bpy.context.preferences.filepaths.save_version=0
    source=Path(__file__).with_name('B1ShutterAndHandwheel.blend')
    bpy.ops.wm.save_as_mainfile(filepath=str(source),compress=True)
    print(json.dumps(index))
