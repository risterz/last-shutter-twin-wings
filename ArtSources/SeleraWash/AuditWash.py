"""Read-only FBX witness • Blender 4.3.2.

Verifies the seven material meshes, metre staging, apertures, real drains,
admission budget and visible drain rays from the screenshot witness. Does
not claim a Unity import or render result. Accepts optional resource root.
"""
import bpy, math, sys, json
from pathlib import Path
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
from collections import defaultdict

SOURCE=Path(__file__).resolve()
ROOT=SOURCE.parents[2]
DIR=Path(sys.argv[-1]).resolve() if '--' in sys.argv else ROOT/'Assets/Resources'
NAMES={'stone','glaze','brushed','polished','rubber','cold','hot'}
CAM=V((-.40422,-1.11566,1.645))
FORWARD=V((.184724968,.929688468,-.318678583))
UP=V((.062105917,.312568223,.947862839))
RIGHT=FORWARD.cross(UP)
RELEASE={'High':('SeleraWashHardware.fbx',21000), 'Low':('SeleraWashHardwareLow.fbx',8500)}
def get(what,parts=None):
    coord=[];tri=[];part=[]
    for o in what:
        slot=o.name[3:]
        if parts is not None and slot not in parts:continue
        data=o.data;data.calc_loop_triangles()
        base=len(coord)
        coord.extend(o.matrix_world@v.co for v in data.vertices)
        for tr in data.loop_triangles:
            tri.append(tuple(base+k for k in tr.vertices))
            part.append(slot)
    return BVHTree.FromPolygons(coord,tri,all_triangles=True),part

def main():
    summary={}
    for q,(name,budget) in RELEASE.items():
        bpy.ops.wm.read_factory_settings(use_empty=True)
        path=(DIR/name).resolve(strict=True)
        blob=path.read_bytes()
        assert not any(key in blob for key in (b'/workspace/',b'/tmp/',b'/home/',b'.png\0')),name
        assert 'FINISHED' in bpy.ops.import_scene.fbx(filepath=str(path),use_anim=False)
        allobjs=list(bpy.context.scene.objects)
        objs=[o for o in allobjs if o.type=='MESH']
        assert {o.name for o in allobjs if o.type=='EMPTY'}=={'SeleraWash'},allobjs
        assert all(o.name.startswith('WS_') and o.parent.name=='SeleraWash' for o in objs)
        assert len(objs)==7 and {o.name[3:] for o in objs}==NAMES
        pts=[o.matrix_world@v.co for o in objs for v in o.data.vertices]
        box=[[min(co[i] for co in pts) for i in range(3)],[max(co[i] for co in pts) for i in range(3)]]
        for val,ref in zip(box[0]+box[1],[-1.428,.0795,.7808,1.428,1.0905,1.369]):
            assert abs(val-ref)<.003,box
        assert box[0][1]>.0601
        counts={}
        min_area=100.
        faces=set();duplicates=0
        for o in objs:
            data=o.data;data.calc_loop_triangles()
            uv=data.uv_layers.active
            assert uv and len(uv.data)==len(data.loops)
            counts[o.name[3:]]=len(data.loop_triangles)
            for tr in data.loop_triangles:
                assert len(set(tr.vertices))==3
                assert math.isfinite(tr.area)
                min_area=min(min_area,tr.area)
                points=tuple(sorted(tuple(round(c,6) for c in o.matrix_world@data.vertices[k].co) for k in tr.vertices))
                if points in faces:duplicates+=1
                faces.add(points)
        assert min_area>1e-10 and not duplicates,(min_area,duplicates)
        assert sum(counts.values())<=budget,counts
        stone,_=get(objs,{'stone'})
        allgeo,materials=get(objs)
        metrics=[]
        for x in (-.692,.692):
            depths=[]
            for j in range(21):
                for k in range(17):
                    px=x+(j-10)*.035;py=.237+k*.018
                    o=V((px,py,1.003));drop=V((0,0,-1))
                    assert stone.ray_cast(o,drop)[0] is None,('Undercounter aperture sealed',q,px,py)
                    co,no,idx,t=allgeo.ray_cast(o,drop)
                    assert co is not None and materials[idx] in {'glaze','brushed','polished','rubber'},(q,px,py,co)
                    assert co.z<.971 and co.z>.760,('Bowl interior',q,px,py,co)
                    depths.append(1.003-co.z)
            # The legitimate drain is a machined ring above but near real
            # eight (six on Low) open-port arcs. Trace radial gaps down to
            # the deeper trap surfaces, not a black disc over the basin.
            trap_hits=steel=0
            for j in range(72):
                t=j*math.tau/72
                o=V((x+.019*math.cos(t),.548+.019*math.sin(t),.837))
                co,no,idx,_=allgeo.ray_cast(o,drop)
                assert co is not None and materials[idx] != 'stone'
                if materials[idx]=='rubber' and co.z<.812:trap_hits+=1
                if materials[idx]=='brushed' and co.z>.813:steel+=1
            assert trap_hits>=12 and steel>=27,(q,trap_hits,steel)
            # Confirm visible path from directly recorded witness camera,
            # sampling the strainer face inside its 7-cm opening.
            total=shown=0
            for i in range(-18,19):
                for j in range(-18,19):
                    if i*i+j*j>18*18:continue
                    end=V((x+i*.002,.548+j*.002,.8197))
                    ray=(end-CAM).normalized();total+=1
                    co,no,idx,_=allgeo.ray_cast(CAM,ray)
                    if co and (co-end).length<.012 and materials[idx] in {'brushed','polished','rubber'}:
                        shown+=1
            assert shown>=100,(q,shown,total)
            metrics.append({'cutRays':len(depths),'clearUnderDeckDepthM':round(min(depths),6),
                'deepestM':round(max(depths),6),'openTrapRays':trap_hits,'metalBasketRays':steel,
                'witnessVisibleDrainRays':shown,'witnessDrainRays':total})
        summary[q]={'file':name,'bytes':len(blob),'bounds':box,'counts':counts,
          'triangles':sum(counts.values()),'duplicateFaces':duplicates,
          'smallestTriangleMetresSquared':min_area,'bowls':metrics}
    print(json.dumps(summary,indent=2))
if __name__=='__main__':main()

