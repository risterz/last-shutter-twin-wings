"""Arcade threshold, galleries, passenger lifts, furniture and landscape."""
from craft import *
def lift(n,x):
 with place((x,0,12.59),neg(Z)):
  # Passenger cars are static and deeper than the freight-car mouth.
  for s in (-1,1):
   bevel('anodized',s*1.594,1.528,-.094,.102,3.012,.174,.018,'steel')
   bevel('nickel',s*1.298,1.341,-.127,.06,2.687,.098,.013,'steel')
   bevel('steel',s*.649,1.317,-.115,1.248,2.594,.03,.01,'anodized')
   # A thin contrasting satin bead and dark centre finger guard.
   box('nickel',s*.023,1.314,-.133,.014,2.558,.017,False)
   for j in range(3):
    plane('anodized',s*.65,.123+j*.035,-.134,1.172,.013)
   for y in (.273,2.494):
    plane('anodized',s*.648,y,-.134,1.168,.012)
   # Silver call bezel with captive button, not an interactable target.
   pole('steel',(s*1.449,1.241,-.145),(s*1.449,1.241,-.174),.045,10,ends=(False,True))
   pole('gum',(s*1.449,1.241,-.174),(s*1.449,1.241,-.18),.033,10,ends=(False,True))
   bevel('black',s*1.447,.552,-.121,.174,.364,.032,.009,'nickel')
   plane('vent',s*1.447,.552,-.142,.133,.299)
   box('bronze',s*1.609,.161,-.153,.168,.242,.122)
   with micro():
    for y in (.485,.584,1.461,1.165,2.773):
     pole('steel',(s*1.596,y,-.178),(s*1.596,y,-.199),.016,6,ends=(False,True))
    plane('asset',s*1.439,.976,-.136,.154,.08)
    plane('screen',s*.823,2.851,-.13,.628,.155)
   bevel('black',s*.872,3.711,-.021,1.671,.689,.07,.025,'anodized')
   plane('woodstrip',s*.874,3.71,-.063,1.562,.578)
  bevel('anodized',0,2.675,-.118,2.617,.078,.072,.013,'steel')
  bevel('steel',0,3.136,-.36,3.474,.122,.107,.013,'edge')
  label('l'+str(n),0,3.71,-.114,.613,.627,'bronze')
  # Grooved sill and bosses in a narrow guide plate.
  tile('steel',0,.005,-.269,2.673,.25)
  for k in range(4):tile('gum',0,.0065,-.189-k*.052,2.634,.012)
  with micro():
   for k in (-1,1):
    for j in range(3):
     pole('nickel',(1.29*k,.006,-.218-.052*j),(1.29*k,.008,-.218-.052*j),.012,6,ends=(False,True))
def guardrails():
 # Fixed edge hardware only. No new material over a sliding leaf or journal.
 for x,z in [(5,-3.5),(-27,25),(27,25)]:
  sector('G Entrance' if x==5 else ('G Cinema court' if x<0 else 'G Style court'),'Three locker crowns')
  with place((x,0,z),m(X,1 if x>0 else -1)):
   chamfer('nickel',0,2.196,0,2.133,.072,.869,.014,'steel',True,True)
   bevel('anodized',0,2.218,-.432,2.095,.037,.036,.006,'nickel')
   for k in (-1,1):
    with place((1.039*k,0,0),m(X,-k)):
     # Side access panel strip, steel corners. Front and rear hardware stop short of hinge.
     bevel('petrol',0,1.09,-.011,.745,1.94,.023,.009,'nickel')
     plane('screen',0,1.867,-.025,.49,.168)
     plane('asset',0,1.66,-.026,.239,.105)
     for j in (-1,1):box('anodized',j*.352,1.123,-.021,.024,2.128,.019)
     with micro():
      for i in (-1,1):
       for y in (.147,1.065,2.021):
        pole('steel',(i*.32,y,-.019),(i*.32,y,-.031),.012,7,ends=(False,True))
