from pathlib import Path
P=Path(__file__).resolve().parent
f=P/'model.py';s=f.read_text();s=s.replace('# Gate aisle safety, barrier body',"""# Staff passage matches the actual B2 entry/retreat point of the Shopper.
for xx in [-32.58,-31.42]:box('Staff door / frame rebated jamb',xx,13.145,1.125,.083,.13,2.25,7,.006)
box('Staff door / steel frame head',-32,13.145,2.248,1.245,.13,.093,7,.006)
box('Staff door / dark reveal',-32,13.146,1.114,1.13,.076,2.19,9,.005)
box('Staff door / pressed leaf',-32,13.18,1.11,1.085,.064,2.15,45,.012)
box('Staff door / stainless kickplate',-32,13.215,.23,1.054,.018,.37,7,.002)
box('Staff door / safety glass bead',-32.25,13.222,1.58,.28,.027,.56,7,.005)
box('Staff door / wireglass inset',-32.25,13.242,1.58,.235,.012,.511,47,.002)
for k in range(5):box('Staff glass / wire mesh',-32.345+k*.047,13.251,1.58,.003,.002,.50,7,0)
for k in range(8):box('Staff glass / cross wire',-32.25,13.251,1.354+k*.063,.23,.002,.003,7,0)
box('Staff door / pushbar',-32,13.263,1.07,.76,.075,.058,7,.012)
sign('Door / staff permit',-31.88,13.216,1.61,.31,.38,30,'N')
textplate('Keluar / staff egress',-32,13.16,2.57,.74,.20,25,'N')
# Wall-mounted true emergency luminaires: opposite ends anchor low-cost warm / cool spill lights.
for xx,yy,dr in [(-18,13.15,1),(-23,37.81,-1)]:
 box('IP65 ramp / backplate',xx,yy,2.42,.67,.08,.20,9,.018)
 box('IP65 ramp / ribbed diffuser',xx,yy+dr*.078,2.42,.60,.085,.15,18,.023)
 for dx in [-.24,-.12,0,.12,.24]:
  box('Protective ramp cage',xx+dx,yy+dr*.13,2.42,.009,.019,.153,23,.002)
# Gate aisle safety, barrier body""");f.write_text(s)
f=P/'surfaces.py';s=f.read_text().replace(' atlas.paste(im,',""" if i in [25,27]:
  ww,hh=(820,154) if i==25 else (520,226)
  wide=Image.new('RGB',(ww,hh),tuple(bv for bv in [(27,83,67),(183,145,61)][i==27]));wd=ImageDraw.Draw(wide);ink=(228,232,214) if i==25 else (44,54,53)
  wd.rectangle((5,5,ww-6,hh-6),outline=ink,width=3)
  if i==25:
   wd.polygon([(33,77),(78,29),(123,77),(98,77),(98,120),(57,120),(57,77)],fill=ink)
   wd.text((147,68),'KELUAR',font=font(84),fill=ink,anchor='lm')
   wd.line((530,22,530,132),fill=ink,width=3);wd.text((552,58),'EXIT RAMP',font=font(38),fill=ink,anchor='lm');wd.text((552,104),'B2  /  02',font=font(33),fill=ink,anchor='lm')
  else:
   wd.text((ww/2,51),'HAD KETINGGIAN',font=font(35),fill=ink,anchor='mm');wd.text((ww/2,135),'2.1 m',font=font(96),fill=ink,anchor='mm');wd.text((ww/2,203),'MAX. CLEARANCE',font=font(20),fill=ink,anchor='mm')
  im=wide.resize((T,T),Image.Resampling.LANCZOS)
 atlas.paste(im,""")
f.write_text(s)

