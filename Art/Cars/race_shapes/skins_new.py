# The twelve Ryusei skins on the new model: same patterns as Art/make_skins.py, new shape.  skins_new.py name name ...
import sys,os,math,numpy as np,OpenImageIO as oi
import classify_io as cio
N=2048; CARDIR="D:/Cowork/TetsuTest/HoverRacer/Assets/Resources/Car/"; OUT=CARDIR+"Skins"
src=open("D:/Cowork/HoverRacer/Art/make_skins.py",encoding="utf8").read()
def load(k):
    b=oi.ImageInput.open(CARDIR+"RyuseiNew_"+k+".png"); b.close(); c=oi.ImageSpec(); c.attribute("oiio:UnassociatedAlpha",1)
    i=oi.ImageInput.open(CARDIR+"RyuseiNew_"+k+".png",c); a=i.read_image(oi.FLOAT)[::-1]; i.close(); return a if a.shape[2]==4 else np.concatenate([a,np.ones((N,N,1),np.float32)],-1)
d=np.load(cio.W+"pos_Ryusei.npz")
def bake(): return cio.grow(d["p"],d["h"]),cio.grow(d["n"],d["h"])
def save(path,rgb,alpha=None): cio.png(path.replace(OUT+os.sep,OUT+"/").replace("Skins/","Skins/RyuseiNew_"),rgb if alpha is None else np.concatenate([rgb,np.broadcast_to(np.asarray(alpha,np.float32),(N,N))[...,None]],-1))
exec("def hexc("+src.split("def hexc(")[1].split("def stage(")[0])
print("## nose",NOSE)
for n in sys.argv[1:]: make(n)
