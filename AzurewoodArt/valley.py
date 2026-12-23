import bpy
if not bpy.app.background:
    raise RuntimeError('请使用 Blender 后台模式运行此脚本，以保护当前窗口的内容。')
import bpy as B, math, sys, os, random, struct, json, numpy as np
from pathlib import Path
from mathutils import Vector, Euler, Matrix, noise
from math import sin,cos,pi,tau,sqrt,exp
D=Path(__file__).resolve().parent
R=random.Random(673)
U=R.uniform
B.ops.wm.read_factory_settings(use_empty=True)
s=B.context.scene
s.render.engine='CYCLES'
p=B.context.preferences.addons['cycles'].preferences
p.compute_device_type='OPTIX'
p.get_devices()
for dev in p.devices:dev.use=dev.type=='OPTIX'
s.cycles.device='GPU'
s.cycles.samples=6
s.cycles.use_denoising=True
s.cycles.max_bounces=4
s.cycles.diffuse_bounces=1
s.cycles.glossy_bounces=1
s.cycles.transparent_max_bounces=6
s.render.resolution_percentage=100
s.render.image_settings.file_format='PNG'
s.view_settings.view_transform='AgX'
s.view_settings.look='AgX - Medium High Contrast'
s.view_settings.exposure=.18
s.render.film_transparent=False
s.world=B.data.worlds.new('Valley skylight')
s.world.use_nodes=True
world=s.world.node_tree.nodes.get('Background')
world.inputs[0].default_value=(.43,.64,.88,1)
world.inputs[1].default_value=.68
def col(n):
 c=B.data.collections.new(n);s.collection.children.link(c);return c
C=col('01 • Models')
def obj(n,d,pos=(0,0,0),rot=(0,0,0),scale=1,cc=None):
 o=B.data.objects.new(n,d);(cc or C).objects.link(o);o.location=pos;o.rotation_euler=rot;o.scale=(scale,)*3 if type(scale) in [float,int] else scale;return o
def geo(n,v,f,m=None,smooth=True):
 g=B.data.meshes.new(n);g.from_pydata(v,[],f);g.update()
 if smooth:g.polygons.foreach_set('use_smooth',np.ones(len(f),dtype=bool))
 if m:g.materials.append(m)
 return g
def node(t,k,x=0,y=0):
 a=t.nodes.new('ShaderNode'+k);a.location=(x,y);return a
def wire(t,a,b):t.links.new(a,b)
def mat(n,c=(.5,.5,.5),r=.68,metal=0):
 m=B.data.materials.new(n);m.use_nodes=True
 t=m.node_tree;b=t.nodes.get('Principled BSDF');b.inputs[0].default_value=(*c,1);b.inputs['Roughness'].default_value=r;b.inputs['Metallic'].default_value=metal
 return m
def render(n,w,h,samples=6):
 s.render.resolution_x=w;s.render.resolution_y=h;s.cycles.samples=samples;s.render.filepath=str(D/(n+'.png'));B.ops.render.render(write_still=True)
cam=obj('Azurewood | Camera',B.data.cameras.new('Landscape'))
cam.data.clip_end=1000
s.camera=cam
def sun(direction,power):
 a=obj('Golden hour',B.data.lights.new('Sun','SUN'));a.data.energy=power;a.data.color=(1,.8,.49);a.data.angle=.12;a.rotation_euler=Vector(direction).to_track_quat('Z','Y').to_euler();return a
models={}
mats={}
source=D.parent/'临时资产'/'03_生成模型'/'初版'
if not source.is_dir():
 source=D.parents[1]/'临时资产'/'03_生成模型'/'初版'
def read(key,prefix):
 path=next(source.glob(prefix+'*.glb'))
 raw=path.read_bytes();l=struct.unpack_from('<I',raw,12)[0];j=json.loads(raw[20:20+l]);data=memoryview(raw)[28+l:]
 def view(i):
  a=j['bufferViews'][i];k=a.get('byteOffset',0);return data[k:k+a['byteLength']]
 def acc(i):
  a=j['accessors'][i];return np.frombuffer(view(a['bufferView']),{5125:'<u4',5126:'<f4'}[a['componentType']]).copy()
 pr=j['meshes'][0]['primitives'][0];att=pr['attributes']
 f=acc(pr['indices']).reshape(-1,3)
 v=acc(att['POSITION']).reshape(-1,3)[:,[0,2,1]];v[:,1]*=-1
 uv=acc(att['TEXCOORD_0']).reshape(-1,2);uv[:,1]=1-uv[:,1]
 m=mat(key);mats[key]=m;t=m.node_tree;b=t.nodes.get('Principled BSDF')
 cache=D/'Sources';cache.mkdir(exist_ok=True);jpg=cache/(key+'.jpg');jpg.write_bytes(view(j['images'][0]['bufferView']));im=B.data.images.load(str(jpg));im.pack()
 tex=node(t,'TexImage',-850,250);tex.image=im;tex.name='Pigment';wire(t,tex.outputs[0],b.inputs[0])
 if key in ('Ancient','Bridge'):sets=[np.arange(len(f))]
 else:
  roots=list(range(len(v)));points={}
  for i,q in enumerate(np.rint(v*10000).astype(int)):roots[i]=points.setdefault(tuple(q),i)
  def root(i):
   while i!=roots[i]:roots[i]=roots[roots[i]];i=roots[i]
   return i
  for a,h,c in f.tolist():roots[root(a)]=root(h);roots[root(c)]=root(h)
  pieces={}
  for i,k in enumerate(f[:,0].tolist()):pieces.setdefault(root(k),[]).append(i)
  sets=sorted(pieces.values(),key=len,reverse=True)
  cnt={'Pine':5,'Isle':5,'Peak':6,'Boulder':7,'Bloom':3}[key]
  print(key,'clusters',list(map(len,sets[:13])),im.size[:],flush=True)
  centers=[v[f[x]].mean(axis=(0,1)) for x in sets[:cnt]]
  for x in sets[cnt:]:sets[np.linalg.norm(centers-v[f[x]].mean(axis=(0,1)),axis=1).argmin()].extend(x)
  sets=sets[:cnt]
 models[key]=[]
 for i,ix in enumerate(sets):
  ids,idx=np.unique(f[ix].ravel(),return_inverse=True);vs=v[ids];lo=vs.min(axis=0);hi=vs.max(axis=0);center=(lo+hi)/2;center[2]=lo[2]
  vs=(vs-center)/(hi[2]-lo[2]);g=geo(key+' %02d'%(i+1),vs.tolist(),idx.reshape(-1,3).tolist(),m)
  g.uv_layers.new().data.foreach_set('uv',uv[ids][idx].astype('f').ravel())
  models[key].append((g,vs.max(axis=0)-vs.min(axis=0)))
for k,n in [('Ancient','tree'),('Bridge','石头'),('Pine','树木'),('Isle','漂浮'),('Peak','montion'),('Boulder','stone'),('Bloom','flowe')]:read(k,n)
def place(k,i,p,h,angle=0,stretch=(1,1,1),name=None):
 g,sz=models[k][i%len(models[k])];return obj(name or g.name,g,p,(0,0,angle),tuple(h*x for x in stretch))

from mathutils import Quaternion
from mathutils.bvhtree import BVHTree
def cap(x):return min(1,max(0,x))
def lerp(a,b,u):return a+(b-a)*u
def fnoise(x,y,z=0):return noise.noise(Vector((x,y,z)),noise_basis='PERLIN_NEW')
def fb(x,y):return fnoise(x,y,1)+.45*fnoise(2.2*x,2.2*y,3)+.20*fnoise(5*x,5*y,2)
def emission(n,c,power):
 m=mat(n);b=m.node_tree.nodes.get('Principled BSDF');b.inputs['Emission Color'].default_value=(*c,1);b.inputs['Emission Strength'].default_value=power;return m
