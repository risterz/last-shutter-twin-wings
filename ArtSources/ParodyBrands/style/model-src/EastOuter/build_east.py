"""Editable mall product collection, Blender 5.3. Origin is at display-floor centre.
Run blender --background --factory-startup --python this_file.py
Coordinates in authoring functions: horizontal screen-right, up, toward aisle.
The Unity export flips X and winding and rotates Blender's Z-up to Unity Y-up.
"""
from pathlib import Path
import bpy, math, struct, hashlib, json, os
from math import pi,sin,cos
from mathutils import Vector
ROOT=Path(__file__).resolve().parent
PROJECT=ROOT.parents[2]
OUT=PROJECT/'Assets'/'Resources'/'ShopStock'/'EastOuter'
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.unit_settings.system='METRIC'
sc.unit_settings.scale_length=1
sc.render.engine='BLENDER_WORKBENCH'
sc.display.shading.light='STUDIO'
sc.display.shading.color_type='MATERIAL'
sc.display.shading.show_shadows=True
sc.display.shading.show_cavity=True
sc.display.shading.cavity_type='WORLD'
sc.display.shading.cavity_ridge_factor=1.35
sc.display.shading.cavity_valley_factor=1.1
sc.display.shading.show_specular_highlight=True
sc.display.shading.background_type='WORLD'
sc.world=bpy.data.worlds.new('Nocturne')
sc.world.color=(.034,.045,.063)
sc.view_settings.view_transform='Standard'
sc.render.resolution_x=1500
sc.render.resolution_y=845
sc.render.resolution_percentage=100
sc.render.image_settings.file_format='PNG'
sc.render.image_settings.color_mode='RGB'
sc.display.render_aa='8'
V=Vector
def up(v): return (v[0],-v[2],v[1])
def lin(c):
    return tuple((((int(c[i:i+2],16)/255+.055)/1.055)**2.4) for i in (0,2,4))+(1.,)
