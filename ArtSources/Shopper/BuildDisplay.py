"""No. 04 / The closing shift / Oxblood. Blender 4.3 source.
Run: blender -b -t 2 --factory-startup --python-exit-code 1 -P ArtSources/Shopper/BuildDisplay.py
Coordinates below match the game skeleton in metres: X right, Y up, Z forward.
Geometry is converted to Blender Z-up as it is written. No external media.
"""
import bpy, math, sys, random
from pathlib import Path
from mathutils import Matrix,Vector,Euler
from math import sin,cos,acos,exp,pi,sqrt,atan2
from collections import defaultdict
HERE=Path(__file__).resolve().parent
OUT=HERE.parent
sys.path.insert(0,str(HERE))
rng=random.Random(419092)
rnd=rng.uniform
tau=2*pi
clamp=lambda x,a=0,b=1:max(a,min(b,x))
fade=lambda x:clamp(x)**2*(3-2*clamp(x))
gauss=lambda x:exp(-x*x)
def c8(h):
    vals=[int(h[i:i+2],16)/255 for i in (0,2,4)]
    return tuple((x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4) for x in vals)
def tint(col,v):return tuple(clamp(x*v) for x in col)
def colmix(a,b,t):return tuple(i+(j-i)*t for i,j in zip(a,b))
def bx(v):return (v[0],-v[2],v[1])
B=Matrix(((1,0,0),(0,0,-1),(0,1,0)))
def br(angles):
    x,y,z=angles
    return B@(Matrix.Rotation(x,3,'X')@Matrix.Rotation(y,3,'Y')@Matrix.Rotation(z,3,'Z'))@B.transposed()
bpy.ops.wm.read_factory_settings(use_empty=True)
S=bpy.context.scene
S.render.film_transparent=False
S.world=bpy.data.worlds.new('Light leaking under shutter')
S.world.use_nodes=True
S.world.node_tree.nodes.get('Background').inputs['Color'].default_value=(.008,.013,.021,1)
S.world.node_tree.nodes.get('Background').inputs['Strength'].default_value=.28
S.unit_settings.system='METRIC'
S.render.engine='CYCLES'
S.render.resolution_percentage=100
S.render.image_settings.file_format='PNG'
S.render.image_settings.color_mode='RGB'
S.render.image_settings.color_depth='8'
S.cycles.use_denoising=False
S.cycles.max_bounces=2
S.cycles.sample_clamp_indirect=1.55
S.cycles.use_light_tree=True
# The normal and albedo passes steer a two-pixel, edge-preserving film filter.
# These open native compositor nodes work even in builds without OpenImageDenoise.
S.use_nodes=True
S.view_layers[0].use_pass_diffuse_color=True
S.view_layers[0].use_pass_normal=True
N=S.node_tree.nodes; L=S.node_tree.links
base=N.get('Render Layers');base.location=(-710,200)
comp=N.get('Composite');comp.location=(460,200)
guide=N.new('CompositorNodeMixRGB');guide.blend_type='MIX';guide.inputs[0].default_value=.20;guide.location=(-441,25)
L.new(base.outputs['DiffCol'],guide.inputs[1])
L.new(base.outputs['Normal'],guide.inputs[2])
f=N.new('CompositorNodeBilateralblur');f.location=(-171,220)
f.iterations=1;f.sigma_color=.08;f.sigma_space=2.
L.new(base.outputs['Image'],f.inputs['Image']);L.new(guide.outputs[0],f.inputs['Determinator'])
grain=N.new('CompositorNodeMixRGB');grain.inputs[0].default_value=.90;grain.location=(120,200)
L.new(base.outputs['Image'],grain.inputs[1]);L.new(f.outputs[0],grain.inputs[2])
L.new(grain.outputs[0],comp.inputs[0])
S.cycles.samples=12
S.cycles.adaptive_threshold=.07
S.cycles.use_adaptive_sampling=True
S.view_settings.view_transform='AgX'
S.view_settings.look='AgX - Medium High Contrast'
S.render.threads_mode='FIXED'
S.render.threads=2
S.render.resolution_x=1080
S.render.resolution_y=1320
S.render.filepath='//No04-portrait.png'
bpy.context.preferences.filepaths.save_version=0
parts=defaultdict(list)
pool={}
def mesh(k,typ,vs,fs,cols,flat=False,hi=False):
    key=(k,typ,flat,hi)
    if key not in pool:pool[key]=[[],[],[]]
    V,F,C=pool[key];n=len(V);V.extend(map(bx,vs));F.extend([tuple(n+j for j in f) for f in fs])
    if isinstance(cols,str):cols=c8(cols)
    if isinstance(cols[0],(int,float)):cols=[cols]*len(vs)
    C.extend(cols)
def fur(a,b,t):return a+(b-a)*t
def sample(nodes,t):
    a=nodes[0]
    if t<=a[0]:return a[1:]
    for i,b in enumerate(nodes[1:]):
        if t<=b[0]:
            l=nodes[max(0,i-1)];r=nodes[min(len(nodes)-1,i+2)];u=(t-a[0])/(b[0]-a[0]);w=b[0]-a[0]
            return [v+(o-v)*(u*u*(3-2*u))+(o-p)*w/(b[0]-l[0])*u*(1-u)**2+(q-v)*w/(r[0]-a[0])*(u*u*(u-1)) for v,o,p,q in zip(a[1:],b[1:],l[1:],r[1:])]
        a=b
    return a[1:]
def loft(k,typ,rows,n,paint,mod=None,caps=True):
    vs=[];fs=[];cols=[]
    if rows[0][0]>rows[-1][0]:rows=rows[::-1]
    for i,row in enumerate(rows):
        y,w,d,z,x=tuple(row)+(0,)*(5-len(row))
        for j in range(n):
            a=tau*j/n
            p=(x+w*sin(a),y,z+d*cos(a))
            if mod:p=mod(p,a,i)
            vs.append(p);cols.append(paint(p,a,i) if callable(paint) else paint)
            if i:
                u=(i-1)*n+j;v=(i-1)*n+(j+1)%n
                fs.append((u,v,v+n,u+n))
    if caps:
        fs.append(tuple(reversed(range(n))));fs.append(tuple(range(len(vs)-n,len(vs))))
    if isinstance(paint,str):cols=c8(paint)
    mesh(k,typ,vs,fs,cols)
def bulb(k,typ,p,r,col,n=10,m=6,tilt=(0,0,0),hi=False):
    rot=Euler(tilt,'XYZ').to_matrix()
    def f(a,b):
        point=Vector((r[0]*sin(a)*cos(b),r[1]*sin(b),r[2]*cos(a)*cos(b)))
        return tuple(Vector(p)+rot@point)
    vs=[];fs=[]
    for i in range(m+1):
        b=(i/m-.5)*pi*.999
        for j in range(n):
            vs.append(f(j*tau/n,b))
            if i>0:
                q=(i-1)*n+j;d=(i-1)*n+(j+1)%n;fs.append((q,d,d+n,q+n))
    mesh(k,typ,vs,fs,col,hi=hi)
def strip(k,typ,path,rad,col,n=6,hi=False):
    vs=[];fs=[];colors=[];path=[Vector(p) for p in path]
    st=None
    for i,p in enumerate(path):
        v=(path[min(len(path)-1,i+1)]-path[max(0,i-1)]).normalized()
        if st is None:st=v.orthogonal().normalized()
        st=(st-v*v.dot(st)).normalized()
        side=v.cross(st).normalized()
        w=rad if isinstance(rad,(float,int)) else rad[i];a,b=(w,w) if isinstance(w,(float,int)) else w
        for j in range(n):
            t=tau*j/n
            vs.append(tuple(p+a*st*cos(t)+b*side*sin(t)))
            colors.append(tint(c8(col) if isinstance(col,str) else col,.825+.175*cos(t)*cos(t)))
            if i>0:
                q=(i-1)*n+j;d=(i-1)*n+(j+1)%n;fs.append((q,d,d+n,q+n))
    fs.extend([tuple(reversed(range(n))),tuple(range(len(vs)-n,len(vs)))])
    mesh(k,typ,vs,fs,colors,hi=hi)
def box(k,typ,p,size,col,tilt=(0,0,0)):
    rot=Euler(tilt,'XYZ').to_matrix()
    vs=[tuple(Vector(p)+rot@Vector((sx*size[0]*.5,sy*size[1]*.5,sz*size[2]*.5))) for (sx,sy,sz) in ((-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),(-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1))]
    mesh(k,typ,vs,[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],col,True)
def swatch(k,typ,pts,col):
    mesh(k,typ,pts,[tuple(range(len(pts)))],col,True)