def rockmat(n,a,b,sz=.45,rough=.75,bump=.05):
 m=mat(n,r=rough);t=m.node_tree;l=t.nodes['Principled BSDF']
 tc=node(t,'NewGeometry',-920,180)
 nt=node(t,'TexNoise',-680,180);nt.inputs['Scale'].default_value=sz;nt.inputs['Detail'].default_value=5;wire(t,tc.outputs[0],nt.inputs[0])
 r=node(t,'ValToRGB',-420,200);wire(t,nt.outputs[0],r.inputs[0]);wire(t,r.outputs[0],l.inputs[0])
 for e,c,k in zip(r.color_ramp.elements,[a,b],[.22,.77]):e.color=(*c,1);e.position=k
 if bump:
  bm=node(t,'Bump',-250,-110);bm.inputs['Distance'].default_value=bump;bm.inputs['Strength'].default_value=.5;wire(t,nt.outputs[0],bm.inputs['Height']);wire(t,bm.outputs[0],l.inputs['Normal'])
 return m
def colorgeo(n,v,f,colors,m=None):
 g=geo(n,v,f,m);attr=g.color_attributes.new(name='Tint',type='FLOAT_COLOR',domain='POINT');attr.data.foreach_set('color',np.array(colors,dtype='f').ravel());return g
def tint(n,shine=.06):
 m=mat(n);t=m.node_tree;b=t.nodes['Principled BSDF'];a=node(t,'VertexColor',-510,300);a.layer_name='Tint';wire(t,a.outputs[0],b.inputs[0]);wire(t,a.outputs[0],b.inputs['Emission Color']);b.inputs['Emission Strength'].default_value=shine;return m
def path(n,ps,r,m,steps=3,cyclic=False):
 c=B.data.curves.new(n,'CURVE');c.dimensions='3D';c.resolution_u=steps;c.bevel_depth=r;c.bevel_resolution=2;c.use_fill_caps=True;sp=c.splines.new('BEZIER');sp.bezier_points.add(len(ps)-1);sp.use_cyclic_u=cyclic
 for b,p in zip(sp.bezier_points,ps):
  b.co=p[:3];b.handle_left_type=b.handle_right_type='AUTO';b.radius=p[3] if len(p)>3 else 1
 c.materials.append(m);return obj(n,c)
def solid(n,v,f,m,bevel=0):
 o=obj(n,geo(n,v,f,m,False))
 if bevel:
  md=o.modifiers.new('Worn edges','BEVEL');md.width=bevel;md.segments=2
 return o
def block(n,pos,dim,m,bevel=.03,a=0):
 x,y,z=[i/2 for i in dim];v=[(i*x,j*y,k*z) for k in [-1,1] for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]]
 f=[(0,3,2,1),(4,5,6,7)]+[(i,(i+1)%4,(i+1)%4+4,i+4) for i in range(4)]
 o=solid(n,v,f,m,bevel);o.location=pos;o.rotation_euler.z=a;return o
def ring(n,pos,rad,m,count=48,bevel=.02,ang=0):
 v=[(cos(i*tau/count+ang)*r,sin(i*tau/count+ang)*r,z) for z,r in rad for i in range(count)]
 f=[(i*count+j,i*count+(j+1)%count,(i+1)*count+(j+1)%count,(i+1)*count+j) for i in range(len(rad)-1) for j in range(count)];f.extend([tuple(reversed(range(count))),tuple(range(len(v)-count,len(v)))])
 o=solid(n,v,f,m,bevel);o.location=pos;return o
def quadstrip(n,rows,m,smooth=True):
 N=len(rows[0]);f=[(i*N+j,i*N+j+1,(i+1)*N+j+1,(i+1)*N+j) for i in range(len(rows)-1) for j in range(N-1)]
 return obj(n,geo(n,[v for row in rows for v in row],f,m,smooth))
cam.location=(0,-5,1.96);cam.rotation_euler=(pi/2-.043,0,0);cam.data.lens=22;cam.data.sensor_width=36
sun((-1,.64,.69),10.8)
world.inputs[1].default_value=.69
# hand-authored procedural sky, latitude and turbulent curtains
def sky():
 w,h=3072,1408
 x=np.linspace(-1.22,1.22,w,dtype='f')[None,:];z=np.linspace(-.28,.84,h,dtype='f')[:,None]
 def wave(x,level,seed):
  g=np.random.default_rng(seed).random(level+1)*2-1;t=x*level;a=np.floor(t).astype(int);k=t-a;k=k*k*(3-2*k);return g[a%level]*(1-k)+g[(a+1)%level]*k
 a=np.clip((z+.03)*4.38,0,1)**.73;glow=np.exp(-((x+.85)**2+(z-.22)**2)*9.2)
 sky=np.empty((h,w,4),'f');sky[:,:,3]=1
 for i,(bottom,top,warm) in enumerate(zip([.52,1.34,1.17],[.004,.064,.096],[1.81,1.56,.54])):
  sky[:,:,i]=bottom*(1-a)+top*a+glow*warm
 for k in range(3):
  x1=x+.036*np.sin(z*12+x*8+k*8)+.08*z*np.sin(x*7+k*7)
  edge=.13+.104*k+.086*np.sin(6*x1+3*k)+.056*np.sin(x1*13+k)+.024*np.cos(29*x1+3*k)+.018*wave(x1,18,22+k)+.006*wave(x1,40,42+k)
  dz=z-edge;intensity=np.exp(-np.maximum(-dz*74,dz*15.6))*(np.clip(.69+sum(wave(x1,num,num+k)*amp for num,amp in [(5,.44),(18,.25),(47,.17),(101,.11),(225,.06)]),.07,1.4))
  for i,gain in enumerate([.035,1.55,.614]):sky[:,:,i]+=intensity*gain
 gen=np.random.default_rng(77)
 for _ in range(4100):
  y,xp=gen.integers(344,h-2),gen.integers(1,w-2);sky[y,xp,:3]+=gen.random()**6*3.7
 im=B.data.images.new('Veil of jade',w,h,float_buffer=True);im.pixels.foreach_set(sky.ravel());im.pack()
 m=mat('Aurora | Sky');t=m.node_tree;b=t.nodes.get('Principled BSDF');t.nodes.remove(b);tex=node(t,'TexImage',-630,0);tex.image=im;l=node(t,'Emission',-250,0);wire(t,tex.outputs[0],l.inputs[0]);wire(t,l.outputs[0],t.nodes.get('Material Output').inputs[0])
 g=geo('Sky',[(x*396,391,2.23+y*396) for x,y in [(-1.22,-.28),(1.22,-.28),(1.22,.84),(-1.22,.84)]],[(0,1,2,3)],m)
 g.uv_layers.new().data.foreach_set('uv',np.array([0.,0.,1.,0.,1.,1.,0.,1.],'f'))
 o=obj('Northern veil',g);o.visible_shadow=False;o.visible_diffuse=False
sky()

grassmat=rockmat('Celadon turf',(.068,.147,.024),(.422,.628,.075),.62,.85,.17)
stone=rockmat('Blue limestone',(.095,.14,.147),(.43,.38,.28),.69,.91,.4)
marble=rockmat('Carved jade limestone',(.35,.42,.37),(.87,.85,.61),1.25)
gold=mat('Gilt inlay',(.93,.56,.12),.31,.58)
blue=mat('Verdigris',(.015,.135,.127),.45,.34)
rune=emission('Soul light',(.06,.92,1),6.4)
C=col('02 • Mountain ranges')
for i in range(35):
 x=U(-181,181);y=U(149,232);h=U(32,67)
 place('Peak',R.choice([0,1,3,4]),(x,y,-30),h,U(-.8,.8),(U(.72,1.27),.72,1))
for x,y,h,idx,stretch in [(-39.1,84,40.4,0,.87),(-55,72,35,1,.87),(-24,89,28,3,1),(-66,59,44,3,1),(52,73,34,0,.85),(69,85,44,1,1),(35,126,36,1,1),(-21,112,25,0,1),(-38,44,24,0,.7),(34,40,23,4,1)]:
 place('Peak',idx,(x,y,-16),h,U(-.32,.32),(stretch,.82,1))
C=col('03 • Floating gardens')
for i,(x,y,z,h,idx) in enumerate([(-23,89,17,8,3),(-12,87,8.8,9.2,1),(-4,132,12,5.8,4),(40,93,12,8,2),(59,94,23,8.7,0),(38,60,7,4.7,3),(-46,148,11,5,2)]):
 place('Isle',idx,(x,y,z),h,1.55+U(-.34,.34),(.85,.94,1))
