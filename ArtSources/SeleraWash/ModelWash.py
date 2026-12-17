"""Original Selera Wash hardware • Blender 4.3.2 • metres.

+X is the player's right, -Y toward the aisle, +Z up.
The underside is a stone apron surrounding a thin deck, not a solid cap.
Build scene and both FBX assets from this script (see README for commands).
"""
import bpy, math, sys, struct, json
from pathlib import Path
from mathutils import Vector as V, Matrix
from math import pi, tau, sin, cos, atan2, sqrt

NAMES=('stone','glaze','brushed','polished','rubber','cold','hot')
SURFACE={
    'stone':('74746a',0,.51), 'glaze':('d8d4c7',0,.76),
    'brushed':('b2b4b4',.94,.65), 'polished':('d9dadb',.99,.81),
    'rubber':('292b2c',0,.29), 'cold':('2c5871',.10,.54), 'hot':('a9453c',.08,.54),
}
TOP=.9995
FRONT=.0795
BACK=1.0905
BASIN=.382
TAP=.675
XSPAN=1.428
ROOT=Path(__file__).resolve().parents[2]
SOURCE=Path(__file__).resolve().parent
OUT=ROOT/'Assets'/'Resources'
PROPS=[(TOP,.467,.233,.077),(.9984,.464,.230,.075),(.9940,.461,.227,.073),(.9875,.460,.226,.072),(.9731,.460,.226,.072)]
def linear(h):
    vals=[int(h[k:k+2],16)/255 for k in (0,2,4)]
    return tuple(q/12.92 if q<.04045 else ((q+.055)/1.055)**2.4 for q in vals)
def mat(slot):
    m=bpy.data.materials.get(slot)
    if m:return m
    h,met,gloss=SURFACE[slot]
    m=bpy.data.materials.new(slot);m.use_nodes=True;m.diffuse_color=(*linear(h),1)
    bs=m.node_tree.nodes['Principled BSDF']
    bs.inputs['Base Color'].default_value=m.diffuse_color
    bs.inputs['Metallic'].default_value=met;bs.inputs['Roughness'].default_value=1-gloss
    if slot=='glaze':
        bs.inputs['Coat Weight'].default_value=.28
        bs.inputs['Coat Roughness'].default_value=.17
    if slot in ('brushed','polished'):
        if slot=='brushed' and 'Anisotropic' in bs.inputs:
            bs.inputs['Anisotropic'].default_value=.27
        bs.inputs['Coat Weight'].default_value=.10
    return m

def rng(n,start=0,stop=tau):
    return [start+(stop-start)*j/n for j in range(n+1)]

def normalize_angles(seq):
    q=sorted(a%tau for a in seq)
    out=[]
    for a in q:
        if not out or abs(a-out[-1])>1.e-7:out.append(a)
    if len(out)>1 and out[-1]-out[0]>tau-1e-7:out.pop()
    return out

# Find the exact skin of the rounded rectangle along a polar ray. The same
# parameters drive the deck hole, its lower edge and the bowl. There is no
# visual top surface hiding a basin, and no boolean modifier needed on import.
def radius_rr(theta,hx,hy,r):
    u=abs(cos(theta)); v=abs(sin(theta))
    if r<1e-8:return min(hx/max(1e-12,u),hy/max(1e-12,v))
    assert 0<r<=min(hx,hy)
    a=hx-r;b=hy-r
    if v*hx<=b*u+1e-13:return hx/max(u,1e-12)
    if u*hy<=a*v+1e-13:return hy/max(v,1e-12)
    t=a*u+b*v
    return t+sqrt(max(0,r*r-a*a-b*b+t*t))
def xy_rr(cx,cy,z,hx,hy,r,angles):
    out=[]
    for a in angles:
        d=radius_rr(a,hx,hy,r)
        out.append(V((cx+d*cos(a),cy+d*sin(a),z)))
    return out
def inner_xy(cx,cy,r,z,angles):
    return [V((cx+r*cos(a),cy+r*sin(a),z)) for a in angles]

