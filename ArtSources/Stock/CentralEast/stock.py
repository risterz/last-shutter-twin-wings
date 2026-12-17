"""Original SI-scale merchandise meshes for the east side of the pharmacy gallery.
Run CentralEast.ps1 to bake the stock data, contact print and offline colour atlas.
Coordinates below are showroom coordinates: x increases toward the viewer's right,
y is height above shop floor, z projects toward the customer. X flips on export.
"""
from math import sqrt, pi, sin, cos, atan2, hypot
from pathlib import Path
import json,struct,gzip,hashlib,random
ROOT = Path(__file__).resolve().parents[3]
ART = ROOT/'Assets/Resources/ShopStock/CentralEast'
ART.mkdir(exist_ok=True, parents=True)
SRC=Path(__file__).resolve().parent
rnd=random.Random(124)
def off(a,b): return tuple(x+y for x,y in zip(a,b))
def sub(a,b): return tuple(x-y for x,y in zip(a,b))
def mul(a,f): return tuple(x*f for x in a)
def dot(a,b): return sum(x*y for x,y in zip(a,b))
def cross(a,b): return (a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0])
def unit(a):
    d=sqrt(dot(a,a)); return mul(a,1/d) if d>1e-10 else (0,1,0)
def avg(seq): return tuple(sum(x)/len(seq) for x in zip(*seq))
def guid(n): return hashlib.md5(('ls-east04/'+n).encode()).hexdigest()
colours=[]; art=[]
def tex(c):
    if isinstance(c,int): return c
    if c not in colours: colours.append(c)
    return colours.index(c)
def badge(name,bg,fg,accent,extra=''):
    val=[name,bg,fg,accent,extra]
    if val not in art: art.append(val)
    return 1000+art.index(val)
