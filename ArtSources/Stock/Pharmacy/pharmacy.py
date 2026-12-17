"""Original tabletop stock for the Last Shutter pharmacy. Units: metres.
Run Pharmacy.ps1 to create the offline Unity bundle and original label atlas.
The player's viewpoint faces +Z, opposite the display windows. Bake accordingly.
"""
from pathlib import Path
from math import sin, cos, pi, sqrt
import struct, gzip, json, sys
SRC=Path(__file__).resolve().parent
ART=SRC.parents[2]/'Assets/Resources/ShopStock/Pharmacy'
ART.mkdir(parents=True,exist_ok=True)
sys.dont_write_bytecode=True
sys.path.insert(0,str(SRC.parent/'CentralEast'))
import stock as kit
from stock import product, face, box, ring, decal, tex, panel, rod, off, sub, avg
kit.groups=[]
def uv(c,s=.5,t=.5):
    if c>=1000:
        k=c-1000
        return (((k%2)*512+9+494*s)/1024, 1-((k//2)*224+128+9+206*(1-t))/1024)
    return (((c%32)*32+4+s*24)/1024, 1-((c//32)*32+4+24*(1-t))/1024)
kit.uv=uv
ink='242d32'; white='f8f5e9'; paper='e4e0d2'; shade='bcb6a8'; turquoise='078778'
navy='235376'; amber='723721'; honey='964421'; bronze='5d2914'; steel='d0d5d5'; rust='c05032'
GAUZE=1000; PLASTER=1001; COTTON=1002; DRESSING=1003
DROPS=1004; SYRUP=1005; SWABS=1006; ROLL=1007
style=[turquoise,rust,navy,'586088','126375','915026','45488a','147274']
def sheet(P,c):
    face(P,c,(0,1,0))
    face(P,paper,(0,-1,0))
def carton(x,z,w,h,d,label,open_top=False):
    # Edge chamfers, trimmed end panel, end seals, tucked lid or splayed dust flaps.
    accent=style[label-1000]; front=z+d/2; back=z-d/2; L=x-w/2; R=x+w/2
    r=.0035
    outline=[(L+r,back),(R-r,back),(R,back+r),(R,front-r),(R-r,front),(L+r,front),(L,front-r),(L,back+r)]
    bottom=[(s,0,t) for s,t in outline]; top=[(s,h,t) for s,t in outline]
    face(bottom,paper,(0,-1,0))
    for k in range(8):
        P=[bottom[k-1],bottom[k],top[k],top[k-1]]
        normal=sub(avg(P),(x,h*.5,z))
        face(P,white if k%2 else paper,normal)
        if open_top:face(P,shade,(-normal[0],0,-normal[2]))
    panel(x,h*.515,front+.0005,w-.008,h*.906,label)
    face([(R-r,.007,back-.0005),(L+r,.007,back-.0005),(L+r,h-.006,back-.0005),(R-r,h-.006,back-.0005)],label,(0,0,-1),[(0,0),(1,0),(1,1),(0,1)])
    for s in (-1,1):
        for j in range(4):
            box(x+s*w/2,h*(.18+.072*j),z,.0018,.003,d*(.61 if j!=3 else .35),ink)
        box(x+s*w/2,h*.743,z,.0018,h*.28,d-.006,accent)
        box(x+s*w/2,h*.738,z,.0022,h*.042,d*.51,white)
    if not open_top:
        face(top,white,(0,1,0))
        box(x,h+.0006,back+.013,w-.007,.0016,.025,accent)
        box(x,h+.0008,front-.005,w-.011,.0018,.007,shade)
        box(x,h+.0018,front-.004,.037,.0019,.017,paper)
        return
    box(x,h-.025,z,w-.008,.002,d-.007,'5f5752')
    sheet([(L+r,h,back),(R-r,h,back),(R-.009,h+.075,back-.055),(L+.009,h+.075,back-.055)],white)
    sheet([(L+.009,h+.075,back-.055),(R-.009,h+.075,back-.055),(R-.024,h+.08,back-.076),(L+.024,h+.08,back-.076)],paper)
    sheet([(L+r,h,front),(R-r,h,front),(R-.018,h+.012,front+.023),(L+.018,h+.012,front+.023)],accent)
    for s in (-1,1):
        a=x+s*w/2
        sheet([(a,h,back+r),(a,h,front-r),(a+s*.03,h+.031,front-.018),(a+s*.029,h+.031,back+.022)],white)
    for k in range(5):
        zz=back+.018+k*(d-.036)/4
        box(x,h-.011+(k%2)*.004,zz,w-.017,.051,.014,white,.004)
        box(x,h+.012+(k%2)*.004,zz,w-.016,.008,.009,'c0dcd9',.003)
product('Gauze - folded cartons and exposed sachets',.21,.004,.072)
carton(-.87,.227,.248,.154,.109,GAUZE,True)
carton(1.463,.173,.231,.168,.116,GAUZE,True)
carton(-1.248,-.099,.23,.199,.123,GAUZE)
product('Plaster - adhesive dressing cartons',.26,.004,.072)
carton(-1.211,.166,.214,.129,.093,PLASTER)
carton(1.151,.194,.217,.139,.096,PLASTER)
product('Dressing - folded pad packs',.22,.004,.072)
carton(-.903,-.102,.24,.203,.114,DRESSING)
carton(1.467,-.146,.244,.19,.128,DRESSING)
def pillow(x,z,w,h,label):
    # Curved polythene body: bulging surface, folded gussets and heat-crimped ends.
    profile=[(0,.036,.437),(.016,.052,.47),(.036,.064,.491),(.081,.066,.497),(h-.033,.055,.47),(h-.013,.018,.455),(h,.011,.47)]
    edge=[]
    for y,d,k in profile:
        side=k*w
        edge.append([(x+a,y,z+b) for a,b in ((-side+.017,-d),(side-.017,-d),(side,-d*.68),(side,d*.68),(side-.017,d),(-side+.017,d),(-side,d*.68),(-side,-d*.68))])
    for base,cap in zip(edge,edge[1:]):
        for j in range(8):
            q=[base[j-1],base[j],cap[j],cap[j-1]]
            face(q,white if j in (1,5) else paper,sub(avg(q),(x,h*.5,z)))
    face(edge[0],paper,(0,-1,0));face(edge[-1],white,(0,1,0))
    for s in (-1,1):
        for j in range(1,4):
            a,b=edge[j][5],edge[j][4]
            c,d=edge[j+1][4],edge[j+1][5]
            t0=(a[1]-.016)/(h-.049)
            t1=(d[1]-.016)/(h-.049)
            P=[(x+(p[0]-x)*s,p[1],z+s*(p[2]-z+.0012)) for p in (a,b,c,d)]
            face(P,label,(0,0,s),[(0,t0),(1,t0),(1,t1),(0,t1)])
    for j in range(13):
        box(x+(j-6)*w*.066,h-.005,z,.005,.011,.033,'d0dada')
product('Cotton wool - crimped pillow packs',.39,.002,.072)
pillow(-1.528,.182,.25,.166,COTTON)
pillow(1.756,-.116,.262,.192,SWABS)
def bottle(x,z,tall,dropper):
    # Amber moulded bottle with graduated shoulder, foot and a torque-rib closure.
    R=.036 if dropper else .049
    neck=.017 if dropper else .027
    H=tall
    ring(x,0,z,[(0,R*.84),(.007,R),(H*.70,R*.99),(H*.77,R*.97),(H*.84,R*.81),(H*.88,neck),(H*.91,neck),(H*.925,neck+.003),(H*.945,neck+.003)],
         [bronze,'713719',honey,amber,bronze,honey,amber,amber],12)
    label=DROPS if dropper else SYRUP
    ring(x,0,z,[(H*.135,R),(H*.69,R)],white,12,cap=False)
    decal(x,H*.417,z,R+.0009,H*.523,label,1.33,10)
    # Ring of alternating knurl facets; no individual cylinder per groove.
    rim=neck+.005
    cap=ink if dropper else paper
    ring(x,H*.93,z,[(0,rim),(.006,rim),(.008,rim*.92),(.012,rim)],['c7bba6',bronze,cap],12)
    base=H*.93+.012
    P=[(x+cos(j*pi/14)*rim*(1.053 if j%2 else 1),base,z+sin(j*pi/14)*rim*(1.053 if j%2 else 1)) for j in range(28)]
    Q=[(i,b+.026,k) for i,b,k in P]
    for j in range(28):
        f=[P[j-1],P[j],Q[j],Q[j-1]]
        face(f,cap if j%2 else ('374040' if dropper else white),sub(avg(f),(x,base+.013,z)))
    face(Q,cap,(0,1,0))
    if dropper:
        ring(x,base+.026,z,[(0,.016),(.005,.012),(.011,.011),(.026,.012),(.034,.009),(.038,.004)],'292c31',11)
    else:
        ring(x,base+.026,z,[(0,rim),(.003,rim-.003)],white,12)
product('Amber syrup bottle - screw cap',.78,.039,.043)
for x,z,h in [(-1.558,-.138,.194),(-1.688,-.165,.152),(-1.82,-.13,.178),(.836,-.057,.199),(.977,-.082,.166),(1.136,-.126,.19)]:
    bottle(x,z,h,False)
product('Dropper bottle - black rubber bulb',.57,.04,.052)
for x,z in [(1.723,.201),(1.843,.18),(-1.796,.023)]:
    bottle(x,z,.113,True)
def bandage(x,z,R,W):
    # Cotton crepe raised off its shadow, annular core, visible wound layers.
    m=18
    def path(ro,depth):
        return [(x+ro*cos(j*pi*2/m),R+ro*sin(j*pi*2/m),z+depth) for j in range(m)]
    outer=path(R,W/2); rear=path(R,-W/2); r=.022
    inner=path(r,W/2); far=path(r,-W/2)
    for i in range(m):
        n=(cos((i-.5)*pi*2/m),sin((i-.5)*pi*2/m),0)
        face([outer[i-1],outer[i],rear[i],rear[i-1]],white if i%4 else paper,n)
        face([inner[i-1],inner[i],far[i],far[i-1]],'a88562',(-n[0],-n[1],0))
        face([rear[i-1],rear[i],far[i],far[i-1]],paper,(0,0,-1))
    seq=[(r,0),(r+.002,.001),(R*.56,.001),(R*.59,0),(R*.79,.001),(R*.816,0),(R,0)]
    for j in range(1,len(seq)):
        a=path(seq[j-1][0],W/2+seq[j-1][1]);b=path(seq[j][0],W/2+seq[j][1])
        for k in range(m):face([a[k-1],a[k],b[k],b[k-1]],['a38c6e',white,shade,'fdfbf4',shade,paper][j-1],(0,0,1))
    # Printed wrap spans the crown of the roll with spiral exposed at front.
    for i in range(10):
        def p(u,v):
            angle=pi*(.10+u*.80)
            return (x+cos(angle)*(R+.0009),R+sin(angle)*(R+.0009),z+v)
        u=i/10;v=u+.1
        face([p(u,.023),p(v,.023),p(v,-.023),p(u,-.023)],turquoise,(cos((u+.05)*pi),sin((u+.05)*pi),0))
    # A soft peeled length, lying across the worktop.
    sheet([(x-R*.81,R*.41,z-W/2),(x-R*.81,R*.41,z+W/2),(x-R-.013,.006,z+W/2),(x-R-.013,.006,z-W/2)],paper)
    sheet([(x-R-.013,.006,z-W/2),(x-R-.013,.006,z+W/2),(x-R-.052,.001,z+W/2+.006),(x-R-.052,.001,z-W/2+.006)],white)
product('Crepe bandage - wound open core',.105,.002,.066)
bandage(.869,.218,.075,.132)
bandage(-1.802,.257,.072,.13)
def foil(x,z):
    box(x,.0022,z,.174,.0042,.094,'a4afb4',.002)
    box(x,.0044,z,.168,.0017,.089,'d3d8df')
    for i in range(4):
        for j in range(2):
            xx=x-.0615+i*.041; zz=z-.021+j*.042
            ring(xx,.005,zz,[(0,.016),(.002,.016),(.003,.013),(.009,.011),(.011,.009),(.012,.005)],
                ['eceee4','788391','c2cbd1','cbd8d6','e6ede8'],8,.793)
            box(xx,.0173,zz,.012,.0009,.0009,'919da5')
    for j in range(3):box(x-.041+j*.041,.0056,z,.001,.0004,.088,'878f9a')
    box(x,.0056,z,.164,.0005,.001,'9aa0a5')
product('Foil blister strip - eight embossed wells',.62,.74,.026)
foil(-1.246,.385)
foil(.885,.408)
stream=bytearray(b'EAS3')+struct.pack('<i',len(kit.groups))
tris=0
for label,g,m,e,vertices,triangles in kit.groups:
    assert len(vertices)<65535
    name=label.encode(); stream+=struct.pack('<B',len(name))+name+struct.pack('<3fii',g,m,e,len(vertices),len(triangles))
    for x,y,z,a,b,c,u,v in vertices:
        # Rotate the gallery authoring orientation 180 degrees for the pharmacy.
        assert .69<=abs(x)<=1.98 and -.000001<=y<=.36 and abs(z)<=.54,(label,x,y,z)
        assert abs(a*a+b*b+c*c-1)<.001 and 0<=u<=1 and 0<=v<=1
        stream+=struct.pack('<8f',-x,y,-z,-a,b,-c,u,v)
    for tri in triangles:stream+=struct.pack('<HHH',*tri)
    tris+=len(triangles); print(label,len(triangles))
print(len(kit.groups),'groups',tris,'triangles')
assert len(kit.groups)==8 and tris<10000 and len(kit.colours)<=128
(ART/'Pharmacy.bytes').write_bytes(gzip.compress(stream,mtime=0))
(ART/'Pharmacy.bytes.meta').write_text('fileFormatVersion: 2\nguid: 55b0775d27164857ad9355e372946fc5\nTextScriptImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
(SRC/'stock.json').write_text(json.dumps({'colours':kit.colours,'style':style}))
