import bpy
if not bpy.app.background:
    raise RuntimeError('请使用 Blender 后台模式运行此脚本，以保护当前窗口的内容。')
import bpy as b
from pathlib import Path
D=Path(__file__).resolve().parent
s=b.context.scene
print('Packed textures',[(i.name,i.size[:],bool(i.packed_file)) for i in b.data.images if i.source!='VIEWER'],flush=True)
assert all(i.packed_file or i.source=='GENERATED' for i in b.data.images if i.source!='VIEWER')
p=b.context.preferences.addons['cycles'].preferences
p.compute_device_type='OPTIX';p.get_devices()
for d in p.devices:d.use=d.type=='OPTIX'
s.cycles.device='GPU'
s.render.use_persistent_data=True
for i,name,w,h,n in [(1,'JadeValley',2560,1440,42),(2,'Ground',1920,1080,30),(3,'Span',1920,1080,30)]:
 s.camera=next(o for o in s.objects if o.type=='CAMERA' and o.name.startswith('%02d'%i))
 s.render.resolution_x=w;s.render.resolution_y=h;s.cycles.samples=n
 s.render.filepath=str(D/(name+'.png'));b.ops.render.render(write_still=True)


