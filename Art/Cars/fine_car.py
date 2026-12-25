import bpy,sys,os,time,math; sys.path.insert(0,"D:/Cowork/HoverRacerDev/cars4k/"); import numpy as np, uvfix
from mathutils import Matrix
CAR=os.environ["CAR"]; W="D:/Cowork/HoverRacerDev/cars4k/"; t0=time.time(); N=4096
def say(*a): print("##",CAR,*a,round(time.time()-t0,1),flush=True)
bpy.ops.wm.open_mainfile(filepath=r"D:\Cowork\TetsuTest\work\cars"+"\\"+CAR+"_fixed.blend")
a=bpy.data.objects[CAR]; a.hide_render=False; me=a.data
for o in [o for o in bpy.data.objects if o!=a]: bpy.data.objects.remove(o)
def only(o): bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active=o
old=a; old.name=CAR+"_old"
bpy.ops.import_scene.gltf(filepath=(W+CAR+"_4k.glb" if os.path.exists(W+CAR+"_4k.glb") else "D:/Cowork/Tetsu-tripo-test/"+CAR+".glb")); hi=[o for o in bpy.data.objects if o.type=="MESH" and o!=old][0]; only(hi)
bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM"); bpy.ops.object.transform_apply(location=True,rotation=True,scale=True); hi.data.transform(Matrix.Scale(4.8,4)@Matrix.Rotation(-math.pi/2,4,'Z'))
zz=np.empty(len(hi.data.vertices)*3,np.float32); hi.data.vertices.foreach_get('co',zz); zz=zz.reshape(-1,3); hi.data.transform(Matrix.Translation([-float(q) for q in (zz.min(0)+zz.max(0))/2]))   # the new file stands on the ground

for im in bpy.data.images: say("image",im.name,im.size[:])
from mathutils.bvhtree import BVHTree
import bmesh
a=hi.copy(); a.data=hi.data.copy(); a.name=CAR; bpy.context.collection.objects.link(a); only(a); me=a.data
if me.has_custom_normals: bpy.ops.mesh.customdata_custom_splitnormals_clear()
while me.uv_layers: me.uv_layers.remove(me.uv_layers[0])
bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=2e-5); bm.to_mesh(me); bm.free()
def dec(n):
    only(a); d=a.modifiers.new("d","DECIMATE"); d.ratio=min(1,n/len(a.data.polygons)); bpy.ops.object.modifier_apply(modifier="d")
dec(400000); me=a.data; say("400k",len(me.polygons))
# keep only what the finished 60,000 triangle car kept: the parts that can be seen
bm=bmesh.new(); bm.from_mesh(old.data); tree=BVHTree.FromBMesh(bm); bm.free(); bm=bmesh.new(); bm.from_mesh(me)
far=[f for f in bm.faces if tree.find_nearest(f.calc_center_median(),.012)[0] is None]; bmesh.ops.delete(bm,geom=far,context="FACES"); bm.to_mesh(me); bm.free(); say("hidden parts out",len(far))
assert len(far)<200000,"the two cars do not line up"
dec(200000); me=a.data; say("size",len(me.polygons),[round(v,3) for v in a.dimensions]); bpy.data.objects.remove(old)
only(a); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(angle_limit=math.radians(66),island_margin=.0008,area_weight=.3); bpy.ops.object.mode_set(mode="OBJECT"); bpy.ops.object.shade_smooth(); say("uv")
for turn in range(3):
    lay,L,uv=uvfix.layers(me); say("overlapping",int((lay!=0).sum()))
    if not (lay!=0).any(): break
    for k in range(1,lay.max()+1): uv[np.unique(L[lay==k])]+=np.array((3.*k,0),np.float32)
    me.uv_layers[0].data.foreach_set("uv",uv.ravel()); only(a)
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.select_all(action="SELECT"); bpy.ops.uv.pack_islands(rotate=False,scale=True,margin_method="FRACTION",margin=.0012); bpy.ops.object.mode_set(mode="OBJECT")
u=np.empty(len(me.loops)*2,np.float32); me.uv_layers[0].data.foreach_get("uv",u); say("uv range",u.min(),u.max())
s=bpy.context.scene; s.render.engine="CYCLES"; p=bpy.context.preferences.addons["cycles"].preferences; p.compute_device_type="OPTIX"; p.get_devices()
for q in p.devices: q.use=q.type=="OPTIX"
s.cycles.device="GPU"; s.cycles.samples=4
hm=hi.data.materials[0]; pb=[n for n in hm.node_tree.nodes if n.type=="BSDF_PRINCIPLED"][0]
for l in [l for l in hm.node_tree.links if l.to_node==pb and l.to_socket.name=="Metallic"]: hm.node_tree.links.remove(l)
pb.inputs["Metallic"].default_value=0
k=s.render.bake; k.use_selected_to_active=True; k.margin=16; k.use_pass_direct=False; k.use_pass_indirect=False; k.cage_extrusion=.02; k.max_ray_distance=.05
m=bpy.data.materials.new("lo2"); me.materials.clear(); me.materials.append(m); m.use_nodes=True; only(a); hi.select_set(True); bpy.context.view_layer.objects.active=a; got={}
for kind in("DIFFUSE","NORMAL"):
    im=bpy.data.images.new(CAR+"_n_"+kind,N,N); im.colorspace_settings.name="sRGB" if kind=="DIFFUSE" else "Non-Color"
    n=m.node_tree.nodes.new("ShaderNodeTexImage"); n.image=im; m.node_tree.nodes.active=n; bpy.ops.object.bake(type=kind); im.filepath_raw=W+CAR+"_"+kind+".png"; im.file_format="PNG"; im.save()
    q=np.empty(N*N*4,np.float32); im2=bpy.data.images.load(W+CAR+"_"+kind+".png"); im2.colorspace_settings.name="Non-Color"; im2.pixels.foreach_get(q); got[kind]=q.reshape(N,N,4)[...,:3]
say("baked"); bpy.data.objects.remove(hi); bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=W+CAR+"_fixed.blend")
src=open(r"D:\Cowork\HoverRacer\Art\make_bodies.py",encoding="utf8").read(); ns={"np":np,"math":math,"N":N}; exec("def bake("+src.split("def bake(")[1].split("\ndef ")[0],ns); P,NO,H=ns["bake"](bpy.data.objects[CAR].data)
np.savez(W+"pos_"+CAR+".npz",p=P,n=NO,h=H,c=got["DIFFUSE"].astype(np.float16),r=np.zeros((N,N),np.float16)); say("done cover",round(float(H.mean()),3))