C=col('04 • Cliffs and meadows')
plots=[]
def hill(n,x,y,z,rx,ry,roll,trees,bluffs=True):
 seed=U(1,91);N=132;K=45;v=[];f=[]
 def loc(a,r):
  fac=1+.075*sin(5*a+seed)+.035*sin(a*12+seed)+.036*sin(8*a-seed)+.03*sin(a*23)*r
  xx=x+cos(a)*rx*r*fac;yy=y+sin(a)*ry*r*fac
  zz=z+roll*(.65*fb(xx*.18,yy*.17)+.27*fb(xx*.73,yy*.71)+.1*fnoise(xx*2,yy*2)-.66*r*r-.62*r**8)
  return xx,yy,zz
 for j in range(K+1):
  for i in range(N):
   v.append(loc(i*tau/N,max(.0001,j/K)))
   a=i+j*N;b=(i+1)%N+j*N
   if j:f.append((a-N,a,b,b-N))
 g=geo(n,v,f,grassmat);obj(n,g);plots.append((g,n))
 cliff=[v[-N:]+[v[-N]]]
 for j in range(1,10):
  row=[]
  for i in range(N+1):
   a=i*tau/N;u,w,h=v[-N+i%N];r=1+.018*sin(a*38+seed)+.025*sin(j*.6+seed+a*27)+.13*(j/9)**2
   row.append((x+(u-x)*r,y+(w-y)*r,h-.12-roll*j*.28-(h+17)*(j/9)**2))
  cliff.append(row)
 quadstrip(n+' | Escarpment',cliff,stone,False)
 if bluffs:
  for i in range(int(rx*1.75)):
   a=U(-pi,.17);u,w,h=loc(a,U(.95,1.03));size=U(.11,.33)*rx
   place('Boulder',R.choice([0,1,2,4,5]),(u,w,h-size*U(.82,1.16)),size,U(0,tau),(.73,.7,1))
 for i in range(trees):
  a=U(-pi,pi);u,w,h=loc(a,U(.48,.94))
  if 1<u<17 and y>28 and abs(u-w*.168)<4:continue
  height=U(1.07,3.10);place('Pine',R.randrange(5),(u,w,h-.16),height,U(.65,2.26),(1.22,1.26,1))
 for i in range(trees*2):
  u,w,h=loc(U(0,tau),U(.53,.96));size=U(.31,1.78);place('Boulder',R.randrange(7),(u,w,h-.35*size),size,U(0,tau))
 return loc
hill('Sanctuary',15,94,6.2,34,20,3.1,27)
hill('High terrace',13.5,79,4.5,19,10,1.42,9)
hill('Emerald ridge',7,61,.22,20,13,2,17)
hill('Lower gardens',1,46,-2.25,17.9,12.8,1.08,12)
hill('Fir slope',-22,43,-1.4,10.3,12,2.4,18)
hill('Mist shore',31,52,-.84,14,17,2,19)
hill('West bank',-17,29,-3.05,10,9,1.79,11)
hill('East bank',21.45,23,-4.5,10.55,8.0,1.36,9)
hill('Cataract',-21,60,4.5,7,6,1.8,9)
hill('North headland',-17.85,17,-5,6.1,4.35,.83,3)
hill('Far cliffs',40,59,5.03,8,9,2.2,10)
C=col('05 • Overlook')
front=hill('Overlook',-1.76,-.63,.035,5.4,1.98,.24,0,False)
place('Boulder',0,(-2.89,.32,-.36),1.16,.2)
place('Boulder',2,(2.69,.57,-.56),.89,1.42)
place('Pine',0,(-7.16,-.18,-.65),6.12,1.74,(1.18,1.1,1))
for i in range(43):
 a=U(0,pi);x=U(-4.2,3.38);y=U(-2.1,1.1)
 if abs(x+.26)<1 and y<.7:continue
 size=U(.082,.37)
 place('Bloom',R.choice([0,1,2,2]),(x,y,-.052-max(0,abs(y)-1.13)*.13),size,U(.45,2.75))
for i in range(23):
 x=U(-3,2.7);y=U(-1.5,1.59)
 if abs(x+.26)<.8:continue
 h=U(.07,.37);place('Boulder',R.randrange(7),(x,y,-h*.55),h,U(0,tau))
C=col('06 • World tree')
place('Ancient',0,(16,99,4.27),40.26,.02,(1.28,.8,1))
C=col('07 • Bridge')
g,sz=models['Bridge'][0];print('Bridge profile',sz)
place('Bridge',0,(8.40,27.63,-8.22),5.71,1.061,(.73,1.1,1))

C=col('08 • Moonwell | Stonework')
def pillar(x,y,z,h,a=0):
 def pt(X,Y,Z):return (x+(X*cos(a)-Y*sin(a))*h,y+(X*sin(a)+Y*cos(a))*h,z+Z*h)
 ring('Lotus plinth',(x,y,z),[(h*k,h*r) for k,r in [(0,.185),(.042,.185),(.055,.151),(.084,.15),(.098,.128),(.124,.127),(.153,.105)]],marble,8,h*.004,a+pi/8)
 ring('Carved shaft',(x,y,z),[(h*k,h*r) for k,r in [(.11,.102),(.22,.106),(.72,.085),(.78,.099),(.92,.099),(.956,.077)]],marble,8,.004*h,a+pi/8)
 for k,r in [(.119,.123),(.781,.108),(.925,.107)]:
  ring('Bronze binding',(x,y,z+h*k),[(0,h*r),(.012*h,h*r)],gold,8,h*.002,a+pi/8)
 for k,r in [(.935,.103),(.969,.074)]:
  ring('Capstone',(x,y,z+h*k),[(0,h*r),(.022*h,h*r),(.041*h,h*r*.68)],marble,8,h*.003,a+pi/8)
 path('Jade inscription',[pt(X,-.1,Z) for X,Z in [(0,.72),(-.051,.628),(0,.548),(.051,.628),(0,.72),(0,.837)]],.007*h,blue)
 for k in range(3):
  path('Inlaid strokes',[pt(X,-.102,Z-k*.087) for X,Z in [(-.037,.513),(0,.476),(.037,.513)]],.006*h,rune if not k else gold)
 for k in (-1,1):block('Gilt fillet',pt(.076*k,-.068,.425),(.007*h,.009*h,.48*h),gold,.002*h,a)
def jewel(n,x,y,z,h,m):
 return ring(n,(x,y,z),[(0,.001),(.52*h,h*.175),(.67*h,h*.15),(h,.002)],m,6,.0)
ax,ay,az=13.5,76,5.12
ring('Moonwell | Stepped disk',(ax,ay,az),[(-2.46,8.92),(-.89,9.52),(-.82,10.75),(-.42,11.25),(-.41,10.8),(-.22,10.78),(-.21,10.22),(0,10.21)],marble,72,.07)
for r in [3.8,5,8.72,9.18,10.1]:
 path('Radial inlay',[(ax+r*cos(i*pi/16),ay+r*sin(i*pi/16),az+.043) for i in range(32)],.062,rune if r==3.8 else gold,3,True)
for i in range(14):
 a=(i+.5)*tau/14
 if sin(a)<-.56:continue
 pillar(ax+9*cos(a),ay+9*sin(a),az,U(4.4,5.73),a+1.57)
ring('Floating seed base',(ax,ay,az),[(0,2.4),(.45,2.4),(.5,1.7),(.8,1.7),(1,1.2)],blue)
jewel('Seed of light',ax,ay,az+1.34,4.78,rune)
for sign in [-1,1]:
 path('Celestial halo',[(ax,ay,az+.86),(ax+sign*1.71,ay,az+4),(ax,ay,az+6.96)],.081,rune)
path('Meridian',[(ax,ay,az+1),(ax,ay,az+9),(ax,ay,az+21,.03)],.07,rune)
for i in range(120):
 a=U(0,tau);r=U(.7,3.75);jewel('Motes',ax+r*cos(a),ay+r*sin(a),az+U(.25,6.34),U(.07,.32),rune)
