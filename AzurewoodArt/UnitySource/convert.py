"""Convert the saved, evaluated Blender scene to the JadeGeo Unity importer format."""
import bpy as B
import numpy as np
import struct,math,sys
from pathlib import Path
from mathutils import Vector
from collections import defaultdict,Counter
out=Path(sys.argv[sys.argv.index('--')+1])
out.mkdir(exist_ok=True,parents=True)
s=B.context.scene
im=B.data.images['Veil of jade']
# Convert the HDR sky to a bounded sRGB field, retaining gradients above white.
vals=np.empty(im.size[0]*im.size[1]*4,'f')
im.pixels.foreach_get(vals)
px=vals.reshape(-1,4)
px[:,:3]=np.maximum(px[:,:3],0)/(1+np.maximum(px[:,:3],0)*.59)
im.pixels.foreach_set(vals)
im.file_format='PNG';im.filepath_raw=str(out/'Veil.png');im.save()
tex={'Peak','Bloom','Bridge','Ancient','Pine','Boulder','Isle'}
# Shared instances remain separate. Reduce heavy source meshes once per distinct mesh.
ratios={'Bloom':.067,'Pine':.135,'Peak':.33,'Boulder':.15,'Isle':.51,'Bridge':.7,'Ancient':1}
for o in list(s.objects):
 if o.type=='CURVE':
  o.data.bevel_resolution=1;o.data.resolution_u=2
 if o.type=='MESH' and o.data.materials:
  key=o.data.materials[0].name
  if key in ratios and ratios[key]<1 and not o.modifiers.get('Realtime'):
   m=o.modifiers.new('Realtime','DECIMATE');m.ratio=ratios[key];m.use_collapse_triangulate=True
 if o.modifiers.get('Worn edges'):o.modifiers['Worn edges'].segments=1
B.context.view_layer.update()
dg=B.context.evaluated_depsgraph_get()
def buf(coll,prop,n,ty=np.float32):
 a=np.empty(len(coll)*n,ty);coll.foreach_get(prop,a.ravel());return a.reshape(-1,n)
def data(o,local):
 eo=o.evaluated_get(dg);g=eo.to_mesh()
 g.calc_loop_triangles()
 idx=buf(g.loop_triangles,'loops',3,np.int32)[:,[0,2,1]].ravel()
 # Escarpment strips were built top to bottom. Restore outside-facing collision normals.
 inward='Escarpment' in o.name
 if inward:idx=idx.reshape(-1,3)[:,[0,2,1]].ravel()
 ii=buf(g.loops,'vertex_index',1,np.int32).ravel()
 v=buf(g.vertices,'co',3);v=v[ii]
 norm=buf(g.corner_normals,'vector',3)
 if inward:norm*=-1
 uv=buf(g.uv_layers.active.data,'uv',2) if g.uv_layers.active else np.zeros((len(ii),2),'f')
 rgb=np.ones((len(ii),4),'f')
 attr=g.color_attributes.get('Tint')
 if attr:
  rgb[:,:]=buf(attr.data,'color',4)[ii]
  if 'fine grass' in o.name:
   norm[:]=[0,0,1]
   rgb[:,3]=np.array([0,0,.45,.45,1],dtype='f')[ii%5]
 elif not local:
  cols=[list(m.diffuse_color[:3])+[1] for m in g.materials]
  for i,m in enumerate(g.materials):
   if m.name=='Soul light':cols[i]=[.048,.91,1,1]
   if m.name=='Foam':cols[i]=[.74,.953,1,1]
   if m.name=='Glacial silk':cols[i]=[.17,.68,.82,1]
  rgb[:]=np.repeat(np.array(cols,'f')[buf(g.polygons,'material_index',1,np.int32).ravel()],buf(g.polygons,'loop_total',1,np.int32).ravel(),axis=0)
  x=np.array(o.matrix_world,'f')
  v=v@x[:3,:3].T+x[:3,3]
  if o.name=='River':v[:,:2]*=18
  norm=norm@np.linalg.inv(x[:3,:3]);norm/=np.maximum(np.linalg.norm(norm,axis=1,keepdims=True),.0001)
 eo.to_mesh_clear()
 # deduplicate full vertex tuples moving Blender's Z up to Unity's Y up
 a=np.column_stack([v[:,[0,2,1]],norm[:,[0,2,1]],uv,rgb]).astype('<f4')
 a=np.ascontiguousarray(a)
 _,first,keys=np.unique(a.view('V48').ravel(),return_index=True,return_inverse=True)
 return a[first],keys.ravel()[idx].astype('<i4')
groups=defaultdict(list);records=[];refs={}
prefix={'02':'Peaks','03':'Isles','04':'Valley','05':'Overlook','06':'WorldTree','07':'Bridge','08':'Sanctuary','09':'River','10':'Strata','11':'Meadow','12':'Hero','13':'Gate','14':'Canopy','15':'Terrace','16':'Cascades','17':'Pines','19':'Shore'}
def hero(n):
 base=n.split('.')[0]
 r='R' if '.' in n else 'L'
 if base=='Boot binding':r='R' if n.endswith(('003','004','005')) else 'L'
 if base=='Cuff':r='R' if n.endswith(('004','005','006','007')) else 'L'
 if base in ('Boot','Boot binding','Trouser'):return 'Leg'+r
 if base in ('Hand','Sleeve','Cuff','Sleeve trim','Inner band'):return 'Arm'+r
 if base in ('Blade','Guard','Sword grip','Edge'):return 'ArmR'
 if base in ('Windblown hair','Ponytail'):return 'Locks'
 if base in ('Flying sash','Thread'):return 'Scarf'
 return 'Robe'
