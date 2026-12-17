"""Export The Last Shopper directly from Blender 4.3; no studio/set geometry.
Build: blender -b ArtSources/Shopper/No04-Oxblood.blend -t 2 --python-exit-code 1 -P ArtSources/Shopper/ExportShopper.py
Audit only: blender -b -t 2 --factory-startup --python-exit-code 1 -P ArtSources/Shopper/ExportShopper.py -- --check-only
Both modes reimport the native FBX, exercising its transforms, mesh data and paint atlas.
"""
from collections import defaultdict
from pathlib import Path
import struct, sys, zlib
import bpy
import numpy as np
from mathutils import Vector

RES = Path(__file__).resolve().parents[2] / "Assets" / "Resources"
FBX, PNG = RES / 'LastShopper.fbx', RES / 'LastShopperPaint.png'
JOINTS = set("hips jacket head hair badge jaw throat tails".split())
JOINTS.update(k+s for k in "arm lower hand locks thigh shin shoe".split() for s in "LR")
DIM, CELL = 1024, 8
SPAN = DIM // CELL
PIVOTS = {
    "hips": (0,0,1.047), "head": (0,-.074,.650), "jaw": (0,-.039,.022)
}
# URP/Lit does not sample Blender vertex colors. Each distinct three-corner
# gradient gets a padded triangular tile. Repeated gradients share the tile.
# The shader still shades metal, glaze, fabric and hair independently.
class Pigment:
    def __init__(self):
        self.lookup = {}
        self.image = np.zeros((DIM,DIM,3), np.uint8)
        v,u = np.mgrid[0:CELL,0:CELL].astype(np.float32)
        u = np.clip((u-1)/(CELL-3),0,1)
        v = np.clip((v-1)/(CELL-3),0,1)
        den = np.maximum(1,u+v)
        self.weights = np.stack((1-(u+v)/den,u/den,v/den),axis=2)
    def tile(self, colors):
        if colors not in self.lookup:
            idx = len(self.lookup)
            assert idx < SPAN * SPAN
            x,y = idx%SPAN * CELL, idx//SPAN * CELL
            rgb = np.array(colors, dtype=np.float32)/255.
            lin = np.where(rgb<.04045,rgb/12.92,((rgb+.055)/1.055)**2.4)
            p = np.maximum(self.weights @ lin,0.)
            s = np.where(p<.0031308,12.92*p,1.055*p**(1/2.4)-.055)
            self.image[y:y+CELL,x:x+CELL] = np.rint(s*255).clip(0,255).astype(np.uint8)
            self.lookup[colors] = [((x+du)/DIM,(y+dv)/DIM) for du,dv in
                                   ((1.5,1.5),(CELL-1.5,1.5),(1.5,CELL-1.5))]
        return self.lookup[colors]
    def save(self):
        # Lossless truecolor PNG, with UV origin at bottom left.
        def chunk(t, data):
            return struct.pack(">I",len(data))+t+data+struct.pack(">I",zlib.crc32(t+data))
        header = struct.pack(">IIBBBBB",DIM,DIM,8,2,0,0,0)
        pixels = b"".join(b"\0"+line.tobytes() for line in self.image[::-1])
        PNG.write_bytes(b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",header)+chunk(b"sRGB",bytes([0]))+
                        chunk(b"IDAT",zlib.compress(pixels,9))+chunk(b"IEND",b""))
        print("Painted gradient tiles:",len(self.lookup))

def marker(name, parent, offset):
    obj = bpy.data.objects.new(name,None)
    bpy.context.scene.collection.objects.link(obj)
    obj.empty_display_type = 'PLAIN_AXES'
    obj.empty_display_size = .03
    obj.parent = parent
    obj.location = offset
    return obj

