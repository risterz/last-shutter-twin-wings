# Offline review/export. Blender --background --factory-startup --python Preview.py
# Imports the *shipped* packed Unity files rather than regenerating meshes.
from pathlib import Path
import bpy, struct, math, itertools, sys
from mathutils import Vector
here=Path(__file__).resolve().parent
out=here.parents[2]/"Assets/Resources/ShopStock/WestNorth"
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
atlas=bpy.data.images.load(str(out/'CounterAtlas.png'))
atlas.pack()
def unpack(fmt):
    return struct.unpack(fmt,f.read(struct.calcsize(fmt)))
def mat(label,g,m):
    material=bpy.data.materials.new(label)
    material.use_nodes=True
    tree=material.node_tree
    pr=tree.nodes.get('Principled BSDF')
    pr.inputs['Roughness'].default_value=1-g
    pr.inputs['Metallic'].default_value=m
    tx=tree.nodes.new('ShaderNodeTexImage')
    tx.image=atlas
    tx.location=(-430,300)
    tree.links.new(tx.outputs['Color'],pr.inputs['Base Color'])
    tree.nodes.active=tx
    return material
for row,key in enumerate(['Chagee','InsideScoop','GigiCoffee','JayaGrocer','ChickenRiceShop']):
    col=bpy.data.collections.new(key)
    scene.collection.children.link(col)
    tally=0
    with (out/(key+'.bytes')).open('rb') as f:
        assert f.read(4)==b'WNS2'
        count,=unpack('<H')
        assert count>=5
        for group in range(count):
            name=f.read(unpack('<B')[0]).decode()
            g,m,n,l=unpack('<ffHI')
            pts=[];norm=[];coords=[]
            for j in range(n):
                x,y,z,nx,ny,nz,u,v=unpack('<hhhhhhHH')
                pts.append((-x/12000,-z/12000,y/12000))
                norm.append((-nx/32766,-nz/32766,ny/32766))
                coords.append((u/65535,v/65535))
                assert abs(x)<=19200 and 839<=y<=20160 and abs(z)<=4800
            faces=[]
            for j in range(l//3):
                a,b,c=unpack('<HHH')
                assert max(a,b,c)<n and min(a,b,c)>=0 and a!=b and b!=c and a!=c
                faces.append((a,c,b))
            me=bpy.data.meshes.new(name)
            me.from_pydata(pts,[],faces)
            assert not me.validate(verbose=True),'invalid mesh: '+name
            uv=me.uv_layers.new(name='Labels')
            uv.data.foreach_set('uv',[s for loop in me.loops for s in coords[loop.vertex_index]])
            me.polygons.foreach_set("use_smooth",[True]*len(me.polygons))
            me.normals_split_custom_set_from_vertices(norm)
            me.update()
            obj=bpy.data.objects.new(name,me)
            col.objects.link(obj)
            obj.location.z=(4-row)*1.83
            me.materials.append(mat(name,g,m))
            tally+=len(me.polygons)
        assert not f.read(1)
    assert tally<10000
    print(key,tally,'validated',flush=True)
cam=bpy.data.cameras.new('Review orthographic')
ob=bpy.data.objects.new(cam.name,cam)
scene.collection.objects.link(ob)
ob.location=(0,-18,10.93)
ob.rotation_euler=(Vector((0,0,4.49))-ob.location).to_track_quat('-Z','Y').to_euler()
cam.type='ORTHO'
cam.ortho_scale=8.75
scene.camera=ob
scene.render.resolution_x=960
scene.render.resolution_y=2350
scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG'
scene.render.filepath=str(here/'Counters.png')
scene.view_settings.view_transform='Standard'
scene.world=bpy.data.worlds.new("Neutral preview")
scene.world.color=(.06,.07,.09)
scene.render.engine='BLENDER_WORKBENCH'
s=scene.display.shading
s.light='STUDIO';s.color_type='TEXTURE'
s.show_specular_highlight=True
s.show_cavity=True;s.cavity_type='WORLD';s.curvature_ridge_factor=.75
# Keep review sources self-contained, without creating additional automatic backup copies.
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(here/'WestNorth.blend'),compress=True)
bpy.ops.render.render(write_still=True)
