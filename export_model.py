# Export the Blendkit DualSense model with ambient occlusion for HyperEmu.
import bpy,bmesh,struct,gzip
from collections import defaultdict
from mathutils import Matrix,Vector
from mathutils.bvhtree import BVHTree
from math import sqrt,cos,sin
groups=defaultdict(list)
allpts=[];allfaces=[];models=[]
total=0
dg=bpy.context.evaluated_depsgraph_get()
T=Matrix.Scale(25,4)@Matrix.Rotation(.19,4,'X')@Matrix.Translation((0,-.004,-.024))
for o in bpy.context.scene.objects:
 if o.type!='MESH' or o.name=='Plane':continue
 mesh=o.evaluated_get(dg).data
 mesh.calc_loop_triangles()
 total+=len(mesh.loop_triangles)
 print(o.name,len(mesh.polygons),len(mesh.loop_triangles),flush=True)
 bm=bmesh.new();bm.from_mesh(mesh)
 bm.transform(T@o.matrix_world);bm.normal_update()
 for edge in bm.edges:
  if edge.is_manifold:edge.smooth=edge.calc_face_angle()<.92
 bm.verts.index_update();off=len(allpts)
 allpts.extend(v.co.copy() for v in bm.verts)
 allfaces.extend([v.index+off for v in face.verts] for face in bm.faces)
 models.append((o,bm))
tree=BVHTree.FromPolygons(allpts,allfaces)
rays=[]
for i in range(16):
 x=(i+.5)/16
 rays.append(Vector((sqrt(x)*cos(2.39996*i),sqrt(x)*sin(2.39996*i),sqrt(1-x))))
def occlusion(v):
 n=v.normal
 if n.length<.9:return 1
 rot=Vector((0,0,1)).rotation_difference(n);origin=v.co+n*.003
 val=0
 for ray in rays:
  distance=tree.ray_cast(origin,rot@ray,.19)[3]
  if distance is not None:val+=1-distance/.19
 return min(1,val/14)
for o,bm in models:
 ao={v:occlusion(v) for v in bm.verts}
 for _ in range(2):
  def smooth(v):
   near=[e.other_vert(v) for e in v.link_edges if e.smooth]
   return .42*ao[v]+.58*sum([ao[v]]+[ao[q] for q in near])/(1+len(near))
  ao={v:smooth(v) for v in bm.verts}
 left=set(bm.verts)
 while left:
  todo=[left.pop()];chunk=[]
  while todo:
   v=todo.pop();chunk.append(v)
   for e in v.link_edges:
    w=e.other_vert(v)
    if w in left:left.remove(w);todo.append(w)
  x,y,z=[(min(t)+max(t))/2 for t in zip(*(v.co for v in chunk))]
  key=0
  if o.name=='buttons':
   if x>0:key=1 if x<.8 else 3 if x>1.03 else 2 if y<.4 else 4
   else:key=5 if x<-1.03 else 7 if x>-.86 else 6 if y<.4 else 8
  if o.name=='trigers':key=11 if x<0 else 12
  if o.name=='sticks':key=13 if x<0 else 14
  if o.name=='options':key=15 if x<0 else 16
  if o.name=='touchpad':key=17
  if o.name=='ps_logo':key=18
  if key and len(chunk)>50:print(o.name,key,[(round(min(t),4),round(max(t),4)) for t in zip(*(v.co for v in chunk))])
  for f in set(f for v in chunk for f in v.link_faces):
   mat=o.data.materials[f.material_index].name.strip()
   code={'plastic white':3,'outershel_bottom':3,'emission_blue':17,'Glas Basic':11,'Material':7,'Material.001':8,'ps_logo':2,'mic':12}.get(mat,0)
   if key==17:code=5
   part=key-2 if key in (11,12) and f.calc_center_median().z>-.055 else key
   f.material_index=100*part+code
 for tri in bm.calc_loop_triangles():
  for l in tri:
   v=l.vert; a,b,c=v.co
   n=v.normal if v.normal.dot(l.face.normal)>.78 else l.face.normal
   groups[l.face.material_index].append((a,b,c,*n,ao[v],(b+1.15)/2.15))
 bm.free()
assert sum(map(len,groups.values()))==total*3
with gzip.open('HyperEmu/Pad.mesh','wb',compresslevel=6) as f:
 f.write(struct.pack('<i',len(groups)))
 for key,points in groups.items():
  verts=dict.fromkeys(points)
  f.write(struct.pack('<iii',key,len(verts),len(points)))
  for idx,t in enumerate(verts):verts[t]=idx;f.write(struct.pack('<8f',*t))
  for p in points:f.write(struct.pack('<i',verts[p]))
print(len(groups),sum(map(len,groups.values()))//3)
