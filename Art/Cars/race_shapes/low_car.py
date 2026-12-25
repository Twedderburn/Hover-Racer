# Tripo car -> about 60k triangles with baked colour, normal and roughness.  CAR=<name>
import bpy, time, math, bmesh, os
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
CAR=os.environ["CAR"]; W=r"D:\Cowork\TetsuTest\work\cars"+"\\"; t0=time.time()
def say(*a): print("##",CAR,*a,round(time.time()-t0,1),flush=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=r"D:\Cowork\Tetsu-tripo-test\%s.glb"%CAR)
hi=[o for o in bpy.data.objects if o.type=="MESH"][0]
def only(o): bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active=o
hi.name="High"; only(hi); bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM"); bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
hi.data.transform(Matrix.Scale(4.8,4)@Matrix.Rotation(-math.pi/2,4,'Z')); say("import",len(hi.data.polygons))
def dec(o,n):
    only(o); d=o.modifiers.new("d","DECIMATE"); d.ratio=min(1,n/len(o.data.polygons)); bpy.ops.object.modifier_apply(modifier="d")
a=hi.copy(); a.data=hi.data.copy(); a.name=CAR; bpy.context.collection.objects.link(a); only(a)
if a.data.has_custom_normals: bpy.ops.mesh.customdata_custom_splitnormals_clear()
while a.data.uv_layers: a.data.uv_layers.remove(a.data.uv_layers[0])
bm=bmesh.new(); bm.from_mesh(a.data); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=2e-5); bm.to_mesh(a.data); bm.free()
dec(a,150000); say("150k",len(a.data.polygons))
bm=bmesh.new(); bm.from_mesh(a.data); bm.faces.ensure_lookup_table(); tree=BVHTree.FromBMesh(bm); dirs=[]
for i in range(48):
    z=1-2*(i+.5)/48; r=math.sqrt(1-z*z); p=i*2.399963; dirs.append(Vector((r*math.cos(p),r*math.sin(p),z)))
seen=set()
for f in bm.faces:
    c=f.calc_center_median()+f.normal*.0008
    for d in dirs:
        if d.dot(f.normal)>.05 and tree.ray_cast(c,d)[0] is None: seen.add(f.index); break
keep=set(seen)
for _ in range(2): keep|={g.index for i in keep for e in bm.faces[i].edges for g in e.link_faces}
bmesh.ops.delete(bm,geom=[f for f in bm.faces if f.index not in keep],context="FACES"); bm.to_mesh(a.data); bm.free(); say("visible",len(a.data.polygons))
dec(a,60000); say("size",len(a.data.polygons),[round(v,3) for v in a.dimensions])
only(a); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(angle_limit=math.radians(66),island_margin=.0012,area_weight=.3); bpy.ops.object.mode_set(mode="OBJECT"); bpy.ops.object.shade_smooth()
s=bpy.context.scene; s.render.engine="CYCLES"; import addon_utils; addon_utils.enable("cycles")
p=bpy.context.preferences.addons["cycles"].preferences; p.compute_device_type="OPTIX"; p.get_devices()
for q in p.devices: q.use=q.type=="OPTIX"
s.cycles.device="GPU"; s.cycles.samples=4
hm=hi.data.materials[0]; pb=[n for n in hm.node_tree.nodes if n.type=="BSDF_PRINCIPLED"][0]
for l in [l for l in hm.node_tree.links if l.to_node==pb and l.to_socket.name=="Metallic"]: hm.node_tree.links.remove(l)
pb.inputs["Metallic"].default_value=0
k=s.render.bake; k.use_selected_to_active=True; k.margin=8; k.use_pass_direct=False; k.use_pass_indirect=False; k.cage_extrusion=.02; k.max_ray_distance=.05
m=bpy.data.materials.new("lo"); a.data.materials.clear(); a.data.materials.append(m); m.use_nodes=True
only(a); hi.select_set(True); bpy.context.view_layer.objects.active=a
for kind in("DIFFUSE","NORMAL","ROUGHNESS"):
    nm=CAR+"_"+kind; im=bpy.data.images.new(nm,2048,2048); im.colorspace_settings.name="sRGB" if kind=="DIFFUSE" else "Non-Color"
    n=m.node_tree.nodes.new("ShaderNodeTexImage"); n.image=im; m.node_tree.nodes.active=n; bpy.ops.object.bake(type=kind); im.filepath_raw=W+nm+".png"; im.file_format="PNG"; im.save()
bpy.data.objects.remove(hi); bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=W+CAR+".blend"); say("done")