ivory='d3cdbf'; ash='4c4b44'; ink='080809'; seam='171a1a'; brass='a07b43'
head='head';jaw='jaw'; bell='throat'; hair='hair'; lap='jacket'; body='hips'
# The front is a continuous sculpted mask with embedded eye wells, nasolabial
# recesses, a raised nasal bridge and an asymmetric stretched-lip silhouette.
ring=[(.022,.081,.073,.038),(.035,.091,.095,.027),(.066,.105,.113,.014),(.087,.119,.123,.009),(.112,.13,.13,.006),(.140,.13,.13,.005),(.164,.133,.137,.003),(.185,.135,.143,.001),(.226,.131,.145,-.004),(.260,.113,.129,-.009),(.286,.082,.093,-.012),(.305,.048,.063,-.012),(.314,.003,.004,-.013)]
def carving(x,y):
    u=abs(x); s=1 if x>0 else -1
    ax=(u-.055)/.039;ay=(y-.142-s*.003-.009*ax)/(.0285-s*.0009)
    d=math.sqrt(ax*ax+ay*ay)
    cheek=.014*gauss((u-.077)/.035)*gauss((y-.100)/.021)
    bone=.008*gauss((u-.089)/.029)*gauss((y-.136)/.037)
    under=-.009*gauss((y-.068)/.03)*gauss((u-.075)/.018)
    eye=-.037*exp(-d*d*1.6)-.009*gauss(d-.33)
    browY=.178+.009*ax-.007*ax*ax
    brow=(.013+.002*s)*gauss((y-browY)/.013)*gauss(ax*.8)
    eyeRim=.0031*gauss((d-1.03)/.12)
    nose=(.019*gauss((y-.117)/.049)+.033*gauss((y-.085)/.013))*gauss(x/.0133)
    wing=.018*gauss((u-.014)/.009)*gauss((y-.078)/.008)
    pore=-.010*gauss((u-.011)/.0047)*gauss((y-.074)/.0032)
    fold=-.004*gauss((u-.015-.58*(.092-y))/.004)*gauss((y-.062)/.025)
    sept=.006*gauss(x/.004)*gauss((y-.069)/.008)
    furrow=.0023*gauss((u-.008)/.004)*gauss((y-.055)/.009)
    lip=.011*gauss((y-.042-.012*(u/.073)**2)/.006)*gauss(x/.06)
    upper=.009*gauss((y-.056)/.022)*gauss(x/.05)
    return cheek+bone+under+eye+brow+eyeRim+nose+wing+pore+fold+sept+furrow+lip+upper
def plane(x,y):
    w,d,z=sample(ring,y);return z+d*sqrt(max(0,1-(x/w)**2))+carving(x,y)
def texture(p,a,i):
    x,y,z=p
    u=abs(x);s=1 if x>0 else -1
    if z<.045:return tint(c8('8a816f'),.88+.09*sin(50*x))
    ax=(u-.055)/.039;ay=(y-.142-s*.003-.009*ax)/(.0285-s*.0009)
    d=sqrt(ax*ax+ay*ay)
    dirt=.13*gauss((u-.073)/.026)*gauss((y-.076)/.026)+.16*gauss((u-.11)/.021)
    edge=.27*exp(-max(0,abs(d-.9))/.23)
    drip=0.
    for j in range(4):
        bot=[.032,.07,.045,.082][j]+s*.01
        axis=.033+.014*j+sin(y*70+j*7+s*6)*.002
        drip+=.64*gauss((u-axis)/(.0035+j*.0006))*clamp((y-bot)/.032)*clamp((.144-y)/.024)
    dirt+=.56*gauss((u-.014)/.009)*gauss((y-.074)/.005)+.24*gauss((y-.19)/.007)*gauss((u-.058)/.03)
    dust=(sin(x*56+y*137)+sin(x*423+y*217)+cos(x*211-y*323)+sin(x*937+y*601))*.03
    c=tint(c8('d2c8b0'),clamp(.98+ dust-dirt-drip-edge,.06,1.09))
    c=colmix(c,c8('342e2b'),.42*gauss((d-.96)/.17))
    return colmix(c,c8('0a0909'),fade((1.025-d)*3))
def face_mod(p,a,i):
    x,y,z=p; front=fade((cos(a)-.04)/.32)
    lower=.0065+.018*(abs(x)/.097)**2
    y+=lower*front*gauss((y-.022)/.026)
    return x,y,z+carving(x,y)*front
ys=[.022,.026,.031]+[.034+i*.00325 for i in range(51)]+[.202,.209,.216,.224,.232,.24,.248,.257,.267,.277,.287,.296,.303,.31,.314]
loft(head,'glaze',[(y,*sample(ring,y)) for y in ys],92,texture,face_mod)
# Socket liners, shadowed artificial wet eyes, brass iris collars and lids.
for s in (-1,1):
    cx=s*.055;cy=.142+s*.003;cz=.102
    bulb(head,'sockets',(cx,cy,cz),(.031,.026,.019),'100e0c',20,10,(0,.27*s,.22*s))
    bulb(head,'iris',(cx,cy,.1206),(.0105,.0115,.0033),'615736',12,6)
    bulb(head,'sockets',(cx,cy,.1233),(.0072,.0084,.0025),'0d0d0d',12,5)
    bulb(head,'glaze',(s*.131,.117,-.01),(.017,.034,.021),'a39582',12,6)
    bulb(head,'metal',(s*.141,.11,.002),(.008,.015,.012),'574431')
    for r,col,sz in [(1.01,'332921',.00155),(1.125,'756352',.00088)]:
        p=[];rr=[]
        for i in range(33):
            t=i*tau/32
            x=cx+r*.039*cos(t);y=cy+r*.0285*sin(t)+s*.008*cos(t)
            p.append((x,y,plane(x,y)+.00072));rr.append(sz*(1.1+cos(2*t)*.18))
        strip(head,'glaze',p,rr,col,4)
    for k in range(2):
        start=.0123+k*.002
        x=s*start;y=.074
        bulb(head,'sockets',(x,y,plane(x,y)+.00065),(.0045,.0028,.0019),'191513',10,4,(.05,s*.12,s*.03))
    # A set of irregular flux marks follows the slowly leaking ceramic stains.
    for j in range(5):
        path=[];weights=[]
        base=.033+.011*j+.003*s
        bottom=.041+rnd(.002,.045)
        for i in range(12):
            t=i/11;y=.122+(bottom-.122)*t;x=s*(base+.003*sin(7*t+j*4+s*.2)+.0015*sin(10*t+j))
            path.append((x,y,plane(x,y)+.0005));weights.append((.0015+.0007*sin(7*t+j*5))*(1-.8*t))
        strip(head,'tear',path,weights,'3a2c22' if j%2 else '1c1d1d',4)
    # Patinated ceramic sockets and broken brow paint.
    pts=[];rad=[]
    for i in range(14):
        u=i/13; x=s*(.021+.087*u);y=.178+.017*sin(u*pi)+.004*(u+s*.35)
        pts.append((x,y,plane(x,y)+.0008));rad.append(.0035*(1-.75*u))
    strip(head,'glaze',pts,rad,'6b5a50',5)
# Etched fractures branch and wrap over actual 3D contours.
def fault(pts,start=.00115,brightness='2b2724'):
    trail=[];rr=[]
    for j,(a,b) in enumerate(zip(pts[:-1],pts[1:])):
        steps=max(3,int(math.dist(a,b)/.0033))
        for i in range(steps):
            t=i/steps;intensity=sin(t*pi)
            x=a[0]+t*(b[0]-a[0])+rnd(-.001,.001)*intensity
            y=a[1]+t*(b[1]-a[1])+rnd(-.00096,.00096)*intensity
            trail.append((x,y,plane(x,y)+.00036));rr.append(start*(1-.78*(j+t)/(len(pts)-1))*rnd(.8,1.3))
    strip(head,'glaze',trail,rr,brightness,4)
fault([(-.047,.166),(-.051,.188),(-.071,.21),(-.067,.218),(-.09,.232),(-.089,.245)],.00152)
fault([(-.065,.201),(-.045,.211),(-.024,.21),(-.012,.228),(.008,.234),(.02,.266)],.001)
fault([(-.024,.21),(-.025,.196),(-.013,.189),(-.008,.172)],.00082)
fault([(.023,.153),(.041,.184),(.034,.213),(.048,.219),(.056,.236),(.087,.253)])
fault([(.036,.205),(.064,.196),(.082,.211),(.10,.217)],.00094)
fault([(.078,.134),(.089,.107),(.084,.091),(.097,.089),(.105,.073)])
fault([(-.027,.129),(-.036,.108),(-.026,.093),(-.033,.077),(-.022,.058)],.00092)
fault([(-.047,.043),(-.078,.072),(-.099,.063)],.00125)
# Eroded, dark-painted lips; individual porcelain tooth crowns lie behind them.
lip=[];rl=[]
for j in range(41):
    x=(j-20)*.0042;y=.038+.021*(x/.082)**2+(sin(129*x)+sin(209*x))*.0009
    lip.append((x,y,plane(x,y)+.0011));rl.append(.0038-.0016*abs(x/.082))