# Each editable component owns a manifold patch or a named material part. UV
# seams are per loop (one geometric vertex at their seam). Smooth inspection
# meshes are exported with their split normals, UV0 and declared units intact.
class Part:
    def __init__(self,slot,name):
        self.slot=slot;self.name=name
        self.v=[];self.f=[];self.uv=[];self.smooth=[]
    def add(self,xyz):
        n=len(self.v);self.v.extend(tuple(p) for p in xyz)
        return list(range(n,len(self.v)))
    def poly(self,i,uv=None,rev=False,smooth=True):
        points=[self.v[j] for j in i]
        if uv is None:
            # Planar metre mapping for deck and bowl. A perfectly vertical
            # flange cannot project to XY, so use the dominant side plane.
            n=V((0,0,0))
            for j,a in enumerate(points):n+=V(a).cross(V(points[(j+1)%len(points)]))
            if abs(n.z)<.035*n.length:
                uv=[(p[1],p[2]) if abs(n.x)>abs(n.y) else (p[0],p[2]) for p in points]
            else:uv=[(p[0],-p[1]) for p in points]
        if rev:i=i[::-1];uv=uv[::-1]
        self.f.append(tuple(i));self.uv.extend(uv);self.smooth.append(smooth)
    def ring(self,a,b,rev=False,skip=(),uvs=None,smooth=True,closed=True):
        assert len(a)==len(b) and len(a)>2
        n=len(a);skip=set(skip)
        for j in range(n if closed else n-1):
            if j in skip:continue
            k=(j+1)%n
            uv=None if uvs is None else [(j/(n if closed else n-1),uvs[0]),((j+1)/(n if closed else n-1),uvs[0]),((j+1)/(n if closed else n-1),uvs[1]),(j/(n if closed else n-1),uvs[1])]
            self.poly([a[j],a[k],b[k],b[j]],uv,rev,smooth)
    def fan(self,ids,point,rev=False,smooth=False,arc=False):
        center=self.add([point])[0]
        for j in range(len(ids)-int(arc)):
            a,b=ids[j],ids[(j+1)%len(ids)]
            self.poly([center,a,b],rev=rev,smooth=smooth)
    def publish(self,collection):
        data=bpy.data.meshes.new(self.name)
        data.from_pydata(self.v,[],self.f);data.update()
        data.polygons.foreach_set('use_smooth',self.smooth)
        u=data.uv_layers.new(name='Wash / UV0')
        u.data.foreach_set('uv',[p for pair in self.uv for p in pair])
        data.materials.append(mat(self.slot))
        obj=bpy.data.objects.new(self.name,data);obj['wash_slot']=self.slot
        collection.objects.link(obj)
        return obj

def box_rays(cx,z,h,front,back,angles,side):
    xmin,xmax=(-h,0) if side<0 else (0,h)
    out=[]
    for a in angles:
        x=cos(a);y=sin(a)
        tx=(xmax-cx)/x if x>1e-12 else (xmin-cx)/x if x<-1e-12 else 10000.
        ty=(back-BASIN)/y if y>1e-12 else (front-BASIN)/y if y<-1e-12 else 10000.
        d=min(tx,ty)
        xx=max(xmin,min(xmax,cx+d*x));yy=max(front,min(back,BASIN+d*y))
        out.append(V((xx,yy,z)))
    return out

def ring_xz_edges(z,h,front,back):
    # Two real millimetre-scale edge catches at a side corner; tangent body
    # normals are not averaged across a whole two metre front face.
    e=.013
    return [
        (-h+e,front,z),(h-e,front,z),(h,front,z),
        (h,front+e,z),(h,back-e,z),(h,back,z),
        (h-e,back,z),(-h+e,back,z),(-h,back,z),
        (-h,back-e,z),(-h,front+e,z),(-h,front,z),
    ]

