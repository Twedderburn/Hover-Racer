# Position and normal of every texel, cached.  CAR=<name>
import bpy, os, numpy as np, math
src=open(r"D:\Cowork\HoverRacer\Art\make_bodies.py",encoding="utf8").read()
N=2048; ns={"np":np,"math":math,"N":N}; exec("def bake("+src.split("def bake(")[1].split("\ndef ")[0],ns)
CAR=os.environ["CAR"]; W=r"D:\Cowork\TetsuTest\work\cars"+"\\"
bpy.ops.wm.open_mainfile(filepath=W+CAR+".blend"); p,n,h=ns["bake"](bpy.data.objects[CAR].data)
def px(k):
    im=bpy.data.images.load(W+CAR+"_"+k+".png"); im.colorspace_settings.name="Non-Color"; a=np.empty(N*N*4,np.float32); im.pixels.foreach_get(a); return a.reshape(N,N,4)[...,:3]
np.savez(W+"pos_"+CAR+".npz",p=p.astype(np.float32),n=n.astype(np.float32),h=h,c=px("DIFFUSE").astype(np.float16),r=px("ROUGHNESS")[...,0].astype(np.float16)); print("## pos",CAR,h.mean())
