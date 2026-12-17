"""The original entrance lanes and two-storey central well."""
from craft import *
def medallion(x,y,z,r):
 # Gilded geometric inlay worked into a ring of eight folded leaf panels.
 with place((x,y,z),Y,neg(Z)):
  ring('edge',O,r*.955,r,32,pi/8)
  ring('bronze',(0,.001,0),r*.91,r*.93,32,pi/8)
  emboss('edge',(0,.003,0),r*.881,8,0,.59,r*.044)
  emboss('bronze',(0,.004,0),r*.725,8,pi/8,.59,r*.048)
  for i in range(8):
   t=(i+.5)*pi/4
   with place(O,rp(t)):
    face('oak',(0,.006,.165*r),(-.068*r,.034,.349*r),(0,.006,.501*r))
    face('anodized',(0,.006,.501*r),(.068*r,.039,.349*r),(0,.006,.165*r))
  lathe('edge',O,Y,[(0,.154*r),(.024,.123*r),(.043,.078*r)],12,(False,True))
def alarm(x,y,z,speaker):
 # Surface mounted PA speaker and smoke detector, in scale with a 600 mm tile grid.
 if speaker:
  lathe('cream',(x,y,z),neg(Y),[(0,.183),(.04,.184),(.06,.165),(.062,.141,'screen')],12)
  panel('screen',(x,y-.061,z),(.238,0,0),(0,0,-.238))
  pole('nickel',(x,y-.055,z),(x,y-.058,z),.152,12,ends=(False,True))
  with micro():
   for i in range(4):
    off=rp(pi*i*.5,0,.172)
    pole('black',v((x,y-.045,z),off),v((x,y-.061,z),off),.006,6,ends=(False,True))
 else:
  lathe('cream',(x,y,z),neg(Y),[(0,.093),(.029,.091),(.039,.073,'screen'),(.07,.071,'cream'),(.082,.064),(.097,.047)],9,(False,True))
  box('red',x,y-.092,z+.055,.019,.009,.009)
def screen_wall(s):
 with place((4.535*s,0,12.5)):
  bevel('teak',0,1.564,-.073,1.924,2.462,.129,.021,'anodized')
  bevel('bronze',0,1.599,-.144,1.697,2.171,.038,.013,'edge')
  bevel('basalt',0,1.603,-.171,1.623,2.113,.024,.009,'oak')
  plane('wave',0,1.597,-.187,1.499,1.974)
  medallion(0,1.595,-.203,.687)
  for k in (-1,1):
   box('edge',0,1.535+k*1.206,-.152,1.911,.028,.039)
   bevel('limestone',k*.977,1.528,-.107,.081,2.57,.189,.018,'quartz')
   with micro():
    for i in range(3):
     box('bronze',k*(.784+.044*i),1.549,-.183,.014,2.165,.023)
    for j in (-1,1):
     pole('edge',(k*.859,1.575+.997*j,-.17),(k*.859,1.575+.997*j,-.204),.034,8,ends=(False,True))
  bevel('basalt',0,.208,-.12,2.022,.352,.219,.02,'jade')
  box('edge',0,.382,-.203,2.024,.029,.095,False)
