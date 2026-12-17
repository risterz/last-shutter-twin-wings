"""Twin Wings: author the fitted furniture around the two Selera washbasins.
Blender 4.3+ background script; run with --factory-startup, flags after --.
All distances in metres, X right, Y into the wall, Z upward. No dependencies.
"""
from pathlib import Path
import sys, argparse, json, math, collections
import bpy, bmesh
from mathutils import Vector, Matrix
from math import pi, sin, cos, sqrt
arg=argparse.ArgumentParser()
arg.add_argument('--out',type=Path,default=Path(__file__).resolve().parents[2]/'Assets/Resources')
arg.add_argument('--proof',type=Path)
arg.add_argument('--blend',type=Path)
args=arg.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
args.out=args.out.resolve();args.out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.unit_settings.system='METRIC';scene.unit_settings.scale_length=1
meshdata=collections.defaultdict(lambda: [[],[],[],[]])
# Studio reference only. Runtime shaders and tints are resolved by WS_ slot,
# never by imported material or the location of a textured Blender checkout.
palette={
 'laminate':('506b62',.01,.36),'plinth':('222d2b',.17,.52),
 'tile':('275851',.018,.25),'grout':('2f403e',0,.81),
 'mirror':('829590',.9,.135),'frame':('9a9c96',.72,.29),
 'dispenser':('d9d7c7',.015,.31),'window':('29464b',.26,.16),
 'label':('d7d9bf',.013,.58),'brushed':('9ba49e',.71,.25),
 'polished':('c9cdcb',.83,.14),'rubber':('121917',0,.62),
 'opal':('e5dfcf',.016,.26)}
def linear(s):
    v=[int(s[i:i+2],16)/255 for i in (0,2,4)]
    return tuple(c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4 for c in v)+(1,)
def mat(name,col,met,rough):
    m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=linear(col)
    p=m.node_tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value=linear(col)
    p.inputs['Metallic'].default_value=met;p.inputs['Roughness'].default_value=rough
    if name=='opal':
        p.inputs['Emission Color'].default_value=linear('ffdda9')
        p.inputs['Emission Strength'].default_value=.4
    return m
mats={k:mat(k,*v) for k,v in palette.items()}
def piece(slot,name,verts,faces,tuv=None):
    rows,links,tags,uvs=meshdata[slot]
    k=len(rows); rows.extend(tuple(v) for v in verts)
    links.extend(tuple(k+i for i in f) for f in faces)
    tags.append((name,k,len(rows)))
    uvs.extend([tuv]*len(faces))
def stitch(faces,a,b,count,closed=True,reverse=False):
    for i in range(count if closed else count-1):
        j=(i+1)%count
        q=(a+i,b+i,b+j,a+j)
        faces.append(q[::-1] if reverse else q)
def ring(x,z,w,h,r,n=3):
    # In the front plane u=right, v=up; positive winding faces the aisle.
    if n==0:return [(x+w/2,z+h/2),(x-w/2,z+h/2),(x-w/2,z-h/2),(x+w/2,z-h/2)]
    r=max(.00003,min(r,w*.499,h*.499))
    pts=[]
    for c,(dx,dz) in enumerate(((1,1),(-1,1),(-1,-1),(1,-1))):
        for i in range(n+1):
            theta=(c+i/n)*.5*pi
            pts.append((x+(w/2-r)*dx+r*cos(theta),z+(h/2-r)*dz+r*sin(theta)))
    return pts
def profile(slot,name,x,z,sections,n=3,loop=False,local=False):
    # Each profile row is (depth, width, height, corner radius).
    vs=[]; fs=[]
    for j,(y,w,h,r) in enumerate(sections):
        assert w>0 and h>0,(name,w,h)
        line=ring(x,z,w,h,r,n); count=len(line)
        vs.extend((u,y,v) for u,v in line)
        if j:stitch(fs,(j-1)*count,j*count,count)
    if loop:stitch(fs,len(vs)-count,0,count)
    else:fs.extend((tuple(range(count)),tuple(reversed(range(len(vs)-count,len(vs))))))
    y,w,h,r=sections[0]
    piece(slot,name,vs,fs,(x,z,w,h) if local else None)