def meta(p):
    f=Path(str(p)+'.meta')
    if not f.exists(): f.write_text('fileFormatVersion: 2\nguid: '+hashlib.md5(('mall-stock-eo-'+p.name).encode()).hexdigest()+'\nTextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
def shop(name):
    global parts,store,col
    parts=[];store=name
    col=bpy.data.collections.new('Stock / '+store);sc.collection.children.link(col)
def part(name,metal=.08,gloss=.42,em=.18):
    global active
    active={'name':name, 'v':[], 'f':[], 'm':[], 's':[], 'finish':(metal,gloss,em)}
    parts.append(active)
def face(verts,c,ref=None,smooth=False):
    v=[V(p) for p in verts]
    n=(v[1]-v[0]).cross(v[2]-v[0])
    if n.length_squared<1e-19:return
    if ref is not None and (sum(v,V())/len(v)-V(ref)).dot(n)<0:v.reverse()
    i=len(active['v'])
    active['v'].extend([up(p) for p in v]);active['f'].append(tuple(range(i,i+len(v))))
    active['m'].append(c);active['s'].append(smooth)
def join(a,b,c,ref=None,smooth=False):
    n=len(a)
    for i in range(n):
        j=(i+1)%n;face([a[i],a[j],b[j],b[i]],c,ref,smooth)
def solid(rings,c,at,cap=True,smooth=False):
    for i in range(1,len(rings)):join(rings[i-1],rings[i],c,at,smooth)
    if cap:
        face(rings[0],c,at);face(rings[-1],c,at)
def roundpoly(w,h,r,n=3):
    a,b=w/2,h/2
    if r<=0:return [(-a,-b),(a,-b),(a,b),(-a,b)]
    r=min(r,a*.999,b*.999)
    return [(sx*(a-r)+r*cos((j+i/n)*pi/2),sy*(b-r)+r*sin((j+i/n)*pi/2)) for j,(sx,sy) in enumerate([(1,1),(-1,1),(-1,-1),(1,-1)]) for i in range(n+1)]
def pad(x,y,z,w,h,d,c,r=0,b=0,flat=False,n=2):
    at=(x,y,z);a=w;t=d if flat else h;dep=h if flat else d
    b=min(b,dep*.42,a*.16,t*.16)
    rings=[]
    for v,bb in ([(-dep/2,b),(-dep/2+b,0),(dep/2-b,0),(dep/2,b)] if b>0 else [(-dep/2,0),(dep/2,0)]):
        pts=roundpoly(a-2*bb,t-2*bb,max(r-bb,.0001) if r else 0,n)
        rings.append([(x+i,y+v,z+j) if flat else (x+i,y+j,z+v) for i,j in pts])
    solid(rings,c,at)
def drum(x,y,z,rr,h,c,N=16,front=False,b=0):
    at=(x,y,z);steps=[(-h/2,rr),(h/2,rr)] if not b else [(-h/2,rr-b),(-h/2+b,rr),(h/2-b,rr),(h/2,rr-b)]
    solid([[(x+r*cos(a*2*pi/N),y+r*sin(a*2*pi/N),z+d) if front else (x+r*cos(a*2*pi/N),y+d,z+r*sin(a*2*pi/N)) for a in range(N)] for d,r in steps],c,at,smooth=True)
def ball(x,y,z,w,h,d,c,N=10,D=6):
    at=(x,y,z); rings=[]
    for t in range(1,D):
        v=pi*t/D
        rings.append([(x+w*.5*sin(v)*cos(a*2*pi/N),y+h*.5*cos(v),z+d*.5*sin(v)*sin(a*2*pi/N)) for a in range(N)])
    solid(rings,c,at,False,True)
    for s in [-1,1]:
        ring=rings[0 if s==1 else -1]
        for i in range(N): face([(x,y+s*h/2,z),ring[i],ring[(i+1)%N]],c,at,True)
def pipe(points,r,c,N=6,ends=True):
    v=list(map(V,points));rings=[]
    base=(v[-1]-v[0]).normalized()
    axis=V((0,0,1)) if abs(base.z)<.91 else V((0,1,0))
    for i,p in enumerate(v):
        t=(v[min(len(v)-1,i+1)]-v[max(0,i-1)]).normalized();u=t.cross(axis).normalized()
        if not u.length:u=t.cross(V((1,0,0))).normalized()
        w=t.cross(u)
        rings.append([p+r*(cos(j*2*pi/N)*u+sin(j*2*pi/N)*w) for j in range(N)])
    for i in range(1,len(rings)):join(rings[i-1],rings[i],c,(v[i]+v[i-1])/2,True)
    if ends:face(rings[0],c,v[1]);face(rings[-1],c,v[-2])
def plate(points,z,c,slant=0.):
    face([(x,y,z+slant*y) for x,y in points],c,(0,1,z-1))
def top(x,y,z,w,d,c):
    face([(x+i,y,z+j) for i,j in roundpoly(w,d,0)],c,(x,y-1,z))
def arc2(x,y,z,r,start,end,t,c,N=16):
    v=[(x+cos(start+i*(end-start)/N)*r,y+sin(start+i*(end-start)/N)*r,z) for i in range(N+1)]
    pipe(v,t,c,5)
def screen(x,y,z,w,h,colors):
    # Abstract hand-drawn ribbons inside the active area; straight on +Z.
    pad(x,y,z,w,h,.001,colors[0],min(w,h)*.084,n=3)
    for k in range(3):
        a,b=colors[k+1],k*.13
        pts=[]
        for i in range(13):
            q=i/12; px=x+w*(q-.5)*.98
            py=y+h*(.22*sin(3.8*q+k*.60 +.4)-.13+b)
            pts.append((px,py))
        for i in range(12):
            a0,b0=pts[i];a1,b1=pts[i+1]
            h0=.023+.028*(1+sin(i*.4+k));h1=.023+.028*(1+sin((i+1)*.4+k))
            plate([(a0,b0),(a1,b1),(a1,b1+h*h1),(a0,b0+h*h0)],z+.00064+k*.00015,a)
def finish():
    groups=[]; stats={};bounds=[[],[],[]]
    for i,p in enumerate(parts):
        geo=bpy.data.meshes.new(p['name'])
        geo.from_pydata(p['v'],[],p['f']);geo.update()
        obj=bpy.data.objects.new(p['name'],geo);col.objects.link(obj)
        cs=list(dict.fromkeys(p['m']))
        for c in cs:
            mat=bpy.data.materials.get(store+' / '+c)
            if not mat:
                mat=bpy.data.materials.new(store+' / '+c);mat.diffuse_color=lin(c);mat.metallic=p['finish'][0];mat.roughness=1-p['finish'][1]
            geo.materials.append(mat)
        for poly,c,soft in zip(geo.polygons,p['m'],p['s']):poly.material_index=cs.index(c);poly.use_smooth=soft
        # Weld matching positions and smooth at shallow angles only, preserving hems and seams.
        import bmesh
        bm=bmesh.new();bm.from_mesh(geo);bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.000008)
        for edge in bm.edges:
            if len(edge.link_faces)!=2 or edge.calc_face_angle(2.)>.74:edge.smooth=False
        bm.to_mesh(geo);bm.free()
        geo.update();geo.calc_loop_triangles()
        vs={}; idx=[]
        for tri in geo.loop_triangles:
            c=cs[tri.material_index]
            for k in [0,2,1]:
                co=geo.vertices[tri.vertices[k]].co
                x,y,z=co
                n=geo.corner_normals[tri.loops[k]].vector
                pt=(-x,z,-y); normal=(-n.x,n.z,-n.y)
                for a,dim in zip(bounds,pt):a.append(dim)
                v=struct.pack('<hhhbbbB',*(round(t*18000) for t in pt),*(round(t*127) for t in normal),cs.index(c))
                if v not in vs: vs[v]=len(vs)
                idx.append(vs[v])
        assert len(cs)<255 and len(vs)<65535 and len(idx)%3==0 and len(idx)>0
        nb=p['name'].encode('ascii')
        groups.append(struct.pack('<B',len(nb))+nb+struct.pack('<fffB',*p['finish'],len(cs))+b''.join(bytes.fromhex(c) for c in cs)+struct.pack('<HI',len(vs),len(idx))+b''.join(vs.keys())+struct.pack('<%dH'%len(idx),*idx))
        stats[p['name']]=len(idx)//3
    bn=[(round(min(a),5),round(max(a),5)) for a in bounds]
    print('STOCK_EAST_OUTER',store,sum(stats.values()),bn,stats,flush=True)
    assert all(min(a)>=lo-.00001 and max(a)<=hi+.00001 for a,(lo,hi) in zip(bounds,[(-1.6,1.6),(.07,1.68),(-.4,.4)]))
    f=OUT/(store+'.bytes'); f.write_bytes(b'EOS2'+struct.pack('<B',len(groups))+b''.join(groups));meta(f)
    for co in bpy.data.collections: co.hide_render=co!=col
    if '--proof' in __import__('sys').argv:
        cam=bpy.data.objects.new('Proof camera',bpy.data.cameras.new('Proof camera')); sc.collection.objects.link(cam)
        cam.location=(.38,-4.55,2.0 if store!='Hm' else 1.4)
        cam.rotation_euler=(V((0,0,.92))-cam.location).to_track_quat('-Z','Y').to_euler()
        cam.data.type='ORTHO';cam.data.ortho_scale=3.45;sc.camera=cam
        sc.render.filepath=str(ROOT/(store+'-proof.png'));bpy.ops.render.render(write_still=True)
        bpy.data.objects.remove(cam,do_unlink=True)
    for co in bpy.data.collections:co.hide_render=False
    for obj in col.objects:obj.location.x={'Machines':-3.5,'Hm':0,'Xiaomi':3.5}[store]