def build():
    source = {o.name[8:]:o for o in bpy.data.objects if o.name.startswith("Joint / ")}
    assert set(source) == JOINTS, "Open the No04-Oxblood.blend before running this export."
    bpy.ops.object.select_all(action='DESELECT')
    rig = marker("No04_Oxblood",None,(0,0,0))
    exported = [rig]
    for key,loc in [('Origin',(0,0,0)),('Front',(0,-1,0)),('Up',(0,0,1))]:
        exported.append(marker("P04_"+key,rig,loc))
    pivots = {k:marker("P04_"+k,None,PIVOTS.get(k,tuple(o.location))) for k,o in source.items()}
    for k,o in source.items():
        pivots[k].parent = pivots[o.parent.name[8:]] if o.parent else rig
    exported.extend(pivots.values())
    exported.append(marker("P04_EyeLine",pivots["head"],(0,-.13,.142)))
    groups = defaultdict(list)
    for k,o in source.items():
        for shell in o.children:
            if shell.type != "MESH":
                continue
            if shell.name.startswith("glint"):
                key = "eyeL" if shell.location.x < 0 else "eyeR"
            else:
                assert shell.active_material.name.startswith("GS / ")
                key = shell.active_material.name[5:]
            groups[(k,key)].append(shell)
    paint = Pigment()
    for (k,kind),batch in sorted(groups.items()):
        v,triangles,normals,colors,coords = [],[],[],[],[]
        for obj in batch:
            data = obj.data
            offset = len(v)
            eye = kind.startswith("eye")
            assert not obj.location.length or eye
            v.extend(tuple((obj.matrix_local if eye else obj.matrix_basis) @ p.co) for p in data.vertices)
            if eye:
                c = [(248,241,205)] * len(data.vertices)
            else:
                src = data.color_attributes['Paint']
                assert src.domain == 'POINT'
                c = [tuple(round(max(0,min(q,1))*255) for q in p.color_srgb[:3]) for p in src.data]
            colors.extend((*p,255) for p in c)
            for t in data.loop_triangles:
                triangles.append(tuple(offset+i for i in t.vertices))
                normals.append(data.polygons[t.polygon_index].use_smooth or eye)
                coords.extend(paint.tile(tuple(c[i] for i in t.vertices)))
        name = "S04_"+k+"_"+kind
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(v,[],triangles)
        mesh.polygons.foreach_set("use_smooth",normals)
        layer = mesh.uv_layers.new(name="Oxblood")
        layer.data.foreach_set("uv",np.asarray(coords,np.float32).ravel())
        attr = mesh.color_attributes.new(name="Paint",type='BYTE_COLOR',domain='POINT')
        attr.data.foreach_set("color_srgb",np.asarray(colors,np.float32).ravel()/255.)
        mesh.color_attributes.active_color=attr
        mesh.update()
        ob = bpy.data.objects.new(name,mesh)
        bpy.context.scene.collection.objects.link(ob)
        ob.parent = pivots[k]
        exported.append(ob)
    paint.save()
    for obj in exported:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.context.view_layer.update()
    result = bpy.ops.export_scene.fbx(filepath=str(FBX),use_selection=True,
        object_types={'EMPTY','MESH'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
        global_scale=1,axis_forward='-Z',axis_up='Y',bake_space_transform=False,
        colors_type='SRGB',use_mesh_modifiers=False,mesh_smooth_type='OFF',bake_anim=False,
        use_custom_props=False,add_leaf_bones=False,path_mode='STRIP')
    assert 'FINISHED' in result

    # Blender serialises the absolute workstation filename even with
    # path_mode='STRIP'. Replace this one descriptive (non-link) field
    # only. Keep the same byte count for every FBX node/end offset.
    origin = bpy.data.filepath.encode('utf8')
    if origin:
        data = FBX.read_bytes()
        label = b'Original|ApplicationNativeFile'
        pos = data.find(origin)
        if pos >= 0:
            assert data.count(origin) == 1 and label in data[max(0, pos-110):pos]
            assert data[pos-5:pos] == b'S' + struct.pack('<I', len(origin))
            source = b'ArtSources/Shopper/No04-Oxblood.blend'
            if len(source) > len(origin):
                source = b'No04-Oxblood.blend'
            assert len(source) <= len(origin)
            FBX.write_bytes(data[:pos] + source.ljust(len(origin), b' ') + data[pos + len(origin):])
        assert origin not in FBX.read_bytes()

def audit():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    assert FBX.stat().st_size+PNG.stat().st_size < 10_000_000
    assert 'FINISHED' in bpy.ops.import_scene.fbx(filepath=str(FBX),use_anim=False,colors_type='SRGB')
    objects = {o.name:o for o in bpy.data.objects}
    meshes = [o for o in objects.values() if o.type=='MESH']
    pivots = {name[4:] for name in objects if name.startswith("P04_")}
    assert pivots == JOINTS|{"Origin","Up","Front","EyeLine"},pivots
    assert set(o.type for o in objects.values()) == {'EMPTY','MESH'}
    assert all(o.name.startswith("S04_") and o.parent.name[4:] in JOINTS for o in meshes)
    assert len(meshes) == 51,len(meshes)
    count = sum(len(o.data.loop_triangles) for o in meshes)
    assert count == 94085,count
    def pos(key):
        return objects["P04_"+key].matrix_world.translation
    for key,val in [('Origin',(0,0,0)), ('Up',(0,0,1)), ('Front',(0,-1,0)), ('EyeLine',(0,-.204,1.979))]:
        assert (pos(key)-Vector(val)).length < .001,(key,pos(key))
    assert objects["P04_jaw"].parent == objects["P04_head"]
    assert objects["P04_head"].parent == objects["P04_jacket"]
    for s in "LR":
        for a,b in [('hand','lower'),('lower','arm'),('shoe','shin'),('shin','thigh')]:
            assert objects["P04_"+a+s].parent == objects["P04_"+b+s]
    coords = [o.matrix_world @ p.co for o in meshes for p in o.data.vertices]
    bottom,top = min(q.z for q in coords),max(q.z for q in coords)
    assert abs(bottom)<.001 and 2.1 < top < 2.3,(bottom,top)
    image = bpy.data.images.load(str(PNG))
    assert tuple(image.size) == (DIM,DIM)
    pixels = np.empty(DIM*DIM*4,dtype=np.float32)
    image.pixels.foreach_get(pixels)
    pixels = pixels.reshape(DIM,DIM,4)
    worst = 0
    for o in meshes:
        m=o.data
        uv=np.empty(len(m.loops)*2,np.float32)
        m.uv_layers.active.data.foreach_get('uv',uv)
        uv=np.floor(uv.reshape(-1,2)*DIM).astype(int)
        col=m.color_attributes.active_color
        values=np.empty(len(col.data)*4,np.float32)
        col.data.foreach_get('color_srgb',values)
        rgb=values.reshape(-1,4)[:,:3]
        if col.domain=='POINT':
            rgb=rgb[[loop.vertex_index for loop in m.loops]]
        worst=max(worst,float(np.max(np.abs(rgb-pixels[uv[:,1],uv[:,0],:3]))))
    assert worst<.00001,worst
    print(f"PASS: {len(JOINTS)} pivots; {len(meshes)} isolated meshes; {count} triangles; "
          f"metres [{bottom:.4f}, {top:.4f}]; all UV corners checked vs original pigment, max delta {worst:.5f}.")
    print(f"FBX {FBX.stat().st_size} + paint {PNG.stat().st_size} bytes")

if '--check-only' not in sys.argv:
    build()
audit()