def plant(x,z):
 with place((x,0,z)):
  chamfer('basalt',0,.062,0,.859,.117,.859,.038,'anodized')
  chamfer('crackle',0,.401,0,.833,.556,.833,.067,'quartz')
  for i in range(4):
   with place(O,rp(pi*.5*i)):
    bevel('jade',0,.423,-.418,.604,.389,.026,.011,'bronze')
    plane('fret',0,.425,-.437,.553,.351)
    box('edge',0,.688,-.418,.763,.027,.031)
    bevel('quartz',0,.745,-.398,.876 if i%2==0 else .705,.065,.084,.016,'limestone',True)
    with micro():
     for j in range(-2,3):
      pole('bronze',(j*.095,.197,-.416),(j*.095,.191,-.431),.015,6,ends=(False,True))
  # Individual tapered leaves, with a folded centre rib and dropped tips. No
  # transparent billboard or flat double-sided rectangle. Positions deterministic.
  for i in range(33):
   def blade(i):
    a=i*2.399963229728653+(0 if x>0 else .771)
    j=i%3;reach=.56-.119*j+.038*sin(i*9.50)
    rise=.594+.184*j+.081*sin(i*7)
    bend=.73-.165*j
    def section(t):
     angle=a+.24*sin(i)*t
     drop=bend*t*t
     height=.758+rise*(1.76*t-drop*1.46)
     centre=rp(angle,height,.1+reach*(.23*t+.77*t*t))
     ax=rp(angle+pi*.5,0,1)
     outer=.004+.073*(sin(t*pi)**.70)*(.782+.2*sin(i*.9))
     fold=rp(angle,-.009*sin(pi*t),.024*sin(pi*t))
     return (v(v(centre,m(ax,outer)),fold),centre,v(v(centre,m(ax,-outer)),fold))
    prev=section(0.)
    for k in range(1,7):
     q=section(k/6)
     for part in range(2):
      f=(prev[part],q[part],q[part+1],prev[part+1])
      colour='leaf' if (i+part)%3==0 else 'green'
      face(colour,*f);face('green',*(d(f[j],(0,.001,0)) for j in (0,3,2,1)))
     prev=q
   if i>21:
    with micro():blade(i)
   else:blade(i)
  with micro():
   for i in range(19):
    center=rp(2.399*i,.757,.149+(i%5)*.041)
    lathe('basalt' if i%3 else 'oak',center,Y,[(0,.039),(.027,.033),(.038,.024)],6,(False,True))
def bench(x,z,w,faceZ):
 a=w*.5;seat=.86 if w>=3.25 else .8
 with place((x,0,z),(0,0,-faceZ)):
  back=seat*.5-.072
  # Pinned back, turned brass rail, cast feet, ergonomically rounded end rests.
  pole('teak',(-a,.933,back),(a,.933,back),.048,9,ends=(True,True))
  pole('oak',(-a,.421,-.394),(a,.421,-.394),.043,8,ends=(True,True))
  for s in (-1,1):
   cx=s*(a-.065); leg=s*w*.368
   chamfer('nickel',leg,.101,0,.207,.067,seat-.072,.023,'steel')
   bevel('bronze',leg,.244,-seat*.5+.071,.132,.212,.073,.015,'anodized')
   pole('anodized',(cx,.712,-.295),(cx,.712,.296),.047,10,ends=(True,True))
   pole('nickel',(cx,.413,-.149),(cx,.687,-.149),.038,8)
   pole('nickel',(cx,.716,.257),(cx,.875,back),.035,8)
   for j in range(3):
    pole('anodized',(leg,.579+j*.146,back-.034),(leg,.579+j*.146,back-.052),.026,7,ends=(False,True))
   with micro():
    for k in (-1,1):
     pole('edge',(cx,.712,k*.242),(cx,.712,k*.262),.049,9)
     pole('steel',(leg,.07,k*.306),(leg,.154,k*.306),.018,6,ends=(False,True))
    pole('bronze',(cx,.933,back),(s*(a-.026),.933,back),.051,9)
    for j in range(5):
     pole('anodized',(leg,.478,-(j-1.45)*.135),(leg,.483,-(j-1.45)*.135),.012,6,ends=(False,True))
    for j in range(3):plane('gum',leg,.578+j*.146,back-.054,.031,.005)
  with micro():
   label('asset',0,.578,back-.064,.182,.072,'nickel')
def column(x,z,s):
 with place((x,0,z)):
  chamfer('basalt',0,.175,0,1.11,.302,1.11,.085,'nickel')
  chamfer('bronze',0,.492,0,1.086,.043,1.086,.071,'edge')
  chamfer('teak' if s<0 else 'nickel',0,5.301,0,1.151,.298,1.151,.085,'anodized',True,True)
  for j in range(4):
   with place(O,rp(j*pi/2)):
    bevel('limestone',0,2.823,-.531,.968,4.591,.068,.019,'quartz')
    bevel('jade' if s>0 else 'maroon',0,4.129,-.552,.664,1.584,.076,.017,'bronze')
    plane('wave' if s<0 else 'adorn',0,4.129,-.595,.56,1.451)
    for k in (-1,1):
     bevel('bronze' if s<0 else 'steel',k*.41,2.809,-.568,.024,4.414,.047,.007,'anodized')
    for k in (1.212,3.104):
     box('anodized',0,k,-.562,.796,.012,.018,False)
    with micro():
     for k in (-1,1):
      box('nickel',k*.469,2.828,-.566,.011,4.491,.015,False)
     bevel('anodized',0,5.846,-.595,1.077,.462,.074,.022,'steel')
     plane('vent',0,5.846,-.636,1.011,.362)