o=obj('Blue heart',B.data.lights.new('Blue heart','POINT'),(ax,ay-1,az+3.6));o.data.energy=3100;o.data.color=(.04,.83,1);o.data.shadow_soft_size=2.7
for j in range(78):
 t=j/77;x=6.1+7.4*t+.91*sin(6.28*t);y=42.5+23.74*t;z=-2.27+7.34*t
 block('Pilgrim stair',(x,y,z-.22),(4.02,.49,.49),marble,.043,-.20-.16*cos(t*tau))
 if j%5==0:
  for sign in [-1,1]:block('Curb',(x+sign*2,y,z-.02),(.39,1.78,.48),marble,.042,-.22)
C=col('08a • Runestone')
pillar(-10,36,-4.1,7.14,-.17)
C=col('08b • Outlying markers')
pillar(16.7,23,-5.14,5.91,.3)
pillar(14.1,24.8,-5.18,4.01,-.14)
pillar(-7.4,43,-3.7,4.53,.23)

C=col('09 • Falls | Jade river')
water=rockmat('River',(.012,.105,.154),(.037,.65,.58),.49,.21,.18)
b=water.node_tree.nodes['Principled BSDF'];b.inputs['Metallic'].default_value=.27;b.inputs['Emission Color'].default_value=(.006,.276,.271,1);b.inputs['Emission Strength'].default_value=.47
foam=emission('Foam',(.56,.89,1),.66)
fall=rockmat('Glacial silk',(.017,.364,.53),(.57,.86,1),.86,.26,.05)
b=fall.node_tree.nodes['Principled BSDF'];b.inputs['Emission Color'].default_value=(.08,.4,.44,1);b.inputs['Emission Strength'].default_value=.63
obj('River',geo('River',[(-96,-20,-6.98),(96,-20,-6.98),(96,87,-6.98),(-96,87,-6.98)],[(0,1,2,3)],water))
def falls(x,y,z,width):
 def pt(u,t):
  return (x+u*width+.08*sin(8*t+u)+.14*sin(16*u)*t,y-1.45*t-.88*t*t-.47*cos(u*6)+.14*sin(u*21),z-(z+7.12)*t*t+.083*sin(14*u+t*7)-.06*t)
 quadstrip('Cascade',[[pt(u/43-.5,t/24) for u in range(44)] for t in range(25)],fall)
 for j in range(28):
  u=U(-.5,.5);ps=[]
  for k in range(8):
   X,Y,Z=pt(u,k/7);ps.append((X,Y-.035,Z+.04,U(.31,1)))
  path('Spray',ps,U(.003,.017),foam)
 for j in range(19):
  r=U(.1,width*.68);a=U(0,tau);path('Ripples',[(x+r*cos(a+t*.21),y-1.8+r*.63*sin(a+t*.21),-6.95) for t in range(7)],U(.009,.048),foam)
falls(-21,54,3.06,2.26);falls(-11.3,19.25,-4.47,3.62);falls(39,50,3.43,2.5);falls(5.84,31.68,-5.1,3.26);falls(13.54,15.73,-5.87,1.32)

C=col('10 • Stratified outcrops')
shale=rockmat('Sunlit granite',(.145,.157,.113),(.64,.54,.34),3.4,.82,.087)
slate=rockmat('Clay schist',(.128,.145,.14),(.394,.335,.214),2,.83,.13)
moss=rockmat('Damp moss',(.065,.115,.015),(.31,.43,.018),4.5,.88,.075)
slabs=[];G=None
def slab(x,y,z,rx,ry,h,ang,material=shale,tilt=.06,turf=False):
 N=R.choice([7,8,9,10]);v=[];f=[]
 skew=U(-tilt,tilt);skew2=U(-tilt,tilt);offs=U(.07,.17)
 poly=[]
 for i in range(N):
  a=i*tau/N+U(-.105,.105)
  u,w=cos(a),sin(a)
  poly.append((math.copysign(abs(u)**.72,u)*rx*U(.83,1.06),math.copysign(abs(w)**.72,w)*ry*U(.84,1.09)))
 for rad,k in [(.97,-1),(1,-.79),(1,-offs),(.92,-.045),(.68,0),(.19,.013)]:
  for dx,dy in poly:
   u=dx*rad+rx*k*offs;w=dy*rad
   v.append((x+u*cos(ang)-w*sin(ang),y+u*sin(ang)+w*cos(ang),z+h*(k+U(-.028,.028))+u*skew+w*skew2))
 for j in range(5):
  for i in range(N):
   a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N))
 f.extend([tuple(reversed(range(N))),tuple(range(5*N,6*N))])
 g=geo('Bedded sandstone',v,f,material,False);g.materials.append(moss);g.materials.append(slate)
 for face in g.polygons:
  if face.index<N:face.material_index=2
  if turf and 3*N<=face.index and face.index!=5*N:face.material_index=1
 o=obj('Stone | ledge',g)
 if rx<1.5:
  mod=o.modifiers.new('Chipped edge','BEVEL');mod.width=min(.018,rx*.043,h*.076);mod.segments=2
 slabs.append(g)
 return o
# fractured strata along cliff contours
for g,n in plots:
 if n=='Overlook':continue
 for j in range(19):
  p=g.vertices[132*45+R.randrange(70,132)].co
  x,y,z=p
  if y<28 and x<0 and x>-6:continue
  w=U(.92,2.67);a=U(-.63,.63);count=R.randrange(2,5);z+=U(-.72,.39)
  for k in range(count):
   h=U(.33,.92)*w
   slab(x,y,z,w,U(.58,.96)*w,h*1.18,a,R.choice([slate,stone,stone,shale]),.2,k==0 and R.random()<.54)
   x+=U(-.32,.32);y-=U(-.19,.38);w*=U(.86,1.09);z-=h
for x,y,z,w in [(3.69,34.5,-4.36,3.38),(12.3,25.2,-4.42,2.6),(-11.1,21.56,-4.65,3.4),(14.42,18.21,-5.69,2.1),(-8.5,32.1,-4.64,3.27)]:
 for i in range(4):slab(x+i*.21,y-i*.16,z-i*1.12,w*(1.04**i),2.26,1.29,.24,slate,.045,i==0)
# foreground terrace
C=col('10a • Split terrace')
slab(-.39,0,.164,.714,.507,.37,.082,shale,.012)
slab(-.44,0,.073,.815,.59,.379,.085,slate,.033)
for x,y,z,rx,ry,a in [(.59,.14,.128,.55,.433,.22),(-1.36,-.28,.091,.51,.35,.14),(-.2,-.678,.072,.448,.233,.28),(.79,-.46,.072,.342,.29,.23),(1.57,.31,.016,.69,.42,.22),(-1.78,.63,.081,.67,.56,-.33),(-.56,.96,.04,.92,.38,.04),(.74,.81,-.023,.48,.26,.21),(-1.72,-.91,.019,.58,.27,.05)]:
 slab(x,y,z,rx,ry,.27,a,shale,.077)
C=col('10b • Gravel and wavelets')
for i in range(57):
 a=U(-pi,pi);x=-.22+cos(a)*U(.88,3.15);y=sin(a)*U(.88,1.54)
 w=U(.071,.25);slab(x,y,U(-.035,.071),w,w*U(.43,.93),U(.11,.22),U(0,3),R.choice([slate,shale]),.16,R.random()<.3)
# droplets and ripples
for i in range(197):
 x=U(-14,15);y=U(9,37);a=U(0,5.87);r=U(.09,1.56)
 path('Wavelet',[(x+r*cos(a+t*.23),y+.68*r*sin(a+t*.23),-6.965) for t in range(R.randrange(3,8))],U(.003,.018),foam,2)
for i in range(7):
 a=U(0,tau);jewel('Sprouting crystal',-2.98+U(-.22,.27),-.45+U(-.12,.22),-.048,U(.11,.42),rune).rotation_euler.y=U(-.42,.42)

