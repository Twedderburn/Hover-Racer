# The twelve painted Ryusei skins, on the new paint.  skins_all.py show|race [names]
import sys,os,numpy as np,OpenImageIO as oi
sys.path.insert(0,"D:/Cowork/TetsuTest/work/cars/"); import classify_io as cio
KIND=sys.argv[1]; SHOW=KIND=="show"; M="D:/Cowork/HoverRacerDev/cars4k/"; N=2048; DIR=M+("new/" if SHOW else "race/"); ID="Ryusei" if SHOW else "Car"; OUT=DIR+"Skins"; os.makedirs(OUT,exist_ok=True); import math
def load(k):
    c=oi.ImageSpec(); c.attribute("oiio:UnassociatedAlpha",1); i=oi.ImageInput.open(DIR+ID+"_"+k+".png",c); a=i.read_image(oi.FLOAT)[::-1]; i.close(); f=a.shape[0]//N
    a=a.reshape(N,f,N,f,-1).mean((1,3)); return a if a.shape[2]==4 else np.concatenate([a,np.ones((N,N,1),np.float32)],-1)
q=np.load(DIR+"zones_Ryusei.npz"); d=np.load((M if SHOW else "D:/Cowork/TetsuTest/work/cars/")+"pos_Ryusei.npz"); f=d["h"].shape[0]//N; pp,nn,hh=d["p"][::f,::f],d["n"][::f,::f],d["h"][::f,::f]
def bake(): return cio.grow(pp,hh),cio.grow(nn,hh)
def save(path,rgb,alpha=None): cio.png(path.replace(os.sep,"/"),rgb if alpha is None else np.concatenate([rgb,np.broadcast_to(np.asarray(alpha,np.float32),(N,N))[...,None]],-1))
src=open("D:/Cowork/HoverRacer/Art/make_skins.py",encoding="utf8").read(); body="def hexc("+src.split("def hexc(")[1].split("def stage(")[0]
a="# Is +Y or -Y the nose?"; assert body.count(a)==1
body=body.replace(a,'red,white,shade=[cio.grow(q[k],q["hit"]) for k in "RWS"]; paint=np.clip(white+red,0,1)\n'+a); assert "heads = (gl.min(-1) > 0.6)" in body
exec(body); assert NOSE==-1.0
for n in sys.argv[2:] or list(SKINS): make(n)
