"""Build the original Night Works powder-coat, brass and screen-print atlas.
Run with python3, Pillow and numpy; set NIGHT_FONTS to a local open-font tree.
The included atlas is production-ready; fonts are only used when redrawing it.
"""
from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
import json,math,random,os
import numpy as np
base=Path(__file__).resolve().parents[2]
fontroot=Path(os.environ.get("NIGHT_FONTS","/usr/share/fonts/truetype/artifacts"))
fonts={"b":"barlow-condensed/BarlowCondensed_700Bold.ttf","s":"inter/Inter_700Bold.ttf","m":"dm-mono/DMMono_400Regular.ttf","p":"inter/Inter_400Regular.ttf","h":"caveat/Caveat_700Bold.ttf"}
rng=random.Random(8077)
noise=np.random.default_rng(887)
size=2048
atlas=Image.new('RGB',(size,size),'#243533')
tiles={}
dark='#112727';teal='#164E50';off='#ECDDB9';warm='#FCF4D9';ochre='#EAB760';red='#A53926';aqua='#87F4CF';ink='#192E37';blue='#304873'

def place(key,x,y,im,b=8):
    w,h=im.size
    uv=(x+b,y+b,w-2*b,h-2*b)
    for nx,ny,nw,nh in tiles.values():
        assert (uv[0]>=nx+nw or uv[1]>=ny+nh or nx>=uv[0]+uv[2] or ny>=uv[1]+uv[3]),key
    assert x+w<=size and y+h<=size
    tiles[key]=uv
    atlas.paste(im,(x,y))