C=col('11 • Silver grass | Wild daisies')
leafm=tint('Sun through grass',.129)
def softnorm(g,up):
 g.normals_split_custom_set_from_vertices([(0,0,1)]*len(g.vertices))
def meadow(g,n):
 near=n=='Overlook';vec=[];ff=[];cc=[]
 p=np.empty(len(g.vertices)*3,'f');g.vertices.foreach_get('co',p);p=p.reshape(-1,3)
 g.calc_loop_triangles()
 faces=np.empty(len(g.loop_triangles)*3,np.int32);g.loop_triangles.foreach_get('vertices',faces);a,b,c=p[faces.reshape(-1,3)].transpose(1,0,2)
 weight=np.abs(np.cross(b-a,c-a)[:,2]);count=int(min(weight.sum()*(940 if near else 38),60000 if near else 13500));rng=np.random.default_rng(len(n)*57+24)
 idx=rng.choice(len(a),size=count,p=weight/weight.sum());u,v=rng.random((2,count,1));u,v=np.where(u+v>1,1-u,u),np.where(u+v>1,1-v,v)
 ps=a[idx]+(b[idx]-a[idx])*u+(c[idx]-a[idx])*v
 for x,y,z in ps.tolist():
  if near and (abs(x)>(5+y)*.88 or y< -2.17):continue
  if not near and (abs(x)>(5+y)*.85 or y>80):continue
  if not near and abs(x-.16*y+.3*sin(y*.34))<1.82:continue
  tufts=cap(.56+.74*fnoise(x*1.6,y*1.7))
  if near:
   dist=sqrt(((x+.36)/1.44)**2+((y+.09)/.77)**2)
   if dist<.83:continue
   tufts*=cap((dist-.73)*3.2)
  h=U(.066,.221) if near else U(.094,.34)
  h*=.45+.62*tufts
  ang=U(-1.28,1.28);bend=(.4+.55*fnoise(x*1.38,y,.5)+U(.04,.36))*h
  w=h*(U(.023,.063) if near else U(.071,.172))
  dx=w*cos(ang);dy=w*sin(ang)
  q=U(.51,1.13);red=(.19+.18*tufts)*q;green=(.376+.24*tufts)*q;blue=.045*q
  k=len(vec)
  vec.extend([(x-dx,y-dy,z-.016),(x+dx,y+dy,z-.016),(x+.68*dx-.35*bend,y+.68*dy,z+h*.59),(x-.68*dx-.35*bend,y-.68*dy,z+h*.59),(x-bend,y+U(-.18,.18)*h,z+h)])
  ff.extend([(k,k+1,k+2,k+3),(k+3,k+2,k+4)])
  cc.extend([(.048*q,.117*q,.015,1)]*2+[(red*.65,green*.78,blue,1)]*2+[(red*1.31,green*1.21,blue*1.97,1)])
 if vec:
  m=colorgeo('Bent blades | '+n,vec,ff,cc,leafm);softnorm(m,1);obj(n+' | fine grass',m)
for plot,name in plots:meadow(plot,name)
# tiny low-poly blossom clusters on the ledge
def flowers():
 v=[];f=[];cs=[]
 for i in range(76):
  x=U(-3.52,3.21);y=U(-1.47,1.48)
  if ((x+.33)/1.56)**2+((y+.14)/.96)**2<1:continue
  color=R.choice([(.94,.97,.81,1),(.94,.97,.81,1),(.23,.59,1,1),(.97,.69,.13,1)])
  for j in range(R.randrange(2,6)):
   X=x+U(-.22,.22);Y=y+U(-.17,.17);Z=U(.106,.252)-.06*max(0,abs(X)-2);r=U(.012,.041)
   k=len(v);v.extend([(X-.004,Y,-.14),(X+.004,Y,-.14),(X-.05,Y,Z)]);f.append((k,k+1,k+2));cs.extend([(.079,.22,.022,1)]*3)
   X-=.05
   for a in np.arange(5)*tau/5:
    k=len(v)
    for ang,d,hit in [(a-.42,.35,0),(a-.42,.76,.24),(a,1,.29),(a+.42,.76,.24),(a+.42,.35,0)]:
     v.append((X+r*d*cos(ang),Y+r*d*.73*sin(ang)-r*.5*hit,Z+r*(d*.78*sin(ang)+hit)))
    f.append(tuple(range(k,k+5)));cs.extend([color]*5)
   k=len(v);v.extend([(X+r*.36*cos(a),Y+r*.27*sin(a),Z+r*.31*sin(a)) for a in np.arange(6)*tau/6]);f.append(tuple(range(k,k+6)));cs.extend([(1,.52,.011,1)]*6)
 obj('Star flowers',colorgeo('Star flowers',v,f,cs,leafm))
flowers()

C=col('12 • Wanderer | Scale figure')
cloth=mat('Embroidered silk',(.868,.808,.601),.69);sash=mat('Ocean thread',(.008,.233,.19),.42);boots=mat('Boot leather',(.054,.024,.018));hair=mat('Black tea',(.022,.011,.009),.52)
skin=mat('Honey',(.63,.337,.17))
O=Vector((-.426,-.073,.098))
def robe(n,loops,m,fold=0,N=40,phase=0):
 v=[];f=[]
 for k,(x,y,z,rx,ry) in enumerate(loops):
  for i in range(N):
   a=i*tau/N;w=fold*(sin(7*a+phase+.32*k)+.46*cos(12*a+phase));r=1+w
   v.append((x+rx*r*cos(a),y+ry*r*sin(a),z+fold*ry*sin(4*a)))
   if k:
    j=k*N+i;b=k*N+(i+1)%N;f.append((j-N,b-N,b,j))
 f.extend([tuple(reversed(range(N))),tuple(range(len(v)-N,len(v)))])
 return obj(n,geo(n,v,f,m),O)
def flow(n,ps,r,m):
 o=path(n,ps,r,m,5);o.location=O;return o
for j in [-1,1]:
 x=.308*j;d=.092 if j==1 else -.036
 robe('Boot',[(x,d,.005,.103,.157),(x,d,.033,.11,.183),(x,d,.107,.099,.151),(x*.94,d-.044,.175,.078,.092),(x*.85,d-.036,.336,.094,.094),(x*.81,d-.03,.364,.083,.086)],boots,.032)
 for z in [.173,.287,.332]:robe('Boot binding',[(x*(1-z*.54),d-.036,z,.104,.112),(x*(1-z*.54),d-.036,z+.024,.105,.114)],gold if z!=.29 else sash)
 robe('Trouser',[(x*.8,d-.03,.34,.079,.089),(x*.84,d-.039,.412,.114,.12),(x*.74,d,.573,.135,.138),(x*.43,0,.982,.132,.146)],cloth,.075)
 robe('Sleeve',[(j*.345,-.056,.898,.057,.062),(j*.369,-.051,.995,.072,.065),(j*.407,-.022,1.065,.118,.105),(j*.375,.01,1.134,.109,.118),(j*.248,.02,1.408,.131,.131),(j*.208,.011,1.497,.085,.102),(j*.177,0,1.523,.031,.047)],cloth,.06)
 for z,r,colr in [(.848,.076,gold),(.867,.095,boots),(.945,.11,gold),(.975,.118,sash)]:
  robe('Cuff',[(j*.353,-.049,z,r,r),(j*.37,-.049,z+(.082 if colr==boots else .027),r+.006,r+.006)],colr)
 robe('Hand',[(j*.341,-.04,.743,.042,.046),(j*.341,-.04,.793,.063,.063),(j*.341,-.04,.87,.054,.057)],skin)
robe('Gown',[(-.14,-.079,.414,.425,.26),(-.12,-.062,.486,.399,.265),(-.047,-.042,.76,.287,.205),(0,0,1.081,.187,.143),(0,0,1.18,.18,.14),(0,0,1.387,.274,.164),(0,0,1.483,.242,.136),(0,0,1.57,.098,.086)],cloth,.039)
robe('Hem',[(-.14,-.079,.413,.431,.269),(-.122,-.062,.465,.409,.275)],sash,.04)
robe('Belt',[(0,0,1.032,.212,.164),(0,0,1.092,.201,.162),(0,0,1.167,.202,.154)],sash,.031)
for z in (1.032,1.154):robe('Braid',[(0,0,z,.208,.17),(0,0,z+.014,.211,.169)],gold)
robe('Collar',[(0,0,1.512,.155,.143),(0,0,1.606,.123,.115)],sash)
for j in (-1,1):
 flow('Silk',[(j*.155,-.084,1.527),(j*.07,-.164,1.451),(0,-.176,1.381)],.032,sash)
 flow('Trim',[(j*.17,-.084,1.516),(j*.09,-.166,1.427),(0,-.18,1.345)],.006,gold)
