"""Offline mesh sculptor for Last Shutter's Style & Tech retail windows.
Run python build.py then powershell -File paint.ps1 to bake the palette.
Design space is metres: x right, y up, z toward the player. A single mirror
on export reconciles Unity's left-handed camera, including its triangle winding.
No modelling tool or Python runtime is required to play.
"""
import struct, json, math, os, sys, uuid, hashlib
from pathlib import Path
from math import sin,cos,pi,sqrt,exp
here=Path(__file__).resolve().parent
root=here.parents[2]
out=root/'Assets/Resources/ShopStock/EastNorth'
out.mkdir(parents=True,exist_ok=True)
tau=2*pi
def sub(a,b):return tuple(x-y for x,y in zip(a,b))
def add(a,b):return tuple(x+y for x,y in zip(a,b))
def mul(a,k):return tuple(x*k for x in a)
def dot(a,b):return sum(x*y for x,y in zip(a,b))
def unit(v):
    l=sqrt(dot(v,v))
    return mul(v,1/l) if l>1e-9 else (0.,1.,0.)
def cross(a,b):return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
X=(1,0,0);Y=(0,1,0);Z=(0,0,1)
def tr(p,v,x=X,y=Y,z=Z):return tuple(p[i]+v[0]*x[i]+v[1]*y[i]+v[2]*z[i] for i in range(3))
def hoop(c,a,b,t,r=1):return tuple(c[i]+r*(cos(t)*a[i]+sin(t)*b[i]) for i in range(3))
def pix(x,y):return (x/1024,1-y/1024)
colors=['BF235E', 'FFFCED', 'BFCAD5', '1C2129', 'FCFBF6', 'F1E8D4', 'CDA462', '70B5AC', 'E49EA0', '98AFBE', '142949', '427585', '335C65', 'C89261', 'C8D3BE', '956040', 'D3A787', 'F3E0B6', '9DB29E', '7DB269', '48805C', '1C2936', 'C32F32', '748594', '425260', '303B44', '15191D', 'A7C3D2', 'E5E9E8', '171618', 'F0CEBD', 'DFAB70', 'DBB06A', 'E4919B', '942042', 'D52A47', 'AE524C', '984460', 'F5D1BC', 'DE806B', '943654', '9C594C', '6C413C', 'DEAB74', 'C46F5A', 'C16070', '84353E', '362028', 'E1DADF', 'BB97A3', 'B0596B', '8D5665', '49263A', 'D79565', 'E9ACA2', '533025', '713F32', 'C79472', 'D5A780', 'A01039', 'ED5F23', '2458BC', 'DFE4EA', 'B6CE36', '168D93', '134081', 'D32B32', '222732', 'DB6F97', 'D2682C', 'D1D944', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '191a24', '194B4F', 'E8AD63', 'F5E7BC', '88C3A8', '3D384E', 'DAA4A2', 'F5E2C4', 'B77371', '513335', 'FFAB65', 'FFF0C9', 'E6A64F', 'D5E774', '21424A', '172D39', '538478']; labels=[]
STYLE_SWATCH={'HarveyNorman': {'C32F32': 107, '1C2936': 106}, 'Sephora': {'171618': 110, 'FCFBF6': 112, 'A01039': 113, 'DBB06A': 111}, 'AlIkhsan': {'142949': 114, 'ED5F23': 115, 'B6CE36': 117, '2458BC': 117}, 'SportsDirect': {'134081': 119, 'D32B32': 118, '168D93': 121, 'DB6F97': 118}}
def sw(c):
    if c not in colors: colors.append(c)
    k=STYLE_SWATCH.get(shop,{}).get(c,colors.index(c))
    return pix((k%16)*64+32,(k//16)*32+16)
Ivory='F1E8D4'; coal='1C2129'; silver='BFCAD5'; white='FCFBF6';rose='CC326A';gold='CDA462'
gloss='15191D';dark='303B44';smoke='425260';steel='748594';cherry='CE373D';copper='BA7650'
sandal='C89261';wood='956040';blue='2458BC';mint='70B5AC';turq='168D93';navy='142949';leather='B86F36'
def label(c,text,w,h,col=coal,bg=Ivory,xx=X,yy=Y):
    d=(text,col,bg)
    if d not in labels:labels.append(d)
    n=labels.index(d);u=n%4*256;v=256+(n//4)*64
    uv=[pix(u+3,v+61),pix(u+253,v+61),pix(u+253,v+3),pix(u+3,v+3)]
    p=[tr(c,(w*i/2,h*j/2,0),xx,yy) for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    face(p,None,cross(xx,yy),uv=uv)
def start(name):
    global shop,groups
    shop=name;groups=[]
def grp(name,fin='satin',product=True):
    global verts,indices,lookup
    verts=[];indices=[];lookup={}
    groups.append((('Product - ' if product else 'Fitting - ')+name, {'satin':0,'steel':1,'glass':2,'matte':3}[fin],verts,indices))
def face(ps,c,n=None,norm=None,uv=None):
    if not uv:uv=[sw(c)]*len(ps)
    def vert(i):
        v=ps[i]+unit(norm[i] if norm else n)+uv[i]
        k=lookup.get(v)
        if k is None: k=len(verts);lookup[v]=k;verts.append(v)
        return k
    for j in range(1,len(ps)-1):
        cr=cross(sub(ps[j],ps[0]),sub(ps[j+1],ps[0]))
        if dot(cr,cr)<1.e-20:continue
        sign=dot(cr,n if n else norm[j])
        tri=[vert(0),vert(j),vert(j+1)]
        if sign>=0:tri.reverse()
        indices.extend(tri)
def box(c,size,col,xx=X,yy=Y,zz=Z):
    axes=[mul(a,r/2) for a,r in zip([xx,yy,zz],size)]
    for i in range(3):
        r,t=axes[(i+1)%3],axes[(i+2)%3]
        for s in (1,-1):
            n=mul(axes[i],s);p=add(c,n)
            face([tr(p,(a,b,0),r,t) for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]],col,n)
def rb(c,size,col,r=.012,k=2,xx=X,yy=Y,zz=Z):
    # Watertight rounded front panel, four filleted corners, twin bevel rings.
    w,h,d=size;r=min(.49*w,.49*h,r); b=min(.43*d,.6*r)
    def point(a,x,y,z):return tr(c,(x,y,z),xx,yy,zz)
    paths=[]
    for z,shrink in [(-d/2,0),(d/2-b,0),(d/2,b)]:
        vv=[]
        for j,(i,l) in enumerate([(1,1),(-1,1),(-1,-1),(1,-1)]):
            for s in range(k+1):
                a=(j+s/k)*pi*.5
                vv.append(point(a,i*(w/2-r)+(r-shrink)*cos(a),l*(h/2-r)+(r-shrink)*sin(a),z))
        paths.append(vv)
    face(paths[0],col,mul(zz,-1));face(paths[-1],col,zz)
    for a,b in zip(paths,paths[1:]):
        for j in range(len(a)):
            n=unit(cross(sub(a[j],a[j-1]),sub(b[j],a[j])))
            face([a[j-1],a[j],b[j],b[j-1]],col,n)
def lat(p,profile,col,steps=14,axis=Y,a=X,b=Z):
    # Surface of revolution. Profile radius, axial height. Supports hollow ware.
    if axis==Z:a=X;b=Y
    elif axis==X:a=Z;b=Y
    radials=[hoop((0,0,0),a,b,tau*j/steps) for j in range(steps)]
    for n,((r,h),(r2,h2)) in enumerate(zip(profile,profile[1:])):
        tint=col[n] if isinstance(col,list) else col
        if r<1e-8 and r2<1e-8:continue
        for j in range(steps):
            a0,a1=radials[j-1],radials[j]
            def pt(d,rad,y):return add(p,add(mul(d,rad),mul(axis,y)))
            def no(d):return unit(sub(mul(d,h2-h),mul(axis,r2-r)))
            ns=[no(a0),no(a1),no(a1),no(a0)]
            face([pt(a0,r,h),pt(a1,r,h),pt(a1,r2,h2),pt(a0,r2,h2)],tint,norm=ns)
def cyl(p,r,h,col,n=12,axis=Y):
    lat(p,[(0,0),(r,0),(r,h),(0,h)],col,n,axis)
def tube(path,r,col,n=7,cap=True):
    old=None;rings=[];ns=[]
    for j,p in enumerate(path):
        t=unit(sub(path[min(j+1,len(path)-1)],path[max(0,j-1)]))
        v=unit(cross(t,old or (Y if abs(t[1])<.9 else Z)))
        u=unit(cross(v,t));old=u
        normals=[hoop((0,0,0),u,v,tau*k/n) for k in range(n)]
        ns.append(normals)
        rings.append([add(p,mul(a,(r[j] if isinstance(r,list) else r))) for a in normals])
    for j in range(1,len(path)):
        for k in range(n):
            ids=[(j-1,k-1),(j-1,k),(j,k),(j,k-1)]
            face([rings[i][l] for i,l in ids],col,norm=[ns[i][l] for i,l in ids])
    if cap:
        face(rings[0],col,sub(path[0],path[1]));face(rings[-1],col,sub(path[-1],path[-2]))
def ring(c,rx,ry,r,col,n=18,k=5,a=X,b=Y):
    tube([hoop(c,mul(a,rx),mul(b,ry),tau*j/n) for j in range(n+1)],r,col,k,False)
def ball(c,s,col,n=12,k=7):
    if isinstance(s,(int,float)):s=(s,s,s)
    def v(i,j):
        t=tau*i/n;p=pi*(j/k-.5);m=(cos(t)*cos(p),sin(p),sin(t)*cos(p))
        return add(c,tuple(a*b for a,b in zip(m,s))),unit(tuple(a/b for a,b in zip(m,s)))
    for i in range(n):
        for j in range(k):
            p,q=zip(v(i,j),v(i+1,j),v(i+1,j+1),v(i,j+1))
            face(p,col,norm=q)
def plaque(x,y,z,name,w=.41,h=.082,col=coal,bg=Ivory):
    rb((x,y,z),(w+.015,h+.014,.014),bg,.008,1);label((x,y,z+.0075),name,w,h,col,bg)
def furniture(title,bg,fg,lo=.73,high=1.13):
    grp('Illuminated retail joinery','satin',False)
    rb((0,.815,-.302),(3.06,1.44,.08),bg,.035)
    for i in (-1,1):
        box((1.514*i,.813,-.005),(.042,1.453,.655),fg)
        box((1.488*i,.813,.31),(.015,1.454,.02),silver)
    rb((0,.137,0),(3.12,.112,.694),coal,.021)
    box((0,.546,0),(3.006,.715,.576),bg)
    for x in (-1.,0,1.):
        rb((x,.479,.288),(.983,.524,.046),fg,.022)
        box((x,.653,.315),(.105,.014,.017),silver)
    box((0,.889,0),(3.098,.052,.708),fg)
    box((0,.852,.352),(3.09,.017,.012),white)
    box((0,1.523,-.125),(3.11,.036,.34),fg)
    if shop=='AlIkhsan':plaque(0,.486,.321,title,.72,.118,fg,bg)
    else:label((0,1.391,-.259),title,.79,.128,fg,bg)
def shelf(x,y,w,c=Ivory):
    box((x,y-.016,-.03),(w,.032,.562),c)
    box((x,y-.023,.257),(w,.01,.014),gold)
def plinth(x,y,wide,tall,z=0,d=.37,c=Ivory):
    rb((x,y+tall/2,z),(wide,tall,d),c,.015)
def guid(s):return hashlib.md5(('LS-product-e5:'+s).encode()).hexdigest()
def meta(path,kind):
    dest=Path(str(path)+'.meta')
    if not dest.exists():dest.write_text('fileFormatVersion: 2\nguid: '+guid(path.name)+'\n'+('TextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n' if kind=='bin' else 'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n' if kind=='dir' else ''),encoding='utf8')
def flush():
    faces=sum(len(x[-1])//3 for x in groups);vs=sum(len(x[-2]) for x in groups)
    print(shop,faces,'tris',vs,'verts',len(groups),'batches')
    assert len(groups)>=5
    f=out/(shop+'.bytes')
    with f.open('wb') as buf:
        buf.write(struct.pack('<4sH',b'EN15',len(groups)))
        for name,fin,vertices,inds in groups:
            assert 0<len(vertices)<65535 and len(inds)%3==0
            assert all(-1.60<=v[0]<=1.60 and .07<=v[1]<=1.68 and -.40<=v[2]<=.40 for v in vertices), (name,[(min(v[j] for v in vertices),max(v[j] for v in vertices)) for j in range(3)])
            assert all(abs(dot(v[3:6],v[3:6])-1)<1e-4 for v in vertices)
            buf.write(struct.pack('<B',len(name))+name.encode('ascii')+struct.pack('<BHI',fin,len(vertices),len(inds)))
            for x,y,z,nx,ny,nz,u,v in vertices:
                buf.write(struct.pack('<8f',-x,y,z,-nx,ny,nz,u,v))
            buf.write(struct.pack('<%dH'%len(inds),*inds))
    meta(f,'bin')
meta(out,'dir')


# Daiso / Japanese homeware. Hollow cast porcelain with a glazed edge, true
# handles, oval pouring spout and piercings on a handled basket.
start('Daiso')
pink='BF235E'; glaze='FFFCED'; sea='427585';leaf='48805C'
furniture('HOME  /  KITCHEN',pink,glaze)
shelf(-.94,1.202,1.08);shelf(.94,1.236,1.08)
grp('Stoneware coffee cups','glass')
for i,x in enumerate([-1.29,-.981,-.664]):
    col=[mint,'E49EA0','98AFBE'][i]
    lat((x,1.202,.102),[(0,0),(.061,0),(.077,.017),(.082,.148),(.079,.155),(.073,.152),(.067,.023),(0,.023)],[glaze,col,col,glaze,glaze,glaze,glaze],14)
    tube([(x+.068+.057*sin(pi*j/8),1.288+.048*cos(pi*j/8),.102) for j in range(9)],.012,col,7)
    cyl((x,1.226,.102),.0773,.008,glaze,14)
grp('Nested fluted rice bowls','glass')
for x in [-1.215,-.81]:
    for i,col in enumerate([navy,glaze,mint]):
        lat((x,.915+.043*i,.035),[(0,0),(.071,0),(.071,.01),(.121,.056),(.147,.124),(.149,.141),(.14,.146),(.132,.117),(.10,.056),(.05,.025),(0,.025)],[col,col,col,col,sea,glaze,glaze,glaze,glaze,glaze],16)
grp('Porcelain sencha teapot','glass')
cp=(-.04,.945,.052)
lat(cp,[(0,0),(.098,0),(.143,.037),(.174,.128),(.158,.193),(.103,.242),(.099,.261),(0,.261)],['335C65',sea,sea,sea,sea,sea,glaze],18)
lat(cp,[(0,.259),(.117,.259),(.112,.274),(.028,.304),(.032,.324),(.028,.34),(0,.346)],[glaze,mint,mint,sea,sea,sea],16)
tube([(-.185,.992,.052),(-.247,1.03,.052),(-.275,1.118,.052),(-.32,1.193,.052),(-.354,1.211,.052)],[.073,.061,.046,.029,.034],sea,12)
tube([(.087+.162*sin(pi*j/11),1.073+.115*cos(pi*j/11),.052) for j in range(12)],.022,sea,9)
lat((-.04,.915,.052),[(0,0),(.155,0),(.21,.025),(.205,.035),(.125,.027),(0,.027)],sandal)
grp('Bamboo cooking utensil set','matte')
for x,c in [(.925,'C8D3BE'),(1.269,sandal)]:
    lat((x,.915,.033),[(0,0),(.089,0),(.097,.118),(.085,.129),(.076,.108),(0,.116)],c,14)
    for j in [-1,0,1]:
        sx=x+j*.039
        tube([(sx,1.023,.033),(sx+j*.055,1.117,.033)],.011,wood,6)
        ball((sx+j*.055,1.137,.033),(.027,.044,.012),sandal,8,4)
grp('Woven desk basket pair','matte')
for x,c in [(.697,'D3A787'),(1.179,'F3E0B6')]:
    box((x,1.237,.021),(.397,.036,.306),wood)
    for j in range(4):
        for d in [-1,1]:
            box((x,1.262+j*.039,.02+d*.154),(.397,.03,.012),c)
            box((x+d*.196,1.262+j*.039,.02),(.013,.031,.304),c)
    for j in (-1,1):
        for k in (-1,1):box((x+.19*j,1.316,.02+.154*k),(.025,.152,.023),wood)
    for j in range(8):box((x-.166+j*.0475,1.316,.183),(.019,.152,.008),c)
    tube([(x-.088*cos(pi*j/10),1.379+.067*sin(pi*j/10),.035) for j in range(11)],.009,wood,6)
grp('Mini planter and foliage','satin')
lat((.537,.915,.04),[(0,0),(.078,0),(.105,.116),(.114,.116),(.114,.139),(.089,.139),(0,.138)],['9DB29E',mint,sea,sea,mint,wood])
for i in range(8):
    t=i*tau/8
    a=(.537,1.054,.04);b=(.537+.109*cos(t),1.137+.035*(i%2),.04+.109*sin(t))
    v=mul((-sin(t),.14,cos(t)),.035)
    m=mul(add(a,b),.5);sp=add(m,(0,.022,0))
    for side in [-1,1]:
        d=add(m,mul(v,side))
        for tri in [(a,d,sp),(sp,d,b)]:
            for n in [Y,mul(Y,-1)]:face(tri,leaf if i%2 else '7DB269',n)
grp('Ceramics price rail','satin',False)
for x,s in [(-1.03,'RICE BOWLS'),(0,'SENCHA SET'),(1.03,'BAMBOO')]:plaque(x,.765,.328,s,.429,.083,glaze,pink)
flush()

# Harvey Norman. Upper/lower glass seals of the microwave, recessed washer
# port, dial, drum/door bezel, twin-door refrigerator, steel spout and base.
start('HarveyNorman')
red='C32F32';light='E5E9E8';ink='1C2936';ice='A7C3D2'
grp('Showroom plinth','satin',False)
rb((0,.147,-.01),(3.154,.144,.688),ink,.023)
box((0,.205,.329),(3.131,.02,.028),red)
box((.66,.866,-.279),(1.675,1.28,.065),ink)
box((.66,1.389,-.242),(1.664,.215,.011),red)
label((.66,1.388,-.235),'Bayar Esok',1.04,.174,white,red)
grp('French door refrigerator','steel')
x=-1.071
rb((x,.918,-.01),(.803,1.398,.561),steel,.032)
for q in (-1,1):
    rb((x+q*.194,1.146,.272),(.38,.916,.061),silver,.017,2)
    rb((x+q*.055,1.046,.312),(.026,.431,.051),smoke,.009,2)
for j in range(2):
    rb((x,.339+j*.22,.266),(.779,.211,.069),silver,.017)
    rb((x,.392+j*.22,.307),(.537,.025,.031),dark,.01)
rb((x-.217,1.141,.309),(.19,.32,.021),gloss,.022)
rb((x-.217,1.128,.321),(.156,.211,.011),smoke,.021)
box((x-.217,1.059,.33),(.091,.049,.013),steel)
box((x-.217,1.255,.327),(.066,.012,.014),ice)
label((x+.225,1.55,.307),'INVERTER',.184,.041,coal,silver)
grp('Front loading washing machine','glass')
x=-.216
rb((x,.637,.005),(.734,.836,.566),light,.034,3)
rb((x,.956,.286),(.680,.146,.022),white,.015)
rb((x-.226,.976,.304),(.188,.065,.023),silver,.009)
box((x-.226,.978,.317),(.122,.008,.008),smoke)
lat((x,.951,.295),[(0,0),(.069,0),(.069,.03),(.058,.039),(0,.039)],[steel,steel,silver,white],16,Z)
box((x,.998,.336),(.011,.022,.004),coal)
rb((x+.206,.953,.303),(.212,.087,.035),gloss,.009)
label((x+.206,.954,.321),'1 : 25',.148,.054,'66F2D5',gloss)
lat((x,.58,.284),[(0,0),(.293,0),(.303,.031),(.287,.064),(.266,.083),(.237,.074),(.218,.044),(.174,.033),(0,.031)],[steel,steel,silver,gloss,gloss,dark,smoke,ink],28,Z)
for r,col in [(.176,steel),(.143,dark)]:ring((x,.58,.326),r,r,.005,col,21,4)
tube([(x+.127*cos(t),.58+.127*sin(t),.331) for t in [2.8,2.5,2.3,2.1,1.9,1.65]],.011,ice)
for i in range(2):box((x-.25+i*.5,.251,.059),(.073,.052,.269),steel)
grp('Countertop microwave','steel')
x=-.216
for j in [-1,1]:box((x+j*.24,1.071,.02),(.055,.033,.336),dark)
rb((x,1.286,.027),(.679,.395,.417),silver,.022)
rb((x-.072,1.285,.231),(.515,.34,.035),gloss,.026)
rb((x-.087,1.286,.251),(.403,.246,.012),smoke,.016)
for i in range(10):box((x-.086,1.185+i*.0215,.258),(.379,.004,.002),ink)
rb((x+.139,1.285,.265),(.021,.231,.041),silver,.009)
rb((x+.24,1.284,.244),(.135,.333,.024),coal,.012)
label((x+.24,1.391,.257),'0:45',.102,.037,'8BF0B8',coal)
for i in range(3):
    for j in range(3):box((x+.203+j*.037,1.302+i*.019,.26),(.024,.009,.009),steel)
cyl((x+.24,1.216,.254),.04,.021,silver,14,Z)
grp('Kitchen sample counter','satin',False)
rb((.922,.512,0),(1.196,.589,.562),wood,.022)
for j in range(3):rb((.922,.32+.181*j,.28),(1.134,.175,.051),sandal,.008)
box((.922,.814,0),(1.257,.042,.642),Ivory)
grp('Electric kettle','steel')
x=.578
cyl((x,.835,.047),.146,.033,coal,19)
lat((x,.868,.047),[(0,0),(.125,0),(.131,.043),(.122,.157),(.095,.253),(.078,.265),(.078,.275),(0,.275)],[coal,coal,silver,silver,coal,gloss,coal],20)
rb((x,.998,.179),(.034,.143,.011),smoke,.012)
for i in range(4):box((x, .952+i*.028,.186),(.019,.003,.003),ice)
tube([(x+.077+.097*sin(j*pi/10),1.003+.094*cos(j*pi/10),.047) for j in range(11)],.019,coal)
tube([(x-.089,1.046,.047),(x-.15,1.111,.047),(x-.178,1.119,.047)],[.039,.021,.021],silver,9)
grp('Espresso machine and ceramic cup','glass')
x=1.15
rb((x,1.004,-.067),(.347,.338,.181),steel,.036)
rb((x,.985,.025),(.286,.156,.012),dark,.014)
for j in range(6):box((x,.926+j*.021,.032),(.217,.008,.004),smoke)
rb((x,1.161,.033),(.373,.185,.319),red,.042)
rb((x,1.089,.187),(.339,.021,.016),silver,.008)
rb((x,1.235,.184),(.337,.012,.013),silver,.005)
rb((x,.856,.084),(.349,.046,.352),gloss,.017)
for j in range(9):box((x-.127+j*.032,.88,.122),(.016,.007,.237),silver)
cyl((x,1.055,.091),.063,.026,steel,14)
cyl((x,1.015,.091),.022,.042,silver,10)
cyl((x,1.16,.192),.045,.021,gloss,16,Z)
cyl((x,1.16,.213),.036,.006,white,16,Z)
tube([(x,1.16,.22),(x+.016,1.173,.22)],.003,red,5)
for d in (-1,1):cyl((x+.107*d,1.153,.19),.016,.014,silver,9,Z)
tube([(x+.126,1.087,.095),(x+.182,.998,.171),(x+.177,.964,.176)],.008,silver)
lat((x,.884,.108),[(0,0),(.044,0),(.065,.079),(.065,.093),(.057,.096),(0,.091)],[white,white,white,white,wood],15)
ring((x+.065,.935,.109),.033,.026,.006,white,10,5)
grp('Energy cards','satin',False)
plaque(.912,.683,.318,'Kopi Dulu',.47,.088,white,red)
flush()


# Sephora: fixtures in the shop's black-and-white stripe language. The
# perfume has an inset coloured reservoir, a polished neck and a solid cap.
start('Sephora')
onyx='171618'; blush='F0CEBD';rouge='A01039';brass='DBB06A'
furniture('Bedak Berani',onyx,white)
for sign in [-1,1]:
    for t in [-.42,0,.42]:
        x=sign*1.21
        tube([(x,1.02,-.25),(x+sign*t*.53,1.268,-.25),(x+sign*t*.6,1.32,-.25)],.008,brass,5)
    rb((sign*.95,.51,.316),(.34,.083,.014),blush,.016)
for x in [-1.125,-.491,.491,1.125]:plinth(x,.915,.573,.086,0,.402,onyx)
for i,x in enumerate([-1.125,-.491,.491,1.125]):plaque(x,.947,.207,['MINYAK WANGI','MERAH BIBIR','SERUM','BERUS'][i],.385,.062,white,onyx)
grp('Sculpted fragrance flacons','glass')
for i,(x,y,c) in enumerate([(-1.249,.205,'DFAB70'),(-1.013,.278,'E4919B')]):
    rb((x,1.001+y/2,.034),(.185,y,.101),blush,.029,3)
    rb((x,1.015+y/2,.084),(.152,y-.054,.018),c,.017)
    cyl((x,1.001+y,.035),.044,.033,brass,14)
    rb((x,1.076+y,.035),(.109,.085,.104),onyx,.014)
    label((x,1.014+y/2,.094),'KEMBANG' if i else 'AMBAR',.134,.041,onyx,Ivory)
grp('Cut lip colour bullets','glass')
for i,(x,c) in enumerate([(-.697,'942042'),(-.561,'D52A47'),(-.428,'AE524C'),(-.296,'984460')]):
    p=(x,1.001,.052)
    lat(p,[(0,0),(.041,0),(.045,.01),(.045,.163),(.046,.163),(.046,.178),(.033,.181),(.033,.245),(.024,.245),(0,.245)],[onyx,onyx,onyx,brass,brass,brass,gold,brass,onyx],12)
    lo=[];top=[]
    for j in range(12):
        a=tau*j/12
        lo.append(add(p,(.023*cos(a),.24,.023*sin(a))))
        top.append(add(p,(.023*cos(a),.299+.019*cos(a),.023*sin(a))))
    for j in range(12):face([lo[j-1],lo[j],top[j],top[j-1]],c,sub(mul(add(lo[j],lo[j-1]),.5),add(p,(0,.24,0))))
    face(top,c,(-.8,1,0))
    label((x,1.102,.0975),'MERAH BIBIR',.071,.022,white,onyx)
grp('Eye palette with hinged mirror','glass')
rb((0,1.028,-.057),(.378,.233,.026),onyx,.017,2,X,(0,.73,-.683),(0,.683,.73))
for j in range(3):
    for i in range(5):
        pos=tr((0,1.028,-.057),((i-2)*.0675,(j-1)*.063,.016),X,(0,.73,-.683),(0,.683,.73))
        shade=['F5D1BC','DE806B','943654','9C594C','6C413C','DEAB74','C46F5A','C16070','84353E','362028','E1DADF','BB97A3','B0596B','8D5665','49263A'][j*5+i]
        rb(pos,(.058,.053,.008),shade,.009,1,X,(0,.73,-.683),(0,.683,.73))
rb((0,1.206,-.162),(.372,.211,.027),onyx,.023,2)
rb((0,1.206,-.147),(.32,.175,.009),steel,.011,2)
for j in range(2):
    tube([(-.135+.087*j,1.133,-.14),(-.008+.087*j,1.278,-.14)],.005,ice,5)
tube([(-.163,1.108,-.144),(.163,1.108,-.144)],.011,brass,8)
plaque(0,.948,.145,'RONA BUMI',.225,.056,white,onyx)
grp('Pump serum and dropper bottles','satin')
for i,x in enumerate([.299,.49,.686]):
    col=['D79565',mint,'E9ACA2'][i];p=(x,1.001,.068)
    lat(p,[(0,0),(.053,0),(.065,.01),(.065,.152),(.059,.167),(.032,.18),(.033,.201),(0,.201)],col,16)
    cyl(add(p,(0,.187,0)),.038,.04,onyx)
    cyl(add(p,(0,.192,0)),.04,.009,brass)
    if i==1:
        cyl(add(p,(0,.222,0)),.014,.031,steel);rb(add(p,(.028,.257,0)),(.105,.019,.032),onyx,.007)
    else:
        lat(p,[(0,.226),(.021,.226),(.019,.28),(.012,.294),(0,.297)],white,10)
    label(add(p,(0,.091,.066)),['VIT C','EMBUN','MAWAR'][i],.102,.045,onyx,white)
grp('Makeup brush roll','matte')
for i in range(5):
    x=.935+i*.097
    tube([(x,1.004,.002),(x,1.214+i*.012,.002)],.016,onyx)
    lat((x,1.214+i*.012,.002),[(0,0),(.017,0),(.027,.048),(.039,.071),(.045,.115),(.034,.13),(0,.14)],[brass,brass,'533025','713F32','C79472','D5A780'],10)
rb((1.125,1.073,.023),(.517,.145,.152),rouge,.014)
label((1.125,1.076,.100),'BEDAK BERANI',.29,.066,white,rouge)
flush()

# Sculpted footwear: forefoot, arch, heel and ankle sections from the side.
# Rings wrap a 3D last with varying width and slope across the instep.
def trainer(x,y,z,k,upper,midsole,det,high=False):
    def pt(px,py,pz):return (x+px*k,y+py*k,z+pz*k)
    profiles=[(-.155,.011,.034,.041),(-.143,.038,.024,.056),(-.107,.055,.022,.064),(-.063,.056,.024,.076),(-.022,.05,.025,.099),(.019,.042,.027,.122),(.05,.039,.028,.12),(.079,.038,.027,.092),(.113,.042,.025,.097),(.14,.035,.024,.113),(.15,.016,.026,.095)]
    vals=[(a,b,f,t+(.04 if high and a>.035 else 0)) for a,b,f,t in profiles]
    rings=[]
    for a,b,f,t in vals:
        rings.append([pt(a,f+(t-f)*q,b*l) for q,l in [(0,-.88),(.14,-1),(.55,-.89),(.9,-.58),(1,.06),(.91,.64),(.6,.91),(.14,1),(0,.91)]])
    for i in range(1,len(rings)):
        for j in range(9):
            q=[rings[i-1][j-1],rings[i-1][j],rings[i][j],rings[i][j-1]]
            cen=mul(add(pt(vals[i-1][0],(vals[i-1][2]+vals[i-1][3])/2,0),pt(vals[i][0],(vals[i][2]+vals[i][3])/2,0)),.5)
            face(q,upper if i not in [1,10] else det,sub(mul(add(q[0],q[2]),.5),cen))
    face(rings[0],det,(-1,0,0));face(rings[-1],det,X)
    def sole(height,d,material,wide):
        pts=[(a,-b*wide) for a,b,f,t in vals]+[(a,b*wide) for a,b,f,t in reversed(vals)]
        lower=[pt(a,height+(max(0,-a-.119)*.44),b) for a,b in pts]
        higher=[pt(a,d+(max(0,-a-.119)*.44),b) for a,b in pts]
        for i in range(len(pts)):
            face([lower[i-1],lower[i],higher[i],higher[i-1]],material,cross(Y,sub(lower[i],lower[i-1])))
        for j in range(1,len(vals)):
            for path,n in [(lower,(0,-1,0)),(higher,Y)]:face([path[j-1],path[j],path[-1-j],path[-j]],material,n)
    sole(.004,.017,coal,1.035);sole(.014,.0315,midsole,1.048)
    for i in range(8):
        a=vals[i+1][0]
        box(pt(a,.003,0),(.015*k,.006*k,vals[i+1][1]*1.92*k),coal)
    for seg in [[(-.04,.062,.063),(.049,.064,.063)],[(-.029,.061,.063),(-.035,.041,.060)],[(.034,.063,.063),(.041,.040,.058)],[(-.022,.073,.063),(.034,.075,.063)]]:
        tube([pt(*p) for p in seg],.0031*k,det,5)
    for i in range(5):
        a=-.051+.021*i;b=.027-i*.0016; h=.084+i*.0104
        tube([pt(a,h-.015,-b),pt(a-.008,h,.005),pt(a+.004,h-.014,b)],.0026*k,midsole,5)
    ball(pt(.089,.104+(.04 if high else 0),0),(.038*k,.007*k,.031*k),coal,10,4)
    ring(pt(.089,.103+(.04 if high else 0),0),.043*k,.032*k,.005*k,det,16,4,X,Z)
    tube([pt(.119,.040,.043),pt(.135,.06,.042),pt(.129,.082,.036)],.0022*k,det,5)
def bottle(x,y,z,c,title):
    p=(x,y,z)
    lat(p,[(0,0),(.048,0),(.054,.017),(.054,.148),(.051,.16),(.045,.166),(.046,.197),(.054,.204),(.054,.23),(.04,.244),(.035,.252),(0,.252)],c,14)
    cyl(add(p,(0,.248,0)),.039,.029,coal,12)
    cyl(add(p,(0,.277,0)),.02,.017,c,10)
    label(add(p,(0,.092,.055)),title,.085,.025,white,c)
def pack(x,y,z,c,trim,title,w=.35,h=.39):
    for d in [-1,1]:
        tube([(x+d*w*.32,y+h*.83,z-.068),(x+d*w*.48,y+h*.46,z-.126),(x+d*w*.362,y+.048,z-.065)],.024,trim,6)
    tube([(x-.066*cos(t),y+h-.013+.05*sin(t),z-.012) for t in [pi*i/8 for i in range(9)]],.009,coal,6)
    rb((x,y+h/2,z),(w,h,.19),c,.078,4)
    rb((x,y+.107,z+.104),(w*.875,.168,.059),trim,.029)
    box((x,y+.148,z+.138),(w*.699,.009,.011),coal)
    box((x+w*.32,y+.131,z+.146),(.011,.039,.008),silver)
    label((x,y+h*.757,z+.097),title,.164,.039,white,c)
start('AlIkhsan')
orange='ED5F23';lime='B6CE36'
furniture('Kaki Bangku',navy,white)
grp('Technical shoe risers','satin',False)
for x in (-.956,0,.956):
    plinth(x,.915,.826,.105,0,.393,navy)
    plaque(x,.962,.202,'LARI' if x<0 else 'GELANGGANG' if x==0 else 'BOLA  /  5',.408,.069,white,navy)
    if x<=0:shelf(x,1.272,.792,steel)
grp('Breathable road runners','matte')
trainer(-.966,1.02,.053,1.38,orange,white,coal)
trainer(-.996,1.272,.043,1.27,white,'DFE4EA',blue)
grp('High top court trainers','matte')
trainer(-.042,1.02,.077,1.29,navy,white,lime,True)
trainer(.011,1.272,.051,1.22,coal,silver,orange,True)
grp('Sprint hydration flasks','satin')
for i,x in enumerate([-1.367,-.55,.386]):bottle(x,.915,.294,[blue,orange,turq][i],'TEGUK')
grp('Match size football','satin')
c=(.803,1.151,.088)
cyl((c[0],1.02,c[2]),.091,.024,dark)
ball(c,.123,white,18,11)
# Twelve stitched pentagonal panels following a regular icosahedron.
g=(1+sqrt(5))/2
for d in [unit(v) for a in [-1,1] for b in [-1,1] for v in [(0,a,b*g),(a,b*g,0),(b*g,0,a)]]:
    u=unit(cross(d,Y));v=unit(cross(d,u))
    for index in range(5):
        a=tau*index/5;b=a+tau/5
        def mark(t,k=.353):return add(c,mul(unit(add(d,hoop((0,0,0),u,v,t,k))),.125))
        p=add(c,mul(d,.125))
        m=mark((a+b)/2,.297)
        face([p,mark(a),m],navy,d);face([p,m,mark(b)],navy,d)
        tube([mark(a,.377),mark((a+b)/2,.313),mark(b,.377)],.0023,orange,4)
grp('Reflective gym backpack','matte')
pack(1.207,1.02,.012,coal,orange,'SIMPANAN')
flush()

# Sports Direct. Machined hex weights, spiral EVA exercise mats, stitched
# sports carryall, channel-seamed basketball, tensioned strings and tennis balls.
start('SportsDirect')
royal='134081';signal='D32B32';brown='D2682C';rubber='222732'
furniture('Pecut Sikit',royal,white)
grp('Brushed red ticket rail','satin',False)
box((0,.789,.32),(3.01,.115,.025),signal)
for x,s in [(-1.134,'LATIHAN'),(-.42,'BERPASUKAN'),(.362,'BEG KIT'),(1.11,'RAKET')]:plaque(x,.786,.336,s,.401,.068,white,signal)
shelf(-1.147,1.189,.632,white)
grp('Hex training weights','steel')
for i,(x,y,z) in enumerate([(-1.126,.915,.101),(-1.112,1.189,.08)]):
    c=[rubber,signal][i]
    cyl((x-.135,y+.088,z),.022,.27,silver,12,X)
    cyl((x-.075,y+.088,z),.026,.15,steel,12,X)
    for j in range(11):cyl((x-.065+.013*j,y+.088,z),.027,.003,silver,10,X)
    for d in [-1,1]:
        q=(x+.165*d,y+.088,z)
        # Hex rubber heads and circular pressed metal endcaps.
        lat(q,[(0,-.064),(.088,-.064),(.1,-.051),(.1,.051),(.088,.064),(0,.064)],[coal,c,c,c,coal],6,X)
        cyl((q[0]+.067*d-.005,q[1],q[2]),.046,.01,silver,10,X)
        label((q[0],q[1],q[2]+.09),'5 KG' if i else '8 KG',.084,.031,white,c)
grp('Foam exercise mats','matte')
for i,x in enumerate([-.701,-.501]):
    col=[mint,'DB6F97'][i]
    p=(x,.915,-.069)
    cyl(p,.092,.538,col,17)
    for y in [.117,.428]:cyl(add(p,(0,y,0)),.095,.042,navy,17)
    tube([add(p,(.079,.146,.057)),add(p,(.106,.244,.073)),add(p,(.079,.449,.057))],.008,navy,5)
    tube([hoop(add(p,(0,.539,0)),X,Z,tau*j/16,.007+.00157*j) for j in range(53)],.0025,navy,4)
grp('Indoor basketball','matte')
c=(-.25,1.069,.123);r=.132
cyl((c[0],.915,c[2]),.089,.026,coal,15)
ball(c,r,brown,22,13)
ring(c,r+.0004,r+.0004,.003,coal,32,5,X,Z)
ring(c,r+.0004,r+.0004,.003,coal,32,5,Z,Y)
for side in (-1,1):
    path=[]
    for j in range(33):
        t=tau*j/32; v=.33+.236*cos(t)**2; s=sqrt(1-v*v)
        path.append(add(c,mul((side*v,s*cos(t),s*sin(t)),r+.0004)))
    tube(path,.003,coal,5,False)
grp('Weekend duffel','matte')
x=.337
rb((x,1.084,.012),(.545,.338,.321),rubber,.082,4)
for s in [-1,1]:
    rb((x+s*.288,1.058,.006),(.101,.286,.27),royal,.03,2)
    rb((x+s*.109,1.078,.177),(.031,.315,.014),signal,.006,1)
    tube([(x-.111*cos(t),1.218+.183*sin(t),.012+s*.147) for t in [pi*j/14 for j in range(15)]],.013,signal,6)
    tube([(x-.071*cos(t),1.22+.181*sin(t),.012+s*.147) for t in [pi*j/14 for j in range(5,10)]],.018,rubber,6)
rb((x,1.038,.195),(.414,.178,.049),royal,.021)
box((x,1.09,.223),(.372,.007,.005),silver)
box((x-.154,1.076,.229),(.01,.038,.007),silver)
label((x,1.018,.221),'PECUT',.157,.048,white,royal)
grp('Strung training racquets','satin')
for j,x in enumerate([.883,1.244]):
    cy=1.302;z=-.067+.048*j; col=[white,signal][j]
    rx,ry=.135,.164
    ring((x,cy,z),rx,ry,.012,col,26,7)
    for d in [-1,1]:
        tube([(x,1.028,z),(x+.026*d,1.082,z),(x+.071*d,1.181,z),(x+.094*d,1.203,z)],.009,col,7)
    tube([(x-.069,1.184,z),(x,1.166,z),(x+.069,1.184,z)],.009,col)
    cyl((x,.915,z),.021,.135,coal,12)
    for i in range(8):cyl((x,.923+i*.016,z),.022,.005,silver,9)
    cyl((x,.915,z),.025,.015,signal)
    # Thin taut crossing strings. Narrow strips facing the aisle, not wireframe.
    for i in range(-8,9):
        a=i/9; s=sqrt(1-a*a)
        box((x+rx*a,cy,z),(.0018,2*ry*s,.0014),silver)
        box((x,cy+ry*a,z+.0011),(2*rx*s,.0018,.0014),silver)
grp('Felt tennis balls','matte')
for i,x in enumerate([.918,1.085,1.254]):
    c=(x,.974,.182);r=.059
    ball(c,r,'D1D944',12,8)
    tube([add(c,mul(unit((cos(t),sin(t),.61*sin(2*t))),r+.0008)) for t in [tau*j/26 for j in range(27)]],.0027,white,4,False)
flush()
assert len(colors)<=128 and len(labels)<=48, (len(colors),len(labels))
(here/'paint.json').write_text(json.dumps(dict(colors=colors,labels=labels),indent=1),encoding='utf8')
# Runtime script unchanged.
print('Palette',len(colors),'colours',len(labels),'label tiles')