for o in list(s.objects):
 if o.type not in ('MESH','CURVE') or o.hide_render or not o.data.materials or o.name=='Northern veil':continue
 n=o.name;k=o.data.materials[0].name;cat=o.users_collection[0].name[:2];group=prefix[cat];ob=n.split('.')[0]
 if k in tex:
  name=o.data.name.replace(' ','')
  if name not in refs:refs[name]=data(o,True)
  x,z,y=o.location;sx,sz,sy=o.scale
  phys=0 if k=='Bloom' or (k=='Boulder' and sy<.52) else 2 if k=='Pine' else 1
  records.append((name,group,ob,k,phys,x,y,z,-math.degrees(o.rotation_euler.z),sx,sy,sz))
  continue
 typ='Stone';phys=1;label=group
 if group=='Hero':
  typ='Hero';phys=0;label=hero(n)
 elif ob=='River':
  label='Lake';typ='Water';phys=0
 elif k=='Soul light':typ='Jade';phys=0
 elif k in ('River','Glacial silk','Foam'):
  typ={'River':'Water','Glacial silk':'Falls','Foam':'Foam'}[k];phys=0
 elif k=='Sun through grass':typ='Grass';phys=0;label=ob
 elif k=='Luminous foliage':typ='Leaf';phys=0;label=ob
 elif k=='Celadon turf':typ='Turf';label=ob
 elif cat=='08' and ob in ['Pilgrim stair','Curb','Moonwell | Stepped disk']:label=ob
 elif n.startswith('Stone | ledge'):
  center=o.data.vertices[0].co
  label='Bed_'+str(math.floor(center.x/17))+'_'+str(math.floor(center.y/17))
  if o.users_collection[0].name.startswith('10b'):phys=0
 elif cat=='14' and ob!='Buttress root':phys=0
 elif cat in ('04','05'):label=ob
 elif cat=='08' and ob in ('Radial inlay','Inlaid strokes','Jade inscription','Gilt fillet'):phys=0
 groups[group,label,typ,phys].append(data(o,False))
for i,((group,label,typ,phys),chunks) in enumerate(groups.items()):
 verts=[];idx=[];start=0
 for a,b in chunks:
  verts.append(a);idx.append(b+start);start+=len(a)
 name='Set%03d'%i
 refs[name]=(np.concatenate(verts),np.concatenate(idx))
 records.append((name,group,label,typ,phys,0,0,0,0,1,1,1))
# Extra topography for the reverse angle and a gently descending walk to the eastern shore.
from math import sin,cos,pi
import random
rr=random.Random(446);u=rr.uniform
spine=[(-1,-10,-.65),(-.42,0,-.116),(.04,2.35,-.31),(2.69,5.84,-1.54),(9.58,8.12,-3.32),(15.1,11,-4.32),(17.91,16.6,-4.67),(18.5,22,-4.53)]
def terrain(X,Z):
 d=np.full_like(X,1000.);height=np.zeros_like(X)
 for (x,z,h),(xx,zz,hh) in zip(spine,spine[1:]):
  a,b=xx-x,zz-z
  t=np.clip(((X-x)*a+(Z-z)*b)/(a*a+b*b),0,1)
  l=np.hypot(X-x-a*t,Z-z-b*t)
  height=np.where(l<d,h+(hh-h)*t,height);d=np.minimum(l,d)
 var=np.sin(X*.75)*np.sin(Z*.56)+.48*np.cos(.34*X+Z*1.3)+.21*np.sin(2.55*X+.66*Z)
 ridge=height+var*.037-.36*np.maximum(0,d-1.43-.18*var)**2
 plateau=-.51+.25*var+.88*np.sin(X*.33)*np.sin(Z*.18)+np.maximum(0,-Z-7)*.16
 plateau-=np.maximum(0,(np.hypot((X+2)*.9,(Z+13)*1.25)-14+var))**2*.247
 plateau=np.minimum(plateau,-.32+.17*np.hypot(X,Z))
 alcove=1.2+1.84*var-.045*((X+29)**2+(.91*Z+19)**2)
 shore=1.7+1.38*var-.053*((X-26)**2+(Z+26)**2)
 land=np.maximum.reduce([plateau,alcove,shore])
 y=np.maximum(ridge,np.minimum(land,ridge+np.maximum(0,d-1.52)*25))
 return np.maximum(-12,y),d
def custom(name,typ,verts,idx,phys):
 refs[name]=(np.array(verts,'<f4'),np.array(idx,'<i4').ravel())
 records.append((name,'SouthPass',name,typ,phys,0,0,0,0,1,1,1))