strip(head,'glaze',lip,rl,'4e2b27',6)
def tooth(k,x,y,z,h,w,angle,flip,colour):
    def shape(p,a,i):
        xx,yy,zz=p
        return (x+xx*cos(angle)+zz*sin(angle)+.09*yy, y+(-yy if flip else yy),z+zz*cos(angle)-xx*sin(angle))
    rows=[(-.51*h,.24*w,.0028),(-.465*h,.43*w,.0038),(-.28*h,.485*w,.005),(0,.52*w,.006),(.29*h,.44*w,.0057),(.52*h,.35*w,.0047)]
    if flip:
        rows=[(-y,w,d) for y,w,d in rows[::-1]]
        flip=False
    loft(k,'teeth',rows,8,lambda p,a,i:tint(c8(colour),(.66+.29*sin(pi*i/6))*(.91+.09*cos(a))),shape)
for j in range(-6,7):
    if j==-4:continue
    x=j*.0114;t=abs(j/6)
    y0=.040+.018*t*t;z0=.138-.031*t*t
    h=rnd(.016,.022)+(.009 if j in (-3,4) else 0)
    tooth(head,x,y0-.5*h,z0,h,.0114*(1.04-.15*t),x*11,False,'cdb58d' if j in [-3,-2,5] else 'ded3b9')
# Retractable lower plate. Its dark pleated interior stretches on the rig.
loft(jaw,'glaze',[(.006,.083,.064,.027),(-.003,.087,.076,.023),(-.014,.085,.085,.021),(-.027,.078,.082,.019),(-.043,.06,.075,.023),(-.053,.042,.06,.023),(-.061,.014,.034,.028)],32,lambda p,a,i:tint(c8('b6a891'),.69+.28*cos(a)+.08*sin(i)))
for j in range(-5,6):
    if j==2:continue
    x=j*.0121;t=abs(j/5);h=rnd(.013,.019);tooth(jaw,x,-.014+.5*h+.01*t*t,.105-.026*t*t,h,.0107,j*.11,True,'cfbc9e')
strip(jaw,'glaze',[(.083*sin(i*pi/24-pi/2),-.012+.021*sin(i*pi/24-pi/2)**2,.025+.083*cos(i*pi/24-pi/2)) for i in range(25)],.0043,'402723')
loft(bell,'sockets',[(.011,.052,.03,.035),(.001,.076,.061,.024),(-.016,.084,.079,.02),(-.038,.078,.076,.015),(-.063,.058,.056,.017),(-.069,.027,.021,.014)],20,'090707')
for s in [-1,1]:
    for j in range(5):
        strip(bell,'patina',[(s*(.048+j*.007+.004*sin(i*2+j)),.004-.0066*i,.078-.004*j+.007*sin(i+j*.5)) for i in range(9)],.0018,'5a4942' if j!=1 else 'a58755',4)
    bulb(head,'metal',(s*.099,.054,.055),(.009,.009,.008),'b18b50')
# Hair is built in two articulated sections under a parted crown. The model has
# actual locks rather than alpha planes; the finer fibres are exported too.
for s in (-1,1):
    k='locksL' if s<0 else 'locksR'
    # Salt-stained streak running from the temple into the independently
    # hinged side locks. Unequal lengths expose the shattered right hinge.
    def fibre(q,index,palette):
        ash=['b4ab9b','786f61','928b81','514d49','c4bba7']
        return ash[index%5] if (s<0 and .12<=q<=.37) or (s>0 and .57<=q<=.69) else palette[index%len(palette)]
    for j in range(17):
        q=j/16
        # Sweep around the cranium from the centre part.
        p=[];rad=[]
        for i in range(14):
            u=i/13;t=u*pi*.5
            x=s*(.003+.151*sin(t))-.008+.0045*sin(3.6*u+j)
            y=.334-.114*(1-cos(t))-.022*q-.007*cos(2*j+.4)
            z=(.125-.256*q)*(.34+.66*sin(t*1.5))+.037*sin(t+j*.02)-.013
            p.append((x,y,z));rad.append((.024-.005*abs(.5-q))*(.76+.3*sin(u*pi)))
        p+=[(s*.147,.162,.129-.284*q),(s*.162,.045,.13-.275*q),(s*.166,-.052-rnd(.005,.12),.135-.276*q)]
        rad.extend([.018,.014,.001])
        strip(hair,'hair',p,rad,fibre(q,j,['191717','25211e','120f0e','1c1b1b']),6)
    for j in range(15):
        q=j/14
        L=.406+.153*rnd(.1,1)+(.151 if s<0 else -.143)+.067*cos(j*3)
        p=[];rad=[]
        for i in range(14):
            u=i/13
            x=s*(.011+.049*u+.014*sin(6.1*u+q*12)+.022*sin(j*1.5)*u+.037*sin(2.7*u)**2+.029*sin(8*u)*u)
            y=.013-L*u
            z=.092-.257*q+.023*sin(u*7.5+j*.77)+.052*u+.052*sin(j*4)*u*u
            width=(.019+.008*sin(j+4))*(1-.38*u)*max(.06,1-u**6)
            p.append((x,y,z));rad.append((width,width*.68))
        strip(k,'hair',p,rad,fibre(q,j,['171614','241f1c','211e1d','121312']),6)
        for fine in range(6):
            n=rnd(-.018,.018);m=rnd(-.018,.018)
            sub=[(x+n+.003*sin(i*1.63+fine)+.014*sin(i*.57+fine)*i/14,y+.003*cos(i+fine),z+m+.004*sin(i*1.14+fine)+.011*cos(i*.83+fine)*i/14) for i,(x,y,z) in enumerate(p)]
            r=[(.00053+.00016*sin(i+fine))*(1-.93*(i/13)**2) for i in range(14)]
            strip(k,'hair',sub,r,['3a322a','171712','2e2823'][fine%3],3,hi=fine>=1)
    for j in range(9):
        h=.10-.021*j*s
        p=[];rad=[]
        for i in range(18):
            u=i/17
            x=-.019+s*(.011*j+.127*sin(.75*pi*u)*(.82+j*.024))
            y=.325-u*(.205+.017*j+.012*s)
            z=.06+.084*sin(pi*u)-.017*j*.57+.026*sin(u*4+j*.065)+.047*u
            p.append((x,y,z));rad.append((.006-.002*cos(j))*(1-u*.92))
        strip(hair,'hair',p,rad,['231f1b','181613','312c28'][j%3],5)
for j in range(7):
    x0=rnd(-.066,-.035)
    p=[];rad=[]
    for i in range(22):
        u=i/21
        p.append((x0+.113*u+.008*sin(u*8+j*.56),.321-(.207-.01*j)*u,.068+.084*min(1,u*3.65)+.014*sin(4.1*u+j*.16)+.024*u*u))
        rad.append(.00085*(1-u*.86))
    strip(hair,'hair',p,rad,['221c1b','171616','2b2923'][j%3],4)
# Back shell of the wig: no see-through gap at the profile.
loft(hair,'hair',[(.332,.023,.032,-.031),(.312,.096,.097,-.036),(.26,.132,.126,-.045),(.18,.15,.1,-.076),(.05,.146,.071,-.101),(-.08,.13,.048,-.105),(-.22,.14,.019,-.092)],22,'141515')
# Matted nape trails over the back shell instead of a straight-edged bob.
for j in range(17):
    q=j/16; path=[];widths=[]
    for i in range(10):
        u=i/9; bend=.031*sin(7*u+4*q)*u
        path.append((.267*(q-.5)-.021*u+bend,.25-u*(.49+.091*sin(j*6.7)+.087*(1-q)), -.149-.04*sin(pi*u)+.024*cos(2.1*u+j*.19)-.066*u**3))
        widths.append(.017*(1-.97*u**3))
    strip(hair,'hair',path,widths,['231c19','15130f','312923','433d35','161512'][j%5] if j not in (4,5,6) else ['685f54','a0988a','746b5c'][j-4],5)
# Bias-cut, faded oxblood twill staff jacket with a pleated placket,
# real lapels, brass piping, a pin badge and a lanyard that counter-swings.
def jacket(p,a,i):
    x,y,z=p;w=.93+.078*sin(a*13+.4*i)+.06*sin(a*22-.1*i)+.08*cos(y*26)+.04*cos(119*x)
    dust=.25*gauss((x+.146)/.098)*gauss((y-.341)/.073)+.3*gauss((x-.102)/.1)*gauss((y-.17)/.075)
    return tint(c8('8b3033'),(w-dust)*clamp(1-.37*(abs(sin(a))**4),.55,1))
def drape(p,a,i):
    x,y,z=p
    q=1+.021*sin(a*15+y*12)+.013*cos(a*21-y*6.3)
    q-=.018*sin(y*99+3*a)*gauss((y-.16)/.09)
    return x*q,y,z*q
