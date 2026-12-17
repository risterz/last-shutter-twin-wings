"""Author the Galeri Seri three-way CCTV console family in Blender 4.3+.
Model scaled in metres. +Z up, +Y away from the operator. All topology comes
from profile sweeps and bevels; no boolean dependencies at FBX import.
"""
import bpy,bmesh,argparse,math,json,sys
from pathlib import Path
from mathutils import Vector
from math import sin,cos,pi
from collections import defaultdict
D=Path(__file__).resolve().parent
P=argparse.ArgumentParser()
P.add_argument('--out',type=Path,default=D.parents[1]/'Assets/Resources')
P.add_argument('--proof',type=Path)
P.add_argument('--blend',type=Path)
P.add_argument('--variant',choices=['03','Food1','Food2'])
A=P.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
D2=A.out.resolve();D2.mkdir(parents=True,exist_ok=True)
L=json.loads((D/'atlas.json').read_text())
S=1024
X=Vector((1,0,0));Y=Vector((0,1,0));Z=Vector((0,0,1))
def pts(w,h,r,n):
    if n<1:return [(w/2,h/2),(-w/2,h/2),(-w/2,-h/2),(w/2,-h/2)]
    r=min(r,w*.498,h*.498);r=max(r,.00008)
    return [((w/2-r)*dx+r*cos((j+i/n)*pi/2),(h/2-r)*dy+r*sin((j+i/n)*pi/2))
       for j,(dx,dy) in enumerate(((1,1),(-1,1),(-1,-1),(1,-1))) for i in range(n+1)]
def join(f,a,b,num,rev=False):
    for k in range(num):
        j=(k+1)%num
        q=(a+k,a+j,b+j,b+k)
        f.append(q[::-1] if rev else q)
class Shape:
    def __init__(self):self.v=[];self.faces=[];self.uv=[];self.names=[]
    def push(self,tag,v,f,tex,uv=None):
        k=len(self.v);j=len(self.faces)
        self.v.extend(v)
        self.faces.extend(tuple(a+k for a in q) for q in f)
        self.names.append((tag,k,len(v),j,len(f)))
        if uv:self.uv.extend(uv)
        elif tex:
            coords=[Vector(co) for co in v]
            for indices in f:
                points=[coords[i] for i in indices]
                raw=(points[1]-points[0]).cross(points[-1]-points[0]).normalized()
                t=max(range(3),key=lambda j:abs(raw[j]))
                axes=((1,2),(0,2),(0,1))[t]
                projected=[(co[axes[0]],co[axes[1]]) for co in points]
                # Pitch physical fine texture at 14 cm, upper surfaces with
                # coherent macro smears and per-module phase in one tile.
                po=coords[0];u0=po[axes[0]];v0=po[axes[1]]
                def uvby(p,t):
                    a=(p-(u0 if not t else v0))*2.9
                    b=((u0*.823+v0*1.73)*math.sqrt(7))%1
                    return (.10+.80*((b*.62)+math.atan(a)*.343+.28))
                self.uv.append([uvmap(tex,uvby(a,0),uvby(b,1)) for a,b in projected])
        else:self.uv.extend([[(0,0)]*len(q) for q in f])
def uvmap(k,u,v):
    x,y,w,h=L['uv'][k]
    return ((x+(.022+.956*u)*w)/S,1-(y+(.978-.956*v)*h)/S)
def par(co,axisU,axisV,normal,dx,dy,dz):return tuple(Vector(co)+axisU*dx+axisV*dy+normal*dz)
def ramp(co,tex,tag,w,d,h0,h1,r,b,n=3,k=None):
    """A compact enclosure has a uniformly sloped keyboard deck, round
    shoulders, chamfered perimeter and flat supporting rubber feet."""
    v=[];f=[]
    X0,Y0,Z0=co
    q=[(0,w-2*b,d-2*b,r-b),(b,w,d,r),(1-b,w,d,r),(1,w-2*b,d-2*b,r-b)]
    for j,(t,W,H,R) in enumerate(q):
        vv=pts(W,H,R,n); nr=len(vv)
        for x,y in vv:
            z=(h0+(h1-h0)*(y/d+.5))
            height= (0,b,z-b,z)[j]
            v.append((X0+x,Y0+y,Z0+height))
        if j:join(f,(j-1)*nr,j*nr,nr)
    f.extend((tuple(reversed(range(nr))),tuple(range(len(v)-nr,len(v)))))
    body.push(tag,v,f,tex)