def deck_angles(cx,side,hero):
    base=rng(56 if hero else 24)[:-1]
    left,right=(-1.421,0.) if side<0 else (0.,1.421)
    for x in (left,right):
        for y in (FRONT+.007,BACK-.007):
            base.append(atan2(y-BASIN,x-cx))
    left,right=(-1.401,0.) if side<0 else (0.,1.401)
    for x in (left,right):
        for y in (FRONT+.026,BACK-.026):
            base.append(atan2(y-BASIN,x-cx))
    # Include exact limb tangent rays for the cutout's straight-to-fillet join.
    a,b,r=PROPS[0][1:]
    for x,y in [(a-r,b),(a,b-r),(-a+r,b),(-a,b-r),(a-r,-b),(a,-b+r),(-a+r,-b),(-a,-b+r)]:
        base.append(atan2(y,x))
    return normalize_angles(base)

def counter(kit):
    hero=kit.hero
    p=kit.part('stone','Cut honed stone deck • recessed double apertures')
    for s in (-1,1):
        x=s*.692;a=deck_angles(x,s,hero)
        rings=[]
        # Keep planarity at top and bottom regardless of quality. The bottom
        # web is only 26mm thick; the outer visible edge steps down 111mm.
        rings.append(p.add(box_rays(x,TOP,1.421,FRONT+.007,BACK-.007,a,s)))
        for props in (PROPS if hero else (PROPS[0],PROPS[2],PROPS[-1])):
            z,hx,hy,r=props
            rings.append(p.add(xy_rr(x,BASIN,z,hx,hy,r,a)))
        rings.append(p.add(box_rays(x,.9731,1.401,FRONT+.026,BACK-.026,a,s)))
        for i in range(len(rings)-1):p.ring(rings[i],rings[i+1])
    fascia=kit.part('stone','Returned counter edge • 111mm')
    edge=[(TOP,1.421,FRONT+.007,BACK-.007),(.9984,1.425,FRONT+.003,BACK-.003),
          (.9952,1.427,FRONT+.001,BACK-.001),(.9906,1.428,FRONT,BACK),
          (.901,1.428,FRONT,BACK),(.8931,1.427,FRONT+.001,BACK-.001),
          (.8895,1.424,FRONT+.004,BACK-.004),(.8885,1.418,FRONT+.010,BACK-.010),
          (.8885,1.404,FRONT+.024,BACK-.024),(.8988,1.401,FRONT+.026,BACK-.026),
          (.9731,1.401,FRONT+.026,BACK-.026)]
    if not hero:edge=[edge[i] for i in [0,3,4,7,8,10]]
    fr=[fascia.add(ring_xz_edges(*r)) for r in edge]
    # Develop texture U around the perimeter at world metre scale and V
    # along the eased return. No zero/tiled gradients at hidden rings.
    around=[0.];cross=[0.]
    for j in range(len(fr[0])):
        a,b=fr[0][j],fr[0][(j+1)%len(fr[0])]
        around.append(around[-1]+(V(fascia.v[a])-V(fascia.v[b])).length)
    for j in range(1,len(fr)):
        cross.append(cross[-1]+(V(fascia.v[fr[j][0]])-V(fascia.v[fr[j-1][0]])).length)
    for j in range(len(fr)-1):
        for i in range(len(fr[j])):
            k=(i+1)%len(fr[j])
            fascia.poly([fr[j][i],fr[j][k],fr[j+1][k],fr[j+1][i]],
                         [(around[i],cross[j]),(around[i+1],cross[j]),(around[i+1],cross[j+1]),(around[i],cross[j+1])],rev=True)