def arcade():
 sector('G Entrance','Entrance arcade')
 for s in (-1,1):
  screen_wall(s)
  # Polished granite floor keys alongside the existing guidance. No raised collider.
  for seg in range(8):
   z=(seg-3.5)*3.104
   tile('jade',s*3.489,.003,z,.332,3.092)
   tile('limestone',s*4.109,.0035,z,.235,3.09)
   for i in (-1,1):tile('bronze',s*3.489+i*.168,.004,z,.016,3.098)
   # Small woven tile at the breaks in the stone field.
   if seg<7:
    tile('edge',s*3.489,.005,z+1.552,.283,.283)
    tile('mark',s*3.489,.006,z+1.552,.249,.249)
   with micro():
    for j in (-1,1):tile('anodized',s*4.111+j*.128,.004,z,.013,3.094)
  # Proscenium at each long face: ribbed dark meranti soffit crossing original brand bays.
  for j in range(4):
   z=(j-1.5)*6.25
   with place((6*s,0,z),m(X,s)):
    bevel('teak',0,4.166,-.605,6.232,.367,.154,.016,'bronze')
    for i in range(4):box('oak',0,4.045+i*.078,-.689,6.208,.041,.042,False)
    box('nickel',0,3.953,-.55,6.234,.058,.381,False)
    box('edge',0,3.931,-.719,6.232,.024,.044)
    for k in (-1,1):
     for h in (2.977,3.81):
      bevel('bronze',k*2.63,h,-.315,.61,.032,.039,.006,'edge')
    with micro():
     for i in range(7):
      p=(i-3)*.851
      bevel('anodized',p,4.172,-.712,.026,.343,.031,.005,'edge')
     for i in (-1,1):
      bevel('nickel',i*2.9,3.936,-.458,.25,.061,.302,.015)
   # Cove housings behind the ceiling services. Existing fixture pack remains visible.
   box('limestone',s*3.827,4.302,z,.384,.132,6.24)
   box('bronze',s*3.636,4.228,z,.038,.049,6.234)
   box('nickel',s*4.002,4.219,z,.014,.072,6.235)
   with micro():
    panel('vent',(s*3.823,4.226,z),m(X,.261),m(Z,-1.496))
   # Tall pilaster and stepped foot. Taller than shelving with a deliberately narrow face.
  for j in (-1,0,1):
   with place((6*s,0,j*6.25),m(X,s)):
    bevel('teak',0,1.919,-.231,.318,3.272,.20,.029,'bronze')
    bevel('basalt',0,.218,-.229,.384,.43,.337,.024,'nickel')
    bevel('limestone',0,3.638,-.293,.448,.546,.32,.029,'quartz')
    bevel('teak',0,3.249,-.264,.344,.267,.203,.019,'anodized')
    for y,w,f in [(.443,.361,'bronze'),(.506,.344,'nickel'),(3.106,.345,'edge'),(3.371,.472,'bronze'),(3.851,.497,'edge')]:
     box(f,0,y,-.292,w,.033,.296 if y<3.355 else .373)
    for i in range(-2,3):
     bevel('oak' if i%2==0 else 'anodized',i*.053,1.794,-.352,.03,2.479,.064,.005,'bronze')
    with micro():
     label('mark',0,3.634,-.477,.251,.251,'bronze')
     for y in (1.306,2.394):
      box('anodized',0,y,-.385,.273,.077,.023)
  for z in (-7.801,-1.753,4.027,8.168):
   with micro():alarm(s*1.467,4.397,z,z<0)
  # Finish the original overhead pharmacy sign without covering either face.
  box('bronze',s*1.836,3.316,.22,.044,.898,.196)
  lathe('nickel',(s*1.267,3.75,.22),Y,[(0,.046),(.064,.046),(.082,.025),(.594,.021),(.62,.063)],8)
 box('edge',0,3.759,.22,3.622,.024,.196)
 # A narrow soffit expansion break near the far threshold. No portal blocking.
 for z in [-11.92,-5.92,6.006,11.998]:
  box('nickel',0,4.309,z,7.238,.11,.129)
  with micro():
   box('bronze',0,4.247,z,7.223,.018,.104)
   for i in (-1,1):
    box('black',i*3.374,4.211,z,.36,.051,.176)
def podium():
 sector('G Atrium','Clock surround and fountain court')
 # Stepped watercourt, no new sill over the receiving basin or moving water.
 for k in range(4):
  with place((0,0,23),rp(pi*.5*k)):
   # Butt joints and mitred marble strips. Intarsia is millimetres above base terrazzo.
   for a,b,mat in [(2.016,2.09,'bronze'),(2.094,2.336,'jade'),(2.342,2.37,'anodized'),(2.381,2.598,'quartz'),(2.6,2.63,'bronze')]:
    face(mat,(-a,.004,a),(-b,.004,b),(b,.004,b),(a,.004,a))
   # Horizontal face on the dry wall of the water feature.
   for x in (-1.659,-1.042,1.042,1.659):
    with place((x,0,0),neg(Z)):
     bevel('limestone',0,.233,-1.974,.515,.197,.043,.012,'quartz')
     with micro():plane('adorn',0,.233,-1.999,.448,.121)
   with micro():
    for i in range(-5,6):
     t=i*.368
     tile('edge',t,.005,2.216,.039,.177)
   # Inlaid diamond at each corner; lower than all quest poses.
   with place((2.226,.006,2.226),rp(pi*.25)):
    tile('bronze',0,0,0,.29,.29)
    tile('mark',0,.001,0,.267,.267)
 # Rolled brass clock mount. Eight lugs and jointed radius ribs, behind the untouched hands.
 with place((0,4.044,27.365),Y,neg(Z)):
  lathe('bronze',O,Y,[(-.107,1.318),(-.069,1.355,'nickel'),(-.025,1.36,'edge'),(.004,1.338,'bronze'),(.034,1.265)],48)
  ring('anodized',(0,.035,0),1.147,1.264,48)
  for i in range(16):
   with place(O,rp(i*pi/8)):
    p=1.626 if not i%2 else 1.491
    beam('bronze',(0,-.044,1.342),(0,-.067,p),.072,.039)
    if not i%2:
     pole('edge',(0,-.088,p-.027),(0,-.056,p-.027),.049,8,ends=(False,True))
    with micro():
     box('anodized',0,-.047,1.36,.094,.104,.037)
  with micro():
   for i in range(32):
    a=rp((i+.5)*pi/16,.035,1.232)
    pole('edge',a,v(a,(0,.017,0)),.022,7,ends=(False,True))
 # Companion bronze stringers fixing the dial to the balcony fascia.
 for s in (-1,1):
  bevel('teak',s*2.529,4.184,27.518,1.987,.464,.15,.024,'bronze')
  plane('adorn',s*2.529,4.184,27.439,1.883,.359)
  for y in (3.916,4.452):
   bevel('edge',s*2.54,y,27.528,2.038,.054,.187,.008,'bronze')
  for i in range(7):
   x=s*(1.629+i*.302)
   bevel('bronze',x,.617,28.824,.029,.542,.118,.005,'edge')
   bevel('teak',x,2.977,28.819,.091,1.546,.117,.011,'bronze')
  # Aged bronze scuppers and the framed light well between timber ribs.
  with place((6.87*s,0,24.78),m(X,s)):
   for j in range(5):
    bevel('limestone',(j-2)*1.56,5.863,-.039,1.506,.738,.064,.021,'anodized')
    plane('fret',(j-2)*1.56,5.866,-.089,1.393,.615)
   box('anodized',0,5.477,-.08,8.822,.053,.112,False)
   box('bronze',0,6.204,-.066,8.814,.047,.151,False)
  # The existing glass deck remains clear. Exposed fasteners secure the steel return.
  for j in range(9):
   box('nickel',s*4.591,6.258,20.42+j*.967,.146,.093,.738)
   with micro():
    for q in (-.233,.233):
     pole('steel',(s*4.591,6.214,20.42+j*.967+q),(s*4.591,6.183,20.42+j*.967+q),.028,7,ends=(False,True))
 box('jade',0,.64,28.822,5.948,.596,.089)
 for y in (.332,.94,2.151):
  bevel('bronze',0,y,28.753,5.987,.048,.141,.014,'edge')