def housing(co,tex,tag,axisU,axisV,w,h,d,r,b,n=2):
    "A mass swept along the face normal: sealed smooth box or cap."
    normal=axisU.cross(axisV);vs=[];fs=[]
    b=min(b,min(w,h)*.2,d*.41)
    sect=[(0,w-2*b,h-2*b,r-b)]
    if b>0:sect.extend(((b,w,h,r),(d-b,w,h,r)))
    sect.append((d,w-2*b,h-2*b,r-b))
    for j,(depth,W,H,R) in enumerate(sect):
        aa=pts(W,H,R,n);size=len(aa)
        vs.extend(par(co,axisU,axisV,normal,x,y,depth) for x,y in aa)
        if j:join(fs,(j-1)*size,j*size,size)
    fs.extend((tuple(reversed(range(size))),tuple(range(len(vs)-size,len(vs)))))
    body.push(tag,vs,fs,tex)
def bezel(c,tex,tag,U,V,w,h,thick,rim,r,n=3):
    nor=U.cross(V);vs=[];fs=[]
    for j,(t,W,H,R) in enumerate(((0,w,h,r),(thick,w,h,r),(thick,w-2*rim,h-2*rim,r-rim),(0,w-2*rim,h-2*rim,r-rim))):
        a=pts(W,H,R,n);v=len(a)
        vs.extend(par(c,U,V,nor,x,y,t) for x,y in a)
        if j:join(fs,(j-1)*v,j*v,v)
    join(fs,3*v,0,v)
    body.push(tag,vs,fs,tex)
def plate(shape,tex,tag,co,U,V,w,h):
    nor=U.cross(V);c=Vector(co)
    vs=[tuple(c+u*U*w*.5+v*V*h*.5) for u,v in ((-1,-1),(1,-1),(1,1),(-1,1))]
    rr=[(0,0),(1,0),(1,1),(0,1)]
    if tex:rr=[uvmap(tex,u,v) for u,v in rr]
    shape.push(tag,vs,[(0,1,2,3)],None,[rr])
def tube(tex,tag,path,radii,n=12):
    b=None;vs=[];f=[]; path=[Vector(p) for p in path]
    for j,p in enumerate(path):
        a=(path[min(len(path)-1,j+1)]-path[max(0,j-1)]).normalized()
        b=a.orthogonal().normalized() if b is None else (b-a*b.dot(a)).normalized()
        k=a.cross(b);r=radii[j] if isinstance(radii,(tuple,list)) else radii
        for i in range(n):vs.append(tuple(p+r*(b*cos(i*2*pi/n)+k*sin(i*2*pi/n))))
        if j:join(f,(j-1)*n,j*n,n)
    f.extend((tuple(reversed(range(n))),tuple(range(len(vs)-n,len(vs)))))
    body.push(tag,vs,f,tex)
def screw(x,y,z,r=.0059):
    tube('metal','button-head screw',[(x,y,z),(x,y,z+.0017),(x,y,z+.0031)],[r,r,r*.81],8)
    housing((x,y,z+.0029),'dark','driver recess',X,Y,r*.99,.00165,.00065,0,0,n=0)
def foot(x,y,z=.001):
    housing((x,y,z),'rubber','moulded foot',X,Y,.043,.037,.007,.009,.002,2)
def key(x,y,z,name,w=.053,d=.049,slope=.094):
    U=X;V=Vector((0,1,slope)).normalized();nor=U.cross(V)
    p=Vector((x,y,z))
    housing(p-.0008*nor,'dark','recess at switch collar',U,V,w+.008,d+.008,.007,.008,.0028)
    housing(p+.005*nor,'rubber','gasket seat',U,V,w+.001,d+.001,.004,.007,.0016)
    housing(p+.008*nor,'face','key / '+name,U,V,w,d,.013,.008,.0030)
    plate(body,'cap'+name,'screen-printed '+name,p+.0216*nor,U,V,w-.009,d-.009)
def label(tag,tex,c,w,h,slope=0):
    plate(body,tex,tag,c,X,Vector((0,1,slope)).normalized(),w,h)