jrows=[(-.02,.127,.098,0),(0,.137,.10,0),(.039,.128,.103,0),(.12,.123,.103,.005),(.177,.135,.112,.006),(.225,.16,.125,.008),(.275,.179,.136,.015),(.328,.207,.143,.017),(.374,.217,.143,.018),(.411,.233,.132,.011),(.449,.260,.128,.003),(.481,.239,.121,0),(.507,.176,.102,0),(.528,.095,.08,.011),(.543,.057,.059,.018)]
loft(lap,'cloth',jrows,38,jacket,drape)
loft(lap,'glaze',[(.492,.075,.079,.027),(.53,.066,.064,.03),(.557,.054,.05,.039),(.609,.05,.054,.058),(.670,.061,.065,.063),(.69,.061,.067,.067)],18,'d4cbb8')
strip(lap,'glaze',[(.01,.548,.095),(.019,.56,.087),(.009,.578,.095),(.024,.598,.101),(.017,.62,.114)],.002,'463732',4)
for a,y in [(0,.57),(.005,.581),(.008,.594)]:
    loft(lap,'metal',[(y,.057,.054,.04+a),(y+.006,.057,.054,.04+a)],16,'655544')
loft(lap,'cloth',[(.47,.117,.113,.014),(.499,.107,.097,.018),(.54,.082,.081,.022),(.555,.084,.081,.022)],26,'2e1c21')
for s in (-1,1):
    def plate(pts,c):
        vs=[(s*x,y,z) for x,y,z in pts]
        if s==1:vs.reverse()
        swatch(lap,'cloth',vs,c)
        swatch(lap,'cloth',[(x,y,z-.002) for x,y,z in reversed(vs)],c)
    plate([(.012,.302,.17),(.119,.423,.136),(.091,.452,.134),(.167,.486,.089),(.077,.542,.087)],'a34840')
    plate([(.008,.329,.17),(.09,.49,.127),(.063,.533,.11),(.014,.523,.116)],'291f21')
    strip(lap,'metal',[(s*.013,.303,.172),(s*.119,.423,.137),(s*.09,.452,.137),(s*.166,.486,.091),(s*.078,.543,.088)],.0019,'917143',5)
    strip(lap,'cloth',[(s*.082,.545,.078),(s*.067,.467,.135),(s*.041,.367,.17),(s*.014,.29,.179)],[(.006,.004),(.008,.005),(.008,.005),(.006,.004)],'342523',6)
    # Tailored shoulder seam and double-stitched panel at the hip.
    strip(lap,'cloth',[(s*.207,.449,.084),(s*.176,.386,.113),(s*.119,.256,.124),(s*.088,.172,.1),(s*.092,.006,.081)],.0026,'48181c',5)
    strip(lap,'metal',[(s*.204,.454,.082),(s*.157,.489,.089),(s*.1,.506,.093)],.002,'88683e',5)
    for j in range(12):
        t=j/12
        box(lap,'cloth',(s*(.205-.044*t),.45+.033*t,.084+.005*t),(.0018,.0016,.0018),'8b826c')
for j in range(5):
    y=.256-j*.043; d=sample(jrows,y)[1]+sample(jrows,y)[2]
    bulb(lap,'metal',(-.019,y,d+.005),(.007,.007,.0038),'a9874c',8,4)
strip(lap,'cloth',[(0,.30,.166),(-.007,.254,.152),(-.007,.178,.121),(-.008,.1,.111),(-.008,.009,.101)],.0035,'371820')
box(lap,'metal',(.129,.347,.135),(.099,.037,.009),'b59967',(.01,.53,.08))
box(lap,'cloth',(.131,.348,.14),(.088,.027,.009),'271a18',(.01,.53,.08))
for s in [-1,1]:
    box(lap,'cloth',(.131,.348+s*.004,.146),(.054,.002,.0012),'beae91',(.01,.53,.08))
# Shift number: a stitched, slightly crooked linen inspection panel moulded
# over the actual back rather than an illuminated floating billboard.
def onback(x,y,z=0):
    w,d,cz=sample(jrows,y); a=pi-math.asin(clamp(x/w,-1,1))
    return drape((x,y,cz+d*cos(a)-.006-z),a,0)
def patchPoint(x,y,z=0):return onback(x-.047*y,.278+y+.055*x,z)
for row in range(6):
    for col in range(12):
        x=-.128+.256*col/12; y=-.078+.156*row/6
        swatch(lap,'cloth',[patchPoint(x+u,y+v) for u,v in ((0,0),(0,.026),(.256/12,.026),(.256/12,0))],tint(c8('d5c5a4'),.83+.033*sin(4*col+row*3)+.041*cos(6*col+row*.7)))
for y in (-.071,.071):
    strip(lap,'cloth',[patchPoint(.122*(j/10-1),y,.003) for j in range(21)],.0023,'62302a',4)
for x in (-.112,.112):
    for y in (-.054,.054):
        bulb(lap,'metal',patchPoint(x,y,.003),(.005,.005,.004),'937247',7,4)
for path in [[(-.043,.048),(-.068,.04),(-.073,.021),(-.073,-.028),(-.065,-.043),(-.043,-.047),(-.021,-.04),(-.016,-.019),(-.016,.029),(-.025,.043),(-.043,.048)],[(.058,-.048),(.058,.05),(.046,.043),(.015,-.01),(.015,-.016),(.081,-.016)]]:
    strip(lap,'cloth',[patchPoint(-x,y,.006) for x,y in path],.008,'322120',5)
# Broken brass seam down exposed left side of the spine.
for x in (-.125,.125):
    for y0,y1 in [(.045,.185),(.37,.465)]:
        strip(lap,'cloth',[onback(x*(.62+.35*t if y0<.1 else 1+.25*t),y0+(y1-y0)*t) for t in [i/8 for i in range(9)]],.0024,'4b2522',4)
# Price tag. A portrait, GS stripes, brass eyelet and individual barcode bars.
tag='badge'
box(tag,'cloth',(0,-.045,0),(.084,.119,.006),'1a2121')
box(tag,'glaze',(0,-.045,.004),(.075,.112,.003),'d2c8ab')
box(tag,'cloth',(0,-.006,.006),(.074,.021,.002),'782e24')
for j in range(19):
    box(tag,'cloth',(-.029+j*.00327,-.081,.0068),(rnd(.0007,.0024),.018,.0015),'1b2221')
box(tag,'cloth',(-.0167,-.041,.0067),(.026,.034,.0016),'414542')
bulb(tag,'glaze',(-.017,-.038,.0078),(.006,.009,.0012),'ac9f83',8,4)
for i in range(5):
    box(tag,'cloth',(.016,-.027-i*.0067,.0068),(.022+.006*cos(i),.002,.0014),'384844')
bulb(tag,'metal',(0,.008,.006),(.005,.005,.004),'c9a065')
loft(body,'cloth',[(.147,.125,.104),(.077,.137,.113),(.033,.16,.123),(-.038,.167,.117),(-.087,.153,.106),(-.14,.153,.113)],28,'282e30')
loft(body,'cloth',[(.105,.137,.11),(.14,.13,.111)],24,'191a19')
box(body,'metal',(0,.122,.114),(.064,.03,.008),'91714c')
box(body,'cloth',(0,.122,.119),(.052,.021,.003),'242928')
for j in range(15):
    a=(j-7)*.219;length=rnd(.275,.63);shade=['522027','471c24','69242a'][j%3]
    # Hem strips join at the belt; vary their lengths on a frayed diagonal.
    rows=[]
    for i in range(7):
        t=i/6; r=.129+.074*t**.5
        rows.append((.013-t*length,(.023+.016*sin(pi*t))*(1-.93*t**4),.021*(1-.76*t**3),-(r*.8+.024*sin(t*4+j*.33))*cos(a)-.06*t,.88*r*sin(a)+.007*sin(t*7+j*.6)))
    loft('tails','cloth',rows,7,shade)
