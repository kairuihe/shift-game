import bpy,os,math,random,json
from mathutils import Vector,Matrix
random.seed(207)
BASE=os.path.abspath('work/Shifter');OUT=BASE+'/Resources/KingdomArt';ART=BASE+'/Art/environment_upgrade'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
assets={};parts=[]
def mat(n,c):
 m=bpy.data.materials.new(n);m.diffuse_color=(*c,1);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*c,1);p.inputs['Roughness'].default_value=.7;return m
INK=mat('Env_Ink',(.018,.027,.046))
stone=mat('Env_BlueStone',(.25,.34,.42));sand=mat('Env_WarmStone',(.52,.45,.32));iron=mat('Env_ForgeIron',(.25,.29,.34));copper=mat('Env_Copper',(.43,.24,.11));wood=mat('Env_ArchiveWood',(.28,.17,.13));rootmat=mat('Env_RootWood',(.24,.16,.13));gold=mat('Env_AntiqueGold',(.75,.48,.12));orange=mat('Env_ForgeEmber',(1,.33,.035));teal=mat('Env_CanalTeal',(.17,.64,.65));paper=mat('Env_ArchivePaper',(.81,.67,.36));leaf=mat('Env_JadeLeaves',(.19,.51,.29));royal=mat('Env_RoyalCrimson',(.57,.06,.12));sun=mat('Env_DawnGold',(1,.61,.14))
def finish(o,n,m):o.name=n;o.data.materials.append(m);parts.append(o);return o
def box(n,p,s,m,bev=.05):
 bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.scale=s;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 if bev:
  md=o.modifiers.new('Comic cut','BEVEL');md.width=bev;md.segments=1;bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=md.name)
 return finish(o,n,m)
def cyl(n,p,r,h,m,nv=8,r2=None):
 bpy.ops.mesh.primitive_cone_add(vertices=nv,radius1=r,radius2=r if r2 is None else r2,depth=h,location=p);return finish(bpy.context.object,n,m)
def ico(n,p,s,m):
 bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=1,location=p);o=bpy.context.object;o.scale=s;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);return finish(o,n,m)
def rod(n,a,b,r,m,nv=8):
 d=Vector(b)-Vector(a);o=cyl(n,(Vector(a)+Vector(b))*.5,r,d.length,m,nv);o.rotation_mode='QUATERNION';o.rotation_quaternion=Vector((0,0,1)).rotation_difference(d);return o
def mesh(n,v,f,m):
 me=bpy.data.meshes.new(n);me.from_pydata(v,[],f);me.update();o=bpy.data.objects.new(n,me);bpy.context.collection.objects.link(o);return finish(o,n,m)
def ring(n,p,r,t,m,rot=(math.pi/2,0,0)):
 bpy.ops.mesh.primitive_torus_add(major_segments=20,minor_segments=4,major_radius=r,minor_radius=t,location=p,rotation=rot);return finish(bpy.context.object,n,m)
def prism(n,p,w,h,d,m,tip=0):
 x,y,z=p
 v=[(x-w/2,y-d/2,z),(x+w/2,y-d/2,z),(x+w/2,y-d/2,z+h*.72),(x+tip,y-d/2,z+h),(x-w/2,y-d/2,z+h*.72)]
 v+= [(a,y+d/2,c) for a,b,c in v]
 o=mesh(n,[Vector(q)-Vector(p) for q in v],[(0,1,2,3,4),(9,8,7,6,5)]+[(i,(i+1)%5,(i+1)%5+5,i+5) for i in range(5)],m);o.location=p;return o
def tube(n,points,radii,m,sides=8):
 vs=[];fs=[]
 for i,p in enumerate(points):
  tangent=Vector(points[min(i+1,len(points)-1)])-Vector(points[max(0,i-1)]);q=Vector((0,0,1)).rotation_difference(tangent.normalized());rr=radii[i] if isinstance(radii,list) else radii
  for k in range(sides):a=k*math.tau/sides;vs.append(Vector(p)+q@Vector((math.cos(a)*rr,math.sin(a)*rr,0)))
 for i in range(len(points)-1):
  for k in range(sides):fs.append((i*sides+k,i*sides+(k+1)%sides,(i+1)*sides+(k+1)%sides,(i+1)*sides+k))
 fs += [tuple(range(sides-1,-1,-1)),tuple(range((len(points)-1)*sides,len(points)*sides))]
 return mesh(n,vs,fs,m)