robe('Head',[(0,.034,1.538,.078,.084),(0,.046,1.631,.122,.119),(0,.028,1.793,.102,.128)],skin)
robe('Hair',[(0,-.017,1.556,.102,.104),(0,-.024,1.643,.136,.133),(0,-.013,1.768,.147,.147),(0,0,1.848,.113,.114),(0,0,1.882,.051,.058)],hair,.024)
flow('Tie',[(-.035,-.14,1.823),(-.052,-.172,1.893)],.071,gold)
for i in range(14):
 f=i/14
 flow('Ponytail',[(-.021,-.074,1.802,.79),(-.084+f*.051,-.202,1.894,.78),(-.165+f*.098,-.232,1.836,1),(-.24+f*.109,-.249,1.64,.94),(-.367+f*.144,-.207,1.486,.85),(-.531+f*.194,-.16,1.435+.051*sin(i),.35),(-.723+.24*f,-.125,1.349+.173*sin(i*2.7),.018)],U(.021,.056),hair)
for j in range(3):
 rows=[]
 for i in range(22):
  t=i/21;X=-.044-(.54+j*.115)*t*t-.117*sin(t*3.14)+.021*j;Y=-.193-.243*t-.028*sin(t*7+j)*t-.037*j*t;Z=1.055-.81*t+.237*t*t+j*.012+sin(t*10+j)*t*.036;w=(.032+.04*(j==1))*(.52+.93*t)
  rows.append([(X+r*w,Y+.02*sin(r*1.37+t*6),Z-r*t*w*.88) for r in [-1,0,1]])
 o=quadstrip('Flying sash',rows,cloth if j==1 else sash);o.location=O
 flow('Thread',[(*r[0],) for r in rows[::2]],.006,gold)
blade=mat('Jade blade',(.24,.72,.78),.19,.65)
flow('Sword grip',[(.225,-.04,.975),(.41,-.038,.687)],.026,boots)
flow('Guard',[(.309,-.04,.646),(.458,-.04,.754)],.023,gold)
flow('Blade',[(.383,-.042,.704),(.635,-.047,.335,.78),(.796,-.036,.093,.01)],.026,blade)
flow('Edge',[(.394,-.064,.699),(.654,-.061,.32,.82),(.797,-.044,.092,.05)],.004,rune)

for i in range(15):
 t=i/15;flow('Windblown hair',[(-.054,-.19,1.89,.84),(-.168+.12*t,-.24,1.833),(-.267+.11*t,-.291,1.57+sin(i)*.074),(-.5+.08*t,-.2,1.47+.104*cos(i),.58),(-.695+.23*t,-.21,1.41+.21*cos(i*.73),.01)],U(.002,.012),hair)
for j in (-1,1):
 flow('Gold collar',[(-.05,-.156,1.494),(.001,-.186,1.41),(j*.19,-.104,1.51)],.009,gold)
 flow('Belt knot',[(0,-.221,1.129),(.058*j,-.229,1.079),(0,-.245,1.03)],.017,gold)
for j in (-1,1):
 flow('Sleeve trim',[(.201*j,-.091,1.49),(.266*j,-.128,1.394),(.318*j,-.079,1.352)],.008,gold)
 flow('Inner band',[(.185*j,-.071,1.495),(.25*j,-.125,1.393),(.32*j,-.085,1.316)],.005,sash)
 flow('Flourish',[(.017*j,-.208,1.09),(.081*j,-.172,1.099),(.152*j,-.123,1.076)],.009,gold)
for o in C.objects:
 if o.type in {'MESH','CURVE'}:o.scale=(1.112,)*3

C=col('13 • Mountain pass')
# curved tiled lintel
roof=mat('Patinated tile',(.037,.081,.093),.32,.15)
gx,gy,gz=14.69,40.81,-4.65
for a in [-1,1]:
 x=gx+2.61*a
 ring('Pier base',(x,gy,gz),[(-1.3,1.03),(.4,1.03),(.65,.83),(.92,.82),(1,.70)],marble,4,.07,pi/4)
 block('Gate upright',(x,gy,gz+3.02),(.91,1.04,4.92),marble,.069)
 for z0 in [1,4.76,5.12,5.68]:
  block('Cornice',(x,gy,gz+z0),(1.47,1.33,.27),blue if z0==4.76 else marble,.038)
 block('Stone corbel',(x,gy,gz+5.88),(1.85,1.65,.32),marble,.095)
 block('Detail strip',(x,gy-.529,gz+2.98),(.064,.039,2.68),gold,.01)
block('Gate beam',(gx,gy,gz+5.33),(7.57,.9,.64),marble,.08)
block('Lintel',(gx,gy,gz+6),(8.42,1.17,.29),gold,.045)
block('Emerald plaque',(gx,gy-.53,gz+5.41),(1.64,.14,.94),blue,.055)
block('Tablet',(gx,gy-.621,gz+5.43),(.38,.065,.38),gold,.035).rotation_euler.y=.7854
for j in [-1,1]:
 def tile(i,k):
  u=i/16;v=k/7
  return (gx+u*(3.45+1.27*v),gy+v*1.39*j,gz+6.21+1.03*(1-v)**2+.83*abs(u)**4*(.5+.51*v))
 quadstrip('Sweeping eave',[[tile(i,k) for i in range(-16,17)] for k in range(8)],roof)
 for i in range(-16,17):path('Tile edge',[tile(i,k) for k in range(8)],.06,roof)
 path('Eave trim',[tile(i,7) for i in range(-16,17)],.086,gold)
 for i in (-16,16):
  a,b,c=tile(i,7);path('Roof finial',[tile(i,4),tile(i,7),(a+i*.029,b+.32*j,c+.62,.03)],.11,gold)
path('Crest',[tile(i,0) for i in range(-16,17)],.158,roof)
C=col("13b • Stepping stones")
# strengthen footing of disk
for i in range(20):
 a=pi+i*pi/19
 if abs(cos(a))<.195:continue
 slab(ax+9.49*cos(a),ay+9.48*sin(a),U(3.71,4.23),U(1.3,2.05),1.86,U(2.16,3.32),a,stone,.086,True)
for i in range(11):
 k=i/10
 slab(-12.5+2.9*k,20.76,k*.39-4.84,.81,1.17,2.9,k,stone,.16,i==0)
# tops of falls
for x,y,z,w in [(5.84,31.68,-5.1,3.26),(-11.3,19.25,-4.47,3.62),(13.54,15.73,-5.87,1.32),(-21,54,3.06,2.26),(39,50,3.43,2.5)]:
 quadstrip('Stream lip',[[(x+w*(u/24-.5),y-.47*cos((u/24-.5)*6)+.14*sin((u/24-.5)*21)+t,z+.062+.083*sin(14*(u/24-.5))) for u in range(25)] for t in (0,1.2,3.5)],water)
 for j in [-1,1]:
  for k in range(4):
   h=U(.33,1.22)
   place('Boulder',R.randrange(7),(x+j*(.48*w+U(.08,.39)),y+U(-.24,.88),z-h*.68),h,U(0,tau))

