import bpy
if not bpy.app.background:
    raise RuntimeError('请使用 Blender 后台模式运行此脚本，以保护当前窗口的内容。')
import bpy as B
from pathlib import Path
from mathutils import Vector, Matrix
import json
D=Path(__file__).resolve().parent/'FBX';D.mkdir(exist_ok=True)
colors={'Clay schist':(.22,.198,.151),'Sunlit granite':(.462,.382,.247),'Damp moss':(.128,.245,.032),'Blue limestone':(.24,.251,.195),'Carved jade limestone':(.62,.655,.466),'Soul light':(.03,.795,.89)}
dg=B.context.evaluated_depsgraph_get();stats={}
def build(key,coll,angle=0):
 c=next(a for a in B.data.collections if a.name.startswith(coll+' '));v=[];f=[];ids=[];materials=[];M=Matrix.Rotation(angle,4,'Z')
 for o in c.objects:
  if o.type not in {'MESH','CURVE'}:continue
  if o.type=='CURVE':
   o.data.bevel_resolution=1;o.data.resolution_u=2;dg.update()
  if o.modifiers.get('Worn edges'):
   o.modifiers['Worn edges'].segments=1;dg.update()
  ob=o.evaluated_get(dg);g=ob.to_mesh()
  m=M@ob.matrix_world;l=len(v);v.extend([m@p.co for p in g.vertices])
  for a in g.polygons:
   poly=tuple(l+i for i in a.vertices);f.append(poly);orig=g.materials[a.material_index]
   if o.name.startswith('Sweeping eave'):f.append(tuple(range(len(v),len(v)+len(poly))));v.extend([v[ii].copy() for ii in reversed(poly)]);ids.append(materials.index(orig) if orig in materials else len(materials))
   if orig not in materials:materials.append(orig)
   ids.append(materials.index(orig))
  ob.to_mesh_clear()
 lo=[min(p[i] for p in v) for i in range(3)];hi=[max(p[i] for p in v) for i in range(3)]
 center=Vector(((hi[0]+lo[0])*.5,(hi[1]+lo[1])*.5,lo[2]))
 mesh=B.data.meshes.new(key);mesh.from_pydata([p-center for p in v],[],f);mesh.update()
 for orig in materials:
  m=B.data.materials.new('AW_'+orig.name.replace(' ','_'));m.use_nodes=True
  b=m.node_tree.nodes.get('Principled BSDF')
  rgba=(*colors.get(orig.name,orig.diffuse_color[:3]),1)
  m.diffuse_color=rgba;b.inputs[0].default_value=rgba;b.inputs['Roughness'].default_value=.72
  if orig.name=='Gilt inlay':b.inputs['Metallic'].default_value=.5
  if orig.name=='Soul light':b.inputs['Emission Color'].default_value=rgba;b.inputs['Emission Strength'].default_value=1.4
  mesh.materials.append(m)
 uv=mesh.uv_layers.new(name='UV0')
 for face,i in zip(mesh.polygons,ids):
  face.material_index=i
  axis=max(range(3),key=lambda d:abs(face.normal[d]));u,w=[(1,2),(0,2),(0,1)][axis]
  for j in face.loop_indices:
   pt=mesh.vertices[mesh.loops[j].vertex_index].co;uv.data[j].uv=(pt[u]*.5,pt[w]*.5)
 o=B.data.objects.new(key,mesh);B.context.scene.collection.objects.link(o)
 B.ops.object.select_all(action='DESELECT');o.select_set(True);B.context.view_layer.objects.active=o
 mesh.calc_loop_triangles()
 stats[key]=[len(mesh.loop_triangles),[round(b-a,3) for a,b in zip(lo,hi)]]
 B.ops.export_scene.fbx(filepath=str(D/(key+'.fbx')),use_selection=True,axis_forward='-Z',axis_up='Y',bake_space_transform=True,use_triangles=True,bake_anim=False,apply_scale_options='FBX_SCALE_UNITS')
build('AW_RunePillar','08a',.17)
build('AW_MountainGate','13')
build('AW_RockTerrace','10a')
build('AW_LayeredCliff','15a')
build('AW_FlatOutcrop','15')
print(stats,flush=True)
B.ops.wm.read_factory_settings(use_empty=True)
for key,(tris,size) in stats.items():
 B.ops.object.select_all(action='DESELECT')
 B.ops.import_scene.fbx(filepath=str(D/(key+'.fbx')),use_anim=False)
 o=next(a for a in B.context.selected_objects if a.type=='MESH')
 o.data.calc_loop_triangles()
 pts=[o.matrix_world@Vector(co) for co in o.bound_box];dimensions=[max(p[i] for p in pts)-min(p[i] for p in pts) for i in range(3)]
 print('CHECK',key,len(o.data.loop_triangles),tuple(round(x,3) for x in dimensions),len(o.data.uv_layers),flush=True)
 assert len(o.data.loop_triangles)==tris and len(o.data.uv_layers)>0 and max(abs(x-y) for x,y in zip(size,dimensions))<.01


