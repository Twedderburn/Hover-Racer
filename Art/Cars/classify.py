# Baked Tripo colours -> the game's texture set.  classify.py <car> [save]
# classes: 0 white paint, 1 red paint, 2 glass, 3 head lamps, 4 red lamps, 5 jets, 6 carbon
import sys,numpy as np,OpenImageIO as oi
from ortho import view,W
from concurrent.futures import ThreadPoolExecutor
POOL=ThreadPoolExecutor(8)
CAR=sys.argv[1]; N=4096; RES="D:/Cowork/HoverRacerDev/cars4k/out/"
def blur(a,r):
    r*=2   # twice the pixels, same width on the car
    k=np.exp(-.5*(np.arange(-3*r,3*r+1)/r)**2).astype(np.float32); k/=k.sum()
    for ax in(0,1):   # the same sum, in strips on all cores
        a=np.ascontiguousarray(a,np.float32); out=np.empty_like(a); edge=np.linspace(0,a.shape[1-ax],17).astype(int)
        def strip(j):
            s=(slice(None),slice(edge[j],edge[j+1])) if ax==0 else (slice(edge[j],edge[j+1]),)
            out[s]=sum(w*np.roll(a[s],i-3*r,ax) for i,w in enumerate(k))
        list(POOL.map(strip,range(16))); a=out
    return a
def grow(a,hit,n=10):
    a,hit=a.copy(),hit.copy(); n*=2
    for _ in range(n):
        for ax,d in((0,1),(0,-1),(1,1),(1,-1)):
            h=np.roll(hit,d,ax)&~hit; a[h]=np.roll(a,d,ax)[h]; hit|=h
    return a
def png(path,a):
    a=(np.clip(a,0,1)*255+.5).astype(np.uint8)[::-1]; s=oi.ImageSpec(N,N,a.shape[2],oi.UINT8); s.attribute("oiio:UnassociatedAlpha",1)
    o=oi.ImageOutput.create(path); o.open(path,s); o.write_image(np.ascontiguousarray(a)); o.close()
d=dict(np.load(W+"pos_"+CAR+".npz")); hit=d["h"]; rgb=d["c"].astype(np.float32); x,y,z=[d["p"][...,i] for i in range(3)]; ax=np.abs(x); nor=d["n"]
soft=blur(grow(rgb,hit,6),1); top,low=soft.max(-1),soft.min(-1)
red=(soft[...,0]-soft[...,1:].max(-1)>.13)&(soft[...,0]-soft[...,1:].max(-1)>.33*top); blue=blur(grow(rgb[...,2]-rgb[...,0],hit,6),2)
front,back=nor[...,1]<-.1,nor[...,1]>.2; dark=low<.40; strip=(blue>.03)&(top>.62)&(top-blur(grow(top,hit,6),14)>.05); spine=np.zeros_like(red)
circ=lambda cx,cz,r:(ax-cx)**2+(z-cz)**2<r*r
box=lambda a,b,c,e:(ax>a)&(ax<b)&(z>c)&(z<e)
if CAR=="Ryusei":
    glass=(y>-1.15)&(y<1.85)&(z>.22)&(ax<np.where(y>.75,.56,.84))&(z<.68-.33*np.clip(y-.9,0,9))&(top<.74)
    head=(y<-1.35)&strip&(z<.1); tail=red&back&(y>1.85)&box(0,.9,.07,.24); jet=(y>1.8)&(blue>.07)&(z<0)
elif CAR=="Hayate":
    glass=(y>-1.15)&(y<.56)&(z>.13)&(z<.56)&(ax<.62)&(top<.74)
    head=(y<-1.3)&strip&(z<.1); tail=red&back&(y>1.7)&box(0,.95,-.02,.10); jet=(y>1.8)&(blue>.06)&(z<0)
elif CAR=="Tsubame":
    glass=(y>-.85)&(y<.78)&(z>.17)&(ax<.36)&(top<.74)
    head=(y<-1.2)&strip&(z<.05)&(ax>.5); tail=red&back&(y>1.85)&box(.1,1.0,-.06,.17); jet=(y>1.8)&(blue>.07)&(ax<.4)&(z>-.12); spine=~red&(((y>.85)&(y<2.1)&(ax<.2)&(z>.2))|((y<-.8)&(ax>.24)&(ax<.7)&(z<.18)&(low<.6)))
else:
    glass=(y>-1.15)&(y<2.15)&(z>.19)&(ax<.93)&(top<.74)&~((y>1.55)&((z>.53)|(ax>.72)|(y>2.17)))&~((y>-.3)&(y<.75)&(ax<.33))&~((y>1.05)&(ax<.2)&(z>.6))
    head=front&(y<-1.6)&((box(.42,1.05,-.17,.02)&(top>.5)&(blue>.02))|(circ(.12,-.215,.075)|circ(.375,-.215,.075))); tail=back&(y>1.75)&box(0,.95,.05,.21)&red; jet=(y>1.7)&back&circ(.1,-.47,.075)