def lcd(cx,cy,cz,w,h,slope_deg):
    tilt=slope_deg*pi/180
    U=X;V=Y*cos(tilt)+Z*sin(tilt);N=U.cross(V);c=Vector((cx,cy,cz))
    # Light leakage is prevented by the two solid retaining pieces around the
    # inactive pocket. Real close-gap LCD: picture quad, status stripe,
    # anti-reflection glass bead. Nothing lies on another surface.
    housing(c-.033*N,'case','rounded LCD back',U,V,w+.012,h+.006,.029,.014,.004)
    bezel(c-.003*N,'metal','LCD anodised outer return',U,V,w+.005,h+.003,.0045,.010,.014)
    bezel(c+.001*N,'rubber','panel edge gasket',U,V,w-.010,h-.011,.0027,.009,.011,3)
    housing(c-.0055*N-.009*V,'glass','inactive glass',U,V,w-.034,h-.046,.0010,.004,.0004)
    it=w-.040;ih=it*.5625
    assert ih <= h-.054
    plate(live,None,'surface from original feed',c-.0018*N-.013*V,U,V,it,ih)
    t=V*(.5*h-.0225)
    housing(c+t-.0013*N,'dark','status shelf',U,V,w-.040,.027,.002,.004,.0009)
    plate(digits,None,'anti-aliased selected camera status',c+t+.0018*N,U,V,w-.049,.022)
def rocker(c,w,d,word,group='ochre',tex=None):
    p=Vector(c);V=Vector((0,.996,.089)).normalized()
    housing(p,'dark','switch recess '+word,X,V,w+.012,d+.010,.004,.005,.0019)
    housing(p+.003*X.cross(V),group,'switch cap '+word,X,V,w,d,.011,.005,.0021)
    if tex:plate(body,tex,'switch legend',p+.0146*X.cross(V),X,V,w-.008,d-.008)
def knob(x,y,z):
    # Conical, three-axis control with a real flexible gaiter, finely
    # stepped stem, concave thumb pad and press ring. No separate physics.
    label('axis direction plate','pan',(x,y,z+.0006),.231,.231,.038)
    tube('metal','retaining flange',[(x,y,z+.002),(x,y,z+.007),(x,y,z+.009)],[.067,.071,.067],24)
    low=z+.010
    radii=[.064,.065,.056,.058,.049,.052,.041,.046,.035,.038,.031,.025]
    heights=[0,.002,.007,.010,.015,.018,.022,.025,.029,.031,.041,.045]
    tube('rubber','corrugated ball gaiter',[(x,y,low+k) for k in heights],radii,24)
    tube('dark','steel pivot shaft',[(x,y,low+.041),(x,y,low+.081),(x+.004,y+.002,low+.117)], [.018,.016,.016],18)
    c=low+.080
    rs=[.018,.023,.031,.036,.036,.032,.030,.028]
    hs=[0,.013,.022,.039,.076,.099,.111,.112]
    tube('rubber','ergonomic grip',[(x+.004,y+.002,c+h) for h in hs],rs,22)
    tube('metal','thumb collar',[(x+.004,y+.002,c+.111),(x+.004,y+.002,c+.115)], [.026,.026],24)
    tube('ochre','thumb button',[(x+.004,y+.002,c+.1154),(x+.004,y+.002,c+.120),(x+.004,y+.002,c+.121)], [.023,.024,.019],24)
    for a in range(18):
        theta=2*pi*a/18
        dx=cos(theta); dy=sin(theta)
        tube('dark','finger knurl',[(x+.004+dx*r,y+.002+dy*r,c+h) for r,h in ((.034,.031),(.036,.041),(.036,.069),(.033,.087))],.00195,5)
def logset(x,d,z):
    housing((x,d,z),'folder','closed night log cover',X,Y,.184,.240,.004,.009,.0015)
    housing((x+.003,d,z+.0042),'paper','night log sheet block',X,Y,.174,.229,.008,.006,.001,2)
    for i in range(3):
        housing((x+.003,d,z+.005+i*.0022),'folder','paper fore-edge',X,Z,.171,.001,.0019,.0,0,0)
    label('real log ruled paper','log',(x+.003,d,z+.0128),.172,.226)
    for i in (-1,0,1):
        y=d+i*.059
        path=[(x-.081+.017*cos((pi/180)*m),y,z+.008+.017*sin((pi/180)*m)) for m in range(18,181,18)]
        tube('metal','spiral-ring section',path,.0013,6)
    angle=-.21;c=Vector((x+.035,d+.076,z+.020));v=Vector((sin(angle),cos(angle),0))
    tube('cable','night log pencil ferrule',[c-v*.060,c-v*.058,c+v*.074],[.0024,.005,.0049],8)
    tube('metal','pencil cap',[c+v*.071,c+v*.084],[.0049,.0044],8)
    tube('folder','pencil bevel',[c-v*.072,c-v*.063,c-v*.061],[.0009,.0024,.0024],8)
