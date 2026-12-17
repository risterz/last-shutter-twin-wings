"""Permanent retail joinery. Physical islands inside sealed windows, compact stock pockets in walk-in shops.
Six walk-in and mode-switching rooms receive no aisle object or glass insert.
"""
from craft import *
from merchandise import service,sidewall
shops=[
 ('Popular','maroon','teak','woodstrip','door'),
 ('ZusCoffee','blue','steel','ceramic','cafe'),
 ('Watsons','petrol','steel','cream','door'),
 ('SecretRecipe','maroon','cream','blossom','sweet'),
 ('Tealive','plum','oak','wave','cafe'),
 ('FamilyMart','petrol','cream','ceramic','door'),
 ('Padini','black','anodized','cane','cloth'),
 ('MrDiy','gold','black','screen','door'),
 ('Chagee','teak','bronze','fan','tea'),
 ('InsideScoop','cream','latte','woodstrip','sweet'),
 ('GigiCoffee','blue','steel','bamboo','cafe'),
 ('JayaGrocer','petrol','oak','cane','grocer'),
 ('ChickenRiceShop','maroon','oak','bamboo','food'),
 ('SushiKing','blue','teak','wave','food'),
 ('GSC','black','bronze','fret','door'),
 ('Nandos','maroon','teak','fold','food'),
 ('Daiso','plum','cream','woodstrip','case'),
 ('HarveyNorman','maroon','black','screen','tech'),
 ('Sephora','black','cream','stripes','beauty'),
 ('AlIkhsan','gold','black','screen','cloth'),
 ('SportsDirect','blue','nickel','screen','cloth'),
 ('Machines','nickel','quartz','screen','door'),
 ('HM','maroon','cream','canvas','cloth'),
 ('Xiaomi','gold','cream','woodstrip','tech')]