for s,side in [(-1,'L'),(1,'R')]:
    a='thigh'+side;b='shin'+side;f='shoe'+side
    loft(a,'cloth',[(.021,.071,.079),(-.031,.087,.093),(-.127,.081,.093,.004),(-.225,.07,.077,.012),(-.337,.061,.062,.018),(-.432,.05,.055,.014),(-.456,.046,.045,.015)],16,'343b3d',drape)
    strip(a,'cloth',[(s*.077,-.028,.026),(s*.079,-.136,.013),(s*.061,-.302,.014),(s*.048,-.446,.012)],.0028,'191b1d')
    bulb(b,'metal',(0,0,0),(.05,.052,.05),'332e28')
    bulb(b,'metal',(s*.046,0,0),(.01,.024,.026),'896944')
    loft(b,'glaze',[(-.022,.045,.047),(-.061,.052,.059,-.005),(-.134,.063,.066,-.022),(-.215,.053,.06,-.019),(-.302,.036,.043,-.03),(-.398,.029,.031,-.034),(-.438,.032,.036,-.031)],14,'b8ae96')
    strip(b,'glaze',[(.012,-.103,.048),(.006,-.166,.044),(-.005,-.227,.034)],.0013,'383834',4)
    bulb(f,'metal',(0,.012,.004),(.034,.033,.032),'4b4134')
    loft(f,'cloth',[(-.068,.055,.117,.054),(-.055,.058,.124,.054),(-.042,.059,.119,.054),(-.02,.053,.101,.037),(-.002,.048,.079,.022),(.013,.042,.061,.008)],18,'27231e')
    loft(f,'cloth',[(-.07,.057,.122,.057),(-.06,.059,.126,.056)],18,'151413')
    box(f,'metal',(0,-.003,.101),(.066,.01,.024),'96794c')
    a='arm'+side;b='lower'+side;f='hand'+side
    if s<0:
        bulb(a,'cloth',(0,-.012,0),(.074,.077,.082),'78282b')
        loft(a,'cloth',[(.014,.07,.071),(-.046,.084,.084),(-.119,.074,.073),(-.156,.071,.067),(-.202,.068,.067),(-.218,.072,.068)],18,jacket,drape)
        loft(a,'metal',[(-.199,.072,.071),(-.208,.072,.07)],18,'ba9862')
        loft(a,'cloth',[(-.126,.078,.078),(-.151,.076,.073)],18,'cabc9d')
        loft(a,'glaze',[(-.198,.061,.056),(-.269,.053,.053,0,s*.004),(-.339,.04,.041,0,s*.009),(-.396,.035,.036,0,s*.01)],14,'d3cbbd')
    else:
        # A real missing sleeve and porcelain shoulder joint. Torn lining
        # peels away from the seam at different lengths as she reaches out.
        bulb(a,'glaze',(0,-.018,0),(.080,.084,.085),'d8cdb7',20,12)
        bulb(a,'metal',(.074,-.017,0),(.011,.035,.035),'5e4632',12,8)
        bulb(a,'glaze',(.082,-.017,0),(.006,.025,.025),'342923',12,6)
        bulb(a,'metal',(.087,-.017,0),(.006,.012,.012),'b58e5f',10,5)
        armrows=[(-.042,.057,.059),(-.098,.068,.066),(-.171,.062,.061),(-.226,.057,.058),(-.269,.053,.053),(-.339,.04,.041),(-.396,.035,.036)]
        loft(a,'glaze',armrows,20,lambda p,t,i:tint(c8('ded5bf'),.83+.08*sin(17*t+i)+.09*sin(t*4.3-2*i)))
        for j in range(9):
            t=pi+.40+j*.30
            def flap(h,r,o=0):return (r*sin(t+o),h,r*cos(t+o))
            swatch(a,'cloth',[flap(.047,.069,-.18),flap(.05,.074,.18),flap(-.036,.09,.17),flap(-.081-.085*abs(sin(j*7)),.084,.074),flap(-.056,.086,-.17)],['7d262e','8e3932','442625'][j%3])
        for i in range(2):
            loft(a,'metal',[(-.089-.011*i,.069,.068),(-.095-.011*i,.07,.069)],20,'745940')
        for q in (0,1.6,3.02):
            path=[]
            for i,t in enumerate([.1,0,.16,.11,.29,.14,.27,.34,.25,.24,.04]):
                y=-.104-.023*i; w,d=sample(armrows[::-1],y)
                path.append(((w+.0005)*sin(q+t),y,(d+.0005)*cos(q+t)))
            strip(a,'glaze',path,[.0028*(1-.82*i/10) for i in range(11)],'45332e',4)
        strip(a,'glaze',[(.02,.043,.055),(.035,.035,.058),(.031,.015,.071),(.05,.004,.062),(.046,-.02,.07),(.039,-.036,.071),(.05,-.053,.056)],.0019,'3f302d',4)
    strip(a,'patina',[(s*.045,-.293,.01),(s*.048,-.36,.024),(s*.049,-.399,.013),(s*.028,-.42,.021)],.0024,'292621')
    bulb(b,'metal',(0,.002,0),(.041,.042,.04),'312d2b')
    bulb(b,'metal',(s*.036,0,0),(.009,.019,.019),'9f8358')
    bulb(b,'metal',(s*.044,0,0),(.005,.01,.01),'26211d',8,4)
    loft(b,'glaze',[(-.025,.036,.036),(-.063,.05,.045),(-.132,.053,.048),(-.183,.046,.043),(-.268,.034,.033),(-.376,.023,.025,.004),(-.412,.024,.024,.006)],16,'d3cdbf')
    loft(b,'metal',[(-.414,.025,.025,.004),(-.454,.018,.022,.006)],14,'41382c')
    strip(b,'glaze',[(s*.014,-.083,.043),(s*.024,-.118,.043),(s*.023,-.135,.042),(s*.035,-.141,.036),(s*.031,-.177,.029)],.0015,'4e4b45',4)
    if s<0:
        loft(b,'cloth',[(-.366,.029,.031,.004),(-.397,.029,.03,.005)],14,'643c29')
        box(b,'metal',(-.031,-.381,.006),(.008,.026,.025),'b29868')
    loft(f,'glaze',[(.009,.021,.029,.004),(-.02,.023,.033,.004),(-.052,.026,.043,.007),(-.077,.025,.046,.007),(-.092,.016,.043,.008)],14,'d4cbb6')
    # Chips, tendon-shaped scoring and paired wrist seals, in the hand's
    # own space so that neither footfalls nor the scare can detach them.
    for j in range(3):
        z=(j-1)*.018+.007
        strip(f,'glaze',[(s*.022,-.023,z*.55),(s*.026,-.043,z*.87),(s*.023,-.067,z),(s*.018,-.085,z+.003)],.0016,'756552',4)
    for j in range(4):
        z=(j-1.5)*.0205;length=[.118,.156,.165,.137][j]
        d=(.024 if s==1 else .037)
        chain=[(0,-.073,z+.006),(s*.006,-.117,z*1.09+.009),(-s*d*.42,-.087-length*.59,z*1.17+.011),(-s*d,-.087-length*.77,z*1.27+.017),(-s*(d+.018),-.086-length,z*1.41+.022)]
        strip(f,'glaze',chain,[.0095,.0103,.009,.0078,.0054],'d4cab5',7)
        bulb(f,'metal',chain[-2],(.0085,.0085,.0085),'605342',6,3)
        strip(f,'glaze',[chain[-1],(chain[-1][0]-s*.009,chain[-1][1]-.012,chain[-1][2]+.003)],[.0055,.0002],'645640',5)
    strip(f,'glaze',[(0,-.037,.036),(-s*.023,-.073,.066),(-s*.052,-.107,.078),(-s*.073,-.123,.077)],[.017,.013,.011,.006],'b7a88c',8)

# V10 / A shop-window figure repaired several times, then left in the dark.
# Details are real opaque surfaces on the existing joint hierarchy. Each detail
# inherits a finish already present on that joint; no extra draw calls.
# Keep additions on an independent stream: undoing an adornment never changes
# the underlying crackle mask, hair silhouette or the lengths of the old skirt.
rng=random.Random(915416)
rnd=rng.uniform
def knots(n):return [i/(n-1) for i in range(n)]
def ribbon(k,finish,curve,normal,width,paint):
    # Thin tapered strips with opposing front/back visibility in the
    # double-sided display finish. Centre ridge catches moving spotlights.
    coords=[];faces=[];clrs=[]
    curve=[Vector(p) for p in curve]
    for j,p in enumerate(curve):
        n=Vector(normal[j]).normalized()
        d=(curve[min(len(curve)-1,j+1)]-curve[max(0,j-1)]).normalized()
        right=d.cross(n).normalized()
        w=width[j]
        for a in (-1,0,1):
            coords.append(tuple(p+right*(a*w)+n*((1-abs(a))*.54*w)))
            clrs.append(tint(c8(paint),(1. if a==0 else .62)))
        if j:
            b=(j-1)*3
            faces.extend([(b,b+1,b+4,b+3),(b+1,b+2,b+5,b+4)])
    mesh(k,finish,coords,faces,clrs)