def basin(kit,s):
    x=s*.692;tag='L' if s<0 else 'R'
    b=kit.part('glaze','Recessed fireclay bowl / '+tag)
    # Surface height monotonically decreases toward the central drain.
    # Higher angles are added near the rear aperture for the cut overflow.
    a=normalize_angles(rng(52 if kit.hero else 24)[:-1]+[pi/2-.128,pi/2+.128]+rng(6 if kit.hero else 2,pi/2-.128,pi/2+.128))
    shape=[
       (.9686,.480,.247,.088,BASIN),(.9710,.471,.236,.081,BASIN),
       (.9737,.459,.224,.075,BASIN),(.9704,.451,.218,.069,BASIN),
       (.9523,.442,.210,.066,BASIN),(.9358,.435,.204,.064,BASIN),
       (.9146,.422,.198,.064,.395),(.8910,.402,.187,.066,.404),
       (.8662,.371,.171,.069,.420),(.8483,.327,.150,.069,.439),
       (.8372,.284,.132,.069,.456),(.8313,.222,.108,.066,.479),
       (.8263,.143,.080,.062,.508),(.8219,.076,.053,.037,.534),
       (.8188,.047,.044,.040,.544),(.8177,.035,.035,.035,.548),
       (.8062,.0345,.0345,.0345,.548),
       (.7996,.064,.047,.035,.548),(.8040,.125,.092,.058,.516),
       (.8114,.228,.122,.072,.490),(.8217,.32,.165,.078,.453),
       (.8439,.378,.186,.080,.423),(.8814,.42,.213,.082,.403),
       (.9274,.451,.227,.082,BASIN),(.9547,.47,.239,.083,BASIN),
    ]
    if not kit.hero:
        idx=[0,2,3,4,5,6,8,10,12,14,15,16,18,20,22,24]
        gap_row=idx.index(4)
        shape=[shape[i] for i in idx]
    else:gap_row=4
    rings=[b.add(xy_rr(x,yy,z,hx,hy,r,a)) for z,hx,hy,r,yy in shape]
    cut=[j for j,jj in enumerate(a) if pi/2-.128-1.e-7<=jj<=pi/2+.128+1.e-7]
    assert cut and cut==list(range(cut[0],cut[-1]+1))
    for j in range(len(rings)):
        b.ring(rings[j],rings[(j+1)%len(rings)],skip=cut[:-1] if j==gap_row else ())
    # True cut overflow, with a 6.4mm-deep liner and a rear closed trap wall.
    # Came from this same bowl's face loops so no decals float inside the basin.
    lip=[rings[gap_row][i] for i in cut]+[rings[gap_row+1][i] for i in cut[::-1]]
    mid=sum((V(b.v[i]) for i in lip),V())/len(lip)
    q=kit.part('brushed','Inset overflow liner / '+tag)
    border=[V(b.v[i]) for i in lip]
    ids=q.add(border)
    inner=q.add([mid+(v-mid)*.76+V((0,.0034,0)) for v in border])
    back=q.add([mid+(v-mid)*.66+V((0,.0064,0)) for v in border])
    q.ring(ids,inner);q.ring(inner,back)
    p=kit.part('rubber','Overflow shadow well / '+tag)
    p.fan(p.add([V(q.v[i])+V((0,.00008,0)) for i in back]),mid+V((0,.0069,0)))

def lathe(p,origin,axis,profile,n,cap_start=False,cap_end=False,closed_profile=False,side=None,arc=None):
    o=V(origin);D=V(axis).normalized()
    U=V(side) if side else (V((1,0,0)) if abs(D.x)<.9 else V((0,0,1)))
    U=(U-D*D.dot(U)).normalized();W=D.cross(U)
    opened=arc is not None
    radians=rng(n,*(arc or (0,tau)))
    if not opened:radians=radians[:-1]
    rows=[];along=[0.]
    for profile_row in profile:
        d,r,*rest=profile_row
        s=rest[0] if rest else r
        rows.append(p.add(o+D*d+U*(r*cos(a))+W*(s*sin(a)) for a in radians))
    for j in range(1,len(rows)+int(closed_profile)):
        a=profile[j-1];b=profile[j%len(rows)]
        along.append(along[-1]+math.hypot(a[0]-b[0],a[1]-b[1]))
    for j in range(len(rows)-int(not closed_profile)):
        k=(j+1)%len(rows)
        # The angular texture path uses circumference U; axial V is in metres.
        p.ring(rows[j],rows[k],uvs=(along[j],along[j+1]),closed=not opened)
    if cap_start:p.fan(rows[0],o+D*profile[0][0],rev=True,arc=opened)
    if cap_end:p.fan(rows[-1],o+D*profile[-1][0],arc=opened)
    if opened and closed_profile:
        for i in (0,-1):
            # These lobes are simple convex profiles. Ear clipping is stable.
            p.poly([r[i] for r in rows],rev=i==0,smooth=False)
    return rows