def panel(slot,name,x,y,z,w,d,h,rad=0,b=0,n=2,local=False):
    b=min(b,w*.28,d*.41,h*.28)
    if rad==0:n=0
    # Rear faces are flush to the carcass, tile bed or wall. Use a single
    # shoulder on those pieces. Keep the compound silhouette on the fronts.
    if rad<=.004:n=0
    elif rad<=.013:n=min(n,1)
    elif rad<.03:n=min(n,2)
    if name in ('mirror wall pad','mirror gasket'):n=2
    if name in ('vent shadow','plate shadow','lamp housing','lens seat'):n=1
    sections=[(y,w-2*b,h-2*b,rad-b)]
    if b:sections.append((y+b,w,h,rad))
    if name not in ('push paddle','diffuser socket','soap body'):sections.append((y+d,w,h,rad))
    else:
        if b:sections.append((y+d-b,w,h,rad))
        sections.append((y+d,w-2*b,h-2*b,rad-b))
    profile(slot,name,x,z,sections,n,False,local)
def bezel(slot,name,x,y,z,w,h,d,b,r,n=3):
    # Solid profiled surround, genuine through opening with a returned lip.
    lip=min(b*.33,d*.33)
    if name in ('milled door border','vent rim','sign frame'):
        profile(slot,name,x,z,[(y,w,h,r),(y+d,w,h,r),
                (y+d,w-2*b,h-2*b,r-b),(y,w-2*b,h-2*b,r-b)],min(n,2),True)
        return
    if name in ('inner bright bead',): n=3
    profile(slot,name,x,z,[(y,w-2*lip,h-2*lip,r-lip),(y+lip,w,h,r),
            (y+d,w,h,r),(y+d,w-2*b,h-2*b,r-b),(y+lip,w-2*b,h-2*b,r-b),
            (y,w-2*b+2*lip,h-2*b+2*lip,r-b+lip)],n,True)
def tube(slot,name,points,radius,sides=10):
    # Parallel-transport sweep. Corrugations and escutcheons can be given a
    # per-ring radius. Flush end caps remain closed, even below the kick.
    path=[Vector(p) for p in points]; vs=[]; fs=[]; b=None
    for j,p in enumerate(path):
        axis=(path[min(len(path)-1,j+1)]-path[max(0,j-1)]).normalized()
        if b is None:b=axis.orthogonal().normalized()
        else:b=(b-axis*b.dot(axis)).normalized()
        q=axis.cross(b);r=radius[j] if isinstance(radius,(list,tuple)) else radius
        for i in range(sides):
            a=2*pi*i/sides;vs.append(p+b*(r*cos(a))+q*(r*sin(a)))
        if j:stitch(fs,(j-1)*sides,j*sides,sides,True,True)
    fs.extend((tuple(reversed(range(sides))),tuple(range(len(vs)-sides,len(vs)))))
    piece(slot,name,vs,fs)
def rod(slot,name,start,end,r,n=10):tube(slot,name,[start,end],r,n)
def disc(slot,name,x,y,z,r,d,n=10):
    count=min(n,6 if r<.008 else 8 if r<.013 else 10)
    rod(slot,name,(x,y,z),(x,y+d,z),r,count)