silver='b9c8d1';cream='f2efe5';dark='141a23';ink='080e1b';ivory='efeee6';orange='a766a4';chrome='798995'
def table(c1,c2,c3,b):
    part('Fixture - '+b,.1,.41,.11)
    pad(0,.125,0,2.75,.10,.52,c1,.035,.008,True)
    pad(0,.514,0,2.62,.71,.48,c2,.06,.015,True)
    pad(0,.852,0,2.81,.022,.565,c3,.032,0,True)
    pad(0,.898,0,2.97,.072,.64,c1,.048,.009,True)
    for i in [-1,0,1]:
        pad(i*.842,.508,.242,.824,.597,.022,c1,.015,n=2)
        pad(i*.842,.749,.255,.178,.012,.016,c3,.004)
    return .934
def pedestal(x,y,z,w,h,d,c,trim):
    pad(x,y+h*.5,z,w,h,d,c,.035,.006,True)
    pad(x,y+h-.021,z,w+.003,.009,d+.003,trim,.035,0,True)

aurora=('202057','d55aff','ffd4c5','75c4f7')
orchid=('152164','6060d4','c279ff','91e6df')
coral=('3d1147','d84864','ff9369','ffda84')
def laptop(x,y,z,shell,pattern):
    # Display enclosure, single hinge, 60 physical black keys and palm-rest trackpad.
    pad(x,y+.011,z,.474,.022,.313,shell,.024,.004,True)
    pad(x,y+.025,z-.031,.417,.008,.16,'343b4b',.009,.002,True)
    for row in range(5):
        for i in range(12):
            px=x+(i-5.5)*.0329
            pad(px,y+.03,z-.093+.029*row,.030,.006,.024,ink)
            top(px-.003,y+.0333,z-.095+.029*row,.008,.004,'b8bec8')
    pad(x,y+.023,z+.095,.176,.003,.092,chrome,.009,flat=True)
    pad(x,y+.025,z+.095,.17,.002,.087,shell,.008,flat=True)
    pipe([(x-.18,y+.036,z-.136),(x+.18,y+.036,z-.136)],.011,chrome,10)
    pad(x,y+.177,z-.14,.474,.294,.015,shell,.023,.003,n=3)
    pad(x,y+.177,z-.132,.462,.282,.004,ink,.019)
    screen(x,y+.18,z-.129,.45,.26,pattern)
    pad(x,y+.309,z-.127,.055,.014,.002,ink,.006)
    for i in range(9):pad(x+(i-4)*.019,y+.071,z-.127,.015,.014,.002,['df5c51','339aff','5bc592','ffa55c','dde1fc'][i%5],.002,n=1)
