"""Close-detail food and stock unique to the arcade's display units."""
from craft import *
def service(index,trim):
 # Food-service display, 64 cm square. A generous margin is maintained
 # around the original hero product set, which remains in the centre.
 if index==3:
  # 38 cm celebration cake, cream filling between two dark chocolate layers.
  lathe('steel',(0,.919,0),Y,[(0,.134),(.031,.146),(.055,.073),(.124,.064),(.147,.248),(.162,.246)],18,(False,True))
  lathe('teak',(0,1.083,0),Y,[(0,.184),(.046,.184,'cream'),(.062,.183,'oak'),(.109,.186,'cream'),(.125,.185,'teak'),(.169,.188,'cream'),(.181,.184)],22,(False,True))
  for i in range(7):
   c=rp(i*2*pi/7,1.264,.132)
   lathe('maroon',c,Y,[(0,.015),(.022,.034),(.048,.016),(.051,.006)],7)
   with micro():lathe('leaf',c,Y,[(.038,.022),(.046,.029),(.053,.005)],6,(False,True))
  with micro():
   for i in range(17):
    c=rp(i*2*pi/17,1.262,.175)
    lathe('cream',c,Y,[(0,.021),(.019,.024),(.046,.004)],6,(False,True))
 elif index==13:
  # Black lacquered sushi tray with eight miniature wrapped rolls.
  chamfer('maroon',0,.939,0,.593,.041,.508,.055,'edge')
  chamfer('black',0,.965,0,.572,.019,.489,.051,'nickel')
  for j in range(2):
   for i in range(4):
    c=((i-1.5)*.131,.975,(j-.5)*.15)
    lathe('green',c,Y,[(0,.052),(.079,.055,'cream'),(.081,.045)],8,(False,True))
    pole('latte' if (i+j)%2 else 'gold',v(c,(0,.08,0)),v(c,(0,.083,0)),.022,7,ends=(False,True))
    with micro():
     for k in (-1,1):
      pole('leaf',v(c,(.023*k,.08,0)),v(c,(.023*k,.085,0)),.013,6,ends=(False,True))
  with micro():
   for j in (-1,1):
    z=.191+j*.016
    pole('kraft',(-.221,.981,z),(.267,.981,z),.007,6,.011,(True,True))
 else:
  # Folded cartons in a timber tray with a visible locking tab.
  chamfer('oak',0,.942,0,.622,.049,.542,.037,'teak')
  for i in (-1,1):
   for j in (-1,1):
    with place((i*.142,.971,j*.119),(.054*i*j,0,1)):
     bevel('kraft' if index==12 else 'paper',0,.073,0,.255,.142,.209,.013,'hessian',True)
     chamfer(trim,0,.147,0,.268,.024,.219,.028,'latte')
     tile('blossom' if index==12 else 'honey',0,.161,0,.22,.18)
     with micro():
      box('paper',0,.125,-.116,.066,.057,.012)
      plane('maroon',0,.122,-.124,.042,.009)
def sidewall(key,half,trim,body,detail):
 # Flush pocket shelving on the *side* of six walk-in stores. Stock never hangs
 # more than 173 mm off a wall. Watsons display remains on the opposite side
 # from the existing medical shelf and from the staff-door switch.
 s=1 if key in ('Watsons','FamilyMart','GSC','Popular') else -1
 with place((s*half,0,1.923),m(X,s)):
  bevel('anodized',0,1.45,-.022,1.38,1.049,.053,.011,'steel')
  plane('screen' if key in ('MrDiy','Machines') else detail,0,1.442,-.053,1.346,.975)
  for k in (-1,1):
   bevel('nickel',.681*k,1.45,-.071,.039,1.074,.141,.007,'steel')
  for row in range(3):
   y=1.008+row*.307
   bevel('teak' if key=='Popular' else 'steel',0,y,-.077,1.319,.04,.146,.009,'anodized')
   if key=='Popular':
    for i in range(11):
     x=(i-5)*.109
     h=.192+.026*((i+2*row)%3)
     book=['teak','blue','maroon','canvas','black'][(i*3+row)%5]
     bevel(book,x,y+.022+h*.5,-.11,.097,h,.099,.007,'kraft')
     with micro():
      plane('paper',x,y+.079,-.163,.064,.025)
      plane('edge',x,y+h,-.163,.071,.01)
   elif key in ('MrDiy','Watsons','Machines'):
    for i in range(7):
     x=(i-3)*.177
     h=.178+.025*((i*3+row)%4)
     a=trim if (i+row)%3==0 else 'paper'
     bevel(a,x,y+.022+h*.5,-.1,.153,h,.085,.008,'cream' if key!='Machines' else 'steel')
     colour='black' if a=='paper' else 'cream'
     if key=='Machines':
      bevel('nickel',x,y+.026+h*.51,-.139,.061,.108,.023,.006,'steel')
      plane('black',x,y+.026+h*.51,-.154,.053,.093)
     elif key=='Watsons':
      plane('petrol' if a=='paper' else 'cream',x,y+h*.359,-.146,.14,.047)
      plane(colour,x,y+h*.864,-.146,.072,.016)
     else:
      plane('black',x,y+.088,-.146,.13,.078)
      with micro():plane('gold',x,y+.087,-.148,.104,.026)
     with micro():plane('nickel',x,y+.009,-.156,.067,.01)
   else:
    for i in range(8):
     x=(i-3.5)*.153
     color=['petrol','latte','maroon','cream'][(i+row)%4]
     if key=='GSC':
      # Tapered popcorn tubs with contrasting rim, no fake menu or call-to-action.
      lathe('maroon',(x,y+.021,-.105),Y,[(0,.043),(.086,.054,'paper'),(.145,.059,'maroon'),(.2,.062,'cream'),(.213,.064)],7,(False,True))
     else:
      lathe(color,(x,y+.022,-.105),Y,[(0,.051),(.164,.051,'steel'),(.178,.047)],7,(False,True))
      with micro():plane('paper',x,y+.089,-.158,.037,.054)
