import bpy,sys,os,time,math; sys.path.insert(0,r"D:\Cowork\TetsuTest\work\cars"); import numpy as np, uvfix
from mathutils import Matrix
CAR=os.environ["CAR"]; W=r"D:\Cowork\TetsuTest\work\cars"+"\\"; t0=time.time(); N=2048
def say(*a): print("##",CAR,*a,round(time.time()-t0,1),flush=True)
bpy.ops.wm.open_mainfile(filepath=r"D:\Cowork\TetsuTest\work\low.blend" if CAR=="Tetsu" else W+CAR+".blend")
a=bpy.data.objects[CAR]; a.hide_render=False; me=a.data
for o in [o for o in bpy.data.objects if o!=a]: bpy.data.objects.remove(o)
def only(o): bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active=o
for turn in range(3):
    lay,L,uv=uvfix.layers(me); say("overlapping",int((lay!=0).sum()))
    if not (lay!=0).any(): break
    for k in range(1,lay.max()+1): uv[np.unique(L[lay==k])]+=np.array((3.*k,0),np.float32)
    me.uv_layers[0].data.foreach_set("uv",uv.ravel()); only(a)
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.select_all(action="SELECT"); bpy.ops.uv.pack_islands(rotate=False,scale=True,margin_method="FRACTION",margin=.0015); bpy.ops.object.mode_set(mode="OBJECT")
u=np.empty(len(me.loops)*2,np.float32); me.uv_layers[0].data.foreach_get("uv",u); say("uv range",u.min(),u.max())
bpy.ops.import_scene.gltf(filepath=r"D:\Cowork\Tetsu-tripo-test\%s.glb"%CAR); hi=[o for o in bpy.data.objects if o.type=="MESH" and o!=a][0]; only(hi)
bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM"); bpy.ops.object.transform_apply(location=True,rotation=True,scale=True); hi.data.transform(Matrix.Scale(4.8,4)@Matrix.Rotation(-math.pi/2,4,'Z'))
s=bpy.context.scene; s.render.engine="CYCLES"; p=bpy.context.preferences.addons["cycles"].preferences; p.compute_device_type="OPTIX"; p.get_devices()
for q in p.devices: q.use=q.type=="OPTIX"
s.cycles.device="GPU"; s.cycles.samples=4
hm=hi.data.materials[0]; pb=[n for n in hm.node_tree.nodes if n.type=="BSDF_PRINCIPLED"][0]
for l in [l for l in hm.node_tree.links if l.to_node==pb and l.to_socket.name=="Metallic"]: hm.node_tree.links.remove(l)
pb.inputs["Metallic"].default_value=0
k=s.render.bake; k.use_selected_to_active=True; k.margin=8; k.use_pass_direct=False; k.use_pass_indirect=False; k.cage_extrusion=.02; k.max_ray_distance=.05
m=bpy.data.materials.new("lo2"); me.materials.clear(); me.materials.append(m); m.use_nodes=True; only(a); hi.select_set(True); bpy.context.view_layer.objects.active=a; got={}
for kind in("DIFFUSE","NORMAL"):
    im=bpy.data.images.new(CAR+"_n_"+kind,N,N); im.colorspace_settings.name="sRGB" if kind=="DIFFUSE" else "Non-Color"
    n=m.node_tree.nodes.new("ShaderNodeTexImage"); n.image=im; m.node_tree.nodes.active=n; bpy.ops.object.bake(type=kind); im.filepath_raw=W+CAR+"_"+kind+".png"; im.file_format="PNG"; im.save()
    q=np.empty(N*N*4,np.float32); im2=bpy.data.images.load(W+CAR+"_"+kind+".png"); im2.colorspace_settings.name="Non-Color"; im2.pixels.foreach_get(q); got[kind]=q.reshape(N,N,4)[...,:3]
say("baked"); bpy.data.objects.remove(hi); bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=W+CAR+"_fixed.blend")
src=open(r"D:\Cowork\HoverRacer\Art\make_bodies.py",encoding="utf8").read(); ns={"np":np,"math":math,"N":N}; exec("def bake("+src.split("def bake(")[1].split("\ndef ")[0],ns); P,NO,H=ns["bake"](bpy.data.objects[CAR].data)
np.savez(W+"pos_"+CAR+".npz",p=P,n=NO,h=H,c=got["DIFFUSE"].astype(np.float16),r=np.zeros((N,N),np.float16)); say("done cover",round(float(H.mean()),3))
