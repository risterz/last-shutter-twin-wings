# LAST SHUTTER | Cinema Walk - offline 3D stock authoring program.
# SI units. Windows Python >=3.10, standard library only. Run from ArtSources/Stock/WestNorth.
from math import *
import struct, json, random, pathlib, uuid, os, sys, zlib
here=pathlib.Path(__file__).resolve().parent
project=here.parents[2]
out=project/'Assets/Resources/ShopStock/WestNorth'
out.mkdir(parents=True,exist_ok=True)
rnd=random.Random(74219)
def uid(name):return uuid.uuid5(uuid.NAMESPACE_DNS,'lastshutter-westnorth.'+name).hex
def meta(p,mode='TextScriptImporter'):
    f=pathlib.Path(str(p)+'.meta')
    if not f.exists():
        f.write_text(f'fileFormatVersion: 2\nguid: {uid(p.name)}\n'+('folderAsset: yes\n' if p.is_dir() else '')+f'{mode}:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
meta(out,'DefaultImporter')
# Retain the atlas slots when adding meshes to a signed-off palette.
_palette=here/'palette.json'
_data=json.loads(_palette.read_text(encoding='utf-8')) if _palette.exists() else {}
COL={v:i for i,v in enumerate(_data.get('colours',[]))}
LAB={v:i for i,v in enumerate(_data.get('labels',[]))}
products=[]
classes=[]
def key(col):
    if col.startswith('@'): return LAB.setdefault(col,len(LAB)) + 128
    return COL.setdefault(col,len(COL))
def uv(k,u=.5,v=.5):
    if k>=128:
        i=k-128
        return ((256*(i%8)+5+246*u)/2048,1-(256+192*(i//8)+5+182*(1-v))/1024)
    return ((64*(k%32)+7+50*u)/2048,1-(64*(k//32)+7+50*(1-v))/1024)
def add(a,b):return tuple(x+y for x,y in zip(a,b))
def sub(a,b):return tuple(x-y for x,y in zip(a,b))
def mul(a,n):return tuple(x*n for x in a)
def dot(a,b):return sum(x*y for x,y in zip(a,b))
def cross(a,b):return a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]
def unit(a):return mul(a,1/sqrt(max(1e-20,dot(a,a))))
def normal(a,b,c):return unit(cross(sub(b,a),sub(c,a)))
X,Y,Z=(1,0,0),(0,1,0),(0,0,1)
def group(name,smooth=.44,metal=.015):
    global vtx,idx,cache
    vtx=[];idx=[];cache={}
    products.append([name,smooth,metal,vtx,idx])
def vert(p,n,uv):
    t=tuple(round(i,6) for i in p+n+uv)
    if t in cache:return cache[t]
    i=len(vtx);vtx.append(t);cache[t]=i
    return i
def poly(ps,col,ns=None,ts=None):
    k=key(col)
    if ns is None:
        n=normal(*ps[:3]);ns=[n]*len(ps)
    if ts is None:ts=((0,0),(1,0),(1,1),(0,1))
    vs=[vert(p,n,uv(k,*t)) for p,n,t in zip(ps,ns,ts)]
    for i in range(2,len(ps)):
        a,b,c=ps[0],ps[i-1],ps[i]
        if dot(cross(sub(b,a),sub(c,a)),cross(sub(b,a),sub(c,a)))>1e-19:
            idx.extend((vs[0],vs[i-1],vs[i]))
def block(x,y,z,w,h,d,col,rot=0):
    # Oriented local prism; front/right/up as seen from +Z.
    R=(cos(rot),0,sin(rot));F=(-sin(rot),0,cos(rot))
    def at(s,t,u):return add((x,y,z),add(mul(R,s*w/2),add(mul(Y,t*h/2),mul(F,u*d/2))))
    for axes in (((-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1)),((1,-1,-1),(-1,-1,-1),(-1,1,-1),(1,1,-1)),((-1,1,1),(1,1,1),(1,1,-1),(-1,1,-1)),((-1,-1,-1),(1,-1,-1),(1,-1,1),(-1,-1,1)),((1,-1,1),(1,-1,-1),(1,1,-1),(1,1,1)),((-1,-1,-1),(-1,-1,1),(-1,1,1),(-1,1,-1))):
        poly([at(*j) for j in axes],col)
def front(x,y,z,w,h,col):
    poly([(x-w/2,y-h/2,z),(x+w/2,y-h/2,z),(x+w/2,y+h/2,z),(x-w/2,y+h/2,z)],col,ts=((1,0),(0,0),(0,1),(1,1)))
def lathe(x,y,z,profile,col,n=14,scale=1,angle=0,tilt=0):
    # Profile follows underside -> outside -> rim -> inside, supports elliptical sections.
    def rot(P):a,b,c=P;return (a*cos(tilt)-b*sin(tilt),a*sin(tilt)+b*cos(tilt),c)
    def pos(r,h,t):return add((x,y,z),rot((r*sin(t),h,r*cos(t)*scale)))
    for seg,((r,h),(s,k)) in enumerate(zip(profile,profile[1:])):
        c=col if type(col)==str else col[seg%len(col)]
        def nn(t):return rot(unit(((k-h)*sin(t),r-s,(k-h)*cos(t)/scale)))
        for i in range(n):
            a=angle+tau*i/n;b=angle+tau*(i+1)/n
            pts=[pos(r,h,a),pos(r,h,b),pos(s,k,b),pos(s,k,a)]
            normals=[nn(a),nn(b),nn(b),nn(a)]
            ts=[(i/n,0),((i+1)/n,0),((i+1)/n,1),(i/n,1)]
            if r==0:
                pts.pop(1);normals.pop(1);ts.pop(1)
            elif s==0:
                pts.pop(3);normals.pop(3);ts.pop(3)
            poly(pts,c,normals,ts)
def cyl(x,y,z,r,h,c,n=12):
    lathe(x,y,z,[(0,0),(r,0),(r,h),(0,h)],c,n)
def sticker(x,y,z,r,s,h,col,d=1.02,n=10):
    for i in range(n):
        a=d*(2*i/n-1);b=d*(2*(i+1)/n-1)
        def pp(t,r,y):return (x+(r+.0018)*sin(t),y,z+(r+.0018)*cos(t))
        p=[pp(a,r,y),pp(b,r,y),pp(b,s,y+h),pp(a,s,y+h)]
        p0=unit((sin(a),(r-s)/h,cos(a)));p1=unit((sin(b),(r-s)/h,cos(b)))
        poly(p,col,[p0,p1,p1,p0],[(1-i/n,0),(1-(i+1)/n,0),(1-(i+1)/n,1),(1-i/n,1)])
def tube(a,b,r,c,n=6,cap=True):
    d=unit(sub(b,a));t=unit(cross(d,Y if abs(d[1])<.9 else X));u=cross(d,t)
    def nr(i):return add(mul(t,cos(tau*i/n)),mul(u,sin(tau*i/n)))
    for i in range(n):
        q=nr(i);v=nr(i+1)
        p=[add(a,mul(q,r)),add(a,mul(v,r)),add(b,mul(v,r)),add(b,mul(q,r))]
        poly(p,c,[q,v,v,q])
        if cap:poly([a,p[1],p[0]],c);poly([b,p[3],p[2]],c)
def fruit(x,y,z,rx,ry,rz,c,n=9,m=5,bump=0,rot=0):
    def R(p):a,b,d=p;return (a*cos(rot)-b*sin(rot),a*sin(rot)+b*cos(rot),d)
    def P(i,j):
        t=tau*i/n;v=pi*(j/m-.5)
        a,b,d=cos(v)*sin(t),sin(v),cos(v)*cos(t)
        k=1+bump*sin(t*3+v*2)*cos(v)*cos(v*6+t)
        return add((x,y,z),R((rx*a*k,ry*b*k,rz*d*k))),R(unit((a/rx,b/ry,d/rz)))
    for j in range(m):
        for i in range(n):
            q=[P(i,j),P(i+1,j),P(i+1,j+1),P(i,j+1)]
            if j==0:q.pop(1)
            if j==m-1:q.pop(3)
            poly([p[0] for p in q],c,[p[1] for p in q])
def wafer(x,y,z,w,h,d,c,fold=.12):
    rows=[(0,.39,.38),(.15,.5,.5),(.64,.49,.43),(.88,.45,.11),(.93,.5,.032),(1,.50,.032)]
    def ring(k):
        hh,a,b=rows[k];return [(x+a*w*s,y+hh*h,z+b*d*t) for s,t in ((-1,1),(1,1),(1,-1),(-1,-1))]
    for j in range(len(rows)-1):
        p,q=ring(j),ring(j+1)
        for i in range(4):poly([p[i],p[(i+1)%4],q[(i+1)%4],q[i]],c)
    poly(ring(0)[::-1],c);poly(ring(len(rows)-1),c)
    block(x,y+.95*h,z,w,.006,.009,'c39959')
def cabinet(base,face,rail,shelf=True):
    group('Cabinet | fitted joinery',.41,.09)
    for s in (-1,1):
        block(1.38*s,.43,0,.13,.71,.54,base)
        block(1.38*s,.138,0,.14,.05,.57,rail)
    block(0,.455,-.012,2.94,.566,.613,face)
    for i in range(4):
        xx=(i-1.5)*.726
        block(xx,.46,.300,.713,.535,.025,base)
        block(xx,.46,.32,.635,.432,.01,face)
        block(xx,.642,.334,.118,.012,.016,rail)
    block(0,.752,0,3.035,.056,.692,rail)
    block(0,.794,0,3.065,.046,.707,'e5d4b9')
    block(0,.824,0,3.08,.014,.708,'fff5e4')
    if shelf:
        for s in (-1,1):block(1.396*s,1.041,-.246,.039,.427,.048,rail)
        block(0,1.253,-.200,2.886,.034,.298,base)
        block(0,1.24,-.047,2.88,.018,.014,rail)
        block(0,1.228,-.059,2.82,.004,.014,'fff1cf')
B=.831;T=1.270
def save(store):
    count=sum(len(p[-1])//3 for p in products)
    allverts=[v for p in products for v in p[-2]]
    bounds=[(round(min(v[i] for v in allverts),4),round(max(v[i] for v in allverts),4)) for i in range(3)]
    print(store,'triangles',count,'verts',len(allverts),'bounds',bounds,'groups',len(products)-1)
    assert len(products)>=5 and count<12500
    assert all(low>=lo and high<=hi for (low,high),lo,hi in zip(bounds,(-1.6,.07,-.4),(1.6,1.68,.4)))
    path=out/(store+'.bytes')
    with path.open('wb') as f:
        f.write(struct.pack('<4sH',b'WNS2',len(products)))
        for name,gloss,metal,verts,ids in products:
            n=name.encode('ascii')
            assert len(verts)<65536 and len(ids)%3==0 and 0<max(ids)<len(verts)
            f.write(struct.pack('<B',len(n))+n+struct.pack('<ffHI',gloss,metal,len(verts),len(ids)))
            for v in verts:
                a,b,c,d,e,g,u,w=v
                assert .98<d*d+e*e+g*g<1.02 and 0<=u<=1 and 0<=w<=1
                f.write(struct.pack('<hhhhhhHH',*(int(round(q*12000)) for q in v[:3]),*(int(round(q*32766)) for q in v[3:6]),int(u*65535+.5),int(w*65535+.5)))
            f.write(struct.pack('<'+'H'*len(ids),*ids))
    meta(path)
    products.clear()

# Branded beverage packaging, with wrapped UV labels, rolled rims, lip and recessed caps.
def cup(x,y,z,h,r,c,label,lid,straw=False):
    lathe(x,y,z,[(0,0),(r*.74,0),(r*.78,.009),(r*.99,.96*h),(r, h),(r*1.055,h+.004),(r*1.055,h+.011),(r*.88,h+.015),(r*.86,h+.012),(0,h+.012)],
        [c,c,c,c,lid,lid,lid,lid,lid],16)
    sticker(x,y+h*.21,z,r*.822,r*.946,h*.55,label,1.07,10)
    if straw:
        cyl(x+.014,y+h+.012,z,.013,.008,lid,8)
        tube((x+.014,y+h+.014,z),(x+.039,y+h+.096,z+.005),.0078,'bfa27d',7)
        tube((x+.039,y+h+.096,z+.005),(x+.041,y+h+.102,z+.005),.005,'594637',7)
    else:
        cyl(x,y+h+.012,z,r*.79,.014,lid)
        fruit(x,y+h+.027,z+r*.61,.012,.0018,.005,'1c2026',7,3)
def tin(x,y,z,r,h,c,lab):
    lathe(x,y,z,[(0,0),(r,0),(r,.010),(r*.975,.012),(r*.975,h-.026),(r*1.02,h-.022),(r*1.02,h-.003),(r*.98,h),(0,h)],[c,'c39959',c,c,'d2b574',c,'c39959',c],14)
    sticker(x,y+h*.2,z,r*.975,r*.975,h*.55,lab,1.,8)
def tea_urn(x,y,z,size,c):
    S=size
    lathe(x,y,z,[(r*S,h*S) for r,h in [(0,0),(.086,0),(.089,.012),(.122,.07),(.126,.117),(.101,.155),(.083,.17),(.092,.19),(.031,.208),(0,.208)]],
          [c,'b69153',c,c,c,'d4b570',c,c,'f6e8c5'],16)
    fruit(x,y+.221*S,z,.022*S,.017*S,.022*S,'b07e3d',10,5)
    for i in range(9):
        a=pi*(i/9-.5);b=pi*((i+1)/9-.5)
        def pt(t):return (x+S*(.076+.102*cos(t)),y+S*(.114+.074*sin(t)),z)
        tube(pt(a),pt(b),.012*S,c,7,False)
    for i in range(3):
        def P(j):return (x-S*(.090+.043*j),y+S*(.077+.032*j+.006*j*j),z)
        tube(P(i),P(i+1),(.036-.007*i)*S,c,9)
def leaf(x,y,z,L,col='548634',ang=.3):
    p=(x,y,z);r=(x+L*cos(ang),y+.4*L,z+L*sin(ang))
    m=mul(add(p,r),.5)
    a=add(m,(-L*.23*sin(ang),L*.09,L*.23*cos(ang)));b=add(m,(L*.23*sin(ang),L*.09,-L*.23*cos(ang)))
    for tri in ((p,a,r),(p,r,b)):
        poly(tri,col);poly(tri[::-1],col)
def booth(x,y,z,sz,k,base='332a26'):
    block(x,y+.051*sz,z,.20*sz,.102*sz,.024*sz,base)
    front(x,y+.051*sz,z+.0125*sz,.187*sz,.09*sz,k)
def tray(x,y,z,w,d,base):
    block(x,y+.013,z,w,.026,d,base)
    for k in (-1,1):
        block(x+k*(w-.01)/2,y+.024,z,.01,.034,d,base)
        block(x,y+.024,z+k*(d-.01)/2,w,.034,.01,base)
def plate(x,y,z,r,c='fff4dc',accent='9c4637',scale=1):
    lathe(x,y,z,[(0,0),(r*.64,0),(r*.72,.008),(r,.032),(r,.041),(r*.95,.044),(r*.92,.043),(r*.70,.021),(0,.021)],
          [c,c,c,c,c,accent,c,c],16,scale)
def bowl(x,y,z,r,c='fff4dc',scale=1):
    lathe(x,y,z,[(0,0),(r*.47,0),(r*.52,.012),(r*.78,.30*r),(r,.75*r),(r*.98,.79*r),(r*.91,.79*r),(r*.86,.66*r),(0,.62*r)],[c,c,c,c,c,'9c4637',c,c],14,scale)
def toast(x,y,z,r,col='c37632'):
    # Sweep a tapered laminated cross-section along a crescent, pinching at the fold lines.
    def section(j,i):
        q=(j-18)/18; a=q*1.35;t=tau*i/10
        u=.386*r*(1-.84*abs(q)**1.53)
        fold=(.88,.99,1,.98,.96,.81)[j%6] if j!=18 else .98
        w=u*fold
        nn=(-sin(a)*sin(t),cos(t),cos(a)*sin(t))
        p=(x+r*.77*sin(a),y+.84*u,z+.83*r*(1-cos(a)))
        return add(p,mul(nn,w)),nn
    for j in range(36):
        for i in range(10):
            q=[section(j,i),section(j,i+1),section(j+1,i+1),section(j+1,i)]
            c=col if j%6 not in (0,4,5) else ('a9653b' if j%6==5 else 'e6ac55')
            if i in (4,5):c='f7c66a'
            poly([p[0] for p in q],c,[p[1] for p in q])
    for j in (0,36):
        cap=mul(add(section(j,0)[0],section(j,5)[0]),.5)
        for i in range(10):
            p=[cap,section(j,i)[0],section(j,i+1)[0]]
            poly(p if j else p[::-1],'e6ac55')
def packet(x,y,z,c,label):
    wafer(x,y,z,.175,.255,.105,c)
    front(x,y+.102,z+.060,.145,.093,label)
    block(x,y+.215,z,.159,.006,.044,'dec28b')
def chagee():
    cabinet('75362d','36261e','c39959')
    group('Product - CHAGEE jasmine milk tea | tall iced tumblers',.34)
    for i in range(6):
        cup(-1.28+i*.183,B,.126,.266 if i%2 else .235,.075,'fff2dc' if i%3 else '902f2a','@jasmine' if i%3 else '@dahong','9d302a',True)
    group('Product - Da Hong Pao | sealed loose-leaf tea caddies',.59,.16)
    for i in range(7):
        tin(-1.2+i*.225,T,-.192,.092,.25 if i%2 else .276,'9d302a' if i%2 else 'e9d8ac','@dahong' if i%2 else '@oolong')
    group('Product - Oolong and jasmine | foil tea pouches',.41)
    for i in range(4):
        packet(.48+i*.23,T,-.184,'177369' if i%2 else '902f2a','@oolong' if i%2 else '@jasmine')
    group('Product - Gongfu tea set | glazed pot and four cups',.68)
    tray(.52,B,.048,1.23,.492,'9a502b')
    tea_urn(.46,B+.029,.008,1.21,'b3d1ba')
    for i in range(4):
        x=.02+.327*i
        zz=.19
        lathe(x,B+.027,zz,[(0,0),(.039,0),(.063,.042),(.061,.048),(.057,.049),(.054,.039),(0,.036)],['b3d1ba','dce6d0','c39959','f8ead2','eff4d7','783e18'],12)
    group('Product - Red plum tea | carry gift carton',.37)
    block(1.294,B+.147,.065,.281,.294,.217,'902f2a')
    block(1.294,B+.269,.065,.289,.041,.222,'ab4734')
    front(1.294,B+.122,.175,.238,.158,'@dahong')
    for k in (-1,1):tube((1.294+.065*k,B+.28,.06),(1.294+.065*k,B+.347,.06),.006,'d4b570')
    tube((1.229,B+.347,.06),(1.359,B+.347,.06),.006,'d4b570')
    save('Chagee')
def scoop(x,y,z,r,c,detail=False):
    fruit(x,y,z,r,r*.87,r,c,11,6,.095)
    if detail:
        for i in range(6):
            a=i*tau/6
            fruit(x+cos(a)*r*.71,y-r*.39,z+sin(a)*r*.71,.034,.024,.034,c,6,3,.1)
        for i in range(8):
            a=tau*i/8;v=.24+(i%3)*.19
            xx=x+r*.976*cos(a)*cos(v);zz=z+r*.976*sin(a)*cos(v)
            tube((xx-.008,y+v*r*.82,zz),(xx+.006,y+v*r*.82+.006,zz),.0037,'774423' if i%2 else 'f9c76a',5,False)
def inside():
    cabinet('176069','98c1bc','d3ab6d')
    group('Product - Gelato counter | strawberry, pistachio and cocoa scoops',.38)
    for j,c in enumerate(['efaab3','8fbb7b','96553a']):
        x=-1.13+.416*j
        block(x,B+.072,.032,.385,.143,.421,'899ba8')
        block(x,B+.141,.032,.398,.021,.445,'d8ddd1')
        block(x,B+.146,.032,.365,.019,.409,c)
        for u in (-1,1):
            for v in (-1,1):scoop(x+u*.086,B+.169,.031+v*.092,.091,c)
        booth(x,B+.012,.26,1.14,['@berry','@pistachio','@chocolate'][j],'123741')
    group('Product - Waffle cones | double scoop and sprinkle stand',.35)
    block(.585,B+.089,.071,.983,.043,.22,'c39959')
    for i in (-1,1):block(.585+.465*i,B+.044,.071,.029,.088,.20,'164444')
    for i,c in enumerate(['f3cb90','efaab3','8fbb7b','96553a']):
        x=.24+.225*i
        lathe(x,B+.023,.07,[(.005,0),(.069,.185),(.073,.194),(.071,.207),(0,.207)],['e2a750','c07939','ffcc79','a66125'],13)
        for j in range(4):
            # Crossing wafer seams rise from the narrow tip toward the rim.
            for sign in (1,-1):
                def P(k):
                    a=j*pi/2+sign*.43*k;rr=.008+.0158*k
                    return (x+rr*sin(a),B+.036+.045*k,.07+rr*cos(a))
                for k in range(4):
                    tube(P(k),P(k+1),.0023,'af7139',4,False)
        scoop(x,B+.246,.07,.087,c,True)
        if i in (1,3):
            scoop(x+.005,B+.359,.062,.077,'f3cb90' if i==1 else 'efaab3',True)
            fruit(x+.017,B+.433,.063,.020,.019,.019,'b93624',7,4,.04)
            tube((x+.017,B+.444,.063),(x+.009,B+.476,.062),.0029,'447635',5,False)
        else:
            tube((x-.021,B+.304,.063),(x-.043,B+.377,.062),.010,'c37632',7)

    group('Product - Take-home ice cream | sealed pint tubs',.42)
    for i in range(8):
        x=-1.237+.354*i
        c,lab=[('c6e1d1','@pistachio'),('f8dca7','@chocolate'),('e5a0b4','@berry')][i%3]
        lathe(x,T,-.192,[(0,0),(.087,0),(.108,.167),(.112,.169),(.112,.197),(.104,.201),(0,.201)],[c,c,'fff1d6','fff1d6','c39959','f8efd8'],12)
        sticker(x,T+.023,-.192,.09,.106,.119,lab,.98)
    group('Product - Fresh mango sundae with wafer sticks',.59)
    x=1.26
    lathe(x,B,.135,[(0,0),(.098,0),(.072,.014),(.024,.029),(.028,.087),(.112,.146),(.121,.187),(0,.188)],'daf0dc',12)
    scoop(x,B+.221,.135,.095,'fac353',True)
    for i in (-1,1):tube((x+.028*i,B+.249,.08),(x+.084*i,B+.413,.069),.011,'c37632',8)
    save('InsideScoop')

def bottle(x,y,z,c,cap,lab,s=1):
    lathe(x,y,z,[(r*s,h*s) for r,h in [(0,0),(.054,0),(.061,.01),(.061,.192),(.057,.211),(.026,.24),(.025,.272),(.03,.274),(.03,.304),(.026,.31),(0,.31)]],[c,c,c,c,c,c,cap,cap,cap,cap],12)
    sticker(x,y+.041*s,z,.061*s,.061*s,.118*s,lab,1.28,9)
def gigi():
    cabinet('1b4384','102544','9dabae')
    group('Product - GIGI iced latte | paper cups and sip lids',.36)
    for i in range(5):
        cup(-1.27+i*.196,B,.138,.21+(i%2)*.047,.075,'244f9f' if i%2 else 'e9f0ef','@gigi' if i%2 else '@latte','233644',i%2==0)
    group('Product - Cold brew | amber glass bottles',.69,.04)
    for i in range(6):
        bottle(.15+i*.221,T,-.185,'532918' if i%2 else 'e7cba1','282929', '@brew' if i%2 else '@latte')
    group('Product - Espresso roast | valve bags',.41)
    for i in range(6):
        x=-1.251+i*.222
        packet(x,T,-.187,'283e59' if i%2 else 'e5c586','@gigi' if i%2 else '@roast')
        cyl(x,T+.257,-.19,.009,.006,'c39959',8)
    group('Product - Breakfast | butter croissants',.32)
    tray(.849,B,.065,1.045,.475,'a9653b')
    for k in range(3):
        toast(.492+.353*k,B+.030,.085,.161)
    group('Product - Espresso and cappuccino | bone china cups',.66)
    for i in range(2):
        x=-.245+.334*i;z=.045
        c='f7eed5' if i else '204e9a'
        plate(x,B,z,.151,'e9f0ef','204e9a')
        lathe(x,B+.022,z,[(0,0),(.052,0),(.071,.028),(.081,.101),(.078,.109),(.073,.109),(.073,.099),(0,.098)],[c,c,c,c,c,'fcf1da','8b4822'],16)
        for j in range(8):
            def P(j):
                a=pi*(j/8-.5)
                return (x+.068+.055*cos(a),B+.082+.036*sin(a),z)
            tube(P(j),P(j+1),.009,c,6,False)
        for j in range(3):
            fruit(x+.01*j,B+.122,z+.017*(j-1),.032-.005*j,.001,.010,'f5e1bb',6,3)
    save('GigiCoffee')
def sidecrate(x,y,z):
    block(x,y+.016,z,.61,.032,.443,'9f5833')
    for k in (-1,1):
        for d in (-1,1):block(x+.29*k,y+.080,z+.195*d,.033,.149,.037,'88422a')
        block(x+.293*k,y+.077,z,.02,.095,.425,'ba7445')
        for j in (0,1):block(x,y+.048+.048*j,z+.207*k,.61,.039,.02,'cb8d4c')
def groceries():
    cabinet('33624a','294533','c39959')
    for n,(c,r,lab,product) in enumerate([('b93624','e35534','@apples','Gala apple crates'),('f39a27','eda131','@citrus','Citrus and mandarins'),('689837','a1bd4d','@pears','Conference pears')]):
        group('Product - Fresh produce | '+product,.49)
        x=-1.06+n*.72;z=.061
        sidecrate(x,B,z)
        for i in range(4):
            for j in range(3):
                xx=x+(i-1.5)*.133;zz=z+(j-1)*.122
                s=.062*(.91+.15*rnd.random())
                yy=B+.093+rnd.random()*.014
                col=c if (i+j)%3 else r
                fruit(xx,yy,zz,s,s*(1.22 if n==2 else .98),s,col,8,5,.09)
                if n==2:fruit(xx-.012,yy+.053,zz,.042,.055,.042,col,7,4,.027)
                st=yy+(.098 if n==2 else .050)
                if n!=1:
                    tube((xx-.008,st,zz),(xx-.017,st+.028,zz),.0038,'532918',4,False)
                    leaf(xx-.012,st+.019,zz,.046,'447635',i+j)
        booth(x,B+.043,.299,1.29,lab,'223831')
    group('Product - Pantry | olive oil and orange juice bottles',.62)
    for i in range(7):
        x=-1.28+i*.182
        bottle(x,T,-.18,'435925' if i<4 else 'eb8e25','c39959' if i<4 else '44965e','@olives' if i<4 else '@juice',1.08)
    group('Product - Preserve jars | berry and forest honey',.64)
    for i in range(6):
        x=.152+i*.21;c='842330' if i%2 else 'ba6826'
        lathe(x,T,-.187,[(0,0),(.068,0),(.075,.014),(.075,.132),(.063,.15),(.073,.152),(.073,.175),(0,.175)],[c,c,c,c,'b38a37','d4a754','bd943c'],12)
        sticker(x,T+.021,-.187,.075,.075,.09,'@jam' if i%2 else '@honey')
    group('Product - Bakery | seeded sourdough loaves',.29)
    sidecrate(1.062,B,.061)
    for i in range(3):
        x=.883+i*.18
        fruit(x,B+.124,.055,.081,.092,.190,'c68135',12,7,.019)
        for j in (-1,0,1):
            def score(k):
                dx=k*.024;dz=.072*j+k*.011
                return (x+dx,B+.124+.092*sqrt(1-(dx/.081)**2-(dz/.19)**2),.055+dz)
            for k in range(-2,2):tube(score(k),score(k+1),.0059,'f7c66a',5,False)
        for j in range(15):
            a=j*2.39; d=.63+.17*cos(j*.44)
            fruit(x+.081*d*cos(a),B+.125+.092*sqrt(1-d*d),.055+.19*d*sin(a),.003,.0023,.007,'faf1cf',4,3)
    save('JayaGrocer')
def chicken():
    cabinet('712a1d','5b1c13','d39a45',False)
    # A raised shelf is intentionally set back to leave foreground plates readable.
    for k in (-1,1):block(1.352*k,1.015,-.219,.048,.369,.046,'c39959')
    block(0,1.2,-.211,2.826,.042,.313,'8e462d')
    group('Product - Chicken rice | fragrant rice and cucumber set',.46)
    for k in (-1,1):
        x=.379*k;z=.098
        plate(x,B,z,.318,'f8f0de','9f372a',.78)
        lathe(x+.112,B+.021,z,[(0,0),(.12,0),(.107,.078),(.087,.119),(.066,.132),(0,.133)],'faf1cf',14)
        for n in range(50):
            a=n*2.399;h=(n*23%51)/51
            if n<15:
                radius=.059*sqrt(h); yy=.155
            else:
                yy=.078+h*.072
                radius=.114-(yy-.078)*.59
            fruit(x+.112+cos(a)*radius,B+yy,z+sin(a)*radius,.006,.004,.008,'e7d4aa' if n%3 else 'fff4dc',4,3,.03,a)

        for j in range(4):
            fruit(x-.157+.019*j,B+.059,z+(j-1.5)*.068,.096,.038,.051,'c57324' if j%2==0 else 'da873c',8,5,.09)
            fruit(x-.149+.019*j,B+.074,z+(j-1.5)*.068,.079,.016,.048,'f6cf9b',8,3,.05)
        for i in range(3):
            xx=x+.027+i*.058
            cyl(xx,B+.026+i*.006,z+.156,.048,.012,'3b7842',10)
            cyl(xx,B+.039+i*.006,z+.156,.041,.003,'c0d985',10)
        for j in range(4):leaf(x+.10,B+.159,z,.073,'447635',j*pi*.5)
    group('Product - Roast chicken | caramelised quarter with greens',.51)
    x=-1.08;z=.072
    plate(x,B,z,.328,'f7eed5','942737',.8)
    fruit(x,B+.127,z,.191,.106,.155,'bb6221',14,8,.093,.15)
    for n in range(29):
        a=n*2.3999;d=.76*sqrt((n+1)/29)
        dx=.191*cos(a)*d;dz=.155*sin(a)*d
        yy=.106*sqrt(1-d*d)
        fruit(x+dx*.989-yy*.149,B+.127+dx*.149+yy*.989,z+dz,.005,.003,.009,'783e18' if n%3 else 'f7c66a',4,3,.035,a)
    for i in (-1,1):
        fruit(x+i*.149,B+.098,z+.056,.081,.065,.121,'a94c1a',10,6,.10)
        tube((x+i*.150,B+.102,.155),(x+i*.211,B+.086,.256),.04,'c9833b',8)
        fruit(x+i*.216,B+.084,.261,.033,.028,.035,'f1d7af',7,4)
        for j in range(5):leaf(x+i*.17,B+.043,.006,.111,'367338',j*.43+pi*(i<0))
    group('Product - Chicken broth | scallions and fish balls',.59)
    x=1.087;z=.065
    plate(x,B,z,.294,'f3e9cd','ad3a22',.81)
    bowl(x,B+.022,z,.185)
    cyl(x,B+.141,z,.16,.006,'d9aa54',14)
    for i in range(6):
        a=tau*i/6
        fruit(x+.111*sin(a),B+.138,z+.113*cos(a),.036,.031,.036,'f2e2b3',8,4)
    for i in range(9):
        tube((x+sin(i)*.071,B+.150,z+cos(i)*.071),(x+sin(i)*.071+.018,B+.156,z+cos(i)*.071),.008,'447635',5)
    for i,c in enumerate(['bc3322','703a1e','eba54a']):
        xx=x+(i-1)*.162
        bowl(xx,B+.027,.256,.073)
        cyl(xx,B+.075,.256,.063,.007,c,11)
    group('Product - Signature chilli and soy | glass sauce bottles',.55)
    for i in range(6):
        bottle(-1.226+i*.196,1.221,-.197,'ab3027' if i%2 else '4a2818','b08134','@chilli' if i%2 else '@soy',.98)
    group('Product - Hainanese takeaway | gable cartons',.28)
    for i in range(4):
        x=.19+i*.316
        wafer(x,1.221,-.206,.251,.236,.201,'f1e2c7')
        front(x,1.320,-.095,.196,.136,'@rice')
        block(x,1.439,-.204,.244,.018,.014,'a72d1b')
    save('ChickenRiceShop')
chagee();inside();gigi();groceries();chicken()
assert len(COL)<=128 and len(LAB)<=32
print('Colours',len(COL),'labels',len(LAB))
(here/'palette.json').write_text(json.dumps({'colours':list(COL),'labels':list(LAB)}),encoding='utf-8')
