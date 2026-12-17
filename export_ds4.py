import bpy,bmesh,gzip,struct,json
from collections import defaultdict
from pathlib import Path
from mathutils import Matrix
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(Path("assets/DS4.glb").resolve()))
groups=defaultdict(list)
keys=['','Button_Square','Button_Cross','Button_Circle','Button_Triangle','DPad','','','','Bumper_L1','Bumper_R1','Trigger_L2','Trigger_R2','Stick_Left','Stick_Right','Button_Share','Button_Options','Touchpad','Button_PS']
f=open("assets/DS4.glb","rb");f.seek(12);size=struct.unpack('<I',f.read(4))[0];f.read(4);j=json.loads(f.read(size));start=f.tell()+8
for i,m in enumerate(j['materials'][:8]):
 im=j['textures'][m['pbrMetallicRoughness']['baseColorTexture']['index']]['source']
 view=j['bufferViews'][j['images'][im]['bufferView']]
 f.seek(start+view.get('byteOffset',0));Path(f'HyperEmu/PS{31+i}.png').write_bytes(f.read(view['byteLength']))
for o in bpy.context.scene.objects:
 if o.type!='MESH' or o.name in ('Touch_pad.001','Joysticks.001','Buttons.001','Triggers.001'):continue
 b=bmesh.new();b.from_mesh(o.data)
 b.transform(Matrix.Scale(.1,4)@Matrix.Translation((0,-9,1.1))@Matrix.Rotation(-1.57079632679,4,'X')@o.matrix_world)
 bmesh.ops.remove_doubles(b,verts=list(b.verts),dist=.000001)
 b.normal_update()
 bmesh.ops.subdivide_edges(b,edges=list(b.edges),cuts=2,use_grid_fill=True,smooth=.23)
 b.normal_update();uv=b.loops.layers.uv.active
 part=keys.index(o.name) if o.name in keys else 0
 mat=o.data.materials[0].name.split('_')[-1]
 key=part*100+(30+int(mat) if mat.isdigit() else 0)
 for tri in b.calc_loop_triangles():
  for l in tri:
   v=l.vert;u,t=l[uv].uv
   groups[key].append((*v.co,*v.normal,u,1-t))
 b.free()
with gzip.open('HyperEmu/DS4.mesh','wb',compresslevel=5) as f:
 f.write(struct.pack('<i',len(groups)))
 for key,points in groups.items():
  verts=dict.fromkeys(points)
  f.write(struct.pack('<iii',key,len(verts),len(points)))
  for idx,t in enumerate(verts):verts[t]=idx;f.write(struct.pack('<8f',*t))
  for p in points:f.write(struct.pack('<i',verts[p]))
print(sum(map(len,groups.values()))//3,groups.keys())