def gear(n,p,r,t,m):
 x,y,z=p;vv=[]
 for depth in [-t*.5,t*.5]:
  for k in range(48):a=k*math.tau/48;rr=r*(1 if k%4 in [0,1] else .82);vv.append((x+math.cos(a)*rr,y+depth,z+math.sin(a)*rr))
 ff=[tuple(range(47,-1,-1)),tuple(range(48,96))]
 for k in range(48):ff.append((k,(k+1)%48,(k+1)%48+48,k+48))
 return mesh(n,vv,ff,m)
def begin():global parts;parts=[]
def end(n):
 bpy.ops.object.select_all(action='DESELECT')
 for o in parts:o.select_set(True)
 bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name=n;bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR');assets[n]=o
 low=min(v.co.z for v in o.data.vertices)
 if low<0:
  for v in o.data.vertices:v.co.z-=low
 # All modules use meters, foot origin and standard Blender -> Unity FBX basis.
 bpy.ops.export_scene.fbx(filepath=OUT+'/'+n+'.fbx',use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',use_mesh_modifiers=True,mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False)
 print('EXPORTED',n,len(o.data.polygons),'faces',len(o.data.materials),'materials',flush=True)

# Furnace: oversized vent, bent stack and compact forge bench read at a distance.
begin();box('Foundation',(-.3,0,.15),(3.5,2.1,.3),INK,.1)
cyl('MainBody',(-.65,.1,1.34),.98,2.25,iron,nv=8,r2=.8)
for z in [.32,1.77,2.41]:cyl('DarkBand',(-.65,.1,z),1 if z<2 else .85,.16,INK,nv=8)
# Bright furnace recess is bounded by a structural dark outline and solid bars.
box('FireboxRim',(-.65,-.86,1.03),(1.32,.22,1.18),INK,.16);box('Firebox',(-.65,-.995,1.03),(1.08,.06,.94),orange,.13)
for x in [-1.01,-.65,-.29]:box('Grate',(x,-1.04,1.02),(.065,.07,.93),INK,.015)
for z in [.65,1.38]:box('GrateCross',(-.65,-1.08,z),(1.10,.05,.065),INK,.01)
tube('BentSmokeStack',[(-.65,.1,2.4),(-.65,.1,3.0),(-.22,.1,3.5),(-.22,.1,4.05)],[.45,.41,.35,.35],iron)
cyl('ChimneyLip',(-.22,.1,4.08),.43,.18,INK);cyl('MouthDark',(-.22,.1,4.18),.30,.03,INK)
box('Bench',(1.05,-.12,1.0),(1.15,1.65,.22),iron,.07)
for x in [.62,1.48]:box('Leg',(x,-.12,.52),(.17,1.25,.90),INK,.025)
gear('SideDrive',(0.3,-.15,1.88),.49,.14,INK);gear('SmallDrive',(0.71,-.20,2.22),.29,.16,orange)
rod('VentPipe',(-1.25,.65,.5),(-1.25,.65,2.8),.12,INK)
for z in [2.6,2.85,3.1]:box('HeatSlot',(-.66,-.325,z),(.22,.035,.055),orange,.008)
end('ForgeFurnace')

# Copper pipes form a strong stepping silhouette and visible bolted collars.
begin();box('PipeMount',(0,.31,1.64),(3.5,.28,3.28),INK,.07)
for x,h in [(-1.22,2.25),(0,3.05),(1.22,2.62)]:
 tube('PipeRun',[(x,-.05,.15),(x,-.05,h-.38),(x+.20,-.05,h),(x+.55,-.05,h)],.17,copper)
 for z in [.33,1.25,h-.5]:cyl('Flange',(x,-.05,z),.235,.10,INK)
 for z in [.35,1.27]:
  for a in [0,math.pi/2,math.pi,math.pi*1.5]:ico('Bolt',(x+math.cos(a)*.20,-.05+math.sin(a)*.20,z+.06),(.045,.045,.035),gold)
rod('CrossManifold',(-1.4,-.13,.72),(1.5,-.13,.72),.23,copper)
for x in [-1.18,.0,1.17]:ring('Coupling',(x,-.385,.72),.15,.035,INK)
gear('ValveHandle',(0,-.52,1.7),.32,.05,gold);rod('ValveSpindle',(0,-.08,1.7),(0,-.55,1.7),.07,INK)
end('PipeCluster')

# Broken waterway buttress with an actual negative-space arch.
begin()
for s in [-1,1]:
 box('PierFoot',(s*1.57,0,.18),(1.04,2.12,.36),INK,.10);box('Pier',(s*1.57,0,1.45),(.78,1.62,2.5),stone,.07)
 for z in [.46,1.1,1.77,2.42]:box('PierSeam',(s*1.57,-.82,z),(.78,.025,.04),INK,.0)
 for z in [.40,2.52]:box('PierCollar',(s*1.57,0,z),(.9,1.82,.18),INK,.025)
for i in range(9):
 a=math.pi*i/8;x=math.cos(a)*1.56;z=2.45+math.sin(a)*1.34
 o=box('ArchStone',(x,0,z),(.59,1.62,.64),stone,.055);o.rotation_euler.y=math.pi/2-a
# Architectural edge inlay, deliberately separate from gameplay piping.
for s in [-1,1]:box('TealInlay',(s*1.57,-.848,1.62),(.19,.035,.67),teal,.015)
box('TopCap',(0,0,4.0),(2.25,1.80,.26),INK,.06)
for x in [-.7,0,.7]:box('DrainTooth',(x,-.78,4.06),(.38,.48,.17),stone,.035)
end('CanalButtress')

# Archive facade: monumental book cabinet, pointed window and substantial ink shadows.
begin();box('CabinetBack',(0,.38,2.15),(4.7,.35,4.3),INK,.04)
for x in [-2.2,2.2]:prism('ArchivePier',(x,.0,0),.42,4.6,.84,wood)
for side in [-1,1]:
 cx=side*1.30
 for z in [.28,1.12,1.96,2.8,3.64]:box('Shelf',(cx,-.12,z),(1.28,.98,.11),wood,.025)
 for row in range(4):
  for i in range(5):
   h=.48+((i+row)%3)*.08;o=box('OversizeBook',(cx-.48+i*.235,-.10,.36+row*.84+h*.5),(.185,.60,h),paper if (i+row)%3==0 else wood,.01)
   if i%2==0:box('SpineInk',(cx-.48+i*.235,-.415,.40+row*.84+h*.5),(.12,.025,.045),INK,.0)
prism('PointedWindow',(0,-.10,1.05),1.10,3.30,.12,paper)
for x in [-.44,0,.44]:rod('WindowMullion',(x,-.20,1.15),(x,-.20,3.25 if x else 4.16),.04,INK)
for z in [1.55,2.45,3.15]:box('WindowBar',(0,-.20,z),(.91,.06,.06),INK,.005)
box('Cornice',(0,0,4.28),(4.8,1.15,.20),wood,.05)
for x in [-.75,0,.75]:prism('CorniceTeeth',(x,0,4.38),.40,.34,.45,INK)
end('ArchiveFacade')

# Ancient root canopy: curving trunk, negative spaces and elongated faceted leaf blades.
begin()
for a in [0,.9,2.0,3.1,4.2,5.3]:
 tube('ButtressRoot',[(math.cos(a)*1.9,math.sin(a)*1.3,.03),(math.cos(a)*.85,math.sin(a)*.58,.3),(.0,.0,1.1)],[.10,.26,.50],rootmat)
tube('TwistedTrunk',[(0,0,.25),(-.35,.05,1.55),(-.10,.18,2.65),(.48,.10,3.55),(.25,.05,4.52)],[.58,.52,.42,.29,.10],rootmat)
for side in [-1,1]:
 tube('Bough',[(-.1,.18,2.65),(side*.9,.1,3.2),(side*1.8,0,3.8),(side*2.45,-.08,4.18)],[.30,.24,.15,.04],rootmat)
 tube('RearBough',[(.0,.0,2.2),(side*.8,.7,3.3),(side*1.6,1.3,4.2)],[.30,.18,.04],INK)
# Leaf clusters are broad jagged fans instead of spherical canopy blobs.
for x,y,z,angle,s in [(-1.6,0,4.1,-25,1.1),(1.6,-.1,4.2,20,1.0),(.2,.2,4.8,0,1.0),(-.7,1.0,4.35,-10,.9),(.9,1.1,4.3,15,1.0)]:
 for k in [-1,0,1]:
  v=[(-.75*s,0,0),(-.38*s,-.20*s,.28*s),(k*.30*s,-.08*s,1.0*s),(.58*s,.04*s,.40*s),(.76*s,.12*s,.02*s),(0,.25*s,.26*s)]
  a=math.radians(angle+k*25);rot=Matrix.Rotation(a,4,'Y');v=[Vector((x,y,z))+rot@Vector(p) for p in v]
  mesh('BladeLeaf',v,[(0,1,2,5),(2,3,4,5),(0,5,4),(0,4,3,2,1)],leaf)
  rod('LeafInkRib',v[0],v[2],.022,INK)
for p in [(-.22,-.42,1.60),(.0,-.20,2.65)]:box('TrunkInkScar',p,(.055,.025,.56),INK,.003)
end('RootCanopy')

# Royal architecture: deep pointed recess, strong buttresses, torn royal hangings.
begin();box('FacadeBack',(0,.42,2.48),(4.8,.5,4.96),INK,.06)
for s in [-1,1]:
 box('ButtressFoot',(s*2.0,.0,.18),(.85,1.45,.36),INK,.07)
 prism('RoyalButtress',(s*2.0,.0,.35),.64,4.9,1.02,stone)
 for z in [1.10,3.95,4.75]:box('ButtressBand',(s*2,0,z),(.73,1.12,.16),INK,.025)
prism('WindowInlay',(0,.14,1.17),2.12,4.08,.16,royal)
for x in [-.88,0,.88]:rod('GothicMullion',(x,.035,1.3),(x,.035,4.11 if x else 5.0),.075,INK)
for z in [1.53,2.55,3.57]:box('StoneCrossbar',(0,.015,z),(1.9,.12,.12),stone,.02)
for s in [-1,1]:
 # Torn cloth extends as a strong mass; thick enough to read from either side.
 v=[(s*1.3-.29,-.40,4.2),(s*1.3+.29,-.40,4.2),(s*1.3+.29,-.40,1.2),(s*1.3+.05,-.40,1.53),(s*1.3-.10,-.40,1.05),(s*1.3-.29,-.40,1.3)]
 mesh('TornRoyalBanner',v+[(x,y+.04,z) for x,y,z in v],[(5,4,3,2,1,0),(6,7,8,9,10,11)]+[(i,(i+1)%6,(i+1)%6+6,i+6) for i in range(6)],royal)
 rod('BannerRod',(s*1.3-.38,-.40,4.26),(s*1.3+.38,-.40,4.26),.045,INK)
box('RoofCornice',(0,.10,5.15),(5.0,1.42,.25),stone,.08)
for x in [-1.60,0,1.60]:prism('CrownPinnacle',(x,.10,5.26),.55,.48,.55,INK)
end('PalaceFacade')

# Throne backdrop: broken solar halo designed to surround the boss without adding a new mechanic.
begin();box('SunPlinth',(0,.05,.17),(7.0,1.35,.34),INK,.10)
for s in [-1,1]:
 prism('SunPier',(s*2.85,.05,.3),.70,4.35,1.05,stone)
 box('SunPierBand',(s*2.85,0,2.0),(.78,1.16,.16),INK,.02)
center=Vector((0,0,3.36));R=2.33
for i in range(17):
 if i in [3,4,12]:continue
 a=(i/17)*math.tau;point=center+Vector((math.cos(a)*R,0,math.sin(a)*R));o=box('SunSegment',point,(.79,.40,.32),sun,.04);o.rotation_euler.y=math.pi/2-a
 point=center+Vector((math.cos(a)*(R+.42),0,math.sin(a)*(R+.42)));o=prism('SunRay',point,.35,.62,.32,INK);o.rotation_euler.y=math.pi/2-a
# Two jagged falling sections establish conflict rather than perfect decorative symmetry.
for p,a in [((-.8,-.35,.47),-.4),((1.18,-.22,.45),.3)]:o=box('FallenSun',p,(1.10,.64,.25),sun,.04);o.rotation_euler.y=a
end('ThroneBackdrop')

# Ground scatter deliberately low and sparse, broad chunks not confetti.
begin()
for p,s in [((-.95,.1,.16),(.40,.36,.17)),((-.40,.39,.11),(.22,.18,.12)),((.12,-.12,.15),(.30,.23,.16))]:ico('BrokenMasonry',p,s,stone)
for i in range(3):
 o=box('SplitPlank',(.62+i*.13,.0,.10+i*.04),(1.12,.15,.10),INK,.01);o.rotation_euler.z=-.3+i*.23
for p in [(-.5,-.43,.07),(.1,.5,.06)]:
 box('LooseArchive',p,(.44,.35,.045),paper,.005)
 rod('RolledPage',(p[0]-.20,p[1],p[2]+.055),(p[0]-.20,p[1]+.32,p[2]+.055),.045,paper)
end('ScatterCluster')

# Add an upgraded wall lantern with a readable top silhouette, exact original asset envelope.
begin();box('LanternFoot',(0,0,.065),(.38,.38,.13),INK,.025)
for x in [-.16,.16]:
 for y in [-.16,.16]:rod('Frame',(x,y,.1),(x,y,.71),.026,INK)
prism('AmberPane',(0,0,.18),.24,.45,.24,orange)
cyl('LanternRoof',(0,0,.76),.28,.14,iron,nv=4,r2=0)
for z in [.14,.69]:box('FrameBand',(0,0,z),(.36,.36,.035),INK,.006)
end('Lantern')

# 3D overview camera and isolated asset renders at the gameplay pitch (35 degrees).
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=32;scene.render.resolution_x=900;scene.render.resolution_y=900;scene.render.resolution_percentage=100;scene.render.image_settings.file_format='PNG';scene.render.film_transparent=False;scene.view_settings.view_transform='AgX'
world=bpy.data.worlds.new('ComicReviewWorld');world.use_nodes=True;world.node_tree.nodes['Background'].inputs[0].default_value=(.055,.075,.11,1);world.node_tree.nodes['Background'].inputs[1].default_value=.6;scene.world=world
bpy.ops.object.camera_add(location=(0,-12,10));cam=bpy.context.object;cam.name='GameplayPitchReview';cam.data.type='ORTHO';scene.camera=cam
for p,power,c in [((-6,-5,10),1900,(1,.72,.44)),((4,3,8),1600,(.36,.64,1))]:
 bpy.ops.object.light_add(type='AREA',location=p);o=bpy.context.object;o.data.energy=power;o.data.color=c;o.data.shape='DISK';o.data.size=7;o.rotation_euler=(Vector((0,0,2))-o.location).to_track_quat('-Z','Y').to_euler()
for n,o in assets.items():
 for obj in assets.values():obj.hide_render=obj!=o
 bounds=[o.matrix_world@Vector(p) for p in o.bound_box];lo=Vector(tuple(min(p[i] for p in bounds) for i in range(3)));hi=Vector(tuple(max(p[i] for p in bounds) for i in range(3)));target=(lo+hi)*.5;cam.location=target+Vector((6,-12,9.4));cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=max(hi.x-lo.x,hi.z-lo.z)*1.3+1
 scene.render.filepath=ART+'/'+n+'.png';bpy.ops.render.render(write_still=True)
 print('PREVIEW',n,flush=True)
# Keep all editable assets in orderly collections with editable face assignments.
for i,(n,o) in enumerate(assets.items()):
 o.hide_render=False;o.location=(i%3*10,i//3*10,0)
bpy.ops.wm.save_as_mainfile(filepath=ART+'/Shifter_Environment_Expansion.blend')
json.dump({'assets':list(assets),'resource_prefix':'KingdomArt/','colliders':'None; decorative only','units':'metres; foot-origin; Unity Y up +Z forward','style':'strong silhouettes, three material blocks, structural ink trim','source':'Shifter_Environment_Expansion.blend'},open(ART+'/environment_manifest.json','w'),indent=2)
print('ENVIRONMENT_COMPLETE',flush=True)
