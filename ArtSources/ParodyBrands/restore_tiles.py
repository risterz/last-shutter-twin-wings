"""Restore only the fictional retail tiles into their existing UV coordinates. Run from any directory: python restore_tiles.py. Requires Pillow."""
from pathlib import Path
from PIL import Image
import hashlib,json
root=Path(__file__).resolve().parents[2]
rows=json.loads((Path(__file__).resolve().with_name('tiles.json')).read_text(encoding='utf8'))
groups={}
for row in rows:
 p=root/row['asset']; t=root/row['tile']
 assert p.resolve()==p and t.resolve()==t and p.is_relative_to(root/'Assets/Resources/ShopStock') and t.is_relative_to(root/'ArtSources/ParodyBrands')
 if p not in groups:
  with Image.open(p) as i:groups[p]=i.convert('RGB')
 assert hashlib.sha256(t.read_bytes()).hexdigest()==row['sha256']
 x,y,w,h=row['rect'];im=groups[p]
 with Image.open(t) as src:
  assert src.size==(w,h) and 0<=x<x+w<=im.width and 0<=y<y+h<=im.height
  im.paste(src.convert('RGB'),(x,y,x+w,y+h))
for p,im in groups.items():im.save(p,format='PNG',compress_level=7)
print(len(rows),'artwork rectangles refreshed in',len(groups),'game atlases')