def cabinet(s,half,trim,body,detail,style,index):
 # Single close-up secondary product island, sited outside all playable aisles.
 x=s*(half-.478)
 with place((x,0,1.194)):
  chamfer('black',0,.079,0,.577,.158,.643,.055)
  chamfer(body,0,.495,0,.643,.682,.69,.041,'edge' if style in ('sweet','tea') else 'anodized')
  bevel(detail,0,.505,-.351,.518,.495,.029,.006,body)
  chamfer('bronze' if style in ('sweet','tea') else 'nickel',0,.839,0,.661,.028,.709,.04)
  chamfer('quartz' if index%2==0 else 'teak',0,.886,0,.693,.067,.752,.047)
  with micro():
   for i in [-1,1]:box('edge',i*.268,.471,-.356,.009,.545,.016)
   bevel('black',0,.935,-.311,.244,.085,.027,.005)
   plane('receipt',0,.935,-.328,.201,.064)
  if index in (3,12,13,15):service(index,trim)
  elif style in ('tea','food','cafe','sweet'):
   # Flared porcelain takeaway cups, stepped lids, band and tiny folded paper sacks.
   for i in [-1,0,1]:
    h=(.238 if style=='food' else .303)-.018*(i+1)
    cx=.185*i;cz=.084 if i==0 else -.107
    color='cream' if style in ('cafe','sweet') else 'kraft'
    if style=='sweet':
     lathe('cream',(cx,.920,cz),Y,[(0,.061),(.04,.074,trim),(.106,.079,'cream'),(.11,.085),(.139,.084),(.143,.076)],10,(False,True))
     pole('cream',(cx,.975,cz),(cx+.025,1.158,cz+.035),.01,5,ends=(False,True))
    else:
     lathe(color,(cx,.920,cz),Y,[(0,.053),(.055,.061,trim),(h-.079,.074,color),(h-.041,.077,'gum'),(h-.034,.082),(h-.023,.083),(h-.014,.073),(h,.071)],9,(False,True))
     with micro():pole(trim,(cx,.909+h,cz),(cx+.018,1.017+h,cz),.005,5,ends=(False,True))
    if style!='sweet':
     with micro():plane('tasting',cx,.919+h*.49,cz-.071,.066,.064)
   # Folded carrier and handle on rear shelf.
   with micro():
    for i in (-1,1):
     a=.177*i
     bevel('kraft',a,1.09,.21,.226,.334,.121,.013,'hessian',True)
     plane(detail,a,1.12,.146,.157,.129)
     for b in (-.046,.046):
      pole('hessian',(a+b,1.25,.216),(a+b,1.332,.201),.008,5)
     pole('hessian',(a-.046,1.332,.201),(a+.046,1.332,.201),.009,5,ends=(True,True))
  elif style=='cloth':
   for j in range(5):
    a=(['paper','canvas',trim,'black','blue'][(j+index)%5])
    xj=(j%2)*.026-.013
    stack=.965+j*.083
    chamfer(a,xj,stack,-.016,.471-j*.012,.079,.458,.049)
    with micro():
     box('paper',xj-.137,stack,-.249,.033,.057,.011)
     for k in (-1,1):
      plane('nickel',xj+k*.148,stack+.019,-.247,.082,.005)
   # folded collar
   for k in (-1,1): beam('canvas',(xj,1.339,-.038),(xj+.114*k,1.382,.108),.042,.04)
  elif style=='beauty':
   for i in range(6):
    x=(i%3-1)*.172; z=(i//3-.5)*.245
    y=.92+.109*(i//3); h=.207+(i%2)*.035
    if i==3:box("cream",0,.975,.122,.543,.107,.208)
    tone=['gold','latte','plum','petrol','cream','black'][i]
    lathe(tone,(x,y,z),Y,[(0,.054),(.007,.061),(.015,.063),(h-.036,.063),(h-.020,.059),(h,.037,'black'),(h+.034,.034,'bronze'),(h+.045,.034)],14,(False,True))
    with micro():
     plane('cosmetics',x,y+h*.45,z-.064,.074,.087)
     pole('nickel',(x,y+h+.043,z),(x,y+h+.089,z),.011,6)
     box('edge',x,y+h+.089,z-.019,.032,.02,.075)
  elif style=='tech':
   # Tilted demo slab in a machined shoe: rounded corners, aperture and grille.
   bevel('steel',0,.966,-.033,.47,.09,.371,.019,'edge',True)
   with place((0,1.177,-.024),(0,-.24,1)):
    bevel('nickel',0,0,0,.45,.304,.044,.012,'steel',True)
    plane('black',0,0,-.024,.403,.258)
    with micro():
     for i in range(7):plane(['paper','teak','blue','gold','cream','petrol','latte'][i],(i-3)*.021,-.104,-.026,.013,.013)
     for i in range(3):
      panel(['nickel','blue','plum'][i],(0,.003+i*.018,-.026),(.331,.074,0),(-.002,.012,0))
    pole('steel',(0,.139,-.022),(0,.139,-.027),.006,7,ends=(False,True))
    with micro():
     for k in (-1,1):
      plane('screen',k*.211,0,-.024,.009,.189)
   for i in (-1,1):bevel("cream",i*.221,1.06,.235,.132,.276,.098,.005,"nickel",True)
  else:
   # Grocery/oat tins and general merchandise boxes.
   for i in range(6):
    x=(i%3-1)*.189;z=(i//3-.5)*.234
    h=.217+.067*(i//3)+.034*(i%2)
    color=['maroon','petrol','cream','gold','latte','blue'][i]
    if style=='grocer':
     lathe(color,(x,.92,z),Y,[(0,.081,'steel'),(.014,.083),(h-.017,.083,'steel'),(h,.082)],9,(False,True))
     plane("paper",x,.907+h*.49,z-.084,.067,.082)
    else:
     bevel(color,x,.92+h*.5,z,.175,h,.204,.007,'paper',True)
     plane('batch',x,.92+h*.583,z-.105,.108,.123)
def entry(index,width):
 key,trim,body,detail,style=shops[index]
 span=width*.5
 main=index<8
 depth=-.296 if main else -.251
 rail='bronze' if key in ('Chagee','SecretRecipe','Tealive','Nandos','Padini') else 'steel'
 # Stepped lintel and a pressed-metal grille, never crossing the shop mark itself.
 box('black',0,2.865,depth+.077,width-.167,.054,.178,False)
 bevel(rail,0,2.858,depth-.011,width-.208,.047,.05,.009)
 bevel('black',0,2.307,-.104,width-.332,.072,.08,.012,rail)
 for s in (-1,1):
  wing=(span-2.069)-(.215 if not main else .269)
  if wing>.10:
   p=s*(2.066+wing*.5)
   bevel(rail,p,3.39,depth+.023,wing,.901,.059,.008,'anodized')
   plane(detail,p,3.39,depth-.011,wing-.047,.814)
   if wing>.48:
    with micro():
     for k in (-1,1):
      box(trim,p+k*(wing*.5-.051),3.399,depth-.029,.019,.813,.025,False)
  # Deep lower-jamb returns, finished heels, fixing collars and sight lines.
  x=s*(span-(.123 if main else .102))
  a=-.169 if main else -.231
  bevel('black',x,1.48,a+.041,.124,2.741,.101,.014,rail)
  bevel(rail,x,.19,a-.002,.154,.301,.092,.012,'nickel')
  box(trim,x,1.565,a-.019,.028,2.392,.021,False)
  with micro():
   for y in [.244,.493,2.44,2.698]:
    pole('steel',(x,y,a-.033),(x,y,a-.052),.015,6,ends=(False,True))
   box('gum',x,2.806,a-.018,.116,.043,.04)
   # Lamp fixing shoe and a turned inner reflector along the canopy rail.
   posx=s*(span-.69)
   lathe('nickel',(posx,2.829,depth+.047),neg(Y),[(0,.076),(.062,.078,'anodized'),(.085,.096),(.1,.096,'cream'),(.104,.077)],9,(False,True))
  # Bespoke lined side walls inside the glazing. Door returns remain unobstructed.
  if style!='door':
   with place((s*span,0,1.455),m(X,s)):
    bevel('basalt',0,1.085,-.04,2.413,1.493,.082,.022,rail)
    plane(detail,0,1.112,-.085,2.264,1.284)
    for j in (-1,1):box(rail,j*.881,1.086,-.094,.023,1.42,.024)
    with micro():
     for j in (-1,1):box('edge',0,1.089+j*.688,-.104,2.273,.018,.019)
  # Slotted track across the upper third of the shutter, clear above all doors.
  for h in [2.394,2.746]:
   box('nickel',s*(span-.401),h,-.119,.193,.037,.067,False)
 # Sealed mastic + cover at the side-glass joint. No fixed hardware at moving doors.
 if style!='door':
  for s in (-1,1):
   x=s*(span-.284)
   for y in (.31,2.076):
    bevel('steel',x,y,-.04,.117,.103,.08,.012,'nickel')
    with micro():pole('black',(x,y,-.08),(x,y,-.089),.017,7,ends=(False,True))
  # Turned door pull mounted over the previous squared extrusion.
  lathe('anodized',(1.764,1.08,-.110),Y,[(-.282,.031),(-.254,.038,'steel'),(-.19,.038,'nickel'),(.19,.038,'steel'),(.254,.038),(.282,.029)],9,(True,True))
  for y in (.863,1.297):
   pole('steel',(1.764,y,-.016),(1.764,y,-.113),.041,8)
  cabinet(-1,span,trim,body,detail,style,index)
  if style in ('cafe','food','tea','sweet'):
   # Turn square original lights into spun reflectors with a rolled lower hem.
   for s in (-1,1):
    cx=s*(span-.73)
    lathe('anodized' if index%2 else 'bronze',(cx,2.34,1.891),neg(Y),[(0,.054),(.074,.093),(.212,.289),(.275,.306,'edge'),(.296,.308),(.316,.292)],12)
    # Preserve the emissive diffuser from the existing fitting.
    with micro():lathe('nickel',(cx,2.34,1.891),Y,[(0,.063),(.043,.063),(.065,.018)],9)
 else:
  sidewall(key,span,trim,body,detail)
  # Overhead interlocked closure. Moving pane and tracks owned by CoopStores.
  for i in range(3):
   box('steel',0,2.434+i*.114,-.099,width-.751,.026,.041,False)
 with micro():
  for i in range(8):
   x=(i-3.5)*(width-.48)/8
   pole('steel',(x,2.304,-.144),(x,2.304,-.155),.012,6,ends=(False,True))
def retail():
 for side in (-1,1):
  for j in range(4):
   sector("G Arcade "+('West' if side<0 else 'East'),"Eight main shopfronts")
   with place((6*side,0,(j-1.5)*6.25),m(X,side)):
    entry((0 if side<0 else 4)+j,6.10)
  for j in range(8):
   corner=j>=5
   sector('G '+('Cinema' if side<0 else 'Style')+(' return' if corner else ' north'),"Sixteen wing shopfronts")
   origin=(33*side,0,23.30+(j-5)*5.70) if corner else (side*(10+5*j),0,38)
   with place(origin,m(X,side) if corner else Z):
    entry((8 if side<0 else 16)+j,5.5 if corner else 4.90)
