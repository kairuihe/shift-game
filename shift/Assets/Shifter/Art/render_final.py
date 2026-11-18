import bpy,bmesh,os,json
from mathutils import Vector
BASE=os.path.abspath('work/Shifter');ART=BASE+'/Art';OUT=BASE+'/Resources/KingdomArt'
bpy.ops.wm.open_mainfile(filepath=ART+'/Shifter_Kingdom_Master.blend')
manifest=json.load(open(ART+'/asset_manifest.json'))
for o in bpy.data.objects:
 if 'InkOutline' in o.name:
  o.visible_shadow=False;o.visible_diffuse=False;o.visible_glossy=False
for n in manifest['assets']:
 for o in bpy.data.collections[n].objects:o.hide_render=True
scene=bpy.context.scene;scene.render.film_transparent=True;scene.render.resolution_x=480;scene.render.resolution_y=600;scene.cycles.samples=40
cam=scene.camera
for n in ['Stone','Halo','Iris','Flora','Trace']:
 obs=list(bpy.data.collections[n].objects);r=next(o for o in obs if o.parent is None)
 for o in obs:o.hide_render=False
 target=r.location+Vector((0,0,1.16));cam.location=target+Vector((3,-7,2.4));cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=3.15 if n=='Stone' else 2.8
 for i,o in enumerate([o for o in scene.objects if o.type=='LIGHT']):o.location=target+Vector(((-3 if i==0 else 3),-4 if i==0 else 2,6));o.rotation_euler=(target-o.location).to_track_quat('-Z','Y').to_euler();o.data.energy=950 if i==0 else 700
 scene.render.filepath=OUT+'/Portraits/'+n+'.png';bpy.ops.render.render(write_still=True)
 for o in obs:o.hide_render=True
for n in manifest['assets']:
 for o in bpy.data.collections[n].objects:o.hide_render=False
bpy.ops.wm.save_as_mainfile(filepath=ART+'/Shifter_Kingdom_Master.blend')
print('INK_COMPLETE')