# Sweep finer, uneven sections over the original dark moulded hair. Trace
# their paths over the crown and side lock control curves in local space.
for sign,key in [(-1,'locksL'),(1,'locksR')]:
    for j in range(37):
        q=(j+rnd(.1,.9))/37
        pos=[];normals=[];widths=[]
        shift=rnd(-.011,.011)
        length=rnd(.58,1.)
        for t in knots(13):
            u=t*length;v=u*pi*.5
            x=sign*(.003+.151*sin(v))-.008+.0045*sin(3.6*u+q*16)
            y=.334-.114*(1-cos(v))-.022*q-.007*cos(32*q+.4)
            z=(.125-.256*q)*(.34+.66*sin(v*1.5))+.037*sin(v+q*.32)-.013
            n=Vector((sign*sin(v),cos(v),.45-1.16*q)).normalized()
            lift=(.024-.005*abs(.5-q))*(.71+.32*sin(u*pi))+.0038*sin(6.*t+j*.9)+.0009
            pos.append(Vector((x,y,z+shift))+n*lift)
            normals.append(n)
            widths.append((.00039+.00137*sin(t*pi)**.58)*(.87+.12*sin(j)))
        ribbon('hair','hair',pos,normals,widths,rng.choice(['4a3830','2a221d','312923','221e1d','544235','382d28']))
    # Trace extra flyaways from already generated lock centrelines. Rigid
    # parent rotations remain untouched; the cords sway with their own side.
    vtx=pool[(key,'hair',False,False)][0]
    for j in range(15):
        # Per lock: fourteen six-corner rings followed by one triangular pilot strand.
        first=j*14*(6+3)
        original=[vtx[first+i:first+i+6] for i in range(0,84,6)]
        centers=[sum((Vector((p[0],p[2],-p[1])) for p in group),Vector())/6 for group in original]
        for s in range(3):
            pos=[];norms=[];width=[]
            bias=rnd(-.45,.45);amount=rnd(.52,1.07)
            for i,(p,t) in enumerate(zip(centers,knots(14))):
                a=.9*sin(4*t+j*.72)+s*1.74+bias
                n=Vector((sign*cos(a),.09,sin(a))).normalized()
                w=(.019+.008*sin(j+4))*(1-.38*t)*max(.06,1-t**6)
                off=(w*amount+.0025+.0032*sin(4.*pi*t+s+j))*(.39+.61*fade(t*5.))
                pos.append(p+n*off+Vector((.0027*sin(5*t+j),-.025*t**4*cos(j+.19),.004*sin(t*9+s))))
                width.append((.00011+.0013*(1-t)**.61)*(.72+.23*cos(j)))
                norms.append(n)
            ash=(sign<0 and j in (2,4)) or (sign>0 and j==9)
            ribbon(key,'hair',pos,norms,width,'887969' if ash and s==1 else rng.choice(['141212','362c26','563e31','382e2c','261f1e']))
# The vintage glass eyes have a brass insert, a hairline fissure in the bezel
# and irregular dark lashes. Keep both original emissive glints the same size.
for sign in (-1,1):
    cx=sign*.055;cy=.142+sign*.003
    for k in range(16):
        theta=tau*(k+rnd(-.2,.2))/16
        tooth=[]
        for r in (.0079,.0091,.01015):
            tooth.append((cx+cos(theta)*r,cy+1.065*sin(theta)*r,.1206+.0033*sqrt(max(0,1-(r/.0106)**2))+.00036))
        strip('head','iris',tooth,[.00025,.00037,.00014],rng.choice(['83633a','9e8154','51442b','49361e']),3)
    for k in range(12):
        angle=(k+rnd(.19,.85))*pi/12
        x=cx+.039*cos(angle);y=cy+.0285*sin(angle)+sign*.008*cos(angle)
        z=plane(x,y)+.0015
        length=rnd(.0031,.0103)
        strip('head','glaze',[(x,y,z),(x+.001*cos(angle),y+.0012,z+length*.46),(x+length*.41*cos(angle),y+.0036,z+length)], [.00081,.00092,.00017],rng.choice(['211917','342621','463528']),3)
    # Small brass pins punched through the broken enamel beside each orbit.
    for k in range(5):
        a=(-.88+.42*k) if sign==1 else (pi-.73+.38*k)
        x=cx+.0468*cos(a);y=cy+.0344*sin(a)+sign*.009*cos(a)
        z=plane(x,y)
        bulb('head','metal',(x,y,z+.0012),(.00165,.00162,.00179),'9d7649',7,4)
    # Craquelure, lifted rims of copper repair staples and dust deposits.
    for k in range(7):
        x=sign*(.045+.043*k/6)
        y=.072+rnd(-.012,.025)
        if k%3==0:y=.192+rnd(.012,.044)
        crack=[]
        for j in range(4):
            crack.append((x,y));x+=rnd(-.006,.005);y+=rnd(.002,.008)
        fault(crack,.00062,rng.choice(['655145','927e67','3e3430']))
for x,y,angle in [(-.063,.207,-.53),(-.073,.218,.72),(-.087,.234,-.27),(.089,.103,.44),(.088,.092,-.50),(-.080,.070,.25)]:
    knots3=[]
    for t in [-1.,-.77,.72,1.]:
        a=x+.0052*t*cos(angle);b=y+.0052*t*sin(angle)
        knots3.append((a,b,plane(a,b)+(.0002 if abs(t)>.91 else .0021)))
    strip(head,'metal',knots3,.00076,'84613a',5)
    for p in (knots3[0],knots3[-1]):
        bulb(head,'metal',p,(.00166,.00157,.00145),'c1945f',6,4)
# Frayed collar trim and side pleats, built on the same parent as the lapel.
def finishrun(k,finish,A,B,n,rad,palette):
    a,b=Vector(A),Vector(B)
    for i in range(n):
        pos=a.lerp(b,(i+.10)/n)
        end=a.lerp(b,(i+.68)/n)
        strip(k,finish,[pos,end],rad,rng.choice(palette),3)
for sign in (-1,1):
    finishrun(lap,'cloth',(sign*.021,.321,.169),(sign*.106,.419,.140),16,.00074,['ac6854','ca8a61','843c39'])
    finishrun(lap,'cloth',(sign*.093,.461,.133),(sign*.148,.485,.105),9,.00072,['ae7463','d69962'])
    finishrun(lap,'cloth',(sign*.155,.488,.098),(sign*.083,.530,.095),12,.00073,['b6744c','bf895f'])
    for j in range(4):
        y=.324+.023*j
        x=sign*(.028+.086*(y-.315)/.105)
        z=.170-.034*(y-.32)/.113
        strip(lap,'cloth',[(x,y,z),(x+.003,y+.003,z+.004),(x-.002,y+.009,z+.0045),(x+.002,y+.015,z+.0007)],[.00074,.00059,.00042,.00011],'b5715c',3)
    # Liveried epaulettes and scuffed buttons. The damaged right side loses
    # fastenings and exposes the remnants rather than a mirrored duplicate.
    for j in range(2 if sign<0 else 1):
        x=sign*(.159+.026*j);y=.474-.018*j;z=.089
        bulb(lap,'metal',(x,y,z),(.0095,.009,.0038),'87613a',10,4)
        bulb(lap,'metal',(x,y,z+.0035),(.0061,.0061,.0024),'b18958',8,3)
        strip(lap,'metal',[(x-.004,y+.002,z+.0055),(x+.004,y-.002,z+.0055)],.00093,'4d3d2b',4)
    # Pulled threads on the back of the clock-in number.
    for k in range(17):
        t=k/17
        p=patchPoint(sign*.120,.068-.14*t,.0037)
        q=patchPoint(sign*.12,.063-.14*t,.0037)
        strip(lap,'cloth',[p,q],.0009,'715040',3)
for k in range(7):
    x=rnd(-.079,.094)
    a=Vector(patchPoint(x,-.074,.002))
    end=Vector(patchPoint(x+rnd(-.011,.007),rnd(-.101,-.083),.012))
    strip(lap,'cloth',[a,a.lerp(end,.38)+Vector((.002,.001,-.003)),end],[.00086,.0007,.00021],'ba9e72',3)
# Aged locker keys and scuffed clip under the original portrait. They inherit
# the price tag's counter-swing during movement.
for a in range(2):
    x=(a-.5)*.032
    strip('badge','metal',[(x+.0067*cos(t*tau),.004+.0067*sin(t*tau),.0072+.001*sin(4*pi*t)) for t in knots(13)],.00077,'9a7542',4)
    strip('badge','metal',[(x,.001,.008),(x+(-.006 if a else .006),-.006,.0077)],.00118,'8d704e',4)
for j in range(2):
    x=-.030+.058*j
    finishrun('badge','cloth',(x,-.015,.0078),(x,-.071,.0076),11,.00048,['9f8870','907356'])
# Coat-tail lining is individually split and edged, with detached ends hanging
# from the original moving skirt. Use the already generated skirt cross-sections.
tailverts=pool[('tails','cloth',False,False)][0]
for j in range(15):
    block=tailverts[49*j:49*(j+1)]
    path=[Vector((p[0],p[2],-p[1])) for p in block[3::7]]
    for a in (-1,1):
        pts=[p+Vector((a*(.003+.006*t),.001,-.0017)) for p,t in zip(path,knots(7))]
        pts=[pts[0]+Vector((rnd(-.015,.015),rnd(-.048,-.018),rnd(-.014,.014))),pts[0]+Vector((.002,-.011,-.004))]+pts
        strip('tails','cloth',pts,[.00014,.00077]+[.0011+.00037*sin(i) for i in range(7)],rng.choice(['a45648','56282b','9e5445','8a3e36']),3)