def swept(p,coords,sizes,n,side=(1,0,0),end0=False,end1=False):
    centers=[V(pos) for pos in coords]
    rows=[];along=[0.]
    for j,c in enumerate(centers):
        D=(centers[min(j+1,len(centers)-1)]-centers[max(j-1,0)]).normalized()
        U=V(side);U=(U-D*D.dot(U)).normalized();W=D.cross(U)
        assert min(D.length,U.length,W.length)>.98
        rr=sizes[j];u,v=rr if isinstance(rr,tuple) else (rr,rr)
        a=rng(n)[:-1]
        rows.append(p.add(c+U*(u*cos(t))+W*(v*sin(t)) for t in a))
        if j:along.append(along[-1]+(c-centers[j-1]).length)
    for j in range(len(rows)-1):
        p.ring(rows[j],rows[j+1],uvs=(along[j],along[j+1]))
    if end0:p.fan(rows[0],centers[0],rev=True)
    if end1:p.fan(rows[-1],centers[-1])

def drain(kit,s):
    x=s*.692;tag='L' if s<0 else 'R';o=(x,.548,.0066)
    n=32 if kit.hero else 16
    p=kit.part('polished','Drain flange and lower steel ferrule / '+tag)
    # Rounded flange bridges over the porcelain and descends into the drain.
    lathe(p,o,(0,0,1),[(.8075,.0348),(.8120,.0444),(.8137,.04465),(.8169,.04182),
      (.8174,.0385),(.8162,.0334),(.8128,.0309),(.8008,.0303),(.8008,.0344)],n,closed_profile=True)
    q=kit.part('rubber','Deep open drain pit / '+tag)
    lathe(q,o,(0,0,1),[(.7742,.0205),(.7794,.0288),(.8024,.0306),(.8091,.03015)],n,cap_start=True)
    # Actual wedge openings between stamped strainer webs. Ambient can see
    # the dark pipe below; it isn't a texture stamped on a flat square.
    q=kit.part('brushed','Open-port basket and etched centre / '+tag)
    lathe(q,o,(0,0,1),[(.8046,.0084),(.8087,.0120),(.8119,.0119),(.8133,.0095)],n,cap_start=True,cap_end=True)
    lathe(q,o,(0,0,1),[(.8051,.0302),(.8102,.0309),(.81165,.0288),(.81002,.0265),
      (.80587,.0264)],n,closed_profile=True)
    for j in range(8 if kit.hero else 6):
        a=tau*j/(8 if kit.hero else 6)
        d=tau/(8 if kit.hero else 6)*(.28 if kit.hero else .25)
        lathe(q,o,(0,0,1),[(.8050,.0107),(.8050,.0284),(.80885,.0289),
           (.81176,.0278),(.8122,.0123),(.8094,.0107)],4 if kit.hero else 2,
          closed_profile=True,arc=(a-d,a+d))