def smart(x,y,z,w,h,shell,pattern,cutout=True,rear=False):
    d=.017
    pad(x,y+h/2,z,w,h,d,shell,w*.15,.003,n=3)
    if not rear:
        pad(x,y+h/2,z+.009,w-.007,h-.007,.003,ink,w*.13,n=3)
        screen(x,y+h/2,z+.011,w-.015,h-.015,pattern)
        if cutout:pad(x,y+h-.019,z+.013,w*.26,h*.028,.002,ink,.004,n=3)
        else:drum(x,y+h-.017,z+.013,.004,.002,ink,12,True)
        pad(x,y+.018,z+.013,w*.32,.002,.001,'febfbe')
    else:
        pad(x-w*.19,y+h-w*.32,z+.014,w*.58,w*.55,.012,shell,w*.1,.001)
        for u,v in [(-.31,.19),(-.31,.43),(-.07,.31)]:
            drum(x+w*u,y+h-w*v,z+.023,.014,.009,'434d59',14,True,.002)
            drum(x+w*u,y+h-w*v,z+.028,.010,.004,ink,14,True)
            drum(x+w*u-.002,y+h-w*v+.001,z+.0305,.004,.001,'4b6c8c',10,True)
        drum(x-w*.075,y+h-w*.14,z+.022,.006,.002,'fff6d3',10,True)
    for a in [-1,1]:
        pad(x+a*w*.502,y+h*.64,z,.004,.022,.007,'636977')
def pedestal_clip(x,y,z,c):
    pad(x,y+.006,z,.155,.012,.116,c,.021,.003,True)
    pad(x,y+.071,z-.026,.047,.127,.02,c,.005,.001)
    pad(x,y+.044,z,.114,.014,.047,c,.004)
def machines():
    shop('Machines')
    q=table('c0cfc1','335459','b07757','Microprocessor service bench')
    # Etched chip-cat on the service desk: die, pins, folded ears and sleeping muzzle.
    part('Fixture - Sleeping chip enamel',.24,.52,.23)
    def processor(x,y,z,w):
        def cord(points,r,c):pipe([(x+u*w,y+v*w,z+w*.063) for u,v in points],r*w,c,6)
        pad(x,y,z,w*.9,w*.91,w*.065,'24505b',w*.13,.0004)
        pad(x,y,z+w*.039,w*.73,w*.73,w*.015,'cae1cf',w*.08)
        for u in [-.23,0,.23]:
            for sign in [-1,1]:
                pad(x+u*w,y+sign*w*.47,z,w*.035,w*.14,w*.044,'926b50')
                pad(x+sign*w*.47,y+u*w,z,w*.14,w*.035,w*.044,'926b50')
        cord([(-.26,-.02),(-.23,.10),(-.20,.23),(-.09,.16),(.04,.15),(.13,.21),(.12,.10),(.17,.035),(.13,-.04),(.04,-.10),(-.06,-.08)],.022,'24505b')
        cord([(-.25,-.02),(-.23,-.12),(-.13,-.19),(.03,-.21),(.18,-.17),(.25,-.08),(.26,.02),(.23,.08)],.021,'24505b')
        cord([(-.165,.043),(-.12,.02)],.014,'24505b')
        cord([(-.006,.027),(.026,.05)],.014,'24505b')
        drum(x-.064*w,y-.009*w,z+w*.072,w*.019,w*.009,'c86d4e',8,True)
    processor(0,.507,.265,.24)
    processor(.80,.506,.265,.094)
    part('Product - Aluminium notebook and keyboard',.38,.67,.22)
    laptop(-.99,q,-.019,'c4d0de',aurora)
    part('Product - Titanium phones and triple cameras',.31,.66,.23)
    pedestal(-.318,q,-.032,.561,.14,.35,ivory,chrome)
    for i in range(3):
        a=-.318+(i-1)*.17
        pedestal_clip(a,q+.14,-.034,silver)
        smart(a,q+.19,-.035,.129,.252,['cfb384','aaadaf','8ba8c2'][i],(orchid,aurora,coral)[i],True,i==1)
    part('Product - Tablet with magnetic stylus',.26,.6,.24)
    x=.309;z=-.04
    pad(x,q+.018,z,.356,.036,.205,silver,.024,.004,True)
    pad(x,q+.145,z-.046,.09,.245,.06,silver,.012,.002)
    pad(x,q+.231,z,.391,.298,.025,'424b5d',.024,.003,n=3)
    screen(x,q+.231,z+.013,.363,.269,coral)
    pipe([(x+.202,q+.13,z),(x+.202,q+.336,z)],.007,'e5e8e7',12)
    drum(x,q+.374,z+.014,.003,.004,ink,10,True)
    for j in range(7):pad(x+(j-3)*.027,q+.118,z+.015,.021,.02,.002,['e8eadf','f56053','36a7d7','5fb370'][j%4],.004,n=1)
    part('Product - Open earbuds case and in-ear buds',.07,.69,.22)
    pedestal(.76,q,.03,.335,.092,.35,'eaeef1','9696a0')
    x=.76; y=q+.092
    pad(x,y+.046,.045,.174,.092,.092,'fffdf3',.035,.013,True,n=3)
    pad(x,y+.091,.045,.149,.009,.075,'afbbc8',.024,.002,True)
    pad(x,y+.127,-.003,.171,.071,.027,'f6f7f5',.028,.006,n=3)
    pad(x,y+.127,.013,.15,.053,.012,'d3dce0',.025,.003)
    for sign in [-1,1]:
        ball(x+.039*sign,y+.132,.065,.054,.045,.049,'fefaf1',12,6)
        pipe([(x+.039*sign,y+.127,.063),(x+.029*sign,y+.088,.053)],.009,ivory,8)
        ball(x+.026*sign,y+.139,.084,.018,.014,.01,'222f3a',8,4)
    drum(x,y+.057,.092,.004,.002,'4dcda2',10,True)
    part('Product - Smartwatch with loop band',.28,.73,.24)
    x=1.15; y=q+.076
    pedestal(x,q,.01,.32,.076,.31,'b6bbc2','666d78')
    pad(x,y+.062,-.057,.028,.124,.046,chrome,.005,.002)
    for i in range(28):
        a=i*pi/14;b=(i+1)*pi/14
        def edge(a,t,rad):return x+t,y+.13+rad*cos(a),.005+rad*sin(a)
        for offset in [-.041,.041]:
            face([edge(a,offset,.118),edge(b,offset,.118),edge(b,offset,.108),edge(a,offset,.108)],'774730',(x,y+.13,0))
        face([edge(a,-.041,.118),edge(a,.041,.118),edge(b,.041,.118),edge(b,-.041,.118)],'9c603e',(x,y+.13,0),True)
        face([edge(a,-.041,.108),edge(b,-.041,.108),edge(b,.041,.108),edge(a,.041,.108)],'563427')
    pad(x,y+.131,.125,.127,.142,.034,silver,.032,.007,n=3)
    pad(x,y+.131,.144,.114,.132,.006,'141922',.025,.001,n=3)
    for i,c in enumerate(['fa3a71','d1f13a','31cde5']):arc2(x,y+.132,.15,.047-i*.011,-1.18+i*.8,4.45,.0039,c,15)
    drum(x+.07,y+.157,.137,.011,.015,chrome,12,True)
    finish()

