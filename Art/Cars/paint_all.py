# A car's paint.  paint_all.py <car> show|race.  Keeping what is in the Tripo picture: seats, bulbs, lamp segments, seals, shut lines.  Only the body colour is replaced.
import sys,os,numpy as np,OpenImageIO as oi,time
from concurrent.futures import ThreadPoolExecutor
POOL=ThreadPoolExecutor(8); M="D:/Cowork/HoverRacerDev/cars4k/"; CAR,KIND=sys.argv[1:3]; SHOW=KIND=="show"; TETSU=CAR=="Tetsu"; N=4096 if SHOW else 2048; SRC=M if SHOW else "D:/Cowork/TetsuTest/work/cars/"; OUT=M+("new/" if SHOW else "race/"); os.makedirs(OUT,exist_ok=True); ID="Car" if CAR=="Ryusei" and not SHOW else CAR; t0=time.time()
FONT="D:/Cowork/HoverRacerDev/HoverRacer/Assets/Resources/Fonts/SairaExtraCondensed-ExtraBold.ttf"
def blur(a,r):   # three running means, close to a soft round brush
    a=np.asarray(a,np.float32); r=max(1,r*N//4096)
    for _ in range(3):
        for ax in(0,1):
            p=np.concatenate([np.take(a,range(N-r-1,N),ax),a,np.take(a,range(r),ax)],ax); c=np.cumsum(p,ax,dtype=np.float64); lo=np.take(c,range(N),ax); hi=np.take(c,range(2*r+1,2*r+1+N),ax); a=((hi-lo)/(2*r+1)).astype(np.float32)
    return a
_near={}
def nearest(hit,n):   # for every empty texel: the painted texel it copies.  Worked out once
    idx=np.arange(N*N,dtype=np.int32).reshape(N,N); h0=hit.copy()
    for _ in range(n):
        for ax,d in((0,1),(0,-1),(1,1),(1,-1)): h=np.roll(h0,d,ax)&~h0; idx[h]=np.roll(idx,d,ax)[h]; h0|=h
    return idx
def grow(a,hit,n=16):
    if n not in _near: _near[n]=nearest(hit,n)
    return a.reshape(N*N,-1)[_near[n].ravel()].reshape(a.shape)
def png(name,a):
    a=(np.clip(a,0,1)*255+.5).astype(np.uint8)[::-1]; s=oi.ImageSpec(N,N,a.shape[2],oi.UINT8); s.attribute("oiio:UnassociatedAlpha",1); o=oi.ImageOutput.create(OUT+name); o.open(OUT+name,s); o.write_image(np.ascontiguousarray(a)); o.close()
read=lambda n:oi.ImageBuf(M+("" if SHOW else "r_")+CAR+n).get_pixels(oi.FLOAT)[::-1,:,:3]
step=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
d=dict(np.load(SRC+"pos_"+CAR+".npz")); hit=d["h"]; rgb=grow(d["c"].astype(np.float32),hit,6); x,y,z=[d["p"][...,i] for i in range(3)]; nor=d["n"]; ax=np.abs(x); win=np.load(SRC+"win_"+CAR+".npy")
top,low=rgb.max(-1),rgb.min(-1); sat=top-low; lum=rgb@np.array((.3,.6,.1),np.float32); print("## loaded",round(time.time()-t0),flush=True)
box=lambda a,b,c,e:(ax>a)&(ax<b)&(z>c)&(z<e)
# --- what is what
if not TETSU:   # shine painted on red panels is not white paint, and Kuma's bonnet vents are not paint at all
    win=win.copy(); pink=blur(grow(rgb[...,0]-rgb[...,1:].max(-1),hit,6),3); near=blur(grow((win==1).astype(np.float32),hit,6),14)
    win[(win==0)&((pink>.09)|(near>.62)|((CAR=="Tsubame")&(y<-1.0)&(ax<.13)&(nor[...,2]>.2)))]=1
    if CAR=="Kuma": win[(win==0)&(y>-1.7)&(y<-1.15)&(ax>.46)&(ax<.82)&(blur(low,2)<.66)]=6
cab=(z>.17)&(y>-1.15)&(y<1.78)&(ax<.92); glass=(win==2); seal=glass&(blur(top,2)<.17); glass&=~seal
head=(win==3)&(y<-1.995); tailbox=(y>1.98)&(z>-.055)&(z<.145)&(ax>.27)&((nor[...,1]>.25)|(ax>.8)); tail=tailbox&(rgb[...,0]-rgb[...,2]>.10)&(top>.12); clear=tailbox&~tail&box(.27,.42,-.055,.015)&(top>.2)&(top<.62)
blink=(y<-1.7)&box(.54,.82,-.30,-.20)&(win==1); pods=(win==4)&~tailbox; jet=(win==5)
if not TETSU:
    seal=np.zeros_like(glass); glass=win==2; head=win==3; pods=(win==4)&(z<-.44); tail=(win==4)&~pods; clear=blink=np.zeros_like(tail)
lens=tail|clear|blink; W0=((win==0)|(TETSU&(win==3)&(y>=-1.995)))&~lens&~seal; R0=(win==1)&~lens&~seal; C0=~(W0|R0|glass|head|lens|pods|jet)
soft=lambda m:blur(grow(m.astype(np.float32),hit,6),1); nearest_ready=grow(hit,hit,6); ws=list(POOL.map(soft,(W0,R0,glass,head,lens,pods,jet,C0))); tot=sum(ws); Wt,R,G,Hd,Ln,Pd,J,C=[w/np.maximum(tot,1e-4) for w in ws]; print("## parts",[round(float(m[hit].mean()),3) for m in(W0,R0,glass,head,lens,pods,jet,C0)],flush=True)
# --- shut lines and small gaps: narrow and darker than the paint around them.  Broad shading is dropped: the game lights the car itself
def lines(mask,ch,r):
    m=(mask&hit).astype(np.float32); mean=blur(ch*m,r)/np.maximum(blur(m,r),1e-3); return np.where(mask,np.clip((mean-ch)/np.maximum(mean,.05)-.035,0,1),0)
ln=np.maximum(lines(W0,low,14),lines(R0,rgb[...,0],14)); gap=step(.03 if TETSU else .09,.30,ln); print("## lines",round(float((gap>.5)[hit].mean()),4),round(time.time()-t0),flush=True)
ao=read("_ao.png")[...,0]; shade=(1-.80*gap)*(.80+.20*step(.25,.85,ao))
# --- the name on the side, in the other paint colour
tb=oi.ImageBuf(M+"name_"+CAR+".png"); tx=tb.get_pixels(oi.FLOAT)[...,0]; cols=np.where(tx.max(0)>.5)[0]; rows=np.where(tx.max(1)>.5)[0]; tx=tx[rows[0]:rows[-1]+1,cols[0]:cols[-1]+1]; th,tw=tx.shape
H=.105; Lw=H*tw/th; cy,z0=dict(Tetsu=(.50,-.325),Ryusei=(-.15,-.27),Hayate=(.32,-.20),Tsubame=(1.30,-.06),Kuma=(0,-.28))[CAR]; y0=cy-Lw/2; side=(np.abs(nor[...,0])>.6)&(ax>(.75 if TETSU else .5))&(W0|R0)
u=np.where(x>0,y-y0,(y0+Lw)-y)/Lw; u=u+0; v=(z-z0)/H; slant=u-.0*v; ins=side&(slant>0)&(slant<1)&(v>0)&(v<1)
D=np.zeros((N,N),np.float32); D[ins]=tx[np.clip(((1-v[ins])*th).astype(int),0,th-1),np.clip((slant[ins]*tw).astype(int),0,tw-1)]; D=blur(D,1)*(side|ins); Wt,R=Wt*(1-D)+R*D,R*(1-D)+Wt*D; print("## name",int(ins.sum()),flush=True)
paint=np.clip(Wt+R,0,1)
# --- colours of everything that is not paint, straight from the picture
gam=lambda c,g,k:np.clip(c,0,1)**g*k
s3=lambda m:m[...,None]
trim=np.clip(.035+gam(rgb,1.15,.62),0,.62); inside=gam(rgb,1.7,.50)*np.array((.86,.95,1.),np.float32)
lampc=gam(rgb,1.4,.82); lensc=gam(rgb,1.0,.80)
blu=rgb[...,2]-rgb[...,0]; rim=J*step(.30,.62,lum)*(1 if TETSU else 1-step(.03,.10,blu)); rest=trim*s3(C)+inside*s3(G)+lampc*s3(Hd)+lensc*s3(Ln)+np.array((.35,.02,.02))*s3(Pd)+(gam(rgb,1,.8)*s3(1-rim)+.72*s3(rim))*s3(J)
# --- light comes from the bulbs, not from the whole lamp
lo,hi=(.80,.97) if TETSU else np.percentile(lum[head&hit],[45,88]); print("## bulbs",lo,hi); bulb=step(lo,hi,blur(lum,1)); gr=np.array((.90,.96,1.)); glow=gr*s3(Hd*(.05+.95*bulb))
t2=np.clip(rgb,0,1)**2.0*(1 if TETSU else 1.45); glow=glow+t2*s3(soft(tail))*.62+np.array((.9,.07,.03))*s3(Pd)+np.array((.2,.75,1.))*s3(J*(1-rim))*s3(.25+.75*step(.15,.5,rgb[...,2]) if TETSU else .06+.94*step(.03,.16,blu))
# --- how shiny: paint and glass are wet, trim is satin, seals and the underside are dull
tr=np.where(z<-.38,.38,.52); chrome=C*step(.42,.66,lum)*(sat<.12)*TETSU; sm=.86*paint*(1-.5*gap)+.96*G+.94*(Hd+Ln)+.9*(Pd+J)+C*(tr*(1-chrome)+.88*chrome)
metal=.9*np.clip(chrome+rim,0,1); occ=np.clip(ao,0,1)**1.15*(1-.5*gap*paint); occ=occ*(1-G)+G
coat=np.clip(paint*(1-gap)+G*.0+Hd+Ln+Pd,0,1)
if CAR=="Ryusei":
    png(ID+"_Base.png",grow(rest+(np.array((.92,.92,.92))*s3(Wt)+np.array((.76,.05,.065))*s3(R))*s3(shade),hit))
    k=N//2048; half=lambda q:q.reshape(2048,k,2048,k).mean((1,3)).astype(np.float32); np.savez(OUT+"zones_Ryusei.npz",W=half(Wt),R=half(R),S=half(shade),hit=hit[::k,::k])
else: png(ID+"_Rest.png",grow(rest,hit)); png(ID+"_Zones.png",grow(np.stack([Wt,R,shade],-1),hit));
png(ID+"_Emissive.png",grow(glow,hit)); png(ID+"_Mask.png",np.concatenate([grow(np.stack([metal,occ,np.zeros_like(occ)],-1),hit),s3(grow(sm,hit))],-1)); png(ID+"_Coat.png",s3(grow(coat,hit)).repeat(3,-1)); print("## maps",round(time.time()-t0),flush=True)
# --- normals: drop the small waves of the made-up surface, keep real edges, and cut the shut lines in
nn=read("_n2.png")*2-1; tilt=np.hypot(nn[...,0],nn[...,1]); keep=np.where(C>.5,step(.02,.10,tilt),step(.10,.30,tilt))*(1-G); xy=nn[...,:2]*s3(keep)
h=-blur(gap*(paint>.5),1)*2.2; xy[...,0]-=(np.roll(h,-1,1)-np.roll(h,1,1))*.5; xy[...,1]-=(np.roll(h,-1,0)-np.roll(h,1,0))*.5; xy=np.clip(xy,-.8,.8); q=np.dstack([xy,np.sqrt(np.clip(1-(xy**2).sum(-1),.05,1))]); q/=np.linalg.norm(q,axis=-1,keepdims=True); png(ID+"_Normal.png",grow(q,hit)*.5+.5)
print("## done",round(time.time()-t0))
