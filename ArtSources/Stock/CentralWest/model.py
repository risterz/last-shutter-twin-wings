# Regenerate the four pharmacy arcade shop racks, all dimensions in metres.
# Python 3 standard library, then run paint.ps1 to rebuild the local print atlas.
from math import sin,cos,pi,sqrt,hypot
import os,pathlib,struct,collections,uuid,json
src=pathlib.Path(__file__).resolve().parent
root=src.parents[2]
out=root/'Assets'/'Resources'/'ShopStock'/'CentralWest'
out.mkdir(parents=True,exist_ok=True)
palette=[]
prints=[]
def paint(bg,ink,title,word,sub,accent=None,style=0):
    v=(bg,ink,title,word,sub,accent or ink,style)
    if v not in prints: prints.append(v)
    return prints.index(v)
def uv(c,x=.5,y=.5):
    if type(c)==str:
        if c not in palette: palette.append(c)
        i=palette.index(c)
        return ((i%32*64+32)/2048,(i//32*64+32)/2048)
    return (((c%8)*256+9+x*238)/2048,1-((c//8)*256+247-y*238)/2048)
def minus(a,b): return tuple(i-j for i,j in zip(a,b))
def norm(a):
    h=sqrt(sum(q*q for q in a))
    if h<1.e-8:raise ValueError(('bad normal',a))
    return tuple(v/h for v in a)
def cross(a,b):return a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]
def group(name,gloss=.4,metal=0):
    global verts,tris,indices
    verts=[];tris=[];indices={}
    items.append((name,gloss,metal,verts,tris))
def vi(p,n,t):
    k=(round(-p[0]*10000),round(p[1]*10000),round(p[2]*10000),round(-n[0]*32767),round(n[1]*32767),round(n[2]*32767),round(t[0]*65535),round(t[1]*65535))
    if k not in indices: indices[k]=len(verts);verts.append(k)
    return indices[k]
def face(c,*ps,N=None,T=None):
    if N is None:N=[norm(cross(minus(ps[1],ps[0]),minus(ps[2],ps[0])))]*len(ps)
    T=T or [(0,0),(1,0),(1,1),(0,1)]
    ids=[vi(p,n,uv(c,*t)) for p,n,t in zip(ps,N,T)]
    for i in range(2,len(ids)):tris.append((ids[0],ids[i],ids[i-1]))
def panel(x,y,z,w,h,c):
    a=w/2;b=h/2
    face(c,(x-a,y-b,z),(x+a,y-b,z),(x+a,y+b,z),(x-a,y+b,z))
def box(x,y,z,w,h,d,c):
    a=w/2;b=d/2
    p=[(x-a,y,z+b),(x+a,y,z+b),(x+a,y,z-b),(x-a,y,z-b)]
    q=[(u,v+h,t) for u,v,t in p]
    for i in range(4):
        j=(i+1)%4;face(c,p[i],p[j],q[j],q[i])
    face(c,*q);face(c,*p[::-1])
def rim(x,y,z,w,h,d,c,r=.012,k=2):
    r=min(r,w/2-.0004,d/2-.0004)
    a=w/2-r;b=d/2-r
    p=[]
    for i,(cx,cz) in enumerate(((a,b),(a,-b),(-a,-b),(-a,b))):
        for j in range(k+1):
            t=(i+j/k)*pi/2
            p.append((x+cx+r*sin(t),y,z+cz+r*cos(t)))
    q=[(u,v+h,t) for u,v,t in p]
    for i in range(len(p)):
        j=(i+1)%len(p);face(c,p[i],p[j],q[j],q[i])
    face(c,*q,T=[(0,0)]*len(q));face(c,*p[::-1],T=[(0,0)]*len(p))
def turn(x,y,z,profile,c,n=12):
    low=profile[0];high=profile[-1]
    def pt(ang,p):return x+sin(ang)*p[1],y+p[0],z+cos(ang)*p[1]
    for k in range(n):
        a=k*2*pi/n;b=(k+1)*2*pi/n
        for l,h in zip(profile,profile[1:]):
            nr=norm((h[0]-l[0],l[1]-h[1],0))
            def no(ang):return sin(ang)*nr[0],nr[1],cos(ang)*nr[0]
            face(c,pt(a,l),pt(b,l),pt(b,h),pt(a,h),N=[no(a),no(b),no(b),no(a)])
        face(c,pt(a,low),(x,y+low[0],z),pt(b,low))
        face(c,pt(a,high),pt(b,high),(x,y+high[0],z))
def cyl(x,y,z,r,h,c,n=12):turn(x,y,z,[(0,r),(h,r)],c,n)
def label(x,y,z,r1,r2,h,id,angle=1.,n=8):
    for i in range(n):
        u=i/n;v=(i+1)/n
        def q(t,k):
            a=(t*2-1)*angle;r=(r2 if k else r1)+.0008
            return x+r*sin(a),y+h*k,z+r*cos(a)
        face(id,q(u,0),q(v,0),q(v,1),q(u,1),T=[(u,0),(v,0),(v,1),(u,1)])
def fruit(x,y,z,w,h,c,n=8):
    turn(x,y,z,[(0,w*.3),(.3*h,w),(.63*h,w*.9),(.84*h,w*.58),(h,w*.16)],c,n)
def carton(x,y,z,w,h,d,c,mark,seal=None):
    rim(x,y,z,w,h,d,c,.005,1)
    panel(x,y+h*.51,z+d/2+.00055,w*.91,h*.91,mark)
    if seal:box(x,y+h+.0002,z,w*.88,.003,d*.96,seal)
def base(bg,rimcol,brand,tone):
    group('Joinery | '+brand,.35)
    rim(0,.075,-.024,2.96,.055,.601,dark,.039)
    rim(0,.130,-.024,3.02,.515,.61,bg,.042)
    for i in (-1,1):
        for j in range(10):
            box(i*(.67+j*.08),.167,.285,.015,.445,.009,rimcol)
    rim(0,.645,-.024,3.09,.038,.669,rimcol,.029)
    rim(0,.683,-.024,3.09,.035,.67,cream,.03)
    box(0,.220,.284,1.18,.32,.015,bg)
    panel(0,.377,.293,1.14,.308,paint(bg,'ffffff',brand,tone,'',rimcol,1))
    # Three demi-levels with stepped shelf edges and a clear presentation zone.
    for j in range(3):
        rim((j-1)*.995,.718,-.148,.954,.263,.312,rimcol,.012,1)
        rim((j-1)*.995,.981,-.148,.964,.022,.324,cream,.012,1)
    for i in range(-1,2):
        box(i*.995,.95,.014,.91,.018,.009,bg)
def flush(key):
    total=0
    b=bytearray(b'CW28')+struct.pack('<I',len(items))
    for name,g,m,V,T in items:
        keyname=name.encode('ascii');total+=len(T)
        assert len(V)<65536 and len(T)>0 and len(keyname)<255
        b.extend(struct.pack('<B',len(keyname))+keyname+struct.pack('<ffII',g,m,len(V),len(T)))
        for p in V:
            assert abs(p[0])<=16000 and 700<=p[1]<=16800 and abs(p[2])<=4000,(name,p[:3])
            b.extend(struct.pack('<hhhhhhHH',*p))
        for t in T:
            assert len(set(t))==3,(name,t)
            p,q,r=[V[j][:3] for j in t]; n=cross(minus(q,p),minus(r,p))
            assert sum(i*i for i in n)>0,(name,t,p,q,r)
            b.extend(struct.pack('<HHH',*t))
        print('  ',name,len(T))
    path=out/(key+'.bytes');path.write_bytes(b)
    meta=path.with_suffix('.bytes.meta')
    if not meta.exists():meta.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\nTextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n',encoding='utf8')
    print(key,'groups',len(items),'triangles',total,'bytes',len(b))
cream='f8efda';white='f5f8f6';dark='20262b';silver='c2cace';gold='c39349';black='111921';coral='d15149'
y=.718;back=1.003
# Personal-care bottles with shouldered profiles, pump collars, taper and nozzles.
items=[]
teal='007e80';mint='80c9ba'
base(teal,mint,'WATSONS','skin care  /  bath')
group('Product - Body wash pump bottles',.64)
for i in range(6):
    x=-1.37+i*.15;z=-.144;c=[mint,white,'edae9d'][i//2];ink=[teal,'418aaf','a13d42'][i//2]
    turn(x,back,z,[(0,.047),(.012,.057),(.198,.057),(.220,.051),(.239,.022)],c,14)
    turn(x,back+.239,z,[(0,.026),(.023,.026),(.023,.010),(.044,.010)],white,10)
    rim(x+.022,back+.283,z,.098,.016,.028,white,.007,1);box(x+.065,back+.273,z,.011,.012,.027,white)
    label(x,back+.047,z,.057,.057,.13,paint(c,ink,'WATSONS',['ALOE','AQUA','ROSE'][i//2],'BODY WASH   500 ml',white),1.06)
group('Product - Amber eye-dropper serum',.72)
for i in range(7):
    x=-.41+i*.133;z=-.124
    turn(x,back,z,[(0,.031),(.009,.042),(.108,.042),(.126,.026),(.128,.020)],'85452c')
    cyl(x,back+.128,z,.026,.036,gold,12)
    turn(x,back+.164,z,[(0,.015),(.026,.014),(.039,.008)],dark,10)
    label(x,back+.022,z,.042,.042,.07,paint(cream,'593c33','DERMA','C + E','SERUM    30 ml',gold),1.12)
group('Product - Folding skincare cartons',.31)
for i in range(6):
    x=.625+i*.148; c=['fff4e1','dbeae4','efd7bc'][i//2]
    carton(x,back,-.129,.13,.245,.134,c,paint(c,'304949','WATSONS',['A+','B5','C+'][i//2],'SKIN DEFENCE',teal),gold)
group('Product - Face cream jars',.59)
for i in range(6):
    x=-1.357+i*.163;z=.176;c=[white,'c1def1',mint][i//2]
    turn(x,y,z,[(0,.05),(.012,.063),(.072,.063),(.078,.059)],c,14)
    cyl(x,y+.078,z,.064,.024,white,14)
    cyl(x,y+.073,z,.0638,.005,gold,14)
    label(x,y+.019,z,.063,.063,.047,paint(c,teal,'','HYDRA','',teal,1))
group('Product - Hand lotion crimped tubes',.49)
for i in range(5):
    x=-.375+i*.185;z=.171;c=[white,'e1bdc4','d2e3df'][i%3]
    cyl(x,y,z,.033,.028,teal,10)
    a=.066;b=.039
    # Tetrapack-like flattened shoulder with narrow heat seal.
    p=[(x-b,y+.028,z+b),(x+b,y+.028,z+b),(x+b,y+.028,z-b),(x-b,y+.028,z-b)]
    q=[(x-a,y+.204,z+.006),(x+a,y+.204,z+.006),(x+a,y+.204,z-.006),(x-a,y+.204,z-.006)]
    for j in range(4):face(c,p[j],p[(j+1)%4],q[(j+1)%4],q[j])
    m=paint(c,'386b6a','WATSONS','HAND','LOTION',teal)
    face(m,*[(u,v,w+.0008) for u,v,w in (p[0],p[1],q[1],q[0])])
    box(x,y+.204,z,.135,.012,.014,c)
group('Product - Foil blister packs',.63,.25)
for row in range(2):
    for i in range(4):
        x=.65+i*.212;z=.126+row*.096
        rim(x,y,z,.193,.009,.09,silver,.009,1)
        for k in range(4):
            for j in (-1,1):
                xx=x+(k-1.5)*.043;zz=z+j*.020
                turn(xx,y+.009,zz,[(0,.017),(.008,.016),(.012,.011)],cream if i%2 else 'efba8a',6)
flush('Watsons')

# Espresso bar. Folded gusseted bags and a mechanical rolled lip on the cups.
items=[]
blue='142d67';tan='c38c55';coffee='653115';crema='ca8a54'
base(blue,'4f87af','ZUS COFFEE','roasted  /  brewed')
group('Product - Valve-sealed roast bags',.27)
for i in range(6):
    x=-1.344+i*.255;z=-.148;c=[blue,cream,'277a82'][i//2];ink=blue if c==cream else white
    def pts(y,w,d):return [(x-w,back+y,z+d),(x+w,back+y,z+d),(x+w,back+y,z-d),(x-w,back+y,z-d)]
    prev=pts(0,.09,.054)
    for yt,w,d in ((.017,.106,.060),(.225,.098,.058),(.280,.112,.011)):
        cur=pts(yt,w,d)
        for j in range(4):face(c,prev[j],prev[(j+1)%4],cur[(j+1)%4],cur[j])
        prev=cur
    box(x,back+.28,z,.223,.016,.019,c)
    box(x,back+.267,z+.017,.22,.004,.005,gold)
    panel(x,back+.130,z+.062,.157,.156,paint(c,ink,'ZUS COFFEE',['BOSS','LYDIA','BLEND'][i//2],'ROASTED    250 g',gold))
group('Product - Cold brew screw-top bottles',.75)
for i in range(6):
    x=.282+i*.207;z=-.145
    turn(x,back,z,[(0,.044),(.016,.050),(.148,.050),(.176,.043),(.19,.022),(.208,.022)],coffee if i<3 else crema,14)
    cyl(x,back+.198,z,.027,.031,black,12)
    cyl(x,back+.194,z,.026,.004,silver,12)
    label(x,back+.03,z,.05,.05,.11,paint(cream,blue,'ZUS COFFEE','COLD','BREW   250 ml',gold),1.11)
group('Product - Insulated takeaway cups',.37)
for i in range(5):
    x=-1.354+i*.179;z=.16;r=.071
    turn(x,y,z,[(0,.043),(.014,.048),(.167,.069),(.173,.073)],cream,16)
    turn(x,y+.171,z,[(0,.073),(.009,.073),(.012,.067),(.022,.063),(.024,.051)],white,16)
    box(x,y+.195,z+.044,.024,.001,.011,coffee)
    turn(x,y+.032,z,[(0,.052),(.11,.067)],blue,14)
    label(x,y+.05,z,.055,.0655,.078,paint(blue,white,'','ZUS','COFFEE','89b7e5',2),1.0)
group('Product - Iced latte and oat drinks',.68)
for i in range(4):
    x=-.372+i*.206;z=.176
    turn(x,y,z,[(0,.045),(.016,.051),(.191,.071)],crema if i%2 else 'dad0ad',14)
    turn(x,y+.161,z,[(0,.069),(.031,.072)],coffee,14)
    turn(x,y+.192,z,[(0,.075),(.009,.075),(.013,.068)],silver,14)
    cyl(x+.018,y+.205,z,.006,.109,blue,8)
    label(x,y+.055,z,.057,.065,.074,paint(cream,blue,'','ZUS','COFFEE',blue,2),.99)
    for j in (-1,0,1):rim(x+j*.031,y+.204,z-.026,.025,.012,.023,'ebd4b3',.005,1)
group('Product - Golden croissants',.34)
rim(.982,y,.159,.925,.018,.25,white,.04)
for i in range(4):
    x=.654+i*.215;z=.154
    # Curved laminated dough rolled in seven overlapping sections.
    for j in range(-3,4):
        r=.047-.008*abs(j)
        fruit(x+j*.025,y+.018,z+.006*j*j,r,r*1.6,'e8a34c' if j%2 else 'c07832',8)
group('Product - Printed coffee sleeves',.34)
for i in range(6):
    x=.54+i*.15
    box(x,y+.003,.285,.133,.002,.064,tan)
    box(x,y+.005,.285,.128,.002,.062,blue)
flush('ZusCoffee')

# Bookseller. Page blocks are sandwiched by covers with articulated spines.
items=[]
red='b82539';rust='d17a43';ochre='dab749';navy='203958';sage='578776';sky='81aec7'
base(red,'e8c096','POPULAR','books  /  stationery')
group('Product - Display hardbacks',.25)
covers=[('ORBIT',navy,'ASTRONOMY'),('RAIN',sage,'POETRY'),('JALAN',rust,'CITY STORIES'),('WILD',ochre,'NATURE'),('MALAYA',red,'HISTORY'),('FORM',sky,'DESIGN')]
for i in range(9):
    x=-1.322+i*.329;z=-.135
    name,c,txt=covers[i%6];h=(.356,.31,.33)[i%3];w=(.246,.221,.236)[i%3]
    box(x,back+.007,z,w-.014,h-.014,.052,cream)
    for j in (-1,1):box(x,back,z+j*.029,w,h,.0055,c)
    rim(x-w*.5+.003,back,z,.013,h,.065,c,.004,1)
    panel(x,back+h*.50,z+.0326,w*.95,h*.936,paint(c,cream,'POPULAR   /   26',name,txt,'f4c47e',3))
    # Discrete acrylic easels behind the back.
    box(x,back,z-.065,.153,.151,.021,dark)
group('Product - Stacked paperbacks',.23)
for i in range(3):
    x=-1.3+i*.32;z=.164
    for j in range(5-i):
        c=covers[(i+j)%6][1];yy=y+j*.034
        for s in (0,.031):box(x,yy+s,z,.279,.003,.188,c)
        box(x,yy+.003,z,.27,.028,.181,'eadfc6')
        box(x,yy+.003,z+.092,.272,.028,.004,c)
        box(x-.097,yy+.006,z+.0945,.002,.022,.002,gold)
        box(x+.084,yy+.015,z+.0945,.054,.005,.002,white)
group('Product - Spiral bound notebooks',.26)
for i in range(3):
    x=-.348+i*.266;z=.115;c=[sage,navy,coral][i]
    box(x,y,z,.207,.269,.04,c)
    panel(x+.014,y+.135,z+.021,.17,.247,paint(c,cream,'PAPER CO.','NOTES','120 PAGES',gold,3))
    for j in range(10):
        yy=y+.015+j*.026
        rim(x-.098,yy,z,.038,.007,.062,silver,.008,1)
group('Product - Lacquered colour pencils',.41)
for i in range(3):
    x=.492+i*.221;z=.156
    turn(x,y,z,[(0,.065),(.135,.071),(.14,.074)],red if i%2 else navy,14)
    for j in range(6):
        a=j*pi/3;xx=x+.041*sin(a);zz=z+.041*cos(a)
        c=covers[(i+j)%6][1];h=.08+.011*((i+j)%4)
        cyl(xx,y+.123,zz,.012,h,c,6)
        turn(xx,y+.123+h,zz,[(0,.012),(.022,.004)],'e6c18c',6)
        turn(xx,y+.145+h,zz,[(0,.004),(.007,.0007)],c,6)
group('Product - Pocket calculators',.53)
for i in range(2):
    x=1.139+i*.214;z=.105
    rim(x,y,z,.183,.228,.052,dark,.014,2)
    panel(x,y+.184,z+.0267,.147,.044,paint('c1d1b8','292c29','','314159','',dark,1))
    for j in range(4):
        for k in range(4):
            box(x+(k-1.5)*.038,y+.018+j*.032,z+.027,.029,.022,.008,coral if k==3 and j==0 else silver)
flush('Popular')

# Cake shop. Individual slice collars, alternating sponge/ganache strata,
# piped rosettes, tapered berries and pastry bases with raised crumbs.
items=[]
cocoa='593124';cake='cf955e';vanilla='ffe7bb';rose='e87d89';berry='b02d38'
base('753033','c29264','SECRET RECIPE','cakes  /  patisserie')
def plate(x,yt,z,r):
    turn(x,yt,z,[(0,r*.81),(.011,r),(.017,r)],white,20)
def berryTop(x,yt,z,col):
    fruit(x,yt,z,.021,.043,col,7)
    cyl(x,yt+.040,z,.01,.006,sage,6)
group('Product - Layered celebration cakes',.39)
for i in range(3):
    x=-1.026+i*1.023;z=-.139
    cyl(x,back,z,.101,.068,gold,14)
    plate(x,back+.068,z,.174)
    for j in range(7):
        c=[cocoa,cream,vanilla][i] if j%2==0 else [cream,rose,cocoa][i]
        cyl(x,back+.085+j*.022,z,.146 if j%2==0 else .144,.022,c,18)
    cyl(x,back+.239,z,.15,.009,[cocoa,rose,white][i],20)
    for j in range(8):
        a=j*pi/4;xx=x+.113*sin(a);zz=z+.113*cos(a)
        fruit(xx,back+.248,zz,.023,.041,white if j%2 else cocoa,7)
    berryTop(x,back+.248,z,berry)
group('Product - Folded carry boxes',.29)
for x in (-.514,.511):
    carton(x,back,-.151,.401,.217,.285,cream,paint(cream,red,'','Secret Recipe','CAKE COLLECTION',red,2),red)
    for j in (-1,1):box(x+j*.079,back+.219,-.151,.018,.057,.025,red)
    box(x,back+.276,-.151,.17,.015,.025,red)
group('Product - Cheesecake wedges',.38)
for i in range(4):
    x=-1.343+i*.226;z=.158
    plate(x,y,z,.108)
    for j,(hh,th,cc) in enumerate(((.017,.016,cake),(.033,.042,vanilla),(.075,.011,cream),(.086,.023,vanilla),(.109,.009,berry if i%2 else cocoa))):
        p=[(x-.095,y+hh,z-.069),(x+.04,y+hh,z-.075),(x+.074,y+hh,z+.091)]
        p.reverse()
        q=[(u,v+th,t) for u,v,t in p]
        for a in range(3):face(cc,p[a],p[(a+1)%3],q[(a+1)%3],q[a])
        face(cc,*q)
    berryTop(x,y+.118,z,berry)
group('Product - Ganache cupcakes',.34)
rim(-.026,y,.155,.867,.013,.228,cream,.04)
for i in range(5):
    x=-.354+i*.168;z=.15
    turn(x,y+.013,z,[(0,.041),(.069,.06),(.078,.056)],gold if i%2 else red,12)
    for j in range(3):
        r=.061-j*.013
        turn(x,y+.088+j*.022,z,[(0,r*.85),(.01,r),(.024,r*.68)],rose if i%2 else white,9)
    berryTop(x,y+.151,z,berry)
group('Product - Glazed fruit tartlets',.38)
for i in range(4):
    x=.626+i*.232;z=.159
    plate(x,y,z,.109)
    turn(x,y+.017,z,[(0,.068),(.033,.089),(.041,.088)],cake,12)
    cyl(x,y+.059,z,.079,.01,vanilla,12)
    for j in range(4):
        a=j*pi/2;fruit(x+.044*sin(a),y+.069,z+.044*cos(a),.025,.04,berry if j%2 else navy,7)
flush('SecretRecipe')
assert len(palette)<=128 and len(prints)<=48,(len(palette),len(prints))
(src/'PrintPlan.json').write_text(json.dumps({'palette':palette,'prints':prints}),encoding='utf8')
print('Atlas',len(palette),'swatches',len(prints),'prints')