def shell():
    # The shadowed toe recess hugs the floor. Structural frame is hollow:
    # nothing above 740 mm obstructs either imported basin or drain.
    panel('plinth','recessed toe kick',0,.216,.079,2.678,.641,.158,0,.003)
    panel('frame','satin kick rail',0,.207,.074,2.658,.011,.103,0,.0035)
    panel('rubber','floor caulk',0,.203,.010,2.672,.016,.020)
    panel('plinth','lower rail',0,.141,.172,2.805,.727,.033,0,.003)
    panel('grout','rear closure',0,.815,.532,2.743,.059,.690)
    panel('plinth','centre partition',0,.14,.537,.030,.696,.701)
    for sign in (-1,1):
        x=1.386*sign
        panel('laminate','edge-banded side',x,.127,.5255,.034,.738,.726,0,.0035)
        panel('frame','corner rail',x,.117,.539,.028,.014,.689,0,.002)
    # Shallow lower rail shadow is visible through the door reveals.
    panel('plinth','cabinet shadow',0,.157,.443,2.762,.032,.547)
    for sign in (-1,1):
        for inner in (True,False):
            cx=(.342 if inner else 1.026)*sign
            panel('laminate','sealed service door',cx,.126,.533,.677,.026,.698,.014,.0038,2)
            bezel('tile','milled door border',cx,.1205,.532,.632,.646,.006,.008,.016,1)
            # Slightly inset field with a discreet raised shoulder.
            panel('laminate','inset panel',cx,.123,.532,.610,.0034,.622,.012,.0011,2)
            # Brushed U-pull with radiused returns, insulating pads and
            # proper spacing for fingers; the closest point is d = -.082.
            px=cx+(.173 if inner else -.173)*sign
            z=.747
            for s in (-1,1):
                disc('rubber','isolator',px+s*.083,.119,z,.016,.005,12)
                disc('brushed','grip washer',px+s*.083,.112,z,.014,.008,12)
            path=[(px-.083,.116,z)]
            for j in range(5):
                a=(j/4)*pi*.5
                path.append((px-.066-.017*cos(a),.107-.017*sin(a),z))
            for j in range(5):
                a=(j/4)*pi*.5
                path.append((px+.066+.017*sin(a),.107-.017*cos(a),z))
            path.append((px+.083,.116,z));tube('brushed','rolled handle',path,.008,8)
            if inner:
                lx=(.060*sign)
                disc('frame','cam rosette',lx,.115,.631,.020,.010,16)
                disc('polished','lock cylinder',lx,.112,.631,.014,.0045,14)
                panel('rubber','lock slot',lx,.1098,.631,.0036,.0027,.015)
                # Recessed grille, rolled louvre lips and small corner fixings.
                panel('plinth','vent shadow',cx,.115,.334,.339,.009,.131,.015,.002,2)
                bezel('frame','vent rim',cx,.107,.334,.362,.153,.018,.014,.023,2)
                for row in range(4):
                    zz=.291+row*.029
                    panel('laminate','vent lip',cx,.106,zz,.311,.011,.014,.006,.002,1)
                for s in (-1,1):
                    disc('polished','grille rivet',cx+.174* s,.104,.334,.0045,.006,8)
            else:
                for k in (0,1):
                    xx=sign*1.348; zz=.333+.405*k
                    panel('frame','hinge mount',xx,.114,zz,.027,.017,.069,.003,.0012,1)
                    rod('brushed','hinge barrel',(xx,.112,zz-.03),(xx,.112,zz+.03),.008,8)
    panel('rubber','counter setting bed',0,.111,.880,2.81,.014,.017)
    panel('brushed','anti-drip return',0,.104,.875,2.795,.008,.011,0,.002)