C=col('14 • Wild canopy')
bark=rockmat('Honey bark',(.066,.036,.021),(.29,.171,.072),4,.87,.08)
leaf=tint('Luminous foliage',.123)
def leaves(n,sites):
 v=[];f=[];colors=[]
 for x,y,z,L,heading,bright in sites:
  rad=.325*L
  dx,dy=cos(heading)*L,sin(heading)*L
  dr=U(-.82,.49)*L;b=U(-.29,.29)*L
  q=len(v)
  v.extend([(x,y,z),(x+.45*dx-.26*dy,y+.45*dy+.26*dx,z+dr*.45+b),(x+dx,y+dy,z+dr),(x+.45*dx+.26*dy,y+.45*dy-.26*dx,z+dr*.45-b),(x+.5*dx,y+.5*dy,z+dr*.5+.16*L)])
  f.extend([(q,q+4,q+1),(q+1,q+4,q+2),(q+2,q+4,q+3),(q+3,q+4,q)])
  green=U(.24,.56)*bright;red=U(.26,.78)*green
  for t in [.49,.91,1.34,.96,1.13]:colors.append((red*t,green*t,.026*t,1))
 g=colorgeo(n,v,f,colors,leaf);obj(n,g)
sites=[]
path('Bower',[(-6.1,1,-.62,1.2),(-5.39,.29,1.28),(-4.58,.12,2.86,.73),(-3.77,.18,3.69,.55),(-2.81,.49,4.02,.36),(-1.91,.48,4.39,.08)],.308,bark,6)
for j in range(15):
 u=j/15;x=-4.52+2.7*u;y=.32;z=2.97+1.38*sqrt(u)
 target=Vector((x+U(.33,.93),y+U(-.56,.5),z+U(-.47,.37)))
 middle=Vector((x+.23,y+U(-.23,.23),z+U(-.08,.31)))
 path('Twig',[(x,y,z),(*middle,.6),(*target,.09)],U(.024,.068),bark,4)
 for i in range(4):
  u=U(.04,.94)
  begin=middle.lerp(target,u)
  dest=begin+Vector((U(-.23,.39),U(-.33,.33),U(-.24,.23)))
  path('Branchlet',[(*begin,1),(*dest,.16)],.017,bark)
  for k in range(14):
   a=tau*k/14;p=begin.lerp(dest,U(.26,1.19))
   sites.append((*p,U(.106,.257),a,U(.86,1.72)))
leaves('Sun kissed canopy',sites)
# Add a broken rim to the central tree crown, following actual mesh normals
B.context.view_layer.update()
tr=next(o for o in s.objects if o.name.startswith('Ancient'))
sites=[]
for pt in tr.data.vertices:
 v=tr.matrix_world@pt.co
 if v.z<31.4 or pt.normal.z<-.28 or v.y>104 or R.random()>.53:continue
 scale=U(.38,1.11)
 for j in range(6):
  sites.append((v.x+U(-.3,.3),v.y+U(-.36,.36),v.z+U(-.22,.39),scale*U(.59,1.16),U(0,tau),U(.54,1.08)))
leaves('Boughs | emerald crown',sites)
for i in range(21):
 a=U(-pi,-.06);x=16+U(7,29)*cos(a);y=97+U(6,16)*sin(a)
 if abs(x-14)<4:continue
 path('Buttress root',[(16+3*cos(a),98+4*sin(a),19,1),(16+(x-16)*.52,98+(y-98)*.49,12,.75),(x,y,5.25,.33),(x+2*cos(a),y-2,3,.04)],U(.43,1.07),bark)
for i in range(62):
 a=U(-3.14,3.14);x=16+U(5,24)*cos(a);z=U(9.44,33);y=U(82,91)
 jewel('Pollen',x,y,z,U(.046,.19),rune)
# pools of warm light and skylight
def keylight(n,pos,dest,power,size,color):
 light=obj(n,B.data.lights.new(n,'AREA'),pos);light.data.shape='DISK';light.data.size=size;light.data.energy=power;light.data.color=color;light.rotation_euler=(Vector(dest)-Vector(pos)).to_track_quat('-Z','Y').to_euler()
keylight('Golden rim',(-3.6,-.4,3.12),(-.8,.16,.7),242,1.51,(1,.67,.27))
keylight('Edge of canopy',(-11,91,36),(9,96,23),9930,18,(1,.79,.25))
keylight('Aureole',(13,84,19),(15,98,24),1860,17,(1,.71,.22))
keylight('Sky reflection',(1,-4,3),(0,0,1.1),54,4,(.52,.82,1))
# miniature stones / dry plates
for j in range(46):
 x=U(-2.38,2.5);y=U(-1.33,.12)
 if ((x+.35)/.94)**2+(y/.65)**2<1:continue
 r=U(.028,.099);place('Boulder',R.choice([0,1,2,3]),(x,y,U(-.012,.029)),r,U(0,tau),(1.25,.9,.86))

for o in B.data.collections['12 • Wanderer | Scale figure'].objects:o.location.z+=.071
C=col('15 • Sandstone benches')
for x,y,z,span,turn in [(1.96,.538,-.055,.61,.08),(-1.87,.782,.201,.58,.39),(-1.78,-.67,.085,.37,.21),(1.54,-.49,.103,.427,-.04),(2.668,-.208,.162,.588,.18),(1.29,-1.17,.062,.34,-.26),(-1.065,-.883,.079,.341,.24)]:
 for i in range(3):
  slab(x+U(-.05,.05),y-i*span*.071,z-span*i*.154,span*(1+.045*i),span*U(.46,.58),span*U(.173,.26),turn+U(-.06,.06),shale if i!=1 else slate,.052,i==2)
# weathered ledge study
C=col('15a • Ridge module')
for x,y,z,w in [(11.62,19.15,-4.45,1.86),(12.44,18.44,-4.91,1.91),(12.82,17.95,-5.08,1.02)]:
 for i in range(5):
  slab(x+U(-.35,.12),y-i*.131,z-.65*i,w*U(.88,1.22),U(.75,1.54),U(.782,.943),U(-.45,.26),stone if i%2==0 else slate,.078,i==0)
C=col('16 • Cascades')
# rocks of the main plunge pool
for x,y,z,w in [(5.84,31.68,-5.1,3.26),(-11.3,19.25,-4.47,3.62),(13.54,15.73,-5.87,1.32)]:
 for i in range(19):
  a=U(0,tau);r=U(.42,1.03)
  if sin(a)<0 and abs(cos(a))<.62:continue
  h=U(.73,1.53)
  place('Boulder',R.choice([0,2,4,6]),(x+w*r*cos(a),y+.66*sin(a),z-h*.58),h,a)
 for i in range(35):
  a=U(0,tau);r=U(.22,w*.76)
  px=x+r*cos(a);py=y-1.78+r*.6*sin(a)
  path('Foamburst',[(px,py,-7.06),(px-.21,py-.11,-6.87+U(-.04,.11)),(px-.47,py-.3,-7.05)],U(.053,.137),foam,2)
# small windswept trees on the ledges
C=col('17 • Ridge trees')
B.context.view_layer.update()
for o in list(B.data.collections['02 • Mountain ranges'].objects):
 if o.location.y>116:continue
 verts=[v for v in o.data.vertices if v.normal.z>.62 and v.co.z>.48]
 if not verts:continue
 for j in range(17):
  vert=R.choice(verts);v=o.matrix_world@vert.co
  if v.z<3:continue
  h=U(.7,2.52);place('Pine',R.choice([0,1,3]),(v.x,v.y,v.z-.21*h),h,U(.72,1.8),(1.35,1.28,.91))
# scatter falling leaves and sunflecks
wind=[]
for j in range(80):
 x=U(-9,9);y=U(4,18);z=U(-.62,6.6)
 if abs(x)<1:continue
 wind.append((x,y,z,U(.072,.163),U(0,tau),U(1.16,2.94)))
leaves('Drifting leaves',wind)

C=col('19 • Watercourse')
for x,y,z,r in [(1.46,31.27,-4.44,2.71),(1.36,33.23,-4.18,2.69),(6.12,34.16,-4.93,2.81),(8.19,33.38,-4.81,1.29),(14.71,22.36,-4.92,2.3)]:
 for j in range(5):
  slab(x+U(-.3,.31),y+U(-.15,.13),z-.784*j,r*U(.88,1.18),2.11,1,.11,stone,.064,j==0)
for x,y in [(gx+2.61,gy),(gx-2.61,gy)]:
 for j in range(4):
  slab(x,y,-4.01-j*.89,1.78,1.61,1.29,.2*j,slate,.04,j==0)
