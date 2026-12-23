import bpy as b, numpy as np, sys, json, struct,math
from pathlib import Path
from mathutils import Vector
D=Path(__file__).resolve().parent
root=D.parents[1]/'临时资产'/'03_生成模型'/'青木灵境'
if not root.is_dir():
 root=D.parents[2]/'临时资产'/'03_生成模型'/'青木灵境'
# Blender 5 background mode. Pass an output folder after -- and optionally
# a list of model indices (0 bridge, 1 gate, 2 ancient tree, 3 garden trees).
args=sys.argv[sys.argv.index('--')+1:]
out=Path(args[0]).resolve()
out.mkdir(exist_ok=True,parents=True)
b.ops.wm.read_factory_settings(use_empty=True)
s=b.context.scene
def make(n,d):
 o=b.data.objects.new(n,d);s.collection.objects.link(o);return o
def read(k):
 name=['MoonBridge','StoneGate','AncientTree','GardenTree'][k]
 src=next(root.glob(['3d*.glb','石门*.glb','*(1).glb','*(2).glb'][k]))
 raw=src.read_bytes();l=struct.unpack_from('<I',raw,12)[0];j=json.loads(raw[20:20+l]);buf=memoryview(raw)[28+l:]
 def chunk(i):
  v=j['bufferViews'][i];t=v.get('byteOffset',0);return buf[t:t+v['byteLength']]
 def data(i,ty,dim):return np.frombuffer(chunk(j['accessors'][i]['bufferView']),ty).reshape(-1,dim)
 v=data(0,'<f4',3).copy()
 f=data(4,'<u4',3).astype(np.int32)
 uvs=data(3,'<f4',2).copy();uvs[:,1]=1-uvs[:,1]
 for i,ext in enumerate(['_Base.jpg','_RM.jpg','_N.png']):
  (out/(name+ext)).write_bytes(chunk(j['images'][i]['bufferView']))
 # Union adjacent triangles and welded UV seams in vectorized rounds
 uvkeys=np.rint(v*100000).astype('i4').view('V12').ravel()
 _,idx,remap=np.unique(uvkeys,return_index=True,return_inverse=True)
 groups=idx[remap].ravel()
 for t in range(64):
  tri=groups[f];low=tri.min(axis=1)
  old=groups.copy()
  for a in range(3):np.minimum.at(groups,tri[:,a],low)
  groups=groups[groups[groups]]
  if np.array_equal(old,groups):break
 ids=groups[f[:,0]]
 roots,counts=np.unique(ids,return_counts=True)
 order=roots[np.argsort(-counts)]
 print(name,len(order),len(f),'tris')
 for a in order[:11]:
  piece=v[groups==a];print(a,(ids==a).sum(),piece.min(axis=0).round(3),piece.max(axis=0).round(3))
 m=b.data.materials.new(name);m.use_nodes=True;t=m.node_tree
 img=t.nodes.new("ShaderNodeTexImage");img.image=b.data.images.load(str(out/(name+'_Base.jpg')));t.links.new(img.outputs[0],t.nodes['Principled BSDF'].inputs[0])
 return name,v,f,uvs,m,ids,order,groups
def mesh(n,v,f,uv,m):
 g=b.data.meshes.new(n);g.vertices.add(len(v));g.vertices.foreach_set('co',v.ravel())
 g.loops.add(f.size);g.loops.foreach_set('vertex_index',f.ravel());g.polygons.add(len(f));g.polygons.foreach_set('loop_start',np.arange(len(f),dtype='i4')*3)
 g.update(calc_edges=True);g.uv_layers.new().data.foreach_set('uv',uv[f.ravel()].ravel());g.polygons.foreach_set('use_smooth',np.ones(len(f),'?'));g.materials.append(m)
 return make(n,g)

def arr(items,k,w,typ='f'):
 a=np.empty(len(items)*w,typ);items.foreach_get(k,a);return a.reshape(-1,w)
def compact(o,limit):
 r=limit/len(o.data.polygons)
 dec=o.modifiers.new('LOD','DECIMATE');dec.ratio=min(r,1);dec.use_collapse_triangulate=True
 b.context.view_layer.update()
 eo=o.evaluated_get(b.context.evaluated_depsgraph_get());g=eo.to_mesh();g.calc_loop_triangles()
 ix=arr(g.loop_triangles,'loops',3,np.int32)[:,[0,2,1]].ravel()
 points=arr(g.loops,'vertex_index',1,np.int32).ravel();vec=arr(g.vertices,'co',3)[points]
 norm=arr(g.corner_normals,'vector',3);uv=arr(g.uv_layers.active.data,'uv',2)
 a=np.column_stack((vec[:,[0,2,1]],norm[:,[0,2,1]],uv,np.ones((len(points),4),'f'))).astype('<f4')
 _,ids,mapto=np.unique(np.ascontiguousarray(a).view('V48').ravel(),return_index=True,return_inverse=True)
 eo.to_mesh_clear();o.modifiers.remove(dec)
 return a[ids],mapto.ravel()[ix].astype('<i4')
def save(data,path):
 with open(path,'wb') as f:
  def i(v):f.write(struct.pack('<i',v))
  def st(v):
   raw=v.encode();i(len(raw));f.write(raw)
  i(314159);i(len(data))
  for label,(v,t) in data.items():
   st(label);i(len(v));i(len(t));f.write(v.tobytes());f.write(t.tobytes())
  st('Highland details')
for k in (list(map(int,args[1:])) or range(4)):
 name,v,f,uv,m,ids,order,groups=read(k)
 print('BEGIN',name,flush=True);segments=5 if k==3 else 1
 if k==3:
  # Assign disconnected leaf clusters to their closest crown rather than duplicating them.
  centers=np.array([(v[groups==a].max(axis=0)+v[groups==a].min(axis=0))*.5 for a in order[:5]])
  for q in order[5:]:
   ix=np.linalg.norm(centers-v[groups==q].mean(axis=0),axis=1).argmin()
   ids[ids==q]=order[ix]
 data={}
 for j in range(segments):
  fid=f[ids==order[j]] if k==3 else f
  sel,sub=np.unique(fid.ravel(),return_inverse=True)
  p=v[sel].copy()
  if k==3:
   p[:,1]-=p[:,1].min();p/=p[:,1].max();foot=p[p[:,1]<.046]
   p[:,0]-=np.median(foot[:,0]);p[:,2]-=np.median(foot[:,2])
  # Blender XYZ = source ZXY, Unity XYZ = Blender XZY.
  obj=mesh(name,np.ascontiguousarray(p[:,[2,0,1]]),sub.reshape(-1,3).astype('i4'),uv[sel],m)
  for level,limit in enumerate([[267000,32500,6100],[207000,27000,4600],[348000,74000,15200],[48000,8300,1650]][k]):
   key='HD_'+name+str(j)+'_'+str(level)
   data[key]=compact(obj,limit)
   print(key,len(data[key][0]),len(data[key][1])//3,flush=True)
  b.data.objects.remove(obj,do_unlink=True)
 save(data,out/(name+'.jadegeo'))