step=.32
Z,X=np.mgrid[-49:26:step,-48:45:step];Y,D=terrain(X,Z)
sz,sx=Y.shape
dz,dx=np.gradient(Y,step)
N=np.sqrt(1+dx**2+dz**2)
# Pale worn path, greener verges, exposed limestone where the banks get steep.
exposed=np.clip((.84-1/N)*2.85,0,1)
worn=np.exp(-(.97*D+.073*np.sin(2*X+Z))**4)
stripes=.81+.14*np.cos(9*Y+X*.85)+.062*np.sin(Z*5+X*2)
shade=.83+.156*np.sin(X*1.2+Z*.86)+.082*np.sin(Z*3.34-X)
def tone(turf,path,rock):
 return ((turf*shade)*(1-worn)+path*worn)*(1-exposed)+stripes*rock*exposed
v=np.stack([X,Y,Z,-dx/N,1/N,-dz/N,X,Z,tone(.189,.29,.217),tone(.327,.228,.202),tone(.046,.108,.165),np.ones_like(X)],axis=-1)
ids=np.arange(sx*sz).reshape(sz,sx)[:-1,:-1]
idx=np.stack([ids,ids+sx,ids+1,ids+1,ids+sx,ids+sx+1],axis=-1)
custom('MeadowTrail','Stone',v.reshape(-1,12),idx,1)
types={name:sorted([k for k in refs if k.startswith(name)]) for name in ('Pine','Boulder','Peak','Bloom')}
def stamp(name,x,z,y,h,collide=1,stretch=1):
 k=rr.choice(types[name])
 records.append((k,'SouthPass',k,name,collide,x,y,z,u(-180,180),h*stretch,h,h*stretch))
for i in range(51):
 a=pi+pi*(i/50)
 r=u(68,153)
 stamp('Peak',r*cos(a),r*sin(a)+u(-9,9),-24,u(34,67),1,u(.57,1.22))
for i in range(27):
 stamp('Peak',rr.choice([-1,1])*u(82,131),u(-44,142),-24,u(42,71),1,u(.6,1.07))
for i in range(97):
 x=rr.choice([-1,1])*u(4,44);z=u(-41,-11)
 y,d=terrain(np.float64(x),np.float64(z))
 if y<-6:stamp('Boulder',x,z,-10,u(2.4,9.1),1,1.15)
 elif y<9:stamp('Pine',x,z,y-.31,u(1.6,5.4),2)
vs=[];fs=[]
for i in range(36000):
 iz=rr.randrange(21,sz-6);ix=rr.randrange(18,sx-11)
 if Y[iz,ix]<-6.9 or D[iz,ix]<.87 or N[iz,ix]>1.58:continue
 x,z=X[iz,ix],Z[iz,ix]
 if x>4.7 and z>16:continue
 if z>-.3 and abs(x)<3 and z<2.5:continue
 x+=u(-.13,.13);z+=u(-.13,.13)
 y=Y[iz,ix]+(x-X[iz,ix])*dx[iz,ix]+(z-Z[iz,ix])*dz[iz,ix]-.042
 if i%41==0 and D[iz,ix]>1.88:
  h=u(.45,1.49);stamp('Boulder',x,z,y-h*.44,h,1 if h>.68 else 0)
 if i%89==0 and D[iz,ix]>2.53 and z<-4:stamp('Pine',x,z,y-.15,u(1.36,4.51),2)
 if i%62==0:stamp('Bloom',x,z,y,u(.17,.46),0)
 h=u(.14,.37)
 for j in range(3):
  t=u(0,6.28);a,b=.027*cos(t),.027*sin(t);q=len(vs)
  for ax,ay,az,c in [(-a,0,-b,0),(a,0,b,0),(-.11+j*.05,h,.079*cos(t),1)]:
   vs.append((x+ax,y+ay,z+az,0,1,0,0,0,.085+.21*c,.17+.41*c,.021+.032*c,c))
  fs.extend((q,q+1,q+2))
custom('SlopeGrass','Grass',vs,fs,0)
for i in range(81):
 x=u(1.4,17);z=float(np.interp(x,[0,2.7,9.58,15.1,17.9],[2.4,5.84,8.12,11,16.6]))+rr.choice([-1,1])*u(3.34,5.17)
 y,d=terrain(np.float64(x),np.float64(z))
 if d>2.57 and y>-8.6:
  h=u(.87,2.6);stamp('Boulder',x,z,y-.77*h,h,1,u(.95,1.77))
with open(out/'Azurewood.jadegeo','wb') as f:
 def i(n):f.write(struct.pack('<i',n))
 def string(s):
  raw=s.encode('utf-8');i(len(raw));f.write(raw)
 i(314159);i(len(refs))
 for name,(a,b) in refs.items():
  string(name);i(len(a));i(len(b));f.write(a.tobytes());f.write(b.astype('<i4').tobytes())
 string('\n'.join('|'.join(str(y).replace('|','-') for y in x) for x in records))
print(len(records),'objects',len(refs),'meshes',sum(len(i)//3 for a,i in refs.values()),'unique tris')
print(Counter(r[3] for r in records))

