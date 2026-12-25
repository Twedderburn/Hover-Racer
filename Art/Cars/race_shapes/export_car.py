import bpy,bmesh,os,numpy as np
CAR=os.environ["CAR"]; ID=CAR+"New"; W=r"D:\Cowork\TetsuTest\work\cars"+"\\"; N=2048
bpy.ops.wm.open_mainfile(filepath=W+CAR+"_fixed.blend"); o=bpy.data.objects[CAR]; o.name=o.data.name=ID; win=np.load(W+"win_"+CAR+".npy")
bm=bmesh.new(); bm.from_mesh(o.data); uvl=bm.loops.layers.uv.active
pane=[v for v in bm.verts if v.link_loops and all(win[min(N-1,int(l[uvl].uv.y*N)),min(N-1,int(l[uvl].uv.x*N))]==2 for l in v.link_loops)]
# smooth the glass without shrinking it: 40 rounds of in-and-out (Taubin) smoothing, edges stay put
P=np.array([v.co for v in bm.verts]); Q=P.copy(); I=np.array([v.index for v in pane]); nb=[[e.other_vert(v).index for e in v.link_edges] for v in pane]; ow=np.repeat(np.arange(len(I)),[len(n) for n in nb]); fl=np.concatenate(nb); cn=np.bincount(ow)
for r in range(80):
    m=np.stack([np.bincount(ow,P[fl,k])/cn for k in range(3)],1); P[I]+=(.5 if r%2==0 else -.52)*(m-P[I])
NN=np.array([v.normal for v in bm.verts]); d=np.clip(((P-Q)*NN).sum(1),-.015,.015); P=Q+NN*d[:,None]   # only in or out, at most 1.5 cm
print("## glass moved up to",round(float(np.linalg.norm(P-Q,axis=1).max()),4),"typical",round(float(np.median(np.linalg.norm(P[I]-Q[I],axis=1))),4))
for v in pane: v.co=P[v.index]
bm.to_mesh(o.data); bm.free(); o.data.materials.clear(); o.data.materials.append(bpy.data.materials.new(ID))
bpy.ops.object.select_all(action="DESELECT"); o.hide_set(False); o.select_set(True); bpy.context.view_layer.objects.active=o
bpy.ops.export_scene.fbx(filepath=r"D:\Cowork\TetsuTest\HoverRacer\Assets\Resources\Car"+"\\"+ID+".fbx",use_selection=True,object_types={"MESH"},mesh_smooth_type="OFF",add_leaf_bones=False,bake_anim=False)
print("## fbx",ID,len(o.data.polygons),"glass verts",len(pane),[round(v,2) for v in o.dimensions])
