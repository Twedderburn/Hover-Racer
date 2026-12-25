import sys,numpy as np,OpenImageIO as oi
from ortho import view
M="D:/Cowork/HoverRacerDev/cars4k/"; KIND=sys.argv[1]; SHOW=KIND=="show"
for car in sys.argv[2:]:
    d=dict(np.load((M if SHOW else "D:/Cowork/TetsuTest/work/cars/")+"pos_%s.npz"%car)); D=M+("new/" if SHOW else "race/"); ID="Car" if car=="Ryusei" and not SHOW else car
    rd=lambda n:oi.ImageBuf(D+ID+n).get_pixels(oi.FLOAT)[::-1,:,:3]
    if car=="Ryusei": c=rd("_Base.png")
    else: z=rd("_Zones.png"); c=rd("_Rest.png")+(.92*z[...,:1]+np.array((.76,.05,.065))*z[...,1:2])*z[...,2:3]
    c=np.ascontiguousarray(np.clip(c+rd("_Emissive.png")*.6,0,1).astype(np.float32)); f=lambda v,b,w:view(d,v,b,wide=w,col=c).get_pixels(oi.FLOAT)[...,:3]
    a=np.concatenate([f("front",(-1.25,1.25,-.72,.72),900),f("rear",(-1.25,1.25,-.72,.72),900)],1); s=f("side",(-2.45,2.45,-.72,.72),1800); t=f("top",(-2.45,2.45,-1.2,1.2),1800); w=min(a.shape[1],s.shape[1],t.shape[1])
    oi.ImageBuf(np.ascontiguousarray(np.concatenate([q[:,:w] for q in(a,s,t)],0))).write(M+"v_%s_%s.png"%(KIND,car)); print(car)