def trayprimary():
    # At 23.58,.8595,29.706, station +Y local points away from the guard.
    # Original table edges, silhouette and CRT remain uninterrupted.
    for x in (-.714,-.450):
        for d in (.021,.228):foot(x,d,z=.0006)
    ramp((-.587,.134,.0074),'case','PTZ base moulding',.320,.254,.041,.056,.029,.0046,3)
    ramp((-.587,.134,.018),'face','separate PTZ faceplate',.309,.243,.036,.047,.026,.0031,2)
    for x in (-.72,-.454):
        screw(x,.033,.054);screw(x,.236,.061)
    knob(-.587,.134,.060)
    label('camera input module','legend5',(-.587,.028,.058),.201,.022,.038)
    # Ghost/puzzle uses Left/Right and Q only. These raised caps are labels
    # and physical UI cues, not a conflicting new input route.
    for x in (-.376,.229):
        for d in (.025,.115):foot(x,d)
    ramp((-.074,.076,.0072),'case','camera keypad shell',.684,.145,.043,.054,.017,.0035,3)
    ramp((-.074,.076,.025),'face','keybed metal carrier',.67,.131,.027,.034,.012,.0025,2)
    for j in range(6):
        x=-.348+j*.108
        key(x,.075,.057,'%02d'%(j+1),w=.074,d=.050)
    label('existing keyboard hints','legend0',(-.086,.026,.05345),.485,.021,.053435)
    label('existing run and radio','legend1',(-.082,.117,.0596),.467,.027,.052)
    for x in (-.386,.234):screw(x,.120,.060)
    housing((.506,.08,.002),'rubber','small display stand pad',X,Y,.418,.143,.011,.018,.0025)
    ramp((.506,.076,.01),'case','separate status chassis',.429,.139,.050,.064,.017,.0038,3)
    lcd(.506,.075,.175,.357,.235,74)
    # Main monitor is untouched; the small LCD is a scaled copy of the
    # existing switched texture and never takes a second render request.
    label('switcher identity','badge03',(.506,.021,.0626),.310,.020,.1007)
    logset(-.666,.390,.003)
    for j in range(3):
        x=.503+(j-1)*.096
        housing((x,.126,.071),'metal','console retaining clip',X,Y,.036,.021,.007,.003,.0016,1)
    # Coiled internal umbilical falls under the shelf footprint.
    tube('cable','keypad harness',[(-.287,.144,.033),(-.285,.162,.035),(-.268,.182,.031),(-.270,.241,.017),(-.278,.299,.008),(-.303,.343,.006)],.0075,10)
def food(id):
    # Wing's existing monitor covers X ±.802 from Y .018.  A negative
    # variant flange leaves a gap to the large live-screen housing.
    x=1.107
    for side in (-1,1):
        for dy in (.041,.230):foot(x+side*.159,dy,z=.001)
    ramp((x,.148,.0076),'case','fixed-feed chassis',.438,.269,.048,.084,.019,.005,3)
    ramp((x,.148,.031),'face','fixed-feed faceplate',.423,.253,.027,.063,.018,.004,2)
    lcd(x,.191,.187,.353,.234,73.5)
    for side in (-1,1):
        screw(x+side*.185,.050,.062)
        screw(x+side*.189,.226,.083)
    labels=['A','B'] if id==1 else ['C']
    for j,slot in enumerate(labels):
        key(x+(j-(len(labels)-1)*.5)*.112,.047,.066,slot,.076,.046,.112)
    label('hold at this station','legend2',(x,.030,.0600),.246,.014,.14229)
    label('local desk legend','badgeFood',(x,.087,.069),.277,.036,.134)
    # Replace the bare mic stick on the opposite end, improve housing and
    # foam grip; the mounting coordinates stay behind the original collider.
    x=-1.096
    for dx in (-.139,.139):
        for dy in (.058,.221):foot(x+dx,dy,z=.001)
    ramp((x,.143,.0074),'case','paging microphone base',.374,.226,.033,.051,.022,.004,3)
    ramp((x,.143,.018),'face','bead-blasted mic cradle',.356,.210,.025,.047,.020,.003,2)
    label('local paging unit','mic',(x,.066,.050),.258,.031,.104)
    rocker((x-.095,.115,.051),.069,.047,'CALL')
    rocker((x+.086,.115,.051),.049,.036,'MONITOR','key')
    tube('metal','threaded collar',[(x,.162,.055),(x,.162,.064),(x,.162,.068)],[.028,.027,.022],16)
    shifts=[(0,0,.064),(-.001,0,.079),(-.008,.003,.122),(-.016,.006,.171),(-.024,.005,.221),(-.025,-.002,.267),(-.023,-.018,.307),(-.015,-.046,.338),(.003,-.083,.359)]
    tube('rubber','flexible microphone gooseneck',[(x+a,.162+d,z) for a,d,z in shifts],.012,12)
    for k in range(18):
        a=.090+k*.010
        y=.165+.004*sin(k*pi/18)
        dx=-.001-.024*sin(k*pi/37)
        tube('case','gooseneck rib',[(x+dx,y,a),(x+dx,y,a+.0038)],.0135,9)
    tube('metal','mic ferrule',[(x+.002,.083,.355),(x+.014,.067,.365),(x+.015,.064,.366)],[.016,.020,.020],12)
    tube('foam','real windsock',[(x+.010,.068,.366),(x+.023,.044,.377),(x+.036,.027,.381),(x+.043,.018,.387)],[.018,.028,.031,.023],16)
    tube('cable','paging lead',[(x-.116,.234,.032),(x-.136,.257,.032),(x-.147,.289,.023),(x-.144,.338,.012),(x-.137,.398,.006)],.0063,9)
