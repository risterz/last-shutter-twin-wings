from pathlib import Path
from itertools import combinations
import json, math, hashlib
import numpy as np
from PIL import Image, ImageDraw
root=Path('tw17/guard'); proof=root/'proof'
strips=root/'overlay/Assets/Resources/GuardArchive17'
meta=json.loads((proof/'pose-evidence.json').read_text())
frames=[np.array(Image.open(proof/f'operative-{i}.png').convert('RGBA')) for i in range(5)]
alpha=[a[:,:,3]>127 for a in frames]
data={'actor_pairs':[],'strip_pairs':{},'stance':[]}; phases=[r['phase'] for r in meta]
for i,j in combinations(range(5),2):
 a,b=alpha[i],alpha[j]
 leg_delta=int((a[190:]!=b[190:]).sum())
 actor_delta=int((a!=b).sum())
 pix_delta=int(np.any(frames[i]!=frames[j],axis=-1).sum())
 def delta(bone):
  return math.dist(meta[i]['joints_m'][bone],meta[j]['joints_m'][bone])
 ankles=[round(delta('foot.'+x),4) for x in 'LR']
 knees=[round(delta('shin.'+x),4) for x in 'LR']
 hands=[round(delta('hand.'+x),4) for x in 'LR']
 assert leg_delta>=500 and actor_delta>=700 and pix_delta>=2000 and max(ankles)>.11 and max(knees)>.07 and max(hands)>.02,(i,j,pix_delta,actor_delta,leg_delta,ankles,knees,hands)
 data['actor_pairs'].append({'i':i,'j':j,'rgba_pixels':pix_delta,'alpha_mask_pixels':actor_delta,'leg_mask_pixels':leg_delta,'ankle_delta_m':ankles,'knee_delta_m':knees,'hand_delta_m':hands})
for i,p in enumerate(phases):
 f=[meta[i]['joints_m']['foot.'+x] for x in 'LR']
 lowest=min(p[2] for p in f)
 assert .10 <= lowest <= .15,(i,f)
 data['stance'].append({'phase':p,'ankles_yz':[(p[1],p[2]) for p in f]})
for name in ('Plot','Clinic'):
 a=np.array(Image.open(strips/f'{name}.png').convert('RGB'))
 assert a.shape==(198,2000,3)
 images=np.split(a,5,axis=1)
 out=[]
 for i,j in combinations(range(5),2):
  delta=int(np.any(np.abs(images[i].astype('int16')-images[j])>28,axis=-1).sum())
  assert delta>=1200,(name,i,j,delta)
  out.append({'i':i,'j':j,'pixels_delta_gt_28':delta})
 data['strip_pairs'][name]=out
data['minimum_pixels']={label:min(p[k] for p in arr) for label,arr,k in [
 ('actor_rgba',data['actor_pairs'],'rgba_pixels'),('actor_mask',data['actor_pairs'],'alpha_mask_pixels'),
 ('actor_leg_mask',data['actor_pairs'],'leg_mask_pixels'),('plot',data['strip_pairs']['Plot'],'pixels_delta_gt_28'),('clinic',data['strip_pairs']['Clinic'],'pixels_delta_gt_28')]}
(proof/'archive-pixel-audit.json').write_text(json.dumps(data,indent=2)+'\n')
board=Image.new('RGB',(1000,425),'#243433')
q=ImageDraw.Draw(board);q.text((12,10),'TWIN WINGS / MISSING GUARD        DVR POSE & COMPOSITE VERIFICATION',fill='#b6d4c8')
for i,fr in enumerate(frames):
 im=Image.fromarray(fr,'RGBA');im.thumbnail((122,172),Image.Resampling.LANCZOS);board.paste(im,(i*200+40,38),im)
for j,n in enumerate(('Plot','Clinic')):
 im=Image.open(strips/f'{n}.png').resize((1000,99),Image.Resampling.LANCZOS);board.paste(im,(0,224+j*100))
board.save(proof/'Missing-Guard-Archive-Distinct-Poses.jpg',quality=88)
print('PASS all 10 direct actor pairs and 20 composited pairs',data['minimum_pixels'])