def faucet(kit,s):
    tag='L' if s<0 else 'R';x=s*.692;o=(x,TAP,0);Z=(0,0,1)
    n=24 if kit.hero else 12
    p=kit.part('rubber','Compressed seat gasket / '+tag)
    lathe(p,o,Z,[(TOP-.001,.0395),(TOP+.0015,.0465),(TOP+.0039,.0456),
        (TOP+.0043,.0434)],n,cap_end=True)
    p=kit.part('polished','Turned deck escutcheon / '+tag)
    lathe(p,o,Z,[(TOP+.0035,.0434),(TOP+.0050,.0447),(TOP+.008,.0447),(TOP+.012,.0426),
        (TOP+.014,.0393),(TOP+.016,.0324),(TOP+.021,.0312)],n,cap_end=True)
    p=kit.part('brushed','Single-mix cartridge and stem / '+tag)
    lathe(p,o,Z,[(TOP+.019,.0285),(TOP+.023,.0311),(TOP+.028,.0316), (1.058,.0318),
       (1.099,.0316),(1.143,.0303),(1.153,.0271),(1.161,.0239),
       (1.174,.0208),(1.181,.0187)],n,cap_end=True)
    p=kit.part('polished','Bonnet turned bead / '+tag)
    lathe(p,o,Z,[(1.1541,.0262),(1.1566,.02655),(1.1609,.02489),(1.1670,.02235),(1.1679,.0222)],n)
    lathe(p,o,Z,[(1.1721,.0203),(1.1742,.0212),(1.1786,.0204),(1.1821,.01878)],n)

    # One continuous round swept tube. A straight lead in has exactly the
    # same first tangent as the 137mm radius semicircular arc.
    p=kit.part('brushed','Seamless swept gooseneck / '+tag)
    R=.137;cy=TAP-R;h=1.215
    coords=[(x,TAP,1.173),(x,TAP,1.191),(x,TAP,1.208)]
    arc=rng(24 if kit.hero else 13,0,pi)
    coords += [(x,cy+R*cos(a),h+R*sin(a)) for a in arc]
    coords += [(x,cy-R,1.197),(x,cy-R,1.187)]
    sizes=[.0184,.0177,.0172]+[.0170-.00245*(a/pi)**1.17 for a in arc]+[.01445,.0138]
    swept(p,coords,sizes,16 if kit.hero else 10,end0=True)
    outlet=(x,cy-R,0)
    p=kit.part('polished','Aerator barrel lip and cavity / '+tag)
    lathe(p,outlet,Z,[(1.1871,.01492),(1.1863,.01652),(1.1832,.01822),
      (1.1766,.01822),(1.1736,.01751),(1.1724,.0152),
      (1.1734,.01343),(1.1822,.01333),(1.1875,.01408)][::-1],n,closed_profile=True)
    q=kit.part('rubber','Recessed aerator gasket / '+tag)
    lathe(q,outlet,Z,[(1.1746,.01393),(1.1764,.01416),(1.1770,.0123),(1.1751,.0122)],n,closed_profile=True)
    lathe(q,outlet,Z,[(1.1822,.01254),(1.1833,.01254)],n,cap_start=True)
    q=kit.part('brushed','Recessed aerator mesh / '+tag)
    for index in range(-3,4) if kit.hero else range(-1,2):
        dist=index*(.00302 if kit.hero else .0054)
        reach=sqrt(.01177**2-dist**2)
        line=[(x+dist,cy-R-reach,1.1782),(x+dist,cy-R+reach,1.1782)]
        swept(q,line,[.00046]*2,4,side=(0,0,1),end0=True,end1=True)
        line=[(x-reach,cy-R+dist,1.17732),(x+reach,cy-R+dist,1.17732)]
        swept(q,line,[.00046]*2,4,side=(0,0,1),end0=True,end1=True)
    if kit.hero:
        for j in range(16):
            a=tau*j/16
            c=V((x,cy-R,1.1794))+V((cos(a),sin(a),0))*.01817
            swept(q,[c-V((0,0,.0028)),c+V((0,0,.0028))],[.00048,.00040],4)

    # Side cartridge, captured pivot and a turned, flattened lever that can
    # be pushed upward or toward the aisle. Neither handle is a floating cube.
    side=(s,0,0);valve=(x,TAP,1.1097)
    q=kit.part('brushed','Lever socket and swept thumb paddle / '+tag)
    lathe(q,valve,side,[(.022,.021),(.028,.025),(.036,.026),
                        (.048,.0257),(.056,.0224),(.061,.0175)],n,cap_end=True)
    p=kit.part('rubber','Lever bearing gasket / '+tag)
    lathe(p,valve,side,[(.0414,.0254),(.0426,.027),(.044,.027),(.0453,.0254)],n)
    p=kit.part('polished','Turned lever ferrule / '+tag)
    lathe(p,valve,side,[(.0564,.017),(.0600,.0199),(.0667,.0193),(.0745,.0171),(.0759,.0151)],n,cap_end=True)
    h=[(x+s*.065,TAP,1.119),(x+s*.068,TAP-.0015,1.1302),
       (x+s*.070,TAP-.0077,1.145),(x+s*.072,TAP-.0208,1.157),
       (x+s*.074,TAP-.0439,1.1665),(x+s*.075,TAP-.06285,1.1701),
       (x+s*.0756,TAP-.0714,1.1697),(x+s*.0758,TAP-.0734,1.16935)]
    w=[(.013,.009),(.013,.0086),(.011,.0069),(.0118,.0056),
       (.0149,.0059),(.0161,.0056),(.0123,.0043),(.0061,.0022)]
    if not kit.hero:h=[h[i] for i in (0,2,4,6,7)];w=[w[i] for i in (0,2,4,6,7)]
    swept(q,h,w,16 if kit.hero else 8,end0=True,end1=True)
    for j,slot in [(-1,'cold'),(1,'hot')]:
        q=kit.part(slot,'Ceramic indicator button / '+slot+' / '+tag)
        c=(x+s*.074+j*.0058,TAP-.0430,1.1705)
        lathe(q,c,(0,0,1),[(0,.00255),(.0013,.00282),(.0020,.0027)],
             10 if kit.hero else 6,cap_end=True)