def material(name,s):
    m=bpy.data.materials.new(name)
    m.use_nodes=True
    tree=m.node_tree
    pr=tree.nodes.get('Principled BSDF')
    def image(asset,raw=None):
        node=tree.nodes.new('ShaderNodeTexImage')
        path=D2/(asset+'.png')
        i=bpy.data.images.load(str(path),check_existing=True)
        if raw:i.colorspace_settings.name='Non-Color'
        if A.blend:
            i.filepath=bpy.path.relpath(str(path),start=str(A.blend.resolve()))
        node.image=i
        return node
    if s=='body':
        color=image('SeriCctvBody');m.diffuse_color=(.101,.127,.112,1)
        tree.links.new(color.outputs['Color'],pr.inputs['Base Color'])
        normal=image('SeriCctvNormal',True);nu=tree.nodes.new('ShaderNodeNormalMap')
        nu.inputs['Strength'].default_value=.30
        tree.links.new(normal.outputs['Color'],nu.inputs['Color'])
        tree.links.new(nu.outputs['Normal'],pr.inputs['Normal'])
        dat=image('SeriCctvFinish',True);dat.image.alpha_mode='CHANNEL_PACKED'
        split=tree.nodes.new('ShaderNodeSeparateColor')
        tree.links.new(dat.outputs['Color'],split.inputs[0])
        tree.links.new(split.outputs[0],pr.inputs['Metallic'])
        inv=tree.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1.0
        tree.links.new(dat.outputs['Alpha'],inv.inputs[1]);tree.links.new(inv.outputs[0],pr.inputs['Roughness'])
        em=image('SeriCctvInk')
        tree.links.new(em.outputs['Color'],pr.inputs['Emission Color']);pr.inputs['Emission Strength'].default_value=.70
    elif s=='digits':
        tx=image('SeriCctvDigits')
        uv=tree.nodes.new("ShaderNodeTexCoord");vo=tree.nodes.new("ShaderNodeVectorMath");vo.operation='MULTIPLY_ADD'
        vo.inputs[1].default_value=(1,38/512,1);vo.inputs[2].default_value=(0,(512-1-40*4-38)/512,0)
        tree.links.new(uv.outputs['UV'],vo.inputs[0]);tree.links.new(vo.outputs['Vector'],tx.inputs['Vector'])
        tree.links.new(tx.outputs['Color'],pr.inputs['Base Color']);tree.links.new(tx.outputs['Color'],pr.inputs['Emission Color'])
        pr.inputs['Emission Strength'].default_value=.85;pr.inputs['Roughness'].default_value=.58
    else:
        # Studio stand-in only. Full Unity provides its existing frame.
        pr.inputs['Base Color'].default_value=(.015,.053,.036,1)
        pr.inputs['Emission Color'].default_value=(.023,.078,.044,1)
        pr.inputs['Emission Strength'].default_value=.55;pr.inputs['Roughness'].default_value=.56
    return m
