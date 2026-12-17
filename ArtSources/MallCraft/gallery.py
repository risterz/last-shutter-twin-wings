"""Level 2 keeps all original sight lines, handrail envelopes, clear aisles and puzzle fronts."""
from craft import *
def balustrade(width,n,skip):
 half=width*.5
 pole('teak',(-half,1.104,0),(half,1.104,0),.063,10,ends=(True,True))
 for j in range(1 if skip else 0,n+1):
  x=width*j/n-half
  if j%4==0 or j==n:
   lathe('anodized',(x,.18,0),Y,[(0,.072),(.048,.072,'bronze'),(.073,.052,'nickel'),(.676,.048,'bronze'),(.742,.063),(.808,.048)],8)
   with micro():
    lathe('anodized',(x,1.104,0),X,[(-.062,.064),(-.05,.07,'bronze'),(.05,.07),(.062,.064)],9)
    for k in (-1,1):
     pole('edge',(x,.863,k*.05),(x,.863,k*.067),.019,7,ends=(False,True))
  elif j%2==0:
   with micro():
    lathe('anodized',(x,.357,0),Y,[(0,.027),(.027,.038),(.062,.036),(.085,.021)],7)
def landing():
 sector('L2 Balcony','Balcony joinery')
 with place((0,4,0)):
  with place((0,0,29.063)): balustrade(7.34,23,False)
  for s in (-1,1):
   with place((6.8*s,0,33.69),neg(X)):balustrade(9.22,29,True)
   # Antislip nosing beside the structural slab, tucked behind the handrail.
   for k in range(5):
    tile('basalt',s*6.603,.004,30.072+k*1.818,.084,1.805)
   for z in [30.476,34.463,37.882]:
    box('nickel',s*3.381,2.429,z,6.714,.081,.089)
    with micro():
     for j in range(3):
      panel('vent',(s*(1.445+1.737*j),2.377,z),m(X,.877),m(Z,-.07))
  # Archival brass index pockets in Dispatch; no new pickup or dummy hint.
  sector('L2 Balcony','Dispatch and forms')
  bevel('teak',-5.541,1.164,36.405,.779,1.301,.153,.021,'bronze')
  plane('woodstrip',-5.541,1.179,36.325,.684,1.204)
  for row in range(4):
   y=.718+row*.242
   # Curled top sheets in staggered trays.
   for j in range(3):
    x=-5.545+.025*sin(j+row*.93)
    h=.196+j*.016
    with place((x,y,36.298-.009*j),(0,.107+.023*j,1)):
     plane(['hessian','canvas','forms'][j],0,0,0,.545-.052*j,h)
   bevel('anodized',-5.54,y-.068,36.26,.638,.106,.116,.012,'bronze')
   with micro():
    plane('fret',-5.54,y-.068,36.195,.447,.054)
    for k in (-1,1):pole('steel',(-5.54+k*.254,y-.068,36.203),(-5.54+k*.254,y-.068,36.192),.012,7,ends=(False,True))
  # Mounted official insignia on the narrow field between the two systems.
  label('monogram',-3.877,1.571,36.402,.416,.419,'bronze')
  for x in [-5.969,-3.638]:
   pole('nickel',(x,.394,36.396),(x,1.864,36.396),.024,7)
   with micro():
    for i in range(3):box('steel',x,.597+.504*i,36.402,.069,.039,.081)
  for s in (-1,1):
   bevel('bronze',-4.15+s*2.385,1.222,36.36,.048,2.295,.136,.011,'edge')
  box('anodized',-4.15,1.894,36.341,4.778,.039,.187)
  box('bronze',-4.15,2.441,36.366,4.885,.043,.224)
  for x in [-3,-4.65]:
   w=1.151 if x==-3 else .691
   beveled_skirt='nickel' if x==-3 else 'anodized'
   bevel(beveled_skirt,x,.065,36.008,w,.126,.684 if x==-3 else .476,.019,'steel',True)
   with micro():
    plane('screen',x,.064,35.66 if x==-3 else 35.764,w*.63,.069)