class Kit:
    def __init__(self,hero):
        self.hero=hero;self.parts=[]
    def part(self,slot,name):
        p=Part(slot,name);self.parts.append(p);return p
    def build(self,collection):
        counter(self)
        for s in (-1,1):
            basin(self,s);drain(self,s);faucet(self,s)
        return [p.publish(collection) for p in self.parts]


HI='01 • Wash hardware / High'
LO='02 • Wash hardware / Low'
SCENE='Galeri Seri / Cut stone and fireclay'
def scene_collection(name):
    c=bpy.data.collections.new(name);bpy.context.scene.collection.children.link(c);return c

def clean_path(im):
    if im.packed_file:
        rel='//'+im.name
        for block in im.packed_files:block.filepath=rel
        im.filepath_raw=rel
def preview_finishes():
    helper=SOURCE.parent/'WashStation'/'blender_nodes.py'
    recipe=ROOT/'Assets'/'Scripts'/'WashStationFinish.cs'
    maps=OUT/'WashFinishes'
    if all(p.exists() for p in (helper,recipe,maps)):
        sys.dont_write_bytecode=True
        sys.path.insert(0,str(helper.parent))
        from blender_nodes import apply
        assert set(apply(recipe,maps,[bpy.data.materials[n] for n in NAMES]))==set(NAMES)
        for im in bpy.data.images:clean_path(im)
        for name in ('stone','glaze','brushed'):
            bs=next(n for n in bpy.data.materials[name].node_tree.nodes if n.type=='BSDF_PRINCIPLED')
            if name=='glaze':
                bs.inputs['Coat Weight'].default_value=.18
                bs.inputs['Coat Roughness'].default_value=.21
            if name=='brushed' and 'Anisotropic' in bs.inputs:bs.inputs['Anisotropic'].default_value=.18

def make_source():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s=bpy.context.scene;s.name=SCENE;s.unit_settings.system='METRIC';s.unit_settings.scale_length=1.
    high=scene_collection(HI);low=scene_collection(LO)
    Kit(True).build(high);Kit(False).build(low)
    preview_finishes()
    low.hide_render=True;low.hide_viewport=True
    s.render.filepath="//SeleraWash-reference.png"
    for screen in bpy.data.screens:
        for area in screen.areas:
            for sp in area.spaces:
                if sp.type=='FILE_BROWSER' and sp.params:sp.params.directory=b"//"
                if sp.type=='VIEW_3D':
                    sp.region_3d.view_location=(0,.57,1.10)
                    sp.region_3d.view_distance=3.2
                    sp.region_3d.view_rotation=V((.28,1.,-.52)).to_track_quat('-Z','Y')
                    sp.clip_end=30.
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/'SeleraWashHardware.blend'),compress=True,copy=True,relative_remap=False)