glass&=~red; head&=~red&~glass; pods=red&(z<-.44)&(np.abs(nor[...,0])>.5)&(ax>.8); lamp=tail|pods; jet&=~red
lens=tail&(soft[...,0]<=.55)&(CAR!="Tetsu"); tail&=~lens; red&=~lens; dark|=lens; lamp=tail|pods
scoop=(y>-.35)&(y<.6)&(ax<.34)&(z>.6)&(soft[...,0]-low>.06)&(CAR=="Kuma"); red|=scoop
if CAR=="Tetsu":
    cyan=(blur(grow(rgb[...,2]-rgb[...,0],hit,6),4)>.07)&(y>1.9)&(z<-.2)&(ax<.45); cab=(z>.17)&(y>-1.15)&(y<1.75)&(ax<.9); glass=cab&~red&(top<.77)&~((ax>.83)&(y<-.4)); jet=cyan&(z<-.24)
    tail=(y>2.05)&(nor[...,1]>.25)&(z>-.05)&(z<.085)&(ax>.30)&(ax<.87); head=(y<-1.85)&(z>-.16)&(z<.12)&(ax>.36)&(top>.45)&(blur(grow(rgb[...,2]-rgb[...,0],hit,6),6)>.022)
    pods=red&(z<-.5)&(np.abs(nor[...,0])>.6)&(ax>.9)&(((y<-1.0)&(y>-1.75))|((y>1.05)&(y<1.8))); lamp=tail|pods; dark=((low<.34)|((z<-.36)&(ax<1.0)&(top<.72)))&~((y>1.9)&(ax<.2)&(z>.1)&(z<.24)); glass&=~red
kinds=[~red&~dark&~spine,red,glass,head,lamp,jet]
for i in range(6):
    for j in range(i+1,6): kinds[i]=kinds[i]&~kinds[j]
kinds.append(~np.any(kinds,0))
w=np.stack([blur(grow(c.astype(np.float32),hit,6),1.5 if 0 else 2) for c in kinds],-1); win=w.argmax(-1)
w=np.stack([blur((win==i).astype(np.float32),1) for i in range(7)],-1); w/=w.sum(-1,keepdims=True); Wt,R,G,Hd,T,J,C=[w[...,i] for i in range(7)]
print("##",CAR,"share",[round(float((win[hit]==i).mean()),3) for i in range(7)])
flat=np.array([(.9,.9,.9),(.8,.1,.1),(.1,.3,.9),(1,1,0),(1,0,1),(0,1,1),(.12,.12,.12)],np.float32)[win]
rows=[view(d,v,b,wide=1000,col=flat).get_pixels(oi.FLOAT) for v,b in(("front",(-1.25,1.25,-.7,.7)),("rear",(-1.25,1.25,-.7,.7)),("side",(-2.45,2.45,-.75,.8)),("top",(-1.6,2.1,-.95,.95)))]
im=np.concatenate(rows,0); oi.ImageBuf(np.ascontiguousarray(im)).write(W+"k_%s.png"%CAR)
if "save" in sys.argv:
    ID=CAR; ref=np.percentile(low[(win==0)&hit],70); refr=np.percentile(rgb[...,0][(win==1)&hit],70); print("## ref",ref,refr)
    shade=np.clip(np.where(win==1,rgb[...,0]/refr,rgb.min(-1)/ref),.45,1)**1.3; paint=np.clip(Wt+R,1e-3,1)
    carbon=np.stack([.055+np.clip(rgb.mean(-1),0,.3)*.22]*3,-1); carbon[...,2]+=.006
    own=CAR=="Ryusei"   # painted skins read the lamp colours from the base picture, so they stay dark there
    col=carbon*((C if own else C+Wt+R))[...,None]
    for k,c in((G,(.055,.075,.09)),(Hd,(.22,.25,.27) if own else (.8,.86,.9)),(T,(.13,.01,.01) if own else (.35,.02,.02)),(J,(.03,.18,.25))): col=col+np.array(c)*k[...,None]
    glow=np.array((.86,.95,1.))*Hd[...,None]+np.array((.9,.07,.03))*T[...,None]+np.array((.2,.75,1.))*J[...,None]
    sm=.5*C+.86*(Wt+R)+.93*G+.9*(Hd+T+J); ao=np.clip(.55+.45*shade,0,1)*paint+(1-paint)*.9
    cat=lambda a,b:np.concatenate([a,b[...,None]],-1)
    if own: png(RES+ID+"_Base.png",grow(col+(np.array((.92,.92,.92))*Wt[...,None]+np.array((.76,.05,.065))*R[...,None])*shade[...,None],hit))
    else: png(RES+ID+"_Rest.png",grow(col,hit)); png(RES+ID+"_Zones.png",grow(np.stack([Wt,R,shade],-1),hit))
    png(RES+ID+"_Emissive.png",grow(glow,hit)); png(RES+ID+"_Mask.png",cat(grow(np.stack([.25*C,ao,np.zeros_like(ao)],-1),hit),grow(sm,hit)))
    nn=oi.ImageBuf(W+CAR+"_NORMAL.png").get_pixels(oi.FLOAT)[::-1,:,:3]; g=np.clip(G,0,1)[...,None]; png(RES+ID+"_Normal.png",nn*(1-g)+np.array((.5,.5,1.))*g)
    np.save(W+"win_"+CAR+".npy",win.astype(np.uint8)); print("## saved",ID)