# Rotating brass knuckle rims, split nail glaze, cuff gaskets and shoe welts.
for side,sig in [('L',-1),('R',1)]:
    lower='lower'+side;hand='hand'+side;shoe='shoe'+side
    for k in range(2):
        a=-.418-.017*k
        strip(lower,'metal',[(.024*cos(t*tau),a,.006+.024*sin(t*tau)) for t in knots(17)],.00177,['8c6741','614c3a'][k],4)
    for j in range(4):
        z=(j-1.5)*.0205;length=[.118,.156,.165,.137][j]
        d=.024 if sig==1 else .037
        end=Vector((-sig*(d+.018),-.086-length,z*1.41+.022))
        vec=Vector((-sig*.018,-length*.23,.14*z+.005)).normalized()
        u=vec.cross(Vector((0,0,1))).normalized()
        v=vec.cross(u)
        p=end-vec*.027
        strip(hand,'metal',[p+.0076*(u*cos(t*tau)+v*sin(t*tau)) for t in knots(10)],.0012,'897053',4)
        strip(hand,'glaze',[end-vec*.019+u*.0048,end+u*.0056,end+vec*.009+u*.0039],[.0013,.0019,.0003],'816d59',4)
    strip(shoe,'cloth',[(.058*sin(t*tau),-.052,.054+.121*cos(t*tau)) for t in knots(21)],.00237,'69553f',4)
    strip(shoe,'metal',[(-.027,.002,.102),(-.027,.006,.102),(.027,.006,.102),(.027,.002,.102)],.00161,'b7844b',4)
    for z in [.0,.013]:
        bulb('shoe'+side,'metal',(sig*.050,-.018,.040+z),(.0038,.0038,.0038),'927452',6,3)

# Direct crown fibres anchored to the surface of existing moulded segments.
# Each segment is seventeen rings wide (14 swept sections + three tails).
crowns=pool[('hair','hair',False,False)][0]
for sign,root in [(-1,0),(1,17*17*6+9*18*5)]:
    for j in range(17):
        raw=crowns[root+j*102:root+(j+1)*102]
        centers=[sum((Vector((p[0],p[2],-p[1])) for p in raw[f:f+6]),Vector())/6 for f in range(0,102,6)]
        assert sign*(centers[11].x+.008)>.115 and centers[0].y>.28,(j,sign,tuple(centers[0]),tuple(centers[11]))
        for s in range(2 if j<8 else 1):
            phase=rnd(-.34,.34)
            pts=[];ns=[];ws=[]
            for k,(pt,f) in enumerate(zip(centers,knots(17))):
                a=min(1,k/13)*pi*.5
                shift=(.18 if j>9 else .70)+phase+.09*sin(6*f+3*j)+.45*s
                vec=Vector((sign*sin(a),cos(a),shift if j<=9 else -shift)).normalized()
                w=(.024-.005*abs(.5-j/16))*(.76+.30*sin(k/13*pi)) if k<14 else [.018,.014,.001][k-14]
                pts.append(pt+vec*(w*(.76+.31*sin(pi*f)**.44)+.0011+.0014*cos(6*f+j*2.16)))
                ns.append(vec)
                ws.append(.00017+.00106*sin(pi*f)**.5)
            pale=(sign<0 and j in (2,4)) or (sign>0 and j==9)
            ribbon('hair','hair',pts,ns,ws,'847568' if pale else rng.choice(['171211','382c25','48372b','251f1d','2d211a']))
# Unequal seams and patch pockets, belt loops and small bronze grommets
# follow the trousers. Each side is parented to its actual leg, not hips.
for side,sig in [('L',-1),('R',1)]:
    thigh='thigh'+side
    base=pool[(thigh,'cloth',False,False)][0]
    def legpoint(row,column,mm=0):
        r=int(min(5,row));c=int(math.floor(column))
        def ring(k):
            def get(j):
                p=base[k*16+j%16]
                return Vector((p[0],p[2],-p[1]))
            return get(c).lerp(get(c+1),column-c)
        p=ring(r).lerp(ring(r+1),row-r)
        return p+mm*.001*Vector((sin(column*tau/16),0,cos(column*tau/16)))
    for q in [.15,.47]:
        path=[legpoint(.32+t*4.36,sig*(3.7+q-.32*sin(pi*t)),1.1) for t in knots(19)]
        for a,b in zip(path,path[1:]):
            finishrun(thigh,'cloth',a,b,2,.00074,['775d46','604e40'])
    for i in range(4):
        c=i*.032+.42
        path=[legpoint(c,t*16,1.5) for t in knots(21)]
        strip(thigh,'cloth',path,.00129,['252127','6e584d','39383a','353638'][i],4)
    def pocket(u,v,off=0):
        return legpoint(3.30-.35*u+.98*v,sig*(.44+2.5*u+.19*v),3.+off+1.7*sin(u*pi)*sin(v*pi))
    for a in range(7):
        for b in range(4):
            pts=[pocket(u/7,v/4) for u,v in ((a,b),(a+1,b),(a+1,b+1),(a,b+1))]
            swatch(thigh,'cloth',pts if sig>0 else pts[::-1],rng.choice(['3d4141','3b4140','3c4242']))
    for a,b in [((0,0),(0,1)),((0,0),(1,0)),((1,0),(1,1)),((0,1),(1,1))]:
        p=[pocket(fur(a[0],b[0],t),fur(a[1],b[1],t),.9) for t in knots(8)]
        strip(thigh,'cloth',p,.00136,'212325',4)
        for x,y in zip(p,p[1:]):finishrun(thigh,'cloth',x,y,2,.00063,['8c735e'])
    p=pocket(.51,.89,1.1)
    bulb(thigh,'cloth',p,(.005,.005,.005),'977458',7,3)
    a=.52*sig
    x=.141*sin(a);z=.113*cos(a)
    box('hips','cloth',(x,.118,z),(.019,.048,.008),'373635',(0,a,0))
    bulb('hips','metal',(x+.004*sin(a),.133,z+.004*cos(a)),(.003,.003,.003),'876948',6,3)
    # A handful of fine porcelain fractures at the shin and old brass heel
    # screws. Index several original leg rings for reliable surface contact.
    shin='shin'+side
    v=pool[(shin,'glaze',False,False)][0]
    for i in range(3):
        points=[]
        for r in [1.45,1.74,1.91,2.28,2.62,2.99,3.21,3.72]:
            j=sig*(.32+1.55*i+.38*sin(r*8+i))
            def get(a,b):
                p=v[14*a+b%14]
                return Vector((p[0],p[2],-p[1]))
            c=math.floor(j);k=int(r)
            def ring(a):return get(a,c).lerp(get(a,c+1),j-c)
            points.append(ring(k).lerp(ring(k+1),r-k)+.00036*Vector((sin(j*tau/14),0,cos(j*tau/14))))
        strip(shin,'glaze',points,[.00015+.00076*sin(t*pi) for t in knots(len(points))],rng.choice(['463d31','635249','857567']),3)


# Convert each shell to a local-space, color-painted Blender mesh.
def material(kind):
    m=bpy.data.materials.get('GS / '+kind)
    if m:return m
    rough,metal={'glaze':(.40,.025),'hair':(.49,.052),'cloth':(.81,0),'sockets':(.68,.0),'iris':(.17,.18),'metal':(.41,.62),'patina':(.55,.22),'teeth':(.31,.018),'tear':(.25,.042)}[kind]
    m=bpy.data.materials.new('GS / '+kind);m.use_nodes=True
    nt=m.node_tree
    bs=nt.nodes.get('Principled BSDF')
    bs.inputs['Base Color'].default_value=(1,1,1,1)
    bs.inputs['Roughness'].default_value=rough;bs.inputs['Metallic'].default_value=metal
    if kind in ('glaze','teeth'):
        bs.inputs['Coat Weight'].default_value=.19
        bs.inputs['Coat Roughness'].default_value=.34
    tex=nt.nodes.new('ShaderNodeTexCoord');tex.location=(-1140,-200)
    a=nt.nodes.new('ShaderNodeAttribute');a.attribute_name='Paint';a.location=(-840,260)
    n=nt.nodes.new('ShaderNodeTexNoise');n.location=(-850,-220)
    n.inputs['Scale'].default_value={'teeth':310,'cloth':290,'hair':140,'glaze':120}.get(kind,90)
    n.inputs['Detail'].default_value=4;n.inputs['Roughness'].default_value=.7
    nt.links.new(tex.outputs['Object'],n.inputs['Vector'])
    ramp=nt.nodes.new('ShaderNodeValToRGB');ramp.location=(-612,-200)
    ramp.color_ramp.elements[0].position=.26;ramp.color_ramp.elements[0].color=(.19,.146,.12,1) if kind in ('glaze','teeth') else (.35,.35,.35,1)
    ramp.color_ramp.elements[1].position=.596;ramp.color_ramp.elements[1].color=(1,1,1,1)
    nt.links.new(n.outputs['Fac'],ramp.inputs['Fac'])
    mult=nt.nodes.new('ShaderNodeMixRGB');mult.blend_type='MULTIPLY';mult.inputs[0].default_value=.76;mult.location=(-252,245)
    nt.links.new(a.outputs['Color'],mult.inputs[1]);nt.links.new(ramp.outputs['Color'],mult.inputs[2]);nt.links.new(mult.outputs[0],bs.inputs['Base Color'])
    b=nt.nodes.new('ShaderNodeBump');b.location=(-246,-50)
    b.inputs['Strength'].default_value=.16;b.inputs['Distance'].default_value=.00042 if kind=='glaze' else .00069
    nt.links.new(n.outputs['Fac'],b.inputs['Height']);nt.links.new(b.outputs['Normal'],bs.inputs['Normal'])
    return m