for i in range(18):
 h=U(.86,2.73);place('Boulder',i,(U(-1.1,2.81),U(28.76,30.41),-7.96),h,U(0,tau))
for i in range(11):
 x=U(7.76,13.61)
 h=U(.88,2.33);place('Boulder',i,(x,U(30.82,32.5),-7.96),h,U(0,tau))
# ledge cracks and little drifts of cover
for i in range(145):
 x=U(-3.12,3.04);y=U(-1.59,1.58)
 if abs(x+.44)<1.15:continue
 h=U(.05,.242);place('Bloom',R.choice([1,1,2]),(x,y,-.074),h,U(0,3.09))
for i in range(23):
 r=U(.071,.29);x=R.choice([-1,1])*U(1.06,3.23);y=U(-1.53,1.42)
 place('Boulder',R.randrange(7),(x,y,U(-.069,-.01)),r,U(0,tau))
# Trim understory against the ledges
import bmesh
allpts=[];polygons=[]
for group in B.data.collections:
 if not group.name.startswith(('10a','10b','15 •')):continue
 for o in group.objects:
  if not o.name.startswith('Stone | ledge'):continue
  mesh=o.data;start=len(allpts)
  allpts.extend([v.co.copy() for v in mesh.vertices])
  polygons.extend([[start+k for k in face.vertices] for face in mesh.polygons])
outcrop=BVHTree.FromPolygons(allpts,polygons)
def rim(x,y):
 hit=outcrop.ray_cast((x,y,1),(0,0,-1))[0]
 return hit.z if hit else -10
def trim(g,stride):
 cuts=[]
 for i in range(0,len(g.vertices),stride):
  x,y,z=g.vertices[i].co
  if rim(x,y)>z+.018:cuts.extend(range(i,i+stride))
 bm=bmesh.new();bm.from_mesh(g);bm.verts.ensure_lookup_table()
 bmesh.ops.delete(bm,geom=[bm.verts[i] for i in cuts],context='VERTS')
 bm.to_mesh(g);bm.free();g.update()
trim(B.data.objects['Overlook | fine grass'].data,5)
trim(B.data.objects['Star flowers'].data,34)
for o in list(s.objects):
 if o.location.y>1.9 or abs(o.location.x)>5:continue
 if o.name.startswith('Bloom') and rim(o.location.x,o.location.y)>.01:
  o.hide_render=True;o.hide_set(True)
 if o.name.startswith('Boulder') and o.scale.z<.54:
  o.location.z=min(o.location.z,-.22*o.scale.z)

def veil(m):
 t=m.node_tree;output=t.nodes.get('Material Output');surf=output.inputs[0].links[0].from_socket
 def op(kind,x,y):
  a=node(t,'Math');a.operation=kind
  for i,v in enumerate([x,y]):
   if isinstance(v,(float,int)):a.inputs[i].default_value=v
   else:wire(t,v,a.inputs[i])
  return a.outputs[0]
 d=node(t,'CameraData').outputs['View Distance']
 g=node(t,'NewGeometry').outputs['Position']
 zz=node(t,'SeparateXYZ');wire(t,g,zz.inputs[0])
 tex=node(t,'TexNoise');tex.inputs['Scale'].default_value=.14;wire(t,g,tex.inputs[0])
 layer=op('MAXIMUM',op('SUBTRACT',op('MULTIPLY',tex.outputs[0],18),op('ADD',zz.outputs['Z'],5.95)),0)
 k=op('ADD',op('MULTIPLY',op('POWER',op('MULTIPLY',d,.00605),4.56),.86),op('MULTIPLY',layer,op('MINIMUM',.18,op('MAXIMUM',0,op('MULTIPLY',.0046,op('SUBTRACT',d,46))))))
 fac=op('SUBTRACT',1,op('POWER',.367879,k))
 em=node(t,'Emission');em.inputs[0].default_value=(.385,.775,.91,1);em.inputs[1].default_value=.96
 mix=node(t,'MixShader');wire(t,fac,mix.inputs[0]);wire(t,surf,mix.inputs[1]);wire(t,em.outputs[0],mix.inputs[2]);wire(t,mix.outputs[0],output.inputs[0])
 for i,a in enumerate([n for n in t.nodes if n.location.x==0 and n!=output]):a.location=(i%6*190-940,-720-(i//6)*305)
 mix.location=(360,100);output.location=(565,100)
for m in B.data.materials:
 if m.use_nodes and m.name!='Aurora | Sky' and m.node_tree.nodes.get('Material Output'):veil(m)

t=B.data.node_groups.new('Dawn glow','CompositorNodeTree');s.compositing_node_group=t
t.interface.new_socket(name='Image',in_out='OUTPUT',socket_type='NodeSocketColor')
rl=t.nodes.new('CompositorNodeRLayers');rl.location=(-620,0)
gl=t.nodes.new('CompositorNodeGlare');gl.location=(-230,0);gl.inputs['Type'].default_value='Fog Glow';gl.inputs['Quality'].default_value='High';gl.inputs['Threshold'].default_value=1.48;gl.inputs['Strength'].default_value=.68;gl.inputs['Size'].default_value=.69
wire(t,rl.outputs[0],gl.inputs[0]);dest=t.nodes.new('NodeGroupOutput');dest.location=(280,0);wire(t,gl.outputs[0],dest.inputs[0])

def view(n,pos,target,focal):
 c=obj(n,B.data.cameras.new(n),pos);c.rotation_euler=(Vector(target)-Vector(pos)).to_track_quat('-Z','Y').to_euler();c.data.lens=focal;c.data.clip_end=900
 return c
C=col("18 • Details")
groundcam=view('Strata | study',(2.47,-3.45,1.11),(-.35,.1,.31),34)
archcam=view('Span | study',(5.21,9.96,-2.41),(10.22,37,-3.85),26)

# Camera and working file for the art pass
s.camera=cam;s.name='青木灵境 | Azurewood'
s.render.resolution_x=2560;s.render.resolution_y=1440;s.cycles.samples=40
s.render.filepath='//JadeValley.png'
s.render.use_persistent_data=False
s.view_settings.exposure=.14
s.render.image_settings.color_depth='8'
s.cycles.use_adaptive_sampling=True;s.cycles.adaptive_threshold=.035
# show ground textures or material tints in workbench
for m in B.data.materials:
 if not m.use_nodes:continue
 t=m.node_tree;pr=t.nodes.get('Principled BSDF');tex=t.nodes.get('Pigment')
 if tex:t.nodes.active=tex
 if pr:m.diffuse_color=pr.inputs[0].default_value
 for a in t.nodes:
  if a.type=='VALTORGB':m.diffuse_color=a.color_ramp.evaluate(.55)
 if m.name in ['Sun through grass','Luminous foliage']:m.diffuse_color=(.21,.46,.066,1)
for o in s.objects:
 if o.name=='Northern veil':o.hide_select=True
for ar in B.context.screen.areas:
 if ar.type=='VIEW_3D':
  v=ar.spaces.active;v.overlay.show_overlays=False;v.shading.type='SOLID';v.shading.color_type='TEXTURE'
  v.shading.show_cavity=True;v.clip_end=1500;v.region_3d.view_perspective='CAMERA';v.region_3d.view_camera_zoom=8
cam.name='01 主视角 · 神树';groundcam.name='02 岩台近景';archcam.name='03 石桥与山门'
for i,label in enumerate(['光照与天空','群峰','浮岛','山崖与草坡','前景坡地','神树','石拱桥','祭坛与石阶','河流与瀑布','岩层','细草与山花','人物占位','山门','枝叶','露岩','水岸','山腰树木','近景相机','岩滩']):
 for collection in B.data.collections:
  if collection.name.startswith('%02d •'%(i+1)):collection.name='%02d • '%(i+1)+label
B.context.view_layer.update()
print('Objects',len(s.objects),'Images',[(im.name,bool(im.packed_file)) for im in B.data.images if im.source!='VIEWER'])
B.context.preferences.filepaths.save_version=0
B.ops.wm.save_as_mainfile(filepath=str(D/'JadeValley.blend'),compress=True)


