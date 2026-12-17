"""Reimport the exact Unity mesh bytes into a local, editable Blender scene.

blender -b --factory-startup -t 2 --python-exit-code 1 --python contact.py
Geometry and atlas are already built by Pharmacy.ps1. No downloaded assets.
"""
from pathlib import Path
from mathutils import Vector
import io, struct, gzip, bpy

SRC=Path(__file__).resolve().parent
ART=SRC.parents[2]/'Assets/Resources/ShopStock/Pharmacy'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
scene=bpy.context.scene
scene.name='Pharmacy | tabletop merchandise'
scene.unit_settings.system='METRIC'
atlas=bpy.data.images.load(str(ART/'Finish.png'))
atlas.pack()
assert tuple(atlas.size)==(1024,1024)
def make_material(name,gloss,metal,glow):
    material=bpy.data.materials.new(name)
    material.use_nodes=True
    graph=material.node_tree
    bsdf=graph.nodes.get('Principled BSDF')
    tex=graph.nodes.new('ShaderNodeTexImage')
    tex.image=atlas
    tex.location=(-485,290)
    graph.links.new(tex.outputs['Color'],bsdf.inputs['Base Color'])
    bsdf.inputs['Roughness'].default_value=1-gloss
    bsdf.inputs['Metallic'].default_value=metal
    graph.links.new(tex.outputs['Color'],bsdf.inputs['Emission Color'])
    bsdf.inputs['Emission Strength'].default_value=glow
    return material

def add_shop(key,offset):
    shop=bpy.data.collections.new(key)
    scene.collection.children.link(shop)
    data=io.BytesIO(gzip.decompress((ART/(key+'.bytes')).read_bytes()))
    def read(s): return struct.unpack('<'+s,data.read(struct.calcsize('<'+s)))
    assert data.read(4)==b'EAS3'
    cnt,=read('i')
    productCount=tris=0
    for i in range(cnt):
        name=data.read(read('B')[0]).decode()
        gloss,metal,glow,nv,nt=read('3fii')
        tris+=nt
        verts=[]; normals=[]; uv=[]
        for _ in range(nv):
            x,y,z,nx,ny,nz,u,v=read('8f')
            assert .69<=abs(x)<=1.98 and 0<=y<=.36 and -.54<=z<=.54
            assert 0<=u<=1 and 0<=v<=1
            verts.append((x,z,y)); normals.append((nx,nz,ny)); uv.append((u,v))
        polygons=[]
        for _ in range(nt):
            a,b,c=read('3H')
            assert max(a,b,c)<nv
            polygons.append((a,c,b))
        mesh=bpy.data.meshes.new(name)
        mesh.from_pydata(verts,[],polygons)
        mesh.update()
        assert not mesh.validate(verbose=False),name
        layer=mesh.uv_layers.new(name='Pack UV')
        for loop in mesh.loops: layer.data[loop.index].uv=uv[loop.vertex_index]
        for p in mesh.polygons: p.use_smooth=True
        mesh.normals_split_custom_set_from_vertices(normals)
        obj=bpy.data.objects.new(name,mesh)
        obj.location=offset; shop.objects.link(obj)
        obj.data.materials.append(make_material(key+' | '+name,gloss,metal,glow))
        obj['source']='Pharmacy/'+key+'.bytes'
        if name.startswith('Product - '):productCount+=1
    assert data.read()==b'' and tris<=10000 and productCount==8
    print('EAS3 VERIFIED:',key,productCount,'product groups',tris,'triangles')

add_shop('Pharmacy',(0,0,0))
# A preview surface only, not part of the exported game stock.
bpy.ops.mesh.primitive_cube_add(location=(0,0,-.041))
top=bpy.context.object
top.name='Preview only | worktop'
top.dimensions=(4.2,1.32,.08)
mat=bpy.data.materials.new('Countertop for preview only')
mat.diffuse_color=(.34,.39,.375,1)
top.data.materials.append(mat)
def rig(name,data,position,target):
    obj=bpy.data.objects.new(name,data)
    scene.collection.objects.link(obj)
    obj.location=position
    obj.rotation_euler=(Vector(target)-obj.location).to_track_quat('-Z','Y').to_euler()
    return obj
def softbox(name,position,watts,colour):
    data=bpy.data.lights.new(name,'AREA')
    data.energy=watts; data.shape='DISK'; data.size=3.4; data.color=colour
    return rig(name,data,position,(0,0,.08))
softbox('Warm key',(-2.1,-1.5,2.13),129,(1,.92,.80))
softbox('Cool fill',(1.9,-1.7,2.2),80,(.83,.91,1))
world=bpy.data.worlds.new('Ink')
world.use_nodes=True
world.node_tree.nodes.get('Background').inputs['Color'].default_value=(.022,.024,.034,1)
scene.world=world
camera=bpy.data.cameras.new('Merchandise front view')
camera.type='ORTHO'; camera.ortho_scale=4.32
scene.camera=rig('Camera',camera,(0,-5.2,2.38),(0,.0,.065))
scene.render.engine='CYCLES'
scene.cycles.device='CPU'
scene.cycles.samples=7
scene.cycles.max_bounces=2
scene.cycles.use_denoising=True
scene.render.resolution_x=1896;scene.render.resolution_y=440
scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG'
scene.render.filepath=str(SRC/'Pharmacy.png')
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
bpy.ops.wm.save_as_mainfile(filepath=str(SRC/'Pharmacy.blend'),compress=True)
bpy.ops.render.render(write_still=True)