def gallery(s):
 tone='bronze' if s<0 else 'steel';trim='maroon' if s<0 else 'petrol'
 for center,width in [(12*s,6),(27.5*s,5)]:
  for sc in (-1,1):
   with place((center,0,20),m(Z,sc)):
    for k in (-1,1):
     x=(width*.5+.109)*k
     bevel('basalt',x,.322,-.415,.235,.566,.13,.023,'anodized')
     bevel(tone,x,2.242,-.417,.098,3.137,.064,.021,'anodized')
     box('teak' if s<0 else 'nickel',x,3.39,-.459,.034,2.37,.039,False)
     bevel(tone,x,4.426,-.346,.27,.353,.165,.029,'anodized')
    bevel('black',0,4.543,-.234,width-.074,.867,.153,.041,'nickel')
    for i in range(4):
     plane('fan' if s<0 else 'screen',(i-1.5)*(width-.223)/4,4.542,-.316,(width-.314)*.25,.732)
    bevel(tone,0,4.066,-.343,width-.091,.043,.097,.009,'anodized')
    with micro():
     for i in range(5):
      x=(i-2)*(width-.411)/4
      box('anodized',x,4.552,-.321,.021,.8,.023)
     box('edge' if s<0 else 'steel',0,4.956,-.309,width-.199,.03,.076)
 for sc in (-1,1):
  with place((20*s,0,20),m(Z,sc)):
   for j in (-1,0,1):
    x=j*2.24
    # Sconce and wired metal cowling above each existing portrait.
    bevel('nickel',x,2.961,-.32,.391,.175,.208,.025,'anodized')
    pole(tone,(x,2.955,-.377),(x,2.955,-.614),.044,8)
    pole(tone,(x-.434,2.916,-.61),(x+.434,2.916,-.61),.077,9,ends=(True,True))
    with micro():
     box('cream',x,2.85,-.61,.745,.038,.077)
     for k in (-1,1):pole('anodized',(x+k*.312,2.916,-.61),(x+k*.348,2.916,-.61),.082,8)
   for j in (-1,1):
    bevel('basalt',j*4.09,1.707,-.275,1.16,2.743,.122,.044,'anodized')
    plane('woodstrip' if s<0 else 'fret',j*4.09,1.707,-.341,1.002,2.589)
    label('mark',j*4.09,1.815,-.397,.568,.568,tone)
    for k in (-1,1):box(tone,j*4.09,1.815+k*.356,-.362,.781,.036,.029)
 # The monolith side faces are not the route board. Keep the map, floor and access clear.
 with place((s*18.8,0,27.7)):
  for side in (-1,1):
   with place(O,m(Z,side)):
    bevel('nickel',0,1.371,-.747,1.024,2.121,.059,.023,'anodized')
    plane('screen',0,1.953,-.781,.816,.698)
    label('monogram',0,1.027,-.795,.565,.565,tone)
    for k in (-1,1):box(tone,k*.469,1.368,-.773,.022,2.124,.037)
  chamfer(tone,0,2.503,0,1.144,.061,1.541,.045,'anodized')
def lobby():
 guardrails()
 for s in (-1,1):
  sector('G Cinema lobby' if s<0 else 'G Style lobby','Concourse lifts and planters')
  if s<0:
   lift(1,-26);lift(2,-11)
  else:
   lift(3,26)
   # Freight car L04: retain the entire travel, reader, cinematic and lift-log envelope.
   # Only trim to the sides of the extrusion and face of the shutter canopy.
   with place((11,0,12.59),neg(Z)):
    for k in (-1,1):
     bevel('nickel',k*1.86,1.598,-.099,.124,2.761,.174,.025,'steel')
     plane('screen',k*1.86,.637,-.194,.091,.518)
    bevel('nickel',1.692,2.54,-.277,.374,.395,.144,.013,'steel')
    label('l4',1.692,2.54,-.359,.327,.352,'anodized')
    for x in (-1.146,0,1.146):
     plane('screen',x,3.086,-.345,1.01,.111)
  plant(s*8,13.5)
  bench(18*s,14,3.5,1)
  # Outer concourse expansion joint to the lens of the building, well above both new doors.
  with place((19.5*s,0,12.5),neg(Z)):
   for i in range(9):
    x=(i-4)*2.951
    bevel('anodized',x,5.491,-.512,2.889,.708,.11,.021,'bronze')
    plane('vent',x,5.491,-.574,2.671,.553)
   box('bronze',0,4.856,-.482,26.671,.044,.086)
   box('nickel',0,6.073,-.118,26.64,.283,.214)
  sector('G Cinema court' if s<0 else 'G Style court','Court seating and directory')
  for x,z,w,q in [(16.6,25.5,3.5,-1),(16.6,31,3.5,1),(28,31,3,1)]:
   bench(x*s,z,w,q)
  for x,z in [(9,27),(21.5,35.8)]:column(x*s,z,s)
  gallery(s)
 sector('G Entrance','South shutter frame')
 with place((0,0,-11.8),neg(Z)):
  for k in (-1,1):
   bevel('nickel',k*1.574,1.365,-.034,.11,2.698,.28,.019,'steel')
   bevel('basalt',k*1.63,.245,-.028,.167,.463,.297,.023,'bronze')
   plane('grate',k*.995,2.63,-.239,.575,.23)
   with micro():
    for i in range(6):pole('steel',(k*1.573,.66+i*.336,-.17),(k*1.573,.66+i*.336,-.189),.022,6,ends=(False,True))
  bevel('nickel',0,2.839,-.041,3.313,.123,.459,.013,'anodized')