def boutique():
    shop('Hm')
    gold='c99072';coal='402638';tan='c38571';oat='e4ebc5';seam='ead2ad'
    part('Fixture - Brass rail and oak plinth',.29,.41,.13)
    pad(0,.12,0,2.995,.09,.59,coal,.025,.008,True)
    pad(0,.174,0,3.044,.033,.608,tan,.028,.004,True)
    for s in [-1,1]:
        drum(s*1.44,.919,-.055,.018,1.478,gold,12)
        drum(s*1.44,.216,-.055,.048,.05,coal,12,b=.008)
        drum(s*1.44,1.62,-.055,.026,.067,coal,12,b=.004)
    pipe([(-1.483,1.621,-.055),(1.483,1.621,-.055)],.015,gold,12)
    def hanger(x,clips=False):
        pts=[(x,1.497,-.055),(x,1.577,-.055)]
        pts.extend((x,1.621+.031*sin(t),-.055+.031*cos(t)) for t in [(-.44+i*.139)*pi for i in range(13)])
        pipe(pts,.0055,chrome,5)
        pipe([(x-.215,1.388,-.055),(x,1.51,-.055),(x+.215,1.388,-.055)],.013,tan,6)
        pipe([(x-.215,1.388,-.055),(x+.215,1.388,-.055)],.012,tan,6)
        if clips:
            for s in [-1,1]:pad(x+s*.164,1.37,-.039,.036,.067,.046,gold,.003)
    def fabric(x,z,profile,c,s=0,fold=.08,N=20):
        lines=[]
        for y,w,d,offset in profile:
            line=[]
            for j in range(N):
                a=j*2*pi/N
                # Pleat amplitude increases as the fabric fans away from the seam.
                r=1+fold*(.72*cos(8*a+.77*y)+.28*cos(5*a+2.9*y))
                line.append((x+w*cos(a)*(.87+.13*r)+offset*s,y+.004*sin(3*a+y),z+d*sin(a)*r))
            lines.append(line)
        for i in range(1,len(profile)):
            y,w,d,o=profile[i];py,_,_,po=profile[i-1]
            join(lines[i-1],lines[i],c,(x+s*(o+po)/2,(y+py)/2,z),True)
        face(lines[0],c,(x+s*profile[0][-1],profile[0][0]-.05,z))
        face(lines[-1],c,(x+s*profile[-1][-1],profile[-1][0]+.05,z))
        return lines
    def band(x,z,y,w,d,h,c,offset=0):
        fabric(x,z,[(y,w,d,0),(y-h,w,d,0)],c,fold=.04,N=16)
    def topwear(x,c,trim,kind):
        hanger(x)
        z=-.045
        start=[(1.459,.069,.043,0),(1.422,.161,.071,0),(1.371,.21,.08,0),(1.286,.201,.089,0)]
        if kind=='dress':
            profile=start+[(1.159,.139,.07,0),(1.075,.163,.081,0),(.933,.203,.099,0),(.572,.28,.127,0),(.5,.304,.141,0)]
            fabric(x,z,profile,c,fold=.22,N=32)
            band(x,z,1.191,.155,.085,.056,trim)
            pad(x,1.161,.047,.049,.045,.008,gold,.007)
            pad(x,1.161,.052,.034,.032,.003,trim,.005)
            for s in [-1,1]:
                fabric(x,z,[(1.395,.044,.053,.162),(1.349,.064,.082,.203),(1.262,.072,.082,.233)],c,s,.11,16)
                pipe([(x+s*.08,1.447,.012),(x+s*.054,1.37,.044),(x,1.317,.052)],.007,trim,5)
            plate([(x-.074,1.445),(x,1.318),(x+.074,1.445)],.05,coal)
            for j in range(12):
                a=.14+j*(pi-.28)/11
                pts=[]
                for y,w,d,_ in profile[5:]:
                    r=1+.22*(.72*cos(8*a+.77*y)+.28*cos(5*a+2.9*y))
                    pts.append((x+w*cos(a)*(.87+.13*r),y,z+d*sin(a)*r+.002))
                pipe(pts,.0025,trim,4)
            return
        jacket=kind=='jacket'
        profile=start+[(1.137,.183,.08,0),(.974,.199,.087,0),(.863 if jacket else .797,.211,.097,0)]
        fabric(x,z,profile,c,fold=.067,N=24)
        low=profile[-1][0]
        band(x,z,low+.041,.216,.105,.047,trim)
        for s in [-1,1]:
            mid=.264 if jacket else .259
            fabric(x,z,[(1.393,.049,.057,.16),(1.336,.074,.078,.201),(1.113,.062,.069,.248),(.996,.057,.064,.257),(.837,.047,.049,mid)],c,s,.1,16)
            band(x+s*mid,z,.864,.053,.056,.055,trim)
            # Raised lapels or contrast rib trim over a recessed undershirt.
            if jacket:
                plate([(x+s*.075,1.464),(x+s*.156,1.36),(x+s*.095,1.338),(x+s*.132,1.296),(x,1.128)],.061,trim)
                pipe([(x+s*.075,1.464,.063),(x+s*.153,1.36,.063),(x+s*.095,1.338,.063)],.0026,seam,4)
                pipe([(x+s*.148,.983,.049),(x+s*.063,.956,.055)],.011,trim,6)
            else:
                pipe([(x+s*.079,1.447,.022),(x+s*.062,1.344,.057),(x,1.217,.062)],.012,trim,6)
                pad(x+s*.119,.986,.034,.098,.116,.014,trim,.01)
                pad(x+s*.119,.978,.044,.085,.092,.007,c,.012)
                for off in [.173,.15]:
                    pipe([(x+s*off,1.308,.016),(x+s*off,1.147,.011),(x+s*off,1.053,.018)],.003,trim,4)
        plate([(x-.07,1.455),(x,1.142 if jacket else 1.218),(x+.07,1.455)],.058,ivory if jacket else coal)
        y0=1.136 if jacket else 1.224
        pipe([(x,y0,.057),(x,low,.065)],.011,trim,6)
        for i in range(4 if jacket else 5):drum(x,y0-.047-.068*i,.07,.011,.009,gold if jacket else coal,10,True)
        if jacket:
            pad(x-.107,1.211,.046,.076,.013,.013,trim,.004)
            pad(x-.113,1.226,.045,.048,.02,.012,ivory,.004)
    part('Product - Belted pleated dress',.02,.23,.2)
    topwear(-1.032,'8c2642','e6908e','dress')
    part('Product - Tailored twill blazer',.025,.28,.19)
    topwear(-.343,'495767','26303f','jacket')
    part('Product - Cable-knit cardigan',.01,.17,.17)
    topwear(.348,'eed2ad','b46d49','cardigan')
    part('Product - Straight denim jeans',.025,.27,.2)
    x=1.018;z=-.055;hanger(x,True)
    fabric(x,z,[(1.36,.185,.059,0),(1.267,.216,.07,0),(1.149,.207,.06,0)],'476891',fold=.06)
    band(x,z,1.362,.191,.065,.052,'2b4669')
    for s in [-1,1]:
        fabric(x,z,[(1.19,.103,.057,.104),(1.001,.099,.064,.11),(.809,.09,.05,.119),(.528,.088,.047,.124),(.409,.091,.05,.128)],'436791',s,.157,16)
        band(x+.128*s,z,.439,.094,.057,.048,'88a3b2')
        pipe([(x+.183*s,1.326,-.02),(x+.199*s,1.1,-.024),(x+.203*s,.761,-.022),(x+.211*s,.434,-.026)],.003,seam,4)
        pipe([(x+.103*s,1.313,.011),(x+.125*s,1.269,.009),(x+.189*s,1.235,-.016)],.004,seam,5)
        for i in [1,2]:pad(x+s*.073*i,1.332,.003,.019,.065,.021,'3d5578',.002)
    pipe([(x,1.317,.019),(x,1.208,.019),(x-.023,1.17,.018)],.003,seam,5)
    drum(x,1.334,.017,.012,.01,'d7b073',10,True)
    part('Product - Leather satchel and shoulder strap',.16,.39,.18)
    x=-.352
    pad(x,.333,.094,.429,.287,.17,'763d2a',.04,.015,n=3)
    pad(x,.402,.18,.431,.155,.036,'ae6445',.036,.008,n=3)
    for s in [-1,1]:
        pad(x+.13*s,.362,.205,.042,.165,.017,'5c3424',.008)
        pad(x+.13*s,.32,.221,.051,.043,.015,gold,.009)
        pad(x+.13*s,.32,.23,.032,.023,.01,'8e5433',.004)
    pipe([(x-.119,.482,.094),(x-.096,.558,.094),(x-.064,.58,.094),(x+.064,.58,.094),(x+.096,.558,.094),(x+.119,.482,.094)],.013,'5c3424',8)
    part('Product - Folded striped knits',.02,.23,.17)
    for i,c in enumerate(['533434','708872','f3ece2','c56e58']):
        xx=.35+.009*sin(i*3)
        pad(xx,.228+i*.075,.067,.435,.074,.298,c,.033,.015,n=2)
        for t in [-1,1]:
            pad(xx+.16*t,.228+i*.075,.218,.015,.055,.007,'efe3c5' if i!=2 else '708872',.003,n=1)
        pad(xx,.228+i*.075,.219,.051,.029,.005,'f8f3e7',.003,n=1)
        pad(xx,.228+i*.075,.223,.026,.006,.002,'502c40')
    part('Fixture - Swing tags and size labels',.03,.22,.16)
    for sx,sy in [(-1.032,1.179),(-.343,1.125),(.348,1.231),(1.018,1.33)]:
        pipe([(sx,sy,.037),(sx+.018,sy-.004,.078),(sx+.045,sy-.047,.105)],.0018,gold,4)
        pad(sx+.045,sy-.081,.105,.049,.09,.004,ivory,.003,n=1)
        drum(sx+.045,sy-.042,.109,.004,.002,coal,7,True)
        # A two-piece swing ticket on each garment, not the old red word-strip.
        plate([(sx+.028,sy-.063),(sx+.038,sy-.051),(sx+.060,sy-.059),(sx+.052,sy-.083),(sx+.025,sy-.075)],.1094,'502c40')
        plate([(sx+.034,sy-.072),(sx+.045,sy-.063),(sx+.061,sy-.071),(sx+.053,sy-.092),(sx+.032,sy-.084)],.1107,'dc9c83')
        for j in range(6):pad(sx+.03+.006*j,sy-.106,.109,.0025 if j%2 else .0035,.015,.002,coal)
    finish()