def lantern():
 sector('L2 Bunga','Bunga pavilion')
 with place((-4,4,45)):
  # Recessed dais. Plate “Bunga / 1989” remains in front of the first tier.
  ring('bronze',(0,.526,0),1.281,1.432,56)
  ring('edge',(0,.528,0),1.207,1.253,56)
  emboss('bronze',(0,.531,0),1.173,8,pi/8,.581,.073)
  emboss('anodized',(0,.533,0),.968,8,0,.582,.064)
  ring('edge',(0,.535,0),.412,.48,32)
  for i in range(4):
   with place(O,rp(i*pi*.5)):
    # Cap and corner badge; cladding on the secondary tier.
    box('edge',0,.465,-1.946,3.799,.024,.029)
    for k in (-1,1):
     bevel('anodized',k*1.714,.151,-2.006,.408,.183,.039,.009,'bronze')
     plane('art',k*1.714,.151,-2.031,.339,.141)
    plane('woodstrip',0,.385,-1.94,3.737,.11)
  # Welded inner cowl and floating turned pendant. All eight vintage panel arms stay visible.
  lathe('bronze',O,Y,[(.704,.029),(.767,.114,'edge'),(.857,.142,'bronze'),(.929,.061),(1.125,.057),(1.251,.291,'edge'),(1.295,.422),(1.327,.391)],16,(True,False))
  for i in range(16):
   with place(O,rp(i*pi/8)):
    pole('anodized',(0,1.292,.372),(0,3.572,.433),.021,6)
    with micro():
     box('edge',0,2.854,.426,.041,.092,.053)
  for y,r in [(1.361,.401),(1.629,.41),(3.313,.457),(3.554,.458)]:
   lathe('bronze',O,Y,[(y-.033,r-.031),(y-.019,r),(y+.019,r,'edge'),(y+.032,r-.031)],16)
  # New arched brass curves between the original segmented petals. Each leaf
  # is a sequence of folded screens edged with real rods, not a billboard.
  for i in range(8):
   with place(O,rp((i+.5)*pi/4)):
    def arc(t):
     rad=.486+1.021*sin(t*pi*.909)
     half=.045+.206*sin(t*pi)**1.29
     height=1.198+t*2.467
     return [(-half,height,rad-.051),(0,height+.021,rad+.031),(half,height,rad-.051)]
    prev=arc(0)
    for j in range(1,10):
     q=arc(j/9)
     for k in (0,1):
      f=(prev[k],prev[k+1],q[k+1],q[k])
      face('cane' if k==0 else 'fret',*f)
      face('anodized',*(d(f[z],(0,0,.004)) for z in (0,3,2,1)))
     for k in (0,2):
      pole('bronze',prev[k],q[k],.017,5)
     with micro():
      pole('edge',prev[1],q[1],.018,5)
     prev=q
    pole('bronze',(0,3.658,.778),(0,4.071,1.766),.037,7)
    with micro():
     for r in (1.62,1.79): box('edge',0,4.076,r,.127,.087,.064)
   # Turned shade caps at the roof end of each hanging rod.
   with place(O,rp(i*pi/4)):
    lathe('nickel',(0,4.232,1.82),Y,[(0,.088),(.024,.093),(.134,.034),(.769,.024)],7)
    lathe('anodized',(0,5.356,1.82),Y,[(0,.059),(.054,.118),(.078,.121)],7,(True,False))
  lathe('bronze',O,Y,[(3.482,.486),(3.529,.548,'edge'),(3.608,.523,'anodized'),(3.661,.391),(3.748,.29),(3.829,.071)],20)
  lathe('nickel',O,Y,[(4.042,1.858),(4.093,1.897,'bronze'),(4.155,1.898,'edge'),(4.217,1.869)],48)
  ring('bronze',(0,4.219,0),1.742,1.868,48)
  # Solid suspended perimeter cap, never crossing the glass room.
  with micro():
   for i in range(8):
    with place(O,rp(i*pi/4)):
     pole('edge',(0,4.015,1.88),(0,4.012,1.941),.042,7,ends=(False,True))
def windows():
 sector('L2 Bunga','Skyline glazing and upper furniture')
 for x,z,span,count,depth in [(-4.5,57.085,23,11,Z),(-16.085,49.65,14.7,7,neg(X))]:
  with place((x,4,z),depth):
   for i in range(count):
    pitch=span/count
    cx=(i-(count-1)*.5)*pitch
    # Sill, louvred return, toe panel and glazing sockets. Preserve the skyline aperture.
    bevel('jade',cx,.319,-.092,pitch-.132,.479,.043,.011,'nickel')
    box('bronze',cx,.103,-.119,pitch-.177,.042,.038,False)
    bevel('limestone',cx-(.085 if count==7 and i==count-1 else 0),.668,-.106,pitch-.113-(.17 if count==7 and i==count-1 else 0),.062,.208,.017,'quartz')
    bevel('nickel',cx,4.819,-.109,pitch-.159,.475,.122,.018,'anodized')
    plane('vent',cx,4.824,-.176,pitch-.238,.35)
    for k in (-1,1):
     box('gum',cx+k*(pitch*.5-.077),2.563,-.08,.018,3.712,.018,False)
     with micro():
      for y in (.865,4.104):bevel('steel',cx+k*(pitch*.5-.089),y,-.111,.075,.176,.065,.011,'anodized')
   for i in range(1,count):
    cx=(i-count*.5)*span/count
    bevel('anodized',cx,2.561,-.121,.095,3.786,.069,.012,'steel')
    for y in (.739,2.174,4.331):
     box('nickel',cx,y,-.129,.122,.063,.119)
     with micro():
      pole('steel',(cx,y,-.179),(cx,y,-.207),.016,6,ends=(False,True))
   box('bronze',0,4.444,-.153,span-.285,.033,.127,False)
 # Existing low seats: grommeted ferrules tied to the structural pedestal.
 for x,z in [(-10.6,42.734),(-10.6,50.136),(1.52,53.155)]:
  with place((x,4,z)):
   for k in (-1,1):
    pole('oak',(-1.656,.442,k*.387),(1.656,.442,k*.387),.044,9,ends=(True,True))
    chamfer('nickel',1.263*k,.165,0,.322,.129,.683,.037,'steel')
    box('bronze',1.263*k,.245,0,.329,.034,.696)
    with micro():
     for i in range(-2,3):
      pole('anodized',(1.263*k,.487,i*.159),(1.263*k,.493,i*.159),.016,7,ends=(False,True))
 for z in (40.07,47.27,54.47):
  for i in range(-5,3 if z>50 else 6):
   x=i*2.91
   # Split collars on exposed structural members, no opaque ceiling cover.
   bevel('nickel',x,8.966,z,.263,.313,.49,.017,'bronze',True)
   with micro():
    for k in (-1,1):
     pole('steel',(x,8.819,z+k*.138),(x,8.789,z+k*.138),.023,7,ends=(False,True))