def walls():
    # Same physical rear wall as the original map. Sink surround makes full
    # contact with it, and does not sit on top of the stone through the bowl.
    panel('grout','setting bed',0,.753,1.583,2.850,.119,1.166)
    for x in (-1.415,1.415): panel('frame','tile return',x,.730,1.58,.022,.035,1.159,0,.002)
    for row in range(8):
        z=1.003+.1445*(row+.5)
        for col in range(20):
            x=.14*(col-9.5)
            if abs(abs(x)-.692)<.34 and abs(z-1.747)<.242:continue
            # Each ceramic has real grout and a chamfer without repeated
            # high-poly fillets. Fire variation comes from the slot UV.
            panel('tile','glazed splash tile',x,.737,z,.1365,.017,.141,0,.0023,local=True)
    panel('brushed','bottom bead',0,.728,1.008,2.803,.019,.015,0,.002)
    for s in (-1,1):
        x=.692*s
        panel('rubber','mirror wall pad',x,.706,1.747,.921,.041,.693,.058,.003,4)
        bezel('frame','stamped mirror surround',x,.666,1.747,.944,.714,.053,.030,.069,5)
        bezel('polished','inner bright bead',x,.664,1.747,.898,.668,.008,.008,.045,4)
        panel('plinth','mirror gasket',x,.672,1.747,.885,.0262,.655,.039,.0025,4)
        panel('mirror','silvered glass',x,.670,1.747,.872,.003,.642,.037,.0008,5)
        for a in (-1,1):
            for b in (-1,1):
                disc('brushed','mirror pin',x+a*.415,.663,1.747+b*.339,.006,.005,8)
        dispenser(1.277*s,s)
def dispenser(x,side):
    # A wall-mounted refillable push dispenser with a folded stainless plate,
    # split front/back moulding, smoked fill slot and a nozzle under the hood.
    z=1.413
    panel('rubber','soap backing',x,.708,z,.144,.035,.269,.021,.004,3)
    panel('brushed','dispenser bracket',x,.691,z,.153,.020,.276,.016,.005,3)
    panel('dispenser','soap body',x,.645,z,.160,.053,.276,.026,.008,3)
    panel('grout','injection seam',x,.638,z,.1593,.011,.275,.025,.003,3)
    profile('dispenser','bowed soap cover',x,z,[
        (.574,.094,.225,.022),(.578,.128,.259,.023),(.589,.151,.274,.028),
        (.607,.161,.281,.032),(.636,.161,.281,.032),(.641,.156,.275,.029)],3)
    # The sight glass sits above a different material press plate; a narrow
    # polished edge and uneven refill level tell the two units apart.
    top=z+.058
    panel('rubber','sight glass bezel',x,.569,top,.039,.009,.092,.018,.0028,3)
    panel('window','smoked liquid window',x,.566,top,.027,.005,.081,.013,.0017,4)
    h=.047 if side<0 else .032
    panel('tile','soap fill',x,.564,top-.035+h*.5,.018,.003,h,.007,.001,2)
    for j in range(3):
        panel('label','refill marks',x+.007,.562,top+.018-j*.014,.006,.003,.0025)
    panel('plinth','push plate bed',x,.564,z-.055,.107,.018,.086,.020,.004,3)
    panel('frame','push paddle',x,.546,z-.055,.097,.021,.072,.016,.006,3)
    for j in range(3):
        panel('rubber','grip ridges',x,.543,z-.042-j*.012,.057,.005,.0037,.0015,.0008,1)
    # Metal pivot pin, bottom valve and small inset delivery bore.
    for a in (-1,1):
        disc('brushed','pivot screw',x+.044*a,.559,z-.024,.004,.007,8)
    q=z-.137
    tube('plinth','soap nozzle collar',[(x,.615,q+.006),(x,.615,q-.007),
        (x,.615,q-.014)], [.030,.028,.015],16)
    rod('polished','dispensing nozzle',(x,.615,q-.014),(x,.615,q-.025),.0105,12)
    rod('rubber','dispensing bore',(x,.615,q-.025),(x,.615,q-.027),.006,12)
    rod('frame','lid key',(x,.628,z+.137),(x,.628,z+.144),.011,10)
    panel('rubber','key seam',x,.624,z+.144,.011,.008,.0015,0,0)
