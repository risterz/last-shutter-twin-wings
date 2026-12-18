import bpy,math
from pathlib import Path
from mathutils import Vector
p=Path(__file__).resolve().parents[1]
scene=bpy.context.scene
for c in list(bpy.data.collections):
 if c.name not in ('bag','tag'):
  c.hide_render=True
for o in bpy.data.collections['tag'].objects:o.location.x+=.38;o.location.y-=.04
for m in bpy.data.materials:
 color=tuple(m.diffuse_color); m.use_nodes=True;n=m.node_tree.nodes.get('Principled BSDF')
 if not n:continue
 n.inputs['Base Color'].default_value=color
 n.inputs['Metallic'].default_value=.75 if m.name in ('antique brass','warm stainless','brushed frame') else 0
 n.inputs['Roughness'].default_value=.42 if m.name!='woven bottle green' else .83
 if 'woven' in m.name:
  nt=m.node_tree;tex=nt.nodes.new('ShaderNodeTexNoise');tex.inputs['Scale'].default_value=100;tex.inputs['Detail'].default_value=2
  bump=nt.nodes.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.2;bump.inputs['Distance'].default_value=.0015;nt.links.new(tex.outputs['Fac'],bump.inputs['Height']);nt.links.new(bump.outputs['Normal'],n.inputs['Normal'])
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.003));m=bpy.data.materials.new('photo floor');m.diffuse_color=(.045,.06,.055,1);bpy.context.object.data.materials.append(m)
def point(obj,target):obj.rotation_euler=(Vector(target)-obj.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add(location=(.936,-1.67,.99));scene.camera=bpy.context.object;point(scene.camera,(.115,0,.205));scene.camera.data.type='ORTHO';scene.camera.data.ortho_scale=1.13
for loc,energy,size,col in [((-.65,-.67,1.85),100,1.3,(1,.88,.74)),((.95,.70,.86),72,.9,(.65,.82,.98)),((.75,-.8,.8),24,1.0,(1,.94,.88))]:
 bpy.ops.object.light_add(type='AREA',location=loc);o=bpy.context.object;o.data.energy=energy;o.data.shape='DISK';o.data.size=size;o.data.color=col;point(o,(.15,0,.16))
scene.world=bpy.data.worlds.new("Studio");scene.world.color=(.10,.10,.10);scene.render.engine='CYCLES';scene.cycles.device='CPU';scene.cycles.samples=32;scene.cycles.use_denoising=False
scene.render.resolution_x=800;scene.render.resolution_y=480;scene.render.resolution_percentage=100
scene.render.filepath=str(p/'proof/Unclaimed-Bag-Art-Preview.jpg');scene.render.image_settings.file_format='JPEG';scene.render.image_settings.quality=92
bpy.ops.render.render(write_still=True)
