# Calm, reflective body surface.  Face normals are denoised (edges kept), then the fine detail and the shadows are baked on top.  CAR=<name>
import bpy,os,time,math,numpy as np
from mathutils import Matrix
CAR=os.environ["CAR"]; SHOW=os.environ["KIND"]=="show"; M="D:/Cowork/HoverRacerDev/cars4k/"; SRC=M if SHOW else "D:/Cowork/TetsuTest/work/cars/"; N=4096 if SHOW else 2048; t0=time.time(); OUT=M+("new/" if SHOW else "race/"); ID="Car" if CAR=="Ryusei" and not SHOW else CAR; PRE=M+("" if SHOW else "r_")+CAR; os.makedirs(OUT,exist_ok=True)
def say(*a): print("##",CAR,*a,round(time.time()-t0,1),flush=True)
bpy.ops.wm.open_mainfile(filepath=SRC+CAR+"_fixed.blend"); o=bpy.data.objects[CAR]; me=o.data; o.hide_render=False
before=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=M+"out/"+CAR+".fbx" if SHOW else M+"race_before/"+ID+".fbx"); f=[q for q in bpy.data.objects if q not in before and q.type=="MESH"][0]
nv,nf=len(me.vertices),len(me.polygons); assert len(f.data.vertices)==nv
P=np.empty(nv*3,np.float32); f.data.vertices.foreach_get("co",P); P=P.reshape(-1,3); mw=np.array(f.matrix_world); P=(P@mw[:3,:3].T+mw[:3,3]).astype(np.float64)
Q=np.empty(nv*3,np.float32); me.vertices.foreach_get("co",Q); assert np.abs(P-Q.reshape(-1,3)).max()<.03; bpy.data.objects.remove(f)
nl=len(me.loops); assert nl==3*nf; L=np.empty(nl,int); me.loops.foreach_get("vertex_index",L); T=L.reshape(-1,3)
uv=np.empty(nl*2,np.float32); me.uv_layers[0].data.foreach_get("uv",uv); uv=uv.reshape(-1,2); win=np.load(SRC+"win_"+CAR+".npy"); W=win.shape[0]
gl=(win[np.clip((uv[:,1]*W).astype(int),0,W-1),np.clip((uv[:,0]*W).astype(int),0,W-1)]==2).reshape(-1,3).sum(1)>=2
A=np.cross(P[T[:,1]]-P[T[:,0]],P[T[:,2]]-P[T[:,0]]); ar=np.linalg.norm(A,axis=1); n=A/np.maximum(ar,1e-12)[:,None]
# neighbours over edges
e=np.sort(np.concatenate([T[:,[0,1]],T[:,[1,2]],T[:,[2,0]]]),1); own=np.tile(np.arange(nf),3); key=e[:,0]*nv+e[:,1]; k=np.argsort(key,kind="stable"); s=key[k][1:]==key[k][:-1]; a,b=own[k][:-1][s],own[k][1:][s]
def denoise(n,on,rounds,c0):
    m=on[a]&on[b]; i,j=a[m],b[m]
    for r in range(rounds):
        w=np.clip(((n[i]*n[j]).sum(1)-c0)/(1-c0),0,1); g=ar[:,None]*n*.5
        for q in range(3): g[:,q]+=np.bincount(i,w*ar[j]*n[j,q],nf)+np.bincount(j,w*ar[i]*n[i,q],nf)
        n=np.where(on[:,None],g/np.maximum(np.linalg.norm(g,axis=1),1e-12)[:,None],n)
    return n
start=n; n=denoise(n,~gl,110 if SHOW else 35,math.cos(math.radians(22))); n=denoise(n,gl,700 if SHOW else 220,math.cos(math.radians(38)))
turn=np.degrees(np.arccos(np.clip((n*start).sum(1),-1,1))); say("turned: body",np.percentile(turn[~gl],[50,95]).round(1),"glass",np.percentile(turn[gl],[50,95]).round(1))
# corner normals: average the faces round a corner that face much the same way (big faces count more), so real edges stay crisp
order=np.argsort(L,kind="stable"); Ls=L[order]; first=np.searchsorted(Ls,np.arange(nv)); cnt=np.bincount(L,minlength=nv); face=order//3; C=np.zeros((nl,3)); lim=math.cos(math.radians(32))
for off in range(int(cnt.max())):
    ok=off<cnt[L]; idx=np.where(ok)[0]; other=face[first[L[idx]]+off]; mine=idx//3; w=((n[other]*n[mine]).sum(1)>lim)&(gl[other]==gl[mine]); C[idx]+=(n[other]*ar[other][:,None])*w[:,None]
C/=np.maximum(np.linalg.norm(C,axis=1),1e-12)[:,None]
me.vertices.foreach_set("co",P.astype(np.float32).ravel()); me.polygons.foreach_set("use_smooth",[True]*nf); me.update(); me.normals_split_custom_set(C.tolist()); say("normals set")
for x in [x for x in bpy.data.objects if x!=o]: bpy.data.objects.remove(x)
def only(x): bpy.ops.object.select_all(action="DESELECT"); x.hide_set(False); x.select_set(True); bpy.context.view_layer.objects.active=x
o.name=me.name=ID; me.materials.clear(); m=bpy.data.materials.new(CAR); me.materials.append(m); m.use_nodes=True; only(o)
bpy.ops.export_scene.fbx(filepath=OUT+ID+".fbx",use_selection=True,object_types={"MESH"},mesh_smooth_type="OFF",add_leaf_bones=False,bake_anim=False)
bpy.ops.import_scene.gltf(filepath=(M+CAR+"_4k.glb" if os.path.exists(M+CAR+"_4k.glb") else "D:/Cowork/Tetsu-tripo-test/"+CAR+".glb")); hi=[x for x in bpy.data.objects if x.type=="MESH" and x!=o][0]; only(hi)
bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM"); bpy.ops.object.transform_apply(location=True,rotation=True,scale=True); hi.data.transform(Matrix.Scale(4.8,4)@Matrix.Rotation(-math.pi/2,4,'Z'))
z=np.empty(len(hi.data.vertices)*3,np.float32); hi.data.vertices.foreach_get("co",z); z=z.reshape(-1,3); hi.data.transform(Matrix.Translation([-float(q) for q in (z.min(0)+z.max(0))/2]))
sc=bpy.context.scene; sc.render.engine="CYCLES"; p=bpy.context.preferences.addons["cycles"].preferences; p.compute_device_type="OPTIX"; p.get_devices()
for q in p.devices: q.use=q.type=="OPTIX"
sc.cycles.device="GPU"; wd=bpy.data.worlds.new("w"); sc.world=wd; wd.light_settings.distance=.22
K=sc.render.bake; K.margin=N//256
def bake(kind,name,samples):
    im=bpy.data.images.new(name,N,N,float_buffer=False); im.colorspace_settings.name="Non-Color"; q=m.node_tree.nodes.new("ShaderNodeTexImage"); q.image=im; m.node_tree.nodes.active=q; sc.cycles.samples=samples
    bpy.ops.object.bake(type=kind); im.filepath_raw=PRE+name+".png"; im.file_format="PNG"; im.save(); say("baked",kind)
K.use_selected_to_active=True; K.cage_extrusion=.02; K.max_ray_distance=.05; only(o); hi.select_set(True); bpy.context.view_layer.objects.active=o; bake("NORMAL","_n2",4)
hi.hide_render=True; K.use_selected_to_active=False; only(o); bake("AO","_ao",48)