def xiaomi():
    shop('Xiaomi')
    snow='f7f6f3';ceramic='ebebee';slate='424956';teal='3d9293';mi=('402841','bd76a7','edd0b4','a8a6d9')
    q=table('e4cfdf','5f435d','b38ca1','Layered handset demo bench')
    def badge(x,y,z,w):
        # Original cut-enamel wireless onion. Old MI characters and square removed.
        egg=[]
        for xx,yy in [(0,-.40),(-.19,-.37),(-.33,-.26),(-.386,-.12),(-.37,.025),(-.29,.14),(-.15,.245),(-.05,.327),(-.017,.382),(.04,.287),(.16,.21),(.29,.12),(.365,-.004),(.383,-.109),(.34,-.238),(.233,-.352)]:egg.append((x+xx*w,y+yy*w))
        plate(egg,z+w*.039,'edaecc')
        for sign in (-1,1):
            pipe([(x+sign*xx*w,y+yy*w,z+w*.044) for xx,yy in [(.02,.247),(.098,.114),(.151,-.008),(.153,-.129),(.099,-.245),(.032,-.318)]],.017*w,'56324e',5)
        for rad,dy in [(.31,.242),(.42,.248)]:
            arc2(x,y+dy*w,z+w*.045,w*rad,.29*math.pi,.71*math.pi,w*.016,'f8d9bc',12)
    badge(0,.506,.263,.229)
    part('Product - Camera flagship phones',.24,.67,.23)
    x=-1.074
    pedestal(x,q,0,.53,.147,.371,ceramic,orange)
    for i in [-1,1]:
        a=x+.115*i;y=q+.197
        pedestal_clip(a,q+.147,.012,silver)
        if i==1:
            smart(a,y,.012,.14,.284,'77adab',mi,False)
        else:
            pad(a,y+.142,.012,.14,.284,.02,'334045',.017,.003,n=3)
            for side in [-1,1]:pad(a+side*.07,y+.178,.012,.003,.039,.01,chrome)
            for j in range(3):
                drum(a,y+.211,.026+j*.006,.062-j*.004,.007,[silver,'b7a073',ink][j],22,True,.001)
            for u,v in [(-1,-1),(-1,1),(1,-1),(1,1)]:
                drum(a+u*.024,y+.211+v*.024,.043,.017,.005,slate,10,True)
                drum(a+u*.024,y+.211+v*.024,.046,.014,.003,ink,10,True)
                drum(a+u*.024-.003,y+.211+v*.024+.003,.048,.006,.001,'5782b1',10,True)
            pad(a+.045,y+.274,.023,.022,.007,.004,'fbf0c6',.003,n=2)
            for j in range(5):pad(a-.046,y+.025+.008*j,.023,.01,.004,.002,ceramic)
    part('Product - Fabric Bluetooth speaker',.07,.37,.18)
    x=-.526;y=q+.039
    pedestal(x,q,-.016,.384,.039,.391,slate,orange)
    drum(x,y+.019,0,.112,.038,dark,24,b=.006)
    drum(x,y+.169,0,.125,.294,'455a68',24,b=.012)
    drum(x,y+.318,0,.12,.017,orange,24,b=.003)
    drum(x,y+.332,0,.119,.023,dark,24,b=.005)
    # Sculpted grille: raised alternating knit flutes over the dark mesh.
    for i in range(18):
        a=(i+.5)*pi/18
        pts=[(x+.125*cos(a+.026*(k%2)),y+.049+k*.058,.125*sin(a+.026*(k%2))) for k in range(5)]
        pipe(pts,.003,'78909e' if i%2 else '627b8b',4,False)
    for k in range(3):drum(x+.051*(k-1),y+.347,0,.014,.009,chrome,10)
    badge(x,y+.158,.131,.061)
    part('Product - Robot vacuum and lidar turret',.08,.58,.2)
    x=.028;y=q
    for i in [-1,1]:pad(x+i*.168,y+.018,.005,.052,.036,.151,dark,.012,.003,True)
    drum(x,y+.052,0,.244,.048,slate,28,b=.009)
    drum(x,y+.098,0,.255,.077,ceramic,28,b=.01)
    drum(x,y+.138,0,.254,.016,slate,28)
    drum(x,y+.15,0,.253,.024,snow,28,b=.006)
    drum(x,y+.164,0,.227,.007,ceramic,28)
    pad(x,y+.1,.253,.133,.043,.009,dark,.015,.002)
    for s in [-1,1]:drum(x+s*.036,y+.1,.26,.011,.005,'5c7e8c',10,True)
    for j in range(3):
        drum(x,y+.178+.02*j,-.069,.084,.021,[snow,orange,snow][j],18,b=.004)
    pad(x,y+.173,.112,.09,.011,.041,slate,.014,0,True)
    for s in [-1,1]:drum(x+s*.022,y+.179,.112,.01,.004,ceramic,10)
    # Side brush sticks beyond the bumper.
    for j in range(5):
        a=j*2*pi/5
        pipe([(x-.183,y+.022,.104),(x-.183+.122*cos(a),y+.009,.104+.122*sin(a))],.006,'454954',5)
    part('Product - Pan and tilt indoor camera',.07,.63,.22)
    x=.591;y=q+.115
    pedestal(x,q,0,.432,.115,.403,ceramic,orange)
    drum(x,y+.03,0,.111,.06,ceramic,24,b=.008)
    drum(x,y+.065,0,.107,.011,slate,24)
    drum(x,y+.092,0,.112,.048,ceramic,24,b=.008)
    ball(x,y+.196,.0,.281,.279,.267,snow,20,11)
    ball(x,y+.202,.104,.186,.244,.088,dark,16,9)
    for j,(r,c) in enumerate([(.053,slate),(.045,ink),(.028,'173554'),(.018,ink)]):
        drum(x,y+.223,.145+j*.005,r,.011,c,16,True,.002)
    drum(x-.01,y+.239,.168,.006,.002,'9bdde6',10,True)
    drum(x,y+.139,.142,.006,.004,'58d8e5',10,True)
    part('Product - Capsule fitness bands',.18,.63,.22)
    x=1.089;y=q+.083
    pedestal(x,q,0,.458,.083,.354,slate,orange)
    for sign,c in [(-1,teal),(1,'ea7542')]:
        cx=x+.093*sign
        pad(cx,y+.099,-.041,.029,.198,.031,chrome,.005,.002)
        # Extruded rubber strap and matching keeper around a display mandrel.
        loops=[]
        for i in range(18):
            a=i*pi/9
            loops.append([(cx+t,y+.157+(r+.048)*sin(a),.002+r*cos(a)) for t,r in [(-.037,.105),(.037,.105),(.037,.094),(-.037,.094)]])
        for i,u in enumerate(loops):
            v=loops[(i+1)%18]; join(u,v,c,sum(map(V,u+v),V())/8,True)
        pad(cx,y+.159,.107,.093,.196,.035,c,.046,.005,n=4)
        pad(cx,y+.159,.124,.079,.18,.011,ink,.038,.003,n=4)
        arc2(cx,y+.19,.131,.025,-1.41,3.71,.004,'59e3cd' if sign<0 else 'ff8140',14)
        for k in range(3):pad(cx-.003*k,y+.141-k*.012,.131,.044-.007*k,.005,.002,[silver,orange,teal][k])
    finish()

machines()
boutique()
xiaomi()
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        area.spaces.active.shading.color_type='MATERIAL'
        region=area.spaces.active.region_3d
        region.view_perspective='ORTHO'
        region.view_location=(0,0,.92)
        region.view_distance=6.8
        region.view_rotation=V((-.08,1,-.2)).to_track_quat('-Z','Y')
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'EastOuter.blend'),compress=True)
