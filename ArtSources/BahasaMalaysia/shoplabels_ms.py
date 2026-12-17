"""Authored Bahasa Malaysia decal variant for the existing SAP1 UV layout.
Retain every UV, icon, numeric key, finish swatch and geometry packet unchanged.
The build imports this one PNG as raw bytes, not as a second mesh.
"""
from pathlib import Path
import os
from PIL import Image, ImageDraw, ImageFont
ROOT=Path(__file__).resolve().parents[2]
FONTS=Path(os.environ.get("NIGHT_FONTS","/usr/share/fonts/truetype/artifacts"))
atlas=Image.new('RGB',(1024,512),'#121a23')
palette={}
images={}
def region(x,y,w,h):
    return [(x/1024,1-(y+h)/512),(x/1024,1-y/512),((x+w)/1024,1-y/512),((x+w)/1024,1-(y+h)/512)]
def sw(c):
    if c.startswith('@'):return images[c[1:]]
    if c not in palette:
        idx=len(palette);assert idx<128
        x=idx%32*32;y=384+idx//32*32
        atlas.paste('#'+c,(x,y,x+32,y+32))
        palette[c]=region(x+14,y+14,4,4)
    return palette[c]
def font(txt,h,w):
    path=FONTS/'barlow-condensed/BarlowCondensed_700Bold.ttf'
    for fs in range(2*h,7,-1):
        font=ImageFont.truetype(str(path) if path.exists() else 'DejaVuSans-Bold.ttf',fs)
        a,b,c,d=font.getbbox(txt)
        if c-a<=w and d-b<=h:return font,(a+c)/2,(b+d)/2
    raise ValueError(txt)
def write(d,x,y,t,h,w,c):
    f,dx,dy=font(t,h,w)
    d.text((round(x-dx),round(y-dy)),t,font=f,fill='#'+c)
def symbol(d,key,x,y,r,col):
    if key=='A':
        d.ellipse((x-r,y-r,x+r,y+r),outline='#'+col,width=6)
    elif key=='B':
        for sx in (x-r*.65,x+r*.65):
            d.line([(sx,y-r),(sx+r*.59,y),(sx,y+r),(sx-r*.59,y),(sx,y-r)],fill='#'+col,width=5,joint='curve')
    elif key=='+':
        d.rectangle((x-r,y-r*.32,x+r,y+r*.32),fill='#'+col)
        d.rectangle((x-r*.32,y-r,x+r*.32,y+r),fill='#'+col)
    elif key in ('<','>','v'):
        s=1 if key=='>' else -1
        pts=[(x-r*s,y),(x+r*s,y),(x,y+r),(x+r*s,y),(x,y-r)] if key!='v' else [(x,y-r),(x,y+r),(x-r,y),(x,y+r),(x+r,y)]
        d.line(pts,fill='#'+col,width=6,joint='curve')
    else:
        d.rectangle((x-r,y-r*.63,x+r*.80,y+r*.63),outline='#'+col,width=4)
        d.rectangle((x+r*.82,y-r*.3,x+r,y+r*.3),fill='#'+col)
        for i in range(3):
            sx=x-r*.67+r*i*.46
            d.rectangle((sx,y-r*.31,sx+r*.28,y+r*.31),fill='#'+col)
def tag(i,name,caption,icon,hue,text):
    x=i%4*256; y=i//4*76
    img=Image.new('RGB',(256,76),'#'+hue);d=ImageDraw.Draw(img)
    d.line((12,65,243,65),fill='#'+text,width=2)
    if icon:
        write(d,154,36,caption,34,171,text)
        symbol(d,icon,40,36,18,text)
    else:
        write(d,128,36,caption,36,212,text)
    atlas.paste(img,(x,y));images[name]=region(x+6,y+6,244,64)
jade='15584e';paper='eaf4d9';ink='14232b';yellow='ffce6b';aqua='75ecda';cold='a7daee';dim='40515c';cream='e3cc9c'
for i,row in enumerate([
 ('tech','BATERI GANTI','cell','19323d','9eedff'),('rx','FARMASI','+',jade,paper),('west','LALUAN BARAT','<',jade,paper),('exit','KELUAR','>',jade,paper),
 ('match','PADANKAN BATERI','B',ink,yellow),('left','SLOT  A','A','243849',cold),('right','SLOT  B','B','243849',cold),('cell','GANTI','B','d9aa51','24282e'),
 ('pull','TARIK','v','463731',yellow),('staff','STAF SAHAJA',None,'103b38',paper),('inside','BUKA DARI DALAM',None,'512f27',yellow),('latch','LALUAN BARAT','<','192e35',aqua),
 ('clue','PINTU SERVIS','v',jade,paper),('rxback','KAUNTER UBAT','+',jade,paper),('cinema','CINEMA WALK',None,jade,paper),('fwd','LALUAN STAF',None,'123f39',paper),
 ('drive','AUDIO','cell','223941',cold),('returns','PEMULANGAN',None,'293e45',cream),('closed','BERKUNCI',None,'7c2b26','ffbc89'),('open','TERBUKA',None,'134f3d','bbffc0')
 ]):tag(i,*row)
# Swatches from the shipped v12 rigid shop fixtures, in SAP1 order.
for item in ['1b232c', '6aebb1', '0d171e', '40515c', 'b9c9cc', '14232b', '87979b', '10181f', '63757e', 'a7daee', 'eaf4d9', 'cca16c', 'cb9748', 'ffce6b', 'fcad52', '527d72', 'cbd5c9', 'b5c7c7', 'd4a44d', '597caa', 'c2c9b7', '259687', 'b55747', 'e5e4c9', '75ecda', '15584e', 'db753c', '455c62', '6e8382', '455157', '354348', '687775', '63726e', '667574', '677874', '82938b', '436966', '264342', '1e2a31', '269f82', 'a1553f']:
    sw(item)
atlas.save(ROOT/'Assets/Resources/ShopLabelsBM.bytes',format='PNG',optimize=True)
print('Shop access:',len(images),'panels;',len(palette),'finish swatches')