def scrub_fbx(path):
    # Blender leaves the native scene's absolute filename in informational
    # metadata even with path_mode STRIP; preserve all offsets while removing it.
    origin=bpy.data.filepath.encode('utf8')
    if not origin:return
    data=path.read_bytes()
    pos=data.find(origin)
    if pos>=0:
        assert data.count(origin)==1
        assert b'Original|ApplicationNativeFile' in data[max(0,pos-100):pos]
        assert data[pos-5:pos]==b'S'+struct.pack('<I',len(origin))
        tag=b'SeleraWashHardware.blend'
        assert len(origin)>=len(tag)
        data=data[:pos]+tag.ljust(len(origin),b' ')+data[pos+len(origin):]
        path.write_bytes(data)
    assert origin not in data
def bake(slot,items,destination,m):
    verts=[];faces=[];uvs=[];normals=[];smooth=[]
    for src in items:
        mesh=src.data;mesh.calc_loop_triangles()
        assert mesh.uv_layers.active is not None,src.name
        base=len(verts)
        model=src.matrix_world
        nm=model.inverted_safe().transposed().to_3x3()
        verts.extend(model@v.co for v in mesh.vertices)
        for tr in mesh.loop_triangles:
            faces.append(tuple(base+i for i in tr.vertices))
            assert tr.area>1.e-10,(src.name,tr.area,tr.vertices)
            for k in tr.loops:
                uvs.extend(mesh.uv_layers.active.data[k].uv)
                normals.append((nm@mesh.corner_normals[k].vector).normalized())
            smooth.append(mesh.polygons[tr.polygon_index].use_smooth)
    name='WS_'+slot
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces);mesh.update()
    mesh.polygons.foreach_set('use_smooth',smooth)
    mesh.normals_split_custom_set(normals)
    u=mesh.uv_layers.new(name='UV0');u.data.foreach_set('uv',uvs);mesh.materials.append(m)
    o=bpy.data.objects.new(name,mesh)
    destination.objects.link(o)
    return o
def export(which,path):
    c=bpy.data.collections[which];hidden=c.hide_viewport;c.hide_viewport=False
    bpy.context.view_layer.update()
    b=scene_collection('_Local_export')
    root=bpy.data.objects.new('SeleraWash',None);b.objects.link(root)
    original=[]
    out=[]
    for n in NAMES:
        keep=bpy.data.materials[n];keep.name='EDIT_'+n
        m=bpy.data.materials.new(n);m.diffuse_color=keep.diffuse_color
        original.append((keep,m,n))
        items=[o for o in c.objects if o.type=='MESH' and o.get('wash_slot')==n]
        assert items,n
        o=bake(n,items,b,m);o.parent=root;out.append(o)
    bpy.ops.object.select_all(action='DESELECT')
    for o in out+[root]:o.select_set(True)
    bpy.context.view_layer.objects.active=root
    count={o.name:len(o.data.polygons) for o in out}
    OUT.mkdir(exist_ok=True,parents=True)
    result=bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,
      object_types={'EMPTY','MESH'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
      global_scale=1,axis_forward='-Z',axis_up='Y',bake_space_transform=False,use_mesh_modifiers=False,
      mesh_smooth_type='OFF',bake_anim=False,use_custom_props=False,add_leaf_bones=False,embed_textures=False,path_mode='STRIP')
    assert 'FINISHED' in result
    scrub_fbx(path)
    print(path.name,'tris',sum(count.values()),count,'bytes',path.stat().st_size)
    for o in out:
        mesh=o.data;bpy.data.objects.remove(o,do_unlink=True);bpy.data.meshes.remove(mesh,do_unlink=True)
    bpy.data.objects.remove(root,do_unlink=True)
    bpy.data.collections.remove(b)
    for keep,m,n in original:
        bpy.data.materials.remove(m);keep.name=n
    c.hide_viewport=hidden
    return count

if __name__=='__main__':
    options=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    if options==['--export-edited']:
        assert (SOURCE/'SeleraWashHardware.blend').resolve()==Path(bpy.data.filepath).resolve()
    elif not options:make_source()
    else:raise ValueError(options)
    high=export(HI,OUT/'SeleraWashHardware.fbx')
    low=export(LO,OUT/'SeleraWashHardwareLow.fbx')
    assert sum(low.values()) < sum(high.values())