def towels():
    # Folded paper is dispensed above the dry strip between the two bowls.
    # The towel's varying width and tiny side plies are real closed geometry.
    panel('plinth','service back',0,.711,1.615,.296,.037,.288,.018,.004,2)
    panel('brushed','folded towel box',0,.586,1.615,.306,.133,.285,.026,.014,4)
    panel('plinth','paper throat',0,.577,1.505,.247,.018,.039,.015,.005,3)
    panel('frame','lower reveal',0,.573,1.526,.241,.014,.012,.005,.002,2)
    panel('window','stack sight',0,.583,1.665,.023,.005,.09,.011,.001,3)
    disc('polished','service latch',0,.581,1.73,.009,.010,12)
    panel('rubber','latch slot',0,.579,1.73,.002,.004,.009)
    # One rounded leading edge, with slight in-plane curl and a crooked tail.
    vs=[];fs=[]
    for j in range(5):
        t=j/4
        for k in range(7):
            u=(k-3)/3
            x=.093*u+.006*t*t; y=.579-.042*sin(t*pi*.71)+.004*t*u+.004*t*cos(u*pi*1.7)
            z=1.504-t*(.152+.007*u-.006*u*u)+.005*t*t*sin(u*pi)
            vs.extend(((x,y,z),(x,y+.0014,z)))
            p=2*(j*7+k)
            if j and k:
                fs.extend(((p-16,p-14,p,p-2),(p-15,p-1,p+1,p-13)))
            if j and k in (0,6):fs.append((p-14,p,p+1,p-13))
            if k and j in (0,4):fs.append((p-2,p,p+1,p-1))
    piece('label','single folded hand towel',vs,fs)
def header():
    # Original bilingual station label remains in the game's font, centred
    # at Z 2.674 / forward -.202. The real metal fascia sits behind it.
    panel('plinth','bulkhead backing',0,.303,2.735,2.854,.566,1.14,0,.006)
    panel('frame','fascia',0,.245,2.735,2.848,.069,1.135,.027,.005,3)
    panel('tile','header enamel',0,.219,2.735,2.808,.033,1.085,.024,.004,2)
    bezel('brushed','sign frame',0,.212,2.674,2.675,.504,.011,.014,.055,4)
    for s in (-1,1):
        for j in range(4):
            x=(1.354-j*.008)*s
            # Outer returns are uninterrupted; pins sit inside die-cut frame.
            z=(2.290,2.393,3.094,3.19)[j]
            disc('frame','fascia rivet',x,.214,z,.005,.007,8)
        for i in range(4):
            z=3.057+i*.038
            panel('plinth','header air slot',s*.653,.214,z,1.115,.007,.015,.007,.001,2)
            panel('laminate','air slot return',s*.653,.211,z-.006,1.092,.006,.006,0,.001)
        x=.692*s
        # The slim underside lights have end caps, a rounded opal lens,
        # a dark silicone join and polished retaining clips.
        panel('brushed','lamp housing',x,.437,2.149,.908,.119,.047,.012,.004,2)
        panel('rubber','lens seat',x,.447,2.123,.854,.099,.015,.006,.002,2)
        rod('opal','frosted tubular diffuser',(x-.397,.491,2.113),(x+.397,.491,2.113),.018,12)
        for t in (-1,1):
            panel('plinth','diffuser socket',x+t*.412,.461,2.115,.033,.065,.052,.006,.002,2)
            rod('frame','retaining ring',(x+t*.400,.491,2.113),(x+t*.39,.491,2.113),.0205,12)
    panel('brushed','fascia drip edge',0,.217,2.18,2.814,.083,.035,0,.004)