def flecks(im,amount=3,veins=11,steel=False):
    w,h=im.size
    arr=np.array(im).astype(np.int16)
    rand=noise.normal(0,amount,(h,w,1)).round().astype(np.int16)
    if steel: rand+=noise.normal(0,2.7,(h,1,1)).round().astype(np.int16)
    clouds=noise.normal(128,amount*1.6,(max(h//20,4),max(w//20,4))).clip(0,255).astype('uint8')
    rand += (np.array(Image.fromarray(clouds).resize((w,h),Image.Resampling.BICUBIC)).astype(np.int16)-128)[:,:,None]
    surface=Image.fromarray((arr+rand).clip(0,255).astype('uint8'))
    D=ImageDraw.Draw(surface,'RGBA')
    for _ in range(veins):
        x,y=rng.randrange(w),rng.randrange(h)
        d=rng.randint(2,22)
        D.line((x,y,x+d,y+rng.randint(-2,3)),(250,243,207,rng.randrange(18,64)))
        D.line((x,y-1,x+d,y-1+rng.randint(-2,2)),(11,20,24,rng.randrange(16,36)))
    return surface

for i,(key,color) in enumerate([('oil','#222E32'),('lagoon','#1F5B61'),('flake','#DED5B8'),('wine','#8A2E25'),('bronze','#D7A060'),('silver','#ABB3AC'),('rubber','#152122'),('slot','#070E13'),('yellow','#F5AF35'),('ivory','#FFF4D2'),('blue','#327876'),('lead','#526166'),('paper','#ECDFBC'),('red','#D15232'),('mint','#7AFECC'),('bulb','#FFFFFF')]):
    img=Image.new('RGB',(256,256),color)
    metal=key in ('bronze','silver','lead')
    if key not in ('bulb','mint'): img=flecks(img,amount=3.2 if metal else 1.75,veins=23 if metal else 14,steel=metal)
    place(key,(i%8)*256,(i//8)*256,img,9)

def start(w,h,col):
    global im,D
    im=Image.new('RGB',(w,h),col)
    D=ImageDraw.Draw(im)
def text(x,y,w,h,line,col,kind='b',align='m'):
    line={'ON':'HIDUP','OFF':'MATI'}.get(line,line)
    height=int(1.6*h)
    while True:
        f=ImageFont.truetype(str(fontroot/fonts[kind]),height)
        a,b,c,d=f.getbbox(line)
        if c-a<=w and d-b<=h:break
        height-=max(1,math.ceil(height*(1-min(w/max(1,c-a),h/max(1,d-b)))))
    left=x-{'m':(c-a)/2,'r':c-a,'l':0}[align]
    D.text((round(left-a),round(y-(d-b)/2-b)),line,col,font=f)
def bar(x,y,w,h,col):
    D.rectangle((x,y,x+w-1,y+h-1),fill=col)
def bars(x,y,w,h,col):
    i=0
    while i < w-6:
        r=rng.choice((1,2,2,3,5,1))
        bar(x+i,y,r,h,col)
        i+=r+rng.choice((1,2,3))
def nw(x,y,n,col):
    for k in range(3):
        xb=x+(k-1)*n*.28
        D.polygon([(xb-n*.16,y+n*.30),(xb+n*.03,y-n*.30),(xb+n*.22,y-n*.30),(xb+n*.03,y+n*.30)],fill=col)
def caution(x,y,w,h,col):
    for j in range(0,w-h,h):
        D.polygon([(x+j,y+h-1),(x+j+.55*h,y+h-1),(x+j+h,y),(x+j+.45*h,y)],fill=col)
def arrow(x,y,r,col):
    bar(x-r,y-r*.13,1.4*r,.26*r,col)
    D.polygon([(x+.2*r,y-.67*r),(x+r,y),(x+.2*r,y+.67*r)],fill=col)

# Laminated, red-stamped maintenance sheet. Numbers carry the clue, not colour.
start(1024,896,'#EFE2BE')
bar(28,33,968,86,dark)
nw(110,76,120,ochre)
text(190,74,552,38,'SYIF MALAM   /   OPERASI',warm,'s','l')
text(966,76,218,30,'M-17  /  REV B',ochre,'m','r')
text(512,219,850,134,'URUTAN SUIS',dark)
bar(58,311,906,4,red)
text(510,354,838,34,'TEKAN TIGA SUIS MENGIKUT URUTAN INI',red,'s')
for i,digit in enumerate('231'):
    cx=176+336*i
    D.rounded_rectangle((cx-122,412,cx+122,681),radius=18,fill=teal)
    D.rounded_rectangle((cx-111,423,cx+111,670),radius=12,outline='#578480',width=3)
    text(cx,546,165,202,digit,warm,'s')
    if i<2:arrow(cx+168,545,32,red)
bar(58,720,906,3,ink)
text(66,771,681,58,"Jangan hilangkan pas lagi.",blue,'h','l')
text(63,842,535,23,"SERAH TUGAS   /   ELEKTRIK",ink,'m','l')
D.rounded_rectangle((748,744,956,845),radius=9,outline=red,width=6)
text(850,779,182,29,'DISEMAK',red,'s')
text(850,818,182,22,'02 : 16',red,'m')
for x in (344,678):
    D.line((x,34,x,859),fill='#E5D4AE',width=2)
    D.line((x-2,34,x-2,859),fill='#F8ECCD',width=1)
place('note',0,512,flecks(im,1.4,28),14)

for i,(key,label,label2,n) in enumerate([('passTitle','PAS PENYELENGGARAAN','AKSES STAF','A'),('lockerTitle','LOKER FIUS','SIMPANAN FIUS','B'),('switchTitle','PANEL GEGANTI','SUIS UTAMA','C')]):
    start(1024,192,dark)
    bar(24,23,138,146,ochre)
    text(92,97,98,106,n,dark,'s')
    text(194,77,790,94,label,warm,'b','l')
    text(196,152,430,26,label2,ochre,'m','l')
    nw(933,149,57,ochre)
    bar(583,150,291,3,ochre)
    place(key,1024,512+192*i,im)
start(1024,96,'#ECB24C')
caution(9,6,1040,85,dark)
place('hazard',1024,1088,im,10)
start(1024,96,dark)
text(510,49,964,46,'PUSAT SERVIS   /   STAF SAHAJA',off,'m')
place('trim',1024,1184,im,9)

# Pass has a clip slot, keyline, printed contacts, graphic ID bar and matching ticket.
start(384,512,'#F0E7C6')
bar(0,0,384,120,teal)
nw(76,71,91,off)
text(231,72,180,42,'STAF',warm,'s')
bar(20,129,344,8,red)
text(192,202,312,84,'PAS',dark,'s')
text(191,281,324,25,'PENYELENGGARAAN',red,'s')
bars(46,324,292,72,dark)
text(192,426,300,26,'NW-52 0184',ink,'m')
bar(0,462,384,50,teal)
place('badge',1024,1280,im)

for i in range(3):
    start(192,192,'#F2E6BE')
    D.rounded_rectangle((15,15,176,176),radius=11,outline=teal,width=6)
    text(94,96,124,120,str(i+1),ink,'s')
    place('num'+str(i+1),1408+i*192,1280,im)
for i,word in enumerate(('ON','OFF','AC')):
    start(192,96,teal if i==0 else dark)
    text(95,48,155,52,word,warm,'s')
    place(word,1408+i*192,1472,im)

start(512,224,off)
bar(18,19,476,73,red)
text(254,56,436,44,'LOG SERVIS',warm,'s')
text(25,128,448,35,'DISEMAK: 02:16',dark,'m','l')
text(27,180,448,30,'ID JURUTEKNIK: NW-52',teal,'m','l')
place('log',1408,1568,im)
start(512,256,'#0D2422')
text(30,48,444,38,'AKSES MALAM',aqua,'m','l')
bar(30,84,451,3,'#426C60')
text(31,148,444,74,'PAS  /  A',aqua,'b','l')
for i in range(18):bar(32+i*25,211,18,16,aqua if i<9 else '#365849')
for y in range(8,248,5):D.line((7,y,505,y),fill='#0E2A29')
place('screen',0,1408,im)
for k,(key,line,c,bg) in enumerate([
    ('passCradle','AMBIL DI SINI',warm,teal),
    ('fuseRack','FIUS GANTI',ink,ochre),
    ('lowerTitle','UNIT SERVIS',off,dark),
    ('tray','SLOT FIUS',dark,ochre),
    ('door','IMBAS PAS',warm,teal),
    ('status','STATUS',warm,dark),
    ('cache','NIGHT WORKS',ink,off),
    ('maker','NW   /   17-B',warm,teal),
    ('volts','SERAMIK',warm,dark),
    ('spare','KENDALI DENGAN CERMAT',ink,off),
    ('warning','PANEL AKSES',ink,ochre),
    ('power','AGIHAN',off,dark)]):
    x,y=[(512,1408),(512,1536),(0,1664),(512,1664),(0,1792),(512,1792),(1024,1792),(1536,1792),(0,1920),(512,1920),(1024,1920),(1536,1920)][k]
    start(512,128,bg)
    text(256,63,456,78,line,c,'b')
    place(key,x,y,im)
atlas.save(base/'Assets/Resources/NightWorks/SurfacesBM.png',optimize=True)
(base/'ArtSources/BahasaMalaysia/uv.json').write_text(json.dumps(tiles,indent=2))
print('Atlas:',len(tiles),'tiles')
