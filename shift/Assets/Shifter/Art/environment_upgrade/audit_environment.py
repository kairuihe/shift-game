import bpy,os,json
from mathutils import Vector
BASE=os.path.abspath('work/Shifter');OUT=BASE+'/Resources/KingdomArt';ART=BASE+'/Art/environment_upgrade'
names=['ForgeFurnace','PipeCluster','CanalButtress','ArchiveFacade','RootCanopy','PalaceFacade','ThroneBackdrop','ScatterCluster','Lantern'];report={}
for n in names:
 bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
 bpy.ops.import_scene.fbx(filepath=OUT+'/'+n+'.fbx')
 meshes=[o for o in bpy.context.scene.objects if o.type=='MESH'];pts=[o.matrix_world@Vector(v) for o in meshes for v in o.bound_box]
 low=[min(p[i] for p in pts) for i in range(3)];high=[max(p[i] for p in pts) for i in range(3)];dims=[high[i]-low[i] for i in range(3)];mats={m.name:list(m.diffuse_color) for o in meshes for m in o.data.materials}
 report[n]={'unity_size_xyz':[round(dims[0],3),round(dims[2],3),round(dims[1],3)],'foot_y':round(low[2],5),'meshes':len(meshes),'materials':mats,'polygons':sum(len(o.data.polygons) for o in meshes),'vertices':sum(len(o.data.vertices) for o in meshes),'valid':len(meshes)==1 and len(mats)<=3 and abs(low[2])<.02 and max(dims)<10}
json.dump(report,open(ART+'/environment_import_audit.json','w'),indent=2)
for n,r in report.items():print(n,r['unity_size_xyz'],r['meshes'],len(r['materials']),'foot',r['foot_y'],'PASS',r['valid'])