def uv(c,s=.5,t=.5):
    if c>=1000:
        i=c-1000;return (((i%4)*256+6+244*s)/1024,1-((i//4)*64+256+6+52*(1-t))/1024)
    return (((c%16)*64+6+52*s)/1024,1-((c//16)*32+4+24*(1-t))/1024)
def begin(name,gloss=.34,metal=.01,light=.22):
    global pts,triangles,lut
    pts=[];triangles=[];lut={}
    groups.append((name,gloss,metal,light,pts,triangles))
def product(name,*properties): begin('Product - '+name,*properties)
def vertex(a,n,w):
    # Unity +Z forward; physical front faces +Z. Preserve outward normals.
    v=(-a[0],a[1],a[2],-n[0],n[1],n[2],*w)
    k=struct.pack('<8f',*v)
    if k not in lut: lut[k]=len(pts);pts.append(v)
    return lut[k]
def add(a,b,c):
    if a==b or a==c or c==b:return
    p,q,r=pts[a],pts[b],pts[c]
    n=cross(sub(q[:3],p[:3]),sub(r[:3],p[:3]))
    if dot(n,n) < 1e-18:return
    if dot(n,avg([p[3:6],q[3:6],r[3:6]]))<0:b,c=c,b
    triangles.append((a,b,c))
def face(P,c,n=None,UV=None):
    c=tex(c);norm=unit(cross(sub(P[1],P[0]),sub(P[-1],P[0])))
    if n is not None and dot(norm,n)<0:norm=mul(norm,-1)
    T=[vertex(p,norm,uv(c,*(UV[i] if UV else (.5,.5)))) for i,p in enumerate(P)]
    for i in range(1,len(P)-1):add(T[0],T[i],T[i+1])
def panel(x,y,z,w,h,c):
    face([(x-w/2,y-h/2,z),(x+w/2,y-h/2,z),(x+w/2,y+h/2,z),(x-w/2,y+h/2,z)],c,(0,0,1),[(0,0),(1,0),(1,1),(0,1)])
def box(x,y,z,w,h,d,c,bevel=0):
    r=min(bevel,.49*min(w,h,d))
    pts2=[(-w/2,-d/2),(w/2,-d/2),(w/2,d/2),(-w/2,d/2)] if not r else [
        (-w/2+r,-d/2),(w/2-r,-d/2),(w/2,-d/2+r),(w/2,d/2-r),
        (w/2-r,d/2),(-w/2+r,d/2),(-w/2,d/2-r),(-w/2,-d/2+r)]
    B=[(x+a,y-h/2,z+b) for a,b in pts2]; T=[(i,y+h/2,k) for i,j,k in B]
    face(B,c,(0,-1,0));face(T,c,(0,1,0))
    for i in range(len(B)):
        P=[B[i-1],B[i],T[i],T[i-1]];face(P,c,sub(avg(P),(x,y,z)))
def extrude(outline,z,depth,c,side=None):
    # convex silhouette in x/y, bevel and layering supplied by profile.
    F=[(x,y,z+depth/2) for x,y in outline]; B=[(x,y,z-depth/2) for x,y in outline]
    face(F,c,(0,0,1));face(B,c,(0,0,-1))
    centre=avg(F)
    for i in range(len(F)):
        P=[F[i-1],F[i],B[i],B[i-1]];face(P,side or c,sub(avg(P),centre))
def ring(x,y,z,profile,c,N=12,scale=1,cap=True):
    # Pairs are height,radius; each band has analytic smooth normals, hard rim breaks.
    start=pi/2
    def circle(a,r,b):
        return [(x+cos(start+i*2*pi/N)*r, y+a,z+sin(start+i*2*pi/N)*r*scale) for i in range(N)]
    cs=[c]*(len(profile)-1) if isinstance(c,(str,int)) else c
    for (ya,ra),(yb,rb),color in zip(profile,profile[1:],cs):
        P,Q=circle(ya,ra,0),circle(yb,rb,0)
        S=tex(color)
        def knot(i):
            a=start+i*2*pi/N
            return unit((cos(a)*(yb-ya),ra-rb,sin(a)*(yb-ya)/scale))
        P=[vertex(p,knot(i),uv(S)) for i,p in enumerate(P)]
        Q=[vertex(p,knot(i),uv(S)) for i,p in enumerate(Q)]
        for i in range(N):
            add(P[i-1],P[i],Q[i]);add(P[i-1],Q[i],Q[i-1])
    if cap:
        for (dy,r),normal,color in [(profile[0],-1,cs[0]),(profile[-1],1,cs[-1])]:
            if r>0.0001:face(circle(dy,r,0),color,(0,normal,0))
def rod(A,B,r,c,N=8,r2=None):
    t=unit(sub(B,A)); i=unit(cross(t,(1,0,0) if abs(t[0])<.8 else (0,0,1)));j=unit(cross(t,i))
    S=tex(c)
    def normal(k):return off(mul(i,cos(k*2*pi/N)),mul(j,sin(k*2*pi/N)))
    Na=[normal(k) for k in range(N)]
    P=[off(A,mul(n,r)) for n in Na];Q=[off(B,mul(n,r if r2 is None else r2)) for n in Na]
    V=[vertex(p,n,uv(S)) for p,n in zip(P,Na)];W=[vertex(q,n,uv(S)) for q,n in zip(Q,Na)]
    for k in range(N):add(V[k-1],V[k],W[k]);add(V[k-1],W[k],W[k-1])
    face(P,c,mul(t,-1));face(Q,c,t)
def cable(P,r,c,N=6):
    for a,b in zip(P,P[1:]):rod(a,b,r,c,N)
def blob(x,y,z,r,c,h=1,N=6):
    ring(x,y,z,[(-h*r,.15*r),(-.35*h*r,.92*r),(.35*h*r,.92*r),(h*r,.15*r)],c,N)
def plate(x,y,z,r,c):
    ring(x,y,z,[(0,r*.75),(.007,r*.79),(.023,r),(.029,r),(.029,.95*r),(.013,r*.72)],c,14)
def decal(x,y,z,r,h,c,theta=1.08,N=10):
    for i in range(N):
        def pos(u,v):
            a=(2*u-1)*theta;return (x+sin(a)*r,y+(v-.5)*h,z+cos(a)*r)
        t=i/N;k=(i+1)/N
        face([pos(t,0),pos(k,0),pos(k,1),pos(t,1)], c,(0,0,1),[(t,0),(k,0),(k,1),(t,1)])
def finish(name):
    stream=bytearray(b'EAS3')+struct.pack('<i',len(groups)); total=0
    for label,g,m,e,vs,ts in groups:
        assert len(vs)<65535
        s=label.encode();stream+=struct.pack('<B',len(s))+s+struct.pack('<3fii',g,m,e,len(vs),len(ts))
        for v in vs:
            assert abs(v[0])<=1.6 and .06999<=v[1]<=1.68 and abs(v[2])<=.40001,(label,v)
            assert abs(dot(v[3:6],v[3:6])-1)<.001
            stream+=struct.pack('<8f',*v)
        for f in ts:stream+=struct.pack('<HHH',*f)
        total+=len(ts)
        print(label,len(vs),len(ts))
    assert total<10000,(name,total)
    dest=ART/(name+'.bytes'); dest.write_bytes(gzip.compress(bytes(stream),mtime=0))
    print('PACK',name,total,'tris',len(groups),'renderers',dest.stat().st_size,'bytes')
    (ART/(name+'.bytes.meta')).write_text('fileFormatVersion: 2\nguid: '+guid(name)+'\nTextScriptImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
def pack(name,colour,glow,board,stamp,shelf=.87):
    global groups
    groups=[]
    begin('Active joinery - '+name,.33,.14,.15)
    box(0,.128,0,3.06,.11,.61,ink,.018)
    box(0,.5,-.018,3,.66,.57,colour,.026)
    for i in range(-2,3):
        x=i*.58
        box(x,.513,.27,.558,.59,.022,board,.007)
        box(x,.747,.29,.245,.014,.018,trim)
        for j in [-1,1]:box(x+j*.11,.747,.282,.012,.024,.02,trim)
    box(0,shelf-.04,0,3.12,.08,.698,colour,.027)
    box(0,shelf-.028,.352,3.10,.022,.01,glow)
    box(0,shelf-.067,.35,3.08,.011,.008,trim)
    box(0,1.164,-.30,3.02,.676,.031,board,.012)
    for i in [-1,1]:
        box(1.515*i,1.18,-.27,.033,.705,.087,trim)
        box(1.514*i,1.179,-.22,.012,.63,.014,glow)
    box(0,1.50,-.23,3.054,.038,.187,colour)
    box(0,1.476,-.15,3.01,.013,.019,warm)
    box(0,.547,.295,.867,.25,.036,colour,.017)
    panel(0,.547,.315,.827,.204,stamp)
    begin('Counter lights - '+name,.4,.04,.72)
    box(0,.788,.355,3.08,.009,.009,glow)
    for i in [-1,1]:box(i*1.5,1.18,-.217,.008,.59,.008,warm)
def card(x,y,z,label,width=.287,height=.075):
    box(x,y+height/2,z,width+.012,height+.012,.012,ink,.003)
    panel(x,y+height/2,z+.0068,width,height,label)

ink='19222d'; satin='303b45'; trim='9ea9a7'; ivory='f2ebde'; warm='fff1c3'; cream='ffe2ac'; gold='dfaa51'
forest='124340'; walnut='783b25'; green='029545'; blue='0678b9'; plum='6e238c'; lavender='bb74ec'; orange='ea701a'; red='cf2427'


if __name__=="__main__":
    # Conbini: deep triangular nori wraps, filled cut sandwiches, matcha soft serve,
    # chilled pudding and PET cold brew bottles. Raised centre level gives depth.
    pack('FamilyMart','1187ac',green,'e0e9db',badge('FamilyMart','ffffff',blue,green,'FRESH  /  DAILY'))
    begin('Conbini - floating shelf',.52,.18)
    box(0,1.16,-.145,2.96,.036,.25,ivory,.012)
    box(0,1.159,-.017,2.954,.023,.014,green)
    for x in [-1.33,-.59,.59,1.33]:box(x,1.028,-.225,.018,.236,.031,trim)
    for i in range(4):
        xx=(-1.10+i*.74)
        card(xx,.791,.364,badge(['ONIGIRI','SANDO','SOFUTO','PUDDING'][i],ivory,blue,green,['TUNA MAYO','EGG & SALAD','MATCHA','CARAMEL'][i]))
    product('Onigiri - nori wraps',.48)
    for i in range(4):
        x=-1.38+i*.185
        z=.135 if i%2 else .11
        y=.875
        shape=[(x-.088,y+.009),(x-.078,y),(x+.078,y),(x+.088,y+.009),(x+.085,y+.032),(x+.013,y+.156),(x-.012,y+.156),(x-.086,y+.03)]
        extrude(shape,z,.085,'153434','163126')
        for k in range(7):
            xx=x+(k-3)*.017
            rod((xx,y+.012,z+.043),(xx,y+.044+.021*(3-abs(k)),z+.043),.0012,'235144',4)
        box(x,y+.145,z,.028,.031,.088,red if i%2==0 else orange,.005)
        panel(x,y+.082,z+.046,.104,.046,badge('TUNA' if i%2 else 'SALMON',ivory,ink,'d56747' if i%2 else '317763','ONIGIRI'))
        rod((x-.061,y+.039,z+.0435),(x,y+.146,z+.0435),.0014,trim,5)
    product('Sandwich - visible cut layers',.25)
    for i in range(3):
        x=-.579+i*.217
        y=.873
        z=.128
        # Bread front and back form wedges, with alternating tomato, egg, lettuce.
        outline=[(x-.096,y+.002),(x+.096,y+.002),(x-.087,y+.166)]
        for j,(col,dep) in enumerate([('f6db9b',.032),('ce6551',.015),('f2bd42',.018),('7ca854',.017),('fff2d5',.037)]):
            outline=[(x-.087,y+.002),(x+.091,y+.002),(x-.087,y+.169)]
            extrude(outline,z,dep,col,'c68947' if j in [0,4] else col);z+=dep*.5+[.015,.018,.017,.037,.016][j]*.5
        for j in range(3): rod((x-.081,y+.006+j*.012,z-.006),(x+.052-j*.013,y+.006+j*.012,z-.006),.005,['a74a31','ffcb42','719841'][j],5)
        panel(x-.064,y+.08,z-.005,.036,.045,badge('FM','fbf6e5',green,blue))
    product('Sofuto - matcha and milk twists',.36)
    for i in range(3):
        x=.097+i*.223;z=.123
        ring(x,.87,z,[(0,.062),(.076,.074),(.083,.078),(.088,.078)],[blue,ivory,green],12)
        ring(x,.956,z,[(0,.067),(.022,.067),(.03,.052),(.039,.064),(.056,.060),(.070,.041),(.081,.051),(.101,.041),(.109,.03),(.119,.036),(.136,.027),(.155,.007)],['a1bc67' if i!=1 else 'fbe8c3',ivory,'9cbb60' if i!=1 else ivory]*4,12)
        decal(x,.916,z,.075,.031,badge('SOFUTO',ivory,green,blue),.95,7)
    product('Custard - caramel pots',.49)
    for i in range(3):
        x=.831+i*.228;z=.117
        ring(x,.87,z,[(0,.068),(.009,.074),(.090,.081),(.095,.088),(.101,.088),(.103,.079),(.109,.073)],[ivory,cream,walnut,'a35728','dca561','955123'],12)
        ring(x,.979,z,[(0,.030),(.015,.035),(.028,.022),(.04,.009)],ivory,9)
        decal(x,.923,z,.080,.026,badge('CUSTARD','fde7b4',walnut,gold),.76,6)
    product('Chilled latte and fruit milk bottles',.62,.035)
    for i in range(12):
        x=-1.33+i*.242;z=-.134
        c=['b98056','f2b8ac','f3e7c1','76c3b6'][i//3]
        ring(x,1.178,z,[(0,.05),(.012,.059),(.145,.059),(.159,.053),(.184,.032),(.198,.032),(.201,.038),(.223,.038),(.226,.032)],[c,c,c,c,c,ivory,blue if i<6 else green,ivory],10)
        decal(x,1.27,z,.0596,.059,badge(['LATTE','BERRY','MILK','MELON'][i//3],ivory,blue,green,'FAMILY / CHILLED'),1.02,7)
    finish('FamilyMart')

    # Padini: broad draped garments with articulated shoulders at different
    # heights. Front folds are modelled rather than applied as a printed image.
    pack('Padini','422e28',gold,'87674c',badge('P A D I N I','171619',ivory,gold,'CONCEPT  STORE'))
    begin('Atelier - wall mounted brass rail',.61,.65)
    rod((-1.405,1.58,-.123),(1.405,1.58,-.123),.011,gold)
    for x in (-1.37,1.37):
        rod((x,.867,-.176),(x,1.579,-.123),.013,'9c7948')
        box(x,.883,-.176,.098,.024,.091,walnut)
    def hanger(x):
        cable([(x-.22,1.45,-.109),(x,1.52,-.10),(x+.22,1.45,-.109)],.012,walnut)
        rod((x,1.515,-.106),(x,1.58,-.121),.006,gold)
        rod((x,1.571,-.124),(x+.022,1.59,-.111),.006,gold)
    def cloth(x,y,w,h,c,second,shine,style):
        hanger(x)
        cols=18;rows=7
        contour=[]
        for j in range(rows+1):
            v=j/rows
            row=[]
            for k in range(cols+1):
                u=2*k/cols-1
                side=(.89+.06*cos(v*2*pi)+.11*max(0,(v-.65)/.35))*w*.5
                if style==2:side*=1+.24*(1-v)
                xx=x+u*side
                yy=y+v*h+.006*cos(u*3*pi)*(1-v)-(.089*abs(u)**1.7+.052*max(0,1-abs(u)*3))*v**6
                z=-.04+.012*cos(u*5*pi+v*.73)*(.92-.4*v)+.014*(1-u*u)+.017*max(0,v-.5)
                row.append((xx,yy,z))
            contour.append(row)
        for j in range(rows):
            for i in range(cols):
                P=[contour[j][i],contour[j][i+1],contour[j+1][i+1],contour[j+1][i]]
                face(P, c if style!=1 or j not in (2,4) else second,(0,0,1))
        for s in (0,cols):
            for j in range(rows):
                a,b=contour[j][s],contour[j+1][s]
                face([a,b,(b[0],b[1],-.175),(a[0],a[1],-.175)],second,(-1 if s==0 else 1,0,0))
        for j in (0,rows):
            for i in range(cols):
                a,b=contour[j][i],contour[j][i+1]
                face([a,b,(b[0],b[1],-.175),(a[0],a[1],-.175)],second,(0,-1 if j==0 else 1,0))
        # Finished placket, short sleeves, volume at shoulder and folded cuffs.
        for s in (-1,1):
            def O(a,b):return (x+s*a*w,y+h-b*h)
            sleeve=[O(.355,.118),O(.535,.168),O(.71,.43),O(.54,.502),O(.365,.344)]
            extrude(sleeve,-.092,.123,c,second)
            extrude([O(.696,.413),O(.714,.432),O(.54,.503),O(.529,.480)],-.092,.128,second)
            if style!=1:
                extrude([O(0,.118),O(.106,.018),O(.194,.067),O(.111,.22)],-.003,.025,second)
        if style==1:
            cable([(x-.095,y+h-.029,.003),(x-.049,y+h-.087,.008),(x+.047,y+h-.087,.008),(x+.092,y+h-.029,.003)],.009,second)
        else:
            box(x+.001,y+h*.453,.002,.026,h*.797,.016,second,.005)
            for j in range(5):rod((x,y+.092+j*h*.14,.011),(x,y+.092+j*h*.14,.016),.0064,shine,7)
            for side in [-1,1]:
                px=x+side*w*.254
                extrude([(px-.049,y+h*.7),(px+.049,y+h*.7),(px+.049,y+h*.538),(px,y+h*.492),(px-.049,y+h*.538)],-.012,.008,second)
                box(px,y+h*.679,-.001,.107,.025,.009,c)
        cable([(x-.08,y+h-.041,.014),(x-.099,y+h-.143,.017)],.002,walnut,4)
        panel(x-.098,y+h-.161,.020,.045,.065,badge('P',ink,ivory,gold))
    product('Poplin camp shirt - welt pockets',.12)
    cloth(-1.025,.906,.43,.617,'e2caa2','b9a382','fcf1dc',0)
    product('Striped cotton crew neck',.095)
    cloth(-.344,.924,.421,.58,'263e59','e8dfcf',ivory,1)
    product('Belted sage blouse - draped hem',.12)
    cloth(.339,.896,.438,.623,'60877a','365e58',gold,2)
    box(.339,1.115,.002,.435,.033,.018,'373332',.004)
    box(.339,1.115,.019,.055,.041,.012,gold)
    box(.339,1.115,.026,.042,.028,.006,'373332')
    product('Denim overshirt - flap pockets',.12)
    cloth(1.022,.905,.431,.602,'435e7c','263e59','ac8960',0)
    product('Folded knitwear - ribbed edging',.082)
    for n,x in enumerate([-.986,.998]):
        for i in range(3):
            a=x+(.004 if i%2 else -.013);y=.893+i*.047
            c=['35475f','b6905d','b05a4b','edad86','f2ebe2','c7987b'][i+n*3]
            box(a,y,.172,.38,.045,.252,c,.021)
            rod((a-.176,y,.295),(a+.176,y,.295),.020,c,8)
            for dx in [-.125,.093]:box(a+dx,y,.312,.008,.023,.007,'d7ccb2')
            if i==2:panel(a,y,.318,.073,.024,badge('P D N',ink,ivory,gold))
    product('Structured handbag - saddlery and brass',.33)
    for n,x in enumerate([-.335,.34]):
        y=.872;z=.19;c=['9a5330','38414b'][n]
        extrude([(x-.146,y),(x+.146,y),(x+.15,y+.027),(x+.119,y+.187),(x-.119,y+.187),(x-.15,y+.027)],z,.167,c,'312321')
        extrude([(x-.123,y+.183),(x+.123,y+.183),(x+.108,y+.111),(x,y+.097),(x-.108,y+.111)],.277,.017,'7f3f24' if not n else '272f39')
        cable([(x+.078*cos(pi*i/8),y+.173+.122*sin(pi*i/8),.201) for i in range(9)],.009,c)
        box(x,y+.108,.29,.056,.023,.009,gold,.003)
        for k in [-1,1]:box(x+k*.083,y+.162,.289,.013,.023,.012,gold)
    finish('Padini')


    # Hardware: multiple plated and molded components. Inclined shafts and
    # closed contours modeled independently. No consumer hazard simulation.
    lemon='ffcc20'; bright='e0392b'; carbon='222831'; steel='bbccd5'; dark='778690'
    pack('MrDiy','34363d',lemon,'5a616a',badge('MR.D.I.Y.',lemon,'d72320',ink,'HOME   /   TOOLS'))
    begin('Powder coated tool backboard',.47,.23)
    for i in range(11):
        box(-1.38+i*.276,1.178,-.264,.012,.534,.019,'343c47')
    for j in range(4):box(0,.971+j*.138,-.251,2.898,.01,.016,'a8aba5')
    product('Double-shot grip screwdrivers',.51,.24)
    for i in range(4):
        x=-1.36+i*.103;z=-.162
        y=1.0+(.02 if i%2 else 0)
        ring(x,y,z,[(0,.023),(.009,.036),(.048,.039),(.118,.028),(.126,.041),(.142,.041),(.146,.012)],[lemon,carbon,carbon,lemon,carbon,lemon],9)
        for s in (-1,1):
            rod((x+.017*s,y+.023,z+.031),(x+.011*s,y+.112,z+.026),.005,lemon,5)
        rod((x,y+.146,z),(x,y+.345,z),.0075,steel)
        extrude([(x-.014,y+.357),(x+.014,y+.357),(x+.006,y+.329),(x-.006,y+.329)],z,.01,dark)
        rod((x-.039,y+.134,z-.014),(x-.039,y+.134,-.274),.007,dark)
        rod((x+.039,y+.134,z-.014),(x+.039,y+.134,-.274),.007,dark)
    card(-1.205,1.399,-.248,badge('DRIVERS',lemon,ink,red))
    product('Combination pliers - pivot joint',.55,.24)
    for n,x in enumerate([-.778,-.527]):
        y=1.178;z=-.147
        for k in [-1,1]:
            def O(a,b):return (x+k*a,y+b)
            grip=[(-.011,-.007),(.015,-.065),(.035,-.135),(.024,-.187)]
            P=[(x+k*a,y+b,z) for a,b in grip]
            cable(P,.019,bright if n==0 else lemon,9)
            rod(P[-2],P[-1],.02,carbon,9)
            extrude([O(.006,.083),O(.008,.111),O(.024,.108),O(.038,.039),O(.026,.008),O(-.013,-.017),O(-.028,.007)],z+.001*k,.028,steel,dark)
            box(x+k*.013,y+.088,z+.017,.005,.031,.003,carbon)
        rod((x,y,z+.006),(x,y,z+.031),.031,dark,10)
        rod((x,y,z+.031),(x,y,z+.036),.015,steel,10)
        box(x,y+.118,z-.039,.13,.012,.014,dark)
    card(-.649,1.399,-.248,badge('PLIERS',lemon,ink,red))
    product('Metric set squares and rule',.46,.4)
    for n,x in enumerate([-.193,.215]):
        offset=.007*n
        box(x,1.193,-.168+offset,.041,.414,.014,steel,.005)
        box(x+.099,.997,-.161+offset,.244,.048,.027,carbon)
        box(x+.104,1.011,-.145+offset,.242,.006,.012,lemon)
        for i in range(24):
            box(x+.013-(.004 if i%5==0 else 0),1.07+i*.013,-.159+offset,.014 if i%5 else .025,.0017,.004,ink)
        rod((x,1.386,-.153+offset),(x,1.386,-.142+offset),.009,carbon,8)
        box(x-.042,1.193,-.24,.02,.432,.015,dark)
    card(.069,1.399,-.248,badge('SQUARE',lemon,ink,red))
    product('Fitted wrench rail',.63,.68)
    for i in range(5):
        x=.538+i*.141;y=1.153+.008*i;z=-.168
        rod((x,y-.091,z),(x,y+.123-i*.009,z),.011,steel,8)
        for j in [1,-1]:
            e=y+(.127-i*.009 if j>0 else -.092)
            cable([(x+k*.025,e-.001*j,z) for k in [-.6,.6]],.012,steel,7)
            for s in [-1,1]:
                rod((x+.016*s,e,z),(x+.028*s,e+.035*j,z),.012,steel,7)
        rod((x,1.184,z-.01),(x,1.184,-.24),.014,lemon)
    box(.821,1.184,-.193,.747,.043,.022,carbon,.008)
    card(.846,1.399,-.248,badge('SPANNER',lemon,ink,red))
    product('Stackable cantilever tool cases',.41,.15)
    for n,x in enumerate([-.991,1.003]):
        y=.871;z=.119
        c=carbon if n else bright
        box(x,y+.088,z,.559,.175,.292,c,.025)
        box(x,y+.179,z,.578,.028,.302,carbon,.013)
        box(x,y+.215,z,.567,.056,.291,lemon if n else bright,.018)
        for s in [-1,1]:
            box(x+.187*s,y+.178,z+.154,.056,.074,.017,steel,.004)
            box(x+.187*s,y+.172,z+.170,.041,.022,.012,dark,.004)
            box(x+.266*s,y+.084,z+.145,.035,.155,.012,carbon,.003)
            box(x+.104*s,y+.281,z,.029,.085,.039,carbon,.009)
        box(x,y+.319,z,.229,.033,.048,carbon,.011)
        for j in range(7):box(x-.075+.025*j,y+.32,z+.023,.008,.022,.005,dark)
        panel(x,y+.098,z+.148,.207,.056,badge('MR.D.I.Y.',lemon,red,ink))
    product('Rubberized retractable tape',.53,.14)
    for i in range(3):
        x=-.339+i*.334;y=.872;z=.138
        box(x,y+.079,z,.182,.158,.13,carbon,.024)
        rod((x,y+.088,z+.054),(x,y+.088,z+.077),.077,lemon,12)
        rod((x,y+.088,z+.077),(x,y+.088,z+.082),.055,carbon,12)
        panel(x,y+.088,z+.085,.082,.04,badge(str([3,5,8][i])+' M',carbon,ivory,lemon))
        cable([(x+.089,y+.055,z),(x+.119,y+.068,z),(x+.127,y+.018,z),(x+.09,y+.014,z)],.004,carbon)
        box(x-.082,y+.029,z+.013,.045,.013,.086,steel)
        box(x-.103,y+.023,z+.013,.008,.028,.083,dark)
    finish('MrDiy')

    # Beverage bar. Front-facing rows of modeled tapioca, faceted drinks, cream
    # and fitted lids. Craft packs and tins share the same dark violet counter.
    pack('Tealive','422050',lavender,'52236f',badge('tealive',plum,ivory,lavender,'BREW  /  SHAKE  /  LIVE'))
    begin('Tea bar - split level rack',.4,.12)
    box(0,1.113,-.156,2.911,.039,.224,'8d70a0',.015)
    box(0,1.106,-.034,2.913,.016,.008,lavender)
    for x in [-1.392,-.505,.51,1.392]:box(x,.991,-.2,.022,.222,.034,'8c6d9d')
    def boba(x,y,z,tea,kind,seal,dome):
        ring(x,y,z,[(0,.049),(.006,.056),(.022,.059),(.045,.06),(.145,.075),(.166,.078),(.173,.081),(.179,.082)],
             ['ded4ba','492d28','745039',tea,tea,'faf2e9','e6dbd0'],12)
        if not dome:
            ring(x,y+.179,z,[(0,.084),(.007,.084),(.011,.077)],seal,12)
        else:
            ring(x,y+.179,z,[(0,.084),(.009,.086),(.011,.078),(.042,.065),(.063,.041),(.074,.021)],['e3dde7','faf3f8','fcebdc','f7ede1','e7d7c2'],12)
            for j in [-1,0,1]:
                u=x+.034*j;v=y+.221-.009*abs(j)
                box(u,v,z+.059,.021,.011,.014,'8f6146',.003)
        for i in range(9):
            a=(i-4)*.312
            h=.034 if i%2 else .017
            blob(x+.058*sin(a),y+h,z+.058*cos(a),.009,'2b1d28',1,5)
        decal(x,y+.108,z,.0745,.042,badge('tealive',plum,ivory,'b687d5'),.84,9)
        rod((x,y+.187,z-.003),(x+.037,y+(.326 if dome else .277),z),.0071,seal,7)
        if kind:card(x,.809,.364,badge(kind,'ede1f2',plum,'c798ca'),.176,.041)
    product('Tapioca milk tea - sealed cups',.64,.017)
    for j in range(3):boba(-1.30+.238*j,.872,.123,['be8254','dca56f','a07563'][j],['ORIGINAL','BROWN SUGAR','BOBA'][j],plum,False)
    product('Matcha frappe - whipped domes',.57)
    for j in range(3):boba(-.48+.244*j,.872,.115,['a0bb74','7f9657','abce82'][j],['MATCHA','LATTE','JASMINE'][j],plum,True)
    product('Fruit tea - strawberry and mango',.55)
    for j in range(3):boba(.42+.252*j,.872,.119,['eba197','e4a23f','e8cd76'][j],['BERRY','MANGO','LEMON'][j],plum,j!=1)
    product('Tea leaf refill pouches',.31,.035)
    for i in range(5):
        x=-1.23+i*.272; z=-.150; y=1.133
        c=['60299a','8c3fbf','43684d','82432e','624281'][i]
        # gusseted side and tapered shoulder; crimps and two heat seals.
        B=[(x-.084,y,z+.055),(x+.084,y,z+.055),(x+.092,y+.141,z+.059),(x+.092,y+.226,z+.009),(x-.092,y+.226,z+.009),(x-.092,y+.141,z+.059)]
        A=[(a,b,2*z-k) for a,b,k in B]
        for j in range(6):
            P=[B[j-1],B[j],A[j],A[j-1]];face(P,c,sub(avg(P),(x,y+.1,z)))
        for L,s in [(B,1),(A,-1)]:
            face([L[0],L[1],L[2],L[-1]],c,(0,0,s))
            face([L[-1],L[2],L[3],L[4]],c,(0,0,s))
        box(x,y+.224,z,.186,.011,.022,ivory,.003)
        panel(x,y+.092,z+.061,.155,.057,badge(['ROAST','EARL GREY','MATCHA','COCOA','TARO'][i],ivory,plum,'b4aa82','LEAF  BLEND'))
    product('Tea caddies - lipped metal tins',.58,.27)
    for i in range(5):
        x=.226+i*.247;z=-.152; y=1.133
        ring(x,y,z,[(0,.073),(.012,.079),(.147,.079),(.15,.082),(.178,.082),(.182,.074)],[gold,['522261','73528b','a570bc','945cac','4e2762'][i],gold,'d3ad70',gold],12)
        decal(x,y+.084,z,.0794,.052,badge('tealive',plum,ivory,'b290d3','PREMIUM TEA'),.90,8)
    product('Cold brew - handled bottle',.56)
    x=1.267;z=.117;y=.871
    ring(x,y,z,[(0,.057),(.007,.066),(.181,.066),(.212,.043),(.224,.037),(.228,.043),(.255,.043)],['cb9b6b','e2bc7e','e5cc94','d4ad78',ivory,plum],14)
    decal(x,y+.109,z,.0666,.043,badge('ORIGINAL',plum,ivory,lavender),1.04,9)
    cable([(x+.029,y+.245,z),(x+.083,y+.271,z),(x+.09,y+.233,z),(x+.044,y+.219,z)],.006,plum,6)
    finish('Tealive')
    print('Palette:',len(colours),'Label tiles:',len(art))
    assert len(colours)<=128 and len(art)<=48
    (SRC/'stock.json').write_text(json.dumps({'colours':colours,'art':art},ensure_ascii=False),encoding='utf-8')
