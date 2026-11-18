import bpy,os
BASE=os.path.abspath('work/Shifter');ART=BASE+'/Art';OUT=BASE+'/Resources/KingdomArt'
bpy.ops.wm.open_mainfile(filepath=ART+'/Shifter_Kingdom_Master.blend')
for n in ['Trace','TraceGlaive']:
 col=bpy.data.collections[n];obs=list(col.objects);root=next(o for o in obs if o.parent is None);loc=root.location.copy();root.location=(0,0,0)
 for o in obs:
  if (n=='Trace' and o.name.startswith('Weapon')) or (n=='TraceGlaive' and o.name.startswith('GlaiveBlade')):
   bpy.context.view_layer.objects.active=o;m=o.modifiers.new('ForgedBladeThickness','SOLIDIFY');m.thickness=.016;m.offset=0
 if root.type=='ARMATURE':
  for t in root.animation_data.nla_tracks:t.mute=False
 bpy.ops.object.select_all(action='DESELECT')
 for o in obs:o.select_set(True)
 bpy.context.view_layer.objects.active=root
 bpy.ops.export_scene.fbx(filepath=OUT+'/'+n+'.fbx',use_selection=True,object_types={'MESH','ARMATURE','EMPTY'},axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',use_mesh_modifiers=True,mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=root.type=='ARMATURE',bake_anim_use_all_actions=False,bake_anim_use_nla_strips=True,bake_anim_simplify_factor=0)
 if root.type=='ARMATURE':
  for t in root.animation_data.nla_tracks:t.mute=True
 root.location=loc
bpy.ops.wm.save_as_mainfile(filepath=ART+'/Shifter_Kingdom_Master.blend')
print('GLAIVE_SOLID_COMPLETE')