def mesh(name,sh,collection,variant):
    assert len(sh.faces)==len(sh.uv)
    me=bpy.data.meshes.new(name)
    me.from_pydata(sh.v,[],sh.faces)
    assert not me.validate(verbose=True),name
    me.update()
    uv=me.uv_layers.new(name='UVMap')
    for p,t in zip(me.polygons,sh.uv):
        for ix,(u,v) in zip(p.loop_indices,t):
            assert 0<=u<=1 and 0<=v<=1
            uv.data[ix].uv=(u,v)
    bm=bmesh.new();bm.from_mesh(me);bm.faces.ensure_lookup_table()
    # Disconnected volume solids may be reoriented. Leave open text and LCD
    # plates authored: Blender's generic recalc can flip isolated quads,
    # invisible in its double-faced preview but culled in Unity.
    open_quad_faces={first for _,_,vn,first,fn in sh.names if vn==4 and fn==1}
    closed=[f for f in bm.faces if f.index not in open_quad_faces]
    if closed:bmesh.ops.recalc_face_normals(bm,faces=closed)
    bm.normal_update()
    holder='SC_Shell'==name
    if not holder:assert all(f.normal.y<-.95 and f.normal.z>.22 for f in bm.faces)
    assert all(f.calc_area()>1e-9 for f in bm.faces)
    for e in bm.edges:e.smooth=(e.is_manifold and e.calc_face_angle()<1.01)
    for f in bm.faces:f.smooth=True
    bmesh.ops.triangulate(bm,faces=list(bm.faces),quad_method='BEAUTY',ngon_method='BEAUTY')
    assert all(f.calc_area()>1e-10 for f in bm.faces)
    nm=sum(not e.is_manifold for e in bm.edges)
    bm.to_mesh(me);bm.free();me.update()
    obj=bpy.data.objects.new(name,me);collection.objects.link(obj)
    s={'SC_Shell':'body','SC_Lcd':'lcd','SC_Digits':'digits'}[name]
    me.materials.append(material('GS_'+s+'_'+variant,s))
    bpy.context.view_layer.objects.active=obj;obj.select_set(True)
    if name=='SC_Shell':
        w=obj.modifiers.new('Molded body normals','WEIGHTED_NORMAL');w.keep_sharp=True;w.weight=55
        bpy.ops.object.modifier_apply(modifier=w.name)
    me=obj.data
    meshStats=dict(name=name,faces=len(me.polygons),verts=len(me.vertices),openEdges=nm,parts=len(sh.names))
    return obj,meshStats
def author(v):
    global body,live,digits
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene
    scene.unit_settings.system='METRIC';scene.unit_settings.scale_length=1.;bpy.context.preferences.filepaths.save_version=0
    group=bpy.data.collections.new('SERILINK / '+v);scene.collection.children.link(group)
    body,live,digits=Shape(),Shape(),Shape()
    if v=='03':trayprimary()
    else:food(int(v[-1]))
    out=[mesh(n,sh,group,v) for n,sh in (('SC_Shell',body),('SC_Lcd',live),('SC_Digits',digits))]
    fn=D2/('SeriCctv'+v+'.fbx')
    tr=sum(x[1]['faces'] for x in out)
    assert tr<(14000 if v=='03' else 9000)
    lo=[min(q[i] for q in body.v)for i in range(3)]
    hi=[max(q[i] for q in body.v)for i in range(3)]
    assert lo[2]>=-.002 and hi[2]<=.435 and lo[1]>=-.060 and hi[1]<.57,(lo,hi)
    lim=.864 if v=='03' else 1.42
    assert max(-lo[0],hi[0])<lim,(lo,hi)
    bpy.ops.export_scene.fbx(filepath=str(fn),axis_forward='-Z',axis_up='Y',
      apply_scale_options='FBX_SCALE_UNITS',apply_unit_scale=True,global_scale=1,
      bake_space_transform=False,path_mode='STRIP',use_selection=True,object_types={'MESH'},
      mesh_smooth_type='OFF',use_tspace=False,add_leaf_bones=False,bake_anim=False,use_custom_props=False,embed_textures=False)
    if A.blend:
        A.blend.mkdir(exist_ok=True,parents=True)
        bpy.ops.wm.save_as_mainfile(filepath=str((A.blend/f'SeriCctv{v}.blend').resolve()),compress=True)
    print('MODEL',v,tr,fn.stat().st_size,'bounds',lo,hi,flush=True)
    return dict(triangles=tr,min=lo,max=hi,details=[rec for _,rec in out])
sel=[A.variant] if A.variant else ['03','Food1','Food2']
res={v:author(v) for v in sel}
if A.proof:
    A.proof.mkdir(exist_ok=True,parents=True)
    (A.proof/'geometry.json').write_text(json.dumps(res,indent=2))