def flight():
 sector('G Escalator','Four escalator landings')
 for x in (-5,5):
  for h,z,deep in [(0,20.5,Z),(4,29,neg(Z))]:
   with place((x,h,z),deep):
    for s in (-1,1):
     # One side panel per newel. Recessed bilingual safety labels beneath the original arrow.
     with place((s*1.25,0,0)):
      bevel('nickel',0,.267,-.091,.268,.411,.063,.018,'steel')
      label('hold' if s<0 else 'nocart',0,.313,-.138,.189,.196,'black')
      plane('grate',0,.135,-.131,.19,.075)
      for k in (-1,1):
       bevel('anodized',k*.118,.588,-.093,.023,.621,.038,.007,'steel')
      # Rolled rubber turn and a narrow polished end rim, inside the guide fence.
      pole('gum',(-.083,.928,-.023),(.083,.928,-.023),.111,13,ends=(True,True))
      with micro():
       for side in (-1,1):
        pole('steel',(side*.083,.928,-.023),(side*.092,.928,-.023),.071,10,ends=(False,True))
        pole('nickel',(side*.093,.928,-.023),(side*.097,.928,-.023),.036,7,ends=(False,True))
       for k in (-1,1):
        for y in [.079,.448]:
         pole('steel',(k*.093,y,-.119),(k*.093,y,-.132),.011,6,ends=(False,True))
      # Rated steel cap tucked behind the lamp panel.
      box('steel',0,.021,-.021,.297,.042,.235)
    # Flush expansion joint and a fine comb inspection plate beside existing moving treads.
    for i in range(5):
     tile('nickel',(i-2)*.435,.004,-.488,.428,.294)
     with micro():
      for j in range(5):
       tile('steel',(i-2)*.435,.005,-.49+(j-2)*.048,.396,.014)
      for k in (-1,1):
       pole('steel',((i-2)*.435+.185*k,.004,-.584),((i-2)*.435+.185*k,.008,-.584),.014,6,ends=(False,True))
    # Travel sign mounting collars. Intentional short-joint gap at each rod.
    sy=2.885 if not h else 2.211
    for s in (-1,1):pole('steel',(s*.92,sy+.21,-.06),(s*.92,sy+.294,-.06),.047,8,ends=(False,True))
  # Functional side trims follow the easing curve of the ramp. No new tread or physics.
  grade=4/(8.5-1.56)
  def h(z):
   q=z-20.5
   if q>4.25:return 4-h(49.5-z)
   return 0 if q<=.52 else grade*(q-.52)**2/1.04 if q<1.04 else grade*(q-.78)
  for s in (-1,1):
   c=x+1.25*s
   for j in range(8):
    z=20.5+8.5/9*(j+1);height=h(z)
    # Fixing patches on the lower glass, aligned to the existing vertical mullions.
    with micro():
     for y in (.345,.769):
      pole('steel',(c-.068,height+y,z),(c+.068,height+y,z),.038,8,ends=(True,True))
   # Continuous light-catching chrome reveal beneath the rubber handrail.
   knots=[20.55,21.02,21.15,21.28,21.41,21.54,27.96,28.09,28.22,28.35,28.48,28.945]
   for a,b in zip(knots,knots[1:]):
    for side in (-1,1):
     dx=c+.061*side
     p=(dx,h(a)+.938,a);q=(dx,h(b)+.938,b)
     u=(0,.017,0)
     points=(p,v(p,u),v(q,u),q)
     face('steel',*(points if side>0 else points[::-1]))