def materialize(out):
    report={};triangles=0;solids=0;allv=[]
    for slot,(v,faces,tags,uvref) in sorted(meshdata.items()):
        name='WS_'+slot
        me=bpy.data.meshes.new(name)
        me.from_pydata(v,[],faces)
        assert not me.validate(verbose=True),name
        me.update()
        assert len(me.polygons)==len(uvref)
        # Resolve planar UVs before triangulation. All per-slot materials use
        # 1 unit / metre except mosaic tiles (0-1 on each glazed face).
        uv=me.uv_layers.new(name='UVMap')
        for i,p in enumerate(me.polygons):
            n=p.normal
            axis=max(range(3),key=lambda j:abs(n[j]))
            for ix in p.loop_indices:
                a,b,c=me.vertices[me.loops[ix].vertex_index].co
                if axis==1: u,t=a,c
                elif axis==0:u,t=b,c
                else: u,t=a,b
                if uvref[i] and axis==1:
                    x,z,w,h=uvref[i];u=(u-x)/w+.5;t=(t-z)/h+.5
                uv.data[ix].uv=(u,t)
        bm=bmesh.new();bm.from_mesh(me)
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        bm.normal_update()
        assert all(e.is_manifold for e in bm.edges),name
        for f in bm.faces:f.smooth=True
        for e in bm.edges:e.smooth=e.calc_face_angle() < 1.04
        bmesh.ops.triangulate(bm,faces=list(bm.faces),quad_method='BEAUTY',ngon_method='BEAUTY')
        bm.normal_update()
        mini=min(f.calc_area() for f in bm.faces)
        assert mini>1e-10,(name,mini)
        bm.to_mesh(me);bm.free();me.update()
        obj=bpy.data.objects.new(name,me);scene.collection.objects.link(obj)
        me.materials.append(mats[slot])
        bpy.context.view_layer.objects.active=obj
        obj.select_set(True)
        weight=obj.modifiers.new('Machined highlights','WEIGHTED_NORMAL')
        weight.keep_sharp=True;weight.weight=70
        bpy.ops.object.modifier_apply(modifier=weight.name)
        me=obj.data
        me.calc_loop_triangles()
        assert len(me.loop_triangles)>0
        assert not any(math.isnan(k) for item in me.uv_layers.active.data for k in item.uv)
        report[name]={'triangles':len(me.loop_triangles),'vertices':len(me.vertices),'parts':len(tags),'min_m2':mini}
        triangles+=len(me.loop_triangles);solids+=len(tags);allv.extend(v)
    assert set(meshdata)==set(palette)
    assert triangles<=13000,triangles
    mn=[min(v[i] for v in allv) for i in range(3)]
    mx=[max(v[i] for v in allv) for i in range(3)]
    assert mn[1]>=.081 and mx[1]<=.879 and mn[0]>=-1.429 and mx[0]<=1.429 and mn[2]>=0 and mx[2]<=3.306,(mn,mx)
    # Nothing intrudes into either below-counter drain/cavity.
    for slot,(v,faces,tags,_) in meshdata.items():
        for tag,a,b in tags:
            vv=v[a:b]
            lo=[min(p[i] for p in vv) for i in range(3)]
            hi=[max(p[i] for p in vv) for i in range(3)]
            for x in (-.692,.692):
                if hi[2] <= .74 or lo[2] >= .9995: continue
                if hi[0] <= x-.488 or lo[0] >= x+.488:continue
                assert hi[1]<=.157 or lo[1]>=.729,(tag,lo,hi)
    dest=out/'SeleraWashVanity.fbx'
    bpy.ops.export_scene.fbx(filepath=str(dest),axis_forward='-Z',axis_up='Y',
        apply_scale_options='FBX_SCALE_UNITS',apply_unit_scale=True,global_scale=1,
        bake_space_transform=False,path_mode='STRIP',use_selection=True,
        object_types={'MESH'},mesh_smooth_type='OFF',use_tspace=False,
        add_leaf_bones=False,bake_anim=False,use_custom_props=False,embed_textures=False)
    if args.blend:
        bpy.ops.wm.save_as_mainfile(filepath=str(args.blend.resolve()),compress=True)
    summary={'asset':dest.name,'size':dest.stat().st_size,'min':mn,'max':mx,'parts':solids,'triangles':triangles,
             'renderers':len(meshdata),'detail':report}
    print('STATION',json.dumps(summary))
    if args.proof:
        args.proof.mkdir(exist_ok=True,parents=True)
        (args.proof/'geometry.json').write_text(json.dumps(summary,indent=2))
shell();walls();towels();header();materialize(args.out)