def newcollection(name):
    C=bpy.data.collections.new(name);S.collection.children.link(C);return C
rigcol=newcollection('01 / LAST SHOPPER · articulated display')
studio=newcollection('02 / CLOSED MALL · portrait set')
lamps=newcollection('03 / CINEMATIC LIGHTING')
hires=[]
for (k,typ,flat,hi),(V,F,C) in pool.items():
    mesh_data=bpy.data.meshes.new(k+' • '+typ)
    mesh_data.from_pydata(V,[],F);mesh_data.update()
    obj=bpy.data.objects.new(k+' / '+typ,mesh_data)
    rigcol.objects.link(obj)
    for poly in mesh_data.polygons:poly.use_smooth=not flat
    attr=mesh_data.color_attributes.new(name='Paint',type='FLOAT_COLOR',domain='POINT')
    attr.data.foreach_set('color',[v for c in C for v in (*c,1)])
    mesh_data.color_attributes.active_color=attr
    obj.data.materials.append(material(typ))
    if hi:hires.append((k,obj))
    else:parts[k].append(obj)
print('GHOST PIVOTS:',list(parts.keys()))
# Assemble the same rest meshes into a joint hierarchy for the cinematic plate.
joints={}
def joint(name,parent,offset,angles=(0,0,0)):
    node=bpy.data.objects.new('Joint / '+name,None);rigcol.objects.link(node)
    node.empty_display_type='PLAIN_AXES';node.empty_display_size=.035
    if parent:node.parent=joints[parent]
    node.location=bx(offset);node.rotation_mode='QUATERNION';node.rotation_quaternion=br(angles).to_quaternion()
    joints[name]=node
    for obj in parts[name]:obj.parent=node
    return node
joint('hips',None,(0,1.061,0),(.0,.065,.03))
joint('jacket','hips',(0,.14,0),(.10,-.17,.046))
joint('badge','jacket',(0,.286,.176),(-.096,-.06,.095))
joint('head','jacket',(.008,.646,.076),(-.110,.215,-.266))
joint('jaw','head',(.002,.004,.041),(.056,.001,-.014))
th=joint('throat','head',(0,.046,.034));th.scale.z=1.25
joint('hair','head',(0,0,0))
joint('tails','hips',(0,.084,-.044),(.08,-.02,.04))
for side,ss in [('L',-1),('R',1)]:
    joint('locks'+side,'head',(ss*.129,.225,.035),(.016,.088*ss,.14))
    joint('thigh'+side,'hips',(ss*.091,-.037,0),(-.049-.095*ss,ss*.016,ss*.019))
    joint('shin'+side,'thigh'+side,(0,-.48,.007),(.15,ss*.04,-ss*.02))
    joint('shoe'+side,'shin'+side,(0,-.46,-.03),(-.103,ss*.128,ss*.016))
    joint('arm'+side,'jacket',(ss*.246,.436,.005),(-.192+.21*ss,ss*.03,.182*ss))
    joint('lower'+side,'arm'+side,(ss*.01,-.426,0),(-.24,ss*.035,-ss*.13))
    joint('hand'+side,'lower'+side,(0,-.454,.006),(.1,-ss*.56,ss*.29))
for k,o in hires:o.parent=joints[k]
def studio_mat(name,rgb,rough=.58,metal=.0,emission=0):
    m=bpy.data.materials.new(name);m.use_nodes=True;bs=m.node_tree.nodes.get('Principled BSDF')
    bs.inputs['Base Color'].default_value=(*c8(rgb),1);bs.inputs['Roughness'].default_value=rough;bs.inputs['Metallic'].default_value=metal
    if emission:
        bs.inputs['Emission Color'].default_value=(*c8(rgb),1)
        bs.inputs['Emission Strength'].default_value=emission
    return m
pupil=studio_mat('Ivory emergency glints','efe5cf',.23,.1,2.2)
for s in [-1,1]:
    bpy.ops.mesh.primitive_uv_sphere_add(segments=20,ring_count=10,radius=1)
    ob=bpy.context.object;ob.name='glint';ob.parent=joints['head'];ob.location=bx((s*.055,.142+s*.003,.125))
    ob.scale=(.0038,.0025,.00485);ob.data.materials.append(pupil)
# Controlled studio rendering in an abandoned retail aisle.
slat=studio_mat('Galvanised shutter','465059',.44,.42);back=studio_mat('Darkened shop','111821',.65,.1)
gold=studio_mat('Brass trim','ad8850',.36,.7)
green=studio_mat('Green enamel','1b3838',.34,.26)
signal=studio_mat('Exit light','b1f5dc',.33,.03,2.4)
orange=studio_mat('Last light','ff9853',.36,.1,1.75)
def brick(n,xyz,size,m,edge=.002):
    bpy.ops.mesh.primitive_cube_add(size=1,location=bx(xyz))
    o=bpy.context.object;o.name=n;o.dimensions=(size[0],size[2],size[1])
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if edge:
        be=o.modifiers.new('Soft edge','BEVEL');be.width=edge;be.segments=2
    for c in list(o.users_collection):c.objects.unlink(o)
    studio.objects.link(o);o.data.materials.append(m)
    return o
brick('Shop interior',(0,1.62,-1.55),(6,4,.12),back)
brick('Terrazzo',(0,-.06,0),(8,.10,8),slat)
for i in range(41):
    brick('Shutter slat',(-.51,.045+i*.07,-1.47),(2.155,.067,.055),slat,.005)
for x in (-1.556,.569):
    brick('Powder-coated frame',(x,1.44,-1.423),(.068,2.87,.09),green)
    brick('Dark brass trim',(x+.045,1.44,-1.421),(.013,2.87,.09),gold)
for j in range(5):
    x=.716+j*.19
    brick('Security grating',(x,1.49,-1.32),(.024,3,.028),slat)
for x in [-1.42,.71,1.15]:
    brick('Emergency tube',(x,1.701,-1.39),(.018,.66,.019),orange if x>.9 else signal)
brick('Porcelain border',(0,2.871,-1.398),(4,.03,.09),gold)
for j in range(3):
    x=-1.01+j*1.147
    brick('Fluorescent tube',(x,2.752,-1.356),(.84,.017,.031),signal)
def lamp(name,p,t,col,power,width,height):
    m=bpy.data.lights.new(name,type='AREA');m.shape='RECTANGLE';m.size=width;m.size_y=height;m.energy=power;m.color=col
    obj=bpy.data.objects.new(name,m);lamps.objects.link(obj)
    obj.location=bx(p);obj.rotation_euler=(Vector(bx(t))-obj.location).to_track_quat('-Z','Y').to_euler()
    return obj
lamp('Left fluorescent · face',(-.37,2.272,.94),(0,1.91,.092),(.81,.94,1.0),11,.37,.69)
lamp('Sodium residue · cheek',(.8,1.93,-.25),(.0,1.94,.03),(1,.48,.208),19,.17,.72)
lamp('Aisle glow · edge',(-.62,2.45,-.49),(-.04,1.84,0),(.326,.75,1),42,.4,.52)
lamp('Ceiling strip · shutter',(-.94,2.8,-.74),(-.75,1.1,-1.43),(.36,.63,.8),4,.95,.42)
lamp('Weak skylight',(-1.44,3.22,1.71),(0,.92,0),(.43,.65,.76),25,1.8,2)
lamp('Lost lamp · shoe reveal',(.7,.44,1.23),(0,.74,0),(1,.63,.39),4,.4,.8)
lamp('Lip bounce',(.133,1.26,.61),(0,1.94,.12),(.45,.53,.58),1.75,.42,.19)
bpy.context.view_layer.update()
def camera(name,pos,aim,lens,fstop):
    m=bpy.data.cameras.new(name);o=bpy.data.objects.new(name,m);lamps.objects.link(o)
    o.location=bx(pos);o.rotation_euler=(Vector(bx(aim))-o.location).to_track_quat('-Z','Y').to_euler();m.lens=lens;m.dof.use_dof=True;m.dof.aperture_fstop=fstop
    pupilpoint=joints['head'].matrix_world@Vector(bx((.04,.143,.12)))
    m.dof.focus_distance=(pupilpoint-o.location).length
    return o
portrait=camera('No. 04 · portrait',(.133,1.905,1.735),(-.018,1.791,.161),58,4.8)
full=camera('No. 04 · full figure',(.47,1.521,3.53),(-.010,1.114,.064),49,6.3)
S.camera=portrait
S.render.filepath="//No04-portrait.png"
for screen in bpy.data.screens:
    for area in screen.areas:
        for space in area.spaces:
            if space.type == 'FILE_BROWSER' and space.params:
                space.params.directory = b"//"
bpy.ops.wm.save_as_mainfile(filepath=str(HERE/'No04-Oxblood.blend'),compress=True)