def stores():
 sector('L2 Stores','Service shutters and riser')
 with place((0,4,0)):
  for i in range(3):
   with place((15.704,0,40.32+3.29*i),X):
    for k in (-1,1):
     bevel('steel',k*1.331,1.505,.036,.102,2.936,.167,.012,'nickel')
     bevel('anodized',k*1.334,.288,-.008,.139,.355,.152,.019,'steel')
     pole('nickel',(k*1.205,.097,.049),(k*1.205,.391,.049),.021,7)
    bevel('nickel',0,2.993,.051,2.761,.131,.217,.022,'steel')
    bevel('steel',0,.254,.028,2.539,.081,.074,.016,'anodized')
    for k in (-1,1):
     pole('nickel',(k*.104,.431,.017),(k*.104,.431,-.083),.022,7)
    pole('steel',(-.116,.431,-.076),(.116,.431,-.076),.023,8,ends=(True,True))
    with micro():
     for k in (-1,1):
      for j in range(6):
       pole('nickel',(k*1.331,.623+.418*j,-.044),(k*1.331,.623+.418*j,-.063),.016,7,ends=(False,True))
  for s in (-1,1):
   # Detailed frame without crossing the cabinet interaction envelope.
   x=11.5+1.648*s
   for k in (-1,1):
    bevel('anodized',x+k*.674,1.373,55.447,.058,2.293,.098,.014,'steel')
   label('alert',x,1.751,55.366,.329,.329,'black')
   for i in range(3):
    plane('vent',x,.447+.371*i,55.434,1.23,.267)
   with micro():
    label('asset',x,1.41,55.424,.205,.13,'nickel')
   # Two utility trunks across the ceiling with stepped cylindrical coupling collars.
   for channel in range(2):
    x=11.5+s*(2.19+channel*.28)
    pole('steel' if channel else 'anodized',(x,3.334,49.331),(x,3.334,56.809),.071 if channel else .09,9,ends=(True,True))
    for j in range(5):
     z=49.713+j*1.666
     lathe('nickel',(x,3.334,z),Z,[(-.064,.096),(-.045,.106),(.045,.106),(.064,.096)],8)
     with micro():box('steel',x,3.437,z,.054,.155,.079)
   # Rack fittings. Existing mesh owns both wall and rack bounds.
   sector('L2 Stores','Warehouse cartons and rack hardware')
   rack=11.5+3.795*s
   for side in (-1,1):
    for j in range(3):
     z=50.418+j*2.908
     x=rack+.478*side
     chamfer('steel',x,.094,z,.154,.187,.158,.019,'nickel')
     if side==-s:
      for i in range(4):
       with place((x,0,z),m(X,s)):
        bevel('nickel',0,.21+.808*i,-.043,.147,.126,.037,.009,'steel')
        with micro():
         for k in (-1,1):pole('steel',(k*.046,.21+.808*i,-.062),(k*.046,.21+.808*i,-.084),.015,6,ends=(False,True))
   for row in range(3):
    for j in range(7):
     if (s+j*3+row)%7==0:continue
     h=.338+((j*7+row*5+3*s+3)%4)*.085
     z=50.929+j*.784;y=.133+row*.809+.054+h*.5
     # Corrugated returns, reinforced corners, folded flap halves and individually
     # coded inventory stickers. Existing straps are preserved around their centre.
     with place((rack,y,z),m(X,s)):
      for k in (-1,1):
       with place((k*.186,0,0)):
        bevel('kraft' if (j+row)%5 else 'petrol',0,0,-.42,.292,h-.026,.034,.008,'hessian')
        tile('kraft',0,h*.5+.004,0,.286,.811)
        with micro():
         plane('tape',k*.013,.327*h,-.445,.257,.052)
         box('hessian',k*.142,0,-.42,.017,h-.021,.044)
      plane('tape',0,0,-.44,.076,h-.016)
      tile('tape',0,h*.5+.01,0,.075,.841)
      code=['batch','shipping','sealed','archive','load'][(j+row*2+s)%5]
      plane(code,-s*.175,.057,-.446,.224,.147)
      with micro():
       plane('asset',s*.168,-.079,-.446,.129,.086)
       for k in (-1,1):
        plane('black',k*.046,-.103,-.46,.009,.019)
   sector('L2 Stores','Service shutters and riser')
