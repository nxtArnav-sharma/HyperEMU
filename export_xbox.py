import bpy,bmesh,gzip,struct
from pathlib import Path
from collections import defaultdict
from mathutils import Matrix
o=next(o for o in bpy.context.scene.objects if o.type=='MESH')
b=bmesh.new();b.from_mesh(o.data);b.transform(o.matrix_world);b.normal_update()
left=set(b.verts)
while left:
 stack=[left.pop()];vs=[]
 while stack:
  v=stack.pop();vs.append(v)
  for e in v.link_edges:
   w=e.other_vert(v)
   if w in left:left.remove(w);stack.append(w)
 n=len(vs);x,y,z=[500*(min(v)+max(v)) for v in zip(*(v.co for v in vs))]
 k=0
 if n==3671:k=11 if x<0 else 12
 if n==2409:k=14
 if n==2274:k=13
 if n==2389:k=5
 if n in (399,455):k=2 if y<18 else 4 if y>32 else 1 if x<43 else 3
 if n==104:k=15
 if n==153:k=16
 if n==149:k=18
 for f in {f for v in vs for f in v.link_faces}:
  p=f.calc_center_median()
  part=(9 if p.x<0 else 10) if n==11186 and abs(p.x)>.036 else k
  f.material_index=part*100+21
b.transform(Matrix.Scale(14.5,4)@Matrix.Rotation(.16,4,'X')@Matrix.Translation((0,.008,-.034)));b.normal_update()
groups=defaultdict(list);uv=b.loops.layers.uv.active
for tri in b.calc_loop_triangles():
 for l in tri:
  v=l.vert;u,t=l[uv].uv
  groups[l.face.material_index].append((*v.co,*v.normal,u,1-t))
with gzip.open('HyperEmu/Xbox.mesh','wb') as f:
 f.write(struct.pack('<i',len(groups)))
 for key,points in groups.items():
  verts=dict.fromkeys(points)
  f.write(struct.pack('<iii',key,len(verts),len(points)))
  for idx,t in enumerate(verts):verts[t]=idx;f.write(struct.pack('<8f',*t))
  for p in points:f.write(struct.pack('<i',verts[p]))
Path('HyperEmu/Xbox.png').write_bytes(bpy.data.images['DefaultMaterial_BaseColor.png'].packed_file.data)
print(sum(map(len,groups.values()))//3,groups.keys())
