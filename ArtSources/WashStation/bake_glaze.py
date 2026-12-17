"""Bake shallow self-occlusion from the shipped Blender basin/stone triangles.
Run Blender 4.3+: blender -b -t 2 --python-exit-code 1 --python bake_glaze.py
  -- Assets/Resources/SeleraWashHardware.fbx ArtSources/WashStation/GlazeCavity.pgm
The PGM is a linear scalar visibility/clearance bake, no internet sources.
Texture transform mirrors the metric FBX UV0 of both bowls; exact model
coordinates, both bowl centers yield the same texel phase and profile.
"""
from pathlib import Path
import bpy,sys,math,json
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from hashlib import sha256
from collections import Counter

fbx,out=map(Path,sys.argv[sys.argv.index("--")+1:])
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(fbx.resolve()),use_custom_normals=True)
def tree(slot_group):
    vs=[]; faces=[]
    for obj in bpy.context.scene.objects:
        if obj.type != 'MESH' or obj.name.split('.')[0].split('__')[0] not in slot_group:continue
        m=obj.data;m.calc_loop_triangles()
        off=len(vs)
        vs.extend(obj.matrix_world@v.co for v in m.vertices)
        faces.extend(tuple(off+i for i in t.vertices)for t in m.loop_triangles)
    return BVHTree.FromPolygons(vs, faces, all_triangles=True)
bowl=tree(('WS_glaze',))
surround=tree(('WS_stone','WS_glaze'))
n=128
count=72
scale_u=1/1.384
scale_v=1/1.452
rear=.382
rays=[(math.sqrt((j+.5)/count)*math.cos(j*2.39996323),
       math.sqrt((j+.5)/count)*math.sin(j*2.39996323),
       math.sqrt(1-(j+.5)/count))for j in range(count)]
data=bytearray()
heights=[]
for row in range(n):
    offset=(.5-(1-(row+.5)/n))/scale_v
    for col in range(n):
        across=((col+.5)/n-.5)/scale_u
        if abs(across)>.485 or abs(offset)>.250:
            data.append(255);continue
        p,nw,idx,d=bowl.ray_cast(Vector((.692+across,rear+offset,1.007)),Vector((0,0,-1)),.25)
        if p is None or nw.z<.003:
            data.append(255)
            continue
        tan=Vector((0,1,0)).cross(nw).normalized()
        bitan=nw.cross(tan).normalized()
        visible=0
        above=p+nw*.00048
        for x,y,z in rays:
            hit,_,_,dist=surround.ray_cast(above,tan*x+bitan*y+nw*z,.42)
            # A very near undercut needs stronger attenuation than the far
            # opposite side. This fades the finite-radius limit smoothly.
            visible+=1 if hit is None else (math.tanh(dist/.185)**2)*.66
        light=visible/count
        height=max(0,min(1,(p.z-.816)/(.973-.816)))
        # Use the measured solid-angle visibility and depth. Most of the
        # cue is recess depth in the shadowless renderer; the lip stays near
        # full-value so the recess is distinct without dark-painted stripes.
        vis=1-.23*math.pow(1-light,.91)
        dense=.70+.30*math.pow(height,.87)
        applied=max(.61,min(1,vis*dense))
        heights.append((p.z,light,applied))
        data.append(round(applied*255))
print("BOWL RANGE",len(heights),min(z for z,_,_ in heights),max(z for z,_,_ in heights))
assert 5300>len(heights)>3400 and max(z for z,_,_ in heights)>.970 and min(z for z,_,_ in heights)<.823
out.write_bytes(f'P5\n{n} {n}\n255\n'.encode()+data)
counts=Counter(data)
print(json.dumps({"fbxSha":sha256(fbx.read_bytes()).hexdigest(),"maskSha":sha256(out.read_bytes()).hexdigest(),
                  "bakedTexels":len(heights),"hemisphereRays":len(heights)*count,
                  "min":min(data),"max":max(data),"low65":sum(v for k,v in counts.items()if k<166),
                  "strongMid":sum(v for k,v in counts.items()if 166<=k<=220)}))
