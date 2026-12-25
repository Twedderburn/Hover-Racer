# Straight-on views with a ruler in metres.  <blender python> ortho.py <car> <view> [c|r] [x0 x1 y0 y1]
import sys, numpy as np, OpenImageIO as oi
W="D:/Cowork/HoverRacerDev/cars4k/"
LIM={"front":(-1.25,1.25,-.75,.8),"rear":(-1.25,1.25,-.75,.8),"side":(-2.45,2.45,-.75,.8),"top":(-2.45,2.45,-1.25,1.25)}
GL=dict(zip("0123456789-.",["757575757"and"111101101101111","010110010010111","111001111100111","111001111001111","101101111001001","111100111001111","111100111101111","111001010010010","111101111101111","111101111001111","000000111000000","000000000000010"]))
def text(im,x,y,s,k=2):
    for ch in s:
        g=np.array([int(q) for q in GL[ch]]).reshape(5,3).repeat(k,0).repeat(k,1); t=im[y:y+5*k,x:x+3*k]; g=g[:t.shape[0],:t.shape[1]]; t[:]=np.where(g[...,None]>0,np.array((0,0,.8)),t*.6+.4); x+=4*k
def view(d,v,box=None,kind="c",wide=1000,col=None):
    h=d["h"]; p=d["p"][h]; n=d["n"][h]
    c=col[h] if col is not None else d["c"][h].astype(np.float32) if kind=="c" else np.repeat(d["r"][h].astype(np.float32)[:,None],3,1)
    a,b,dep,face={"front":(0,2,-p[:,1],-n[:,1]),"rear":(0,2,p[:,1],n[:,1]),"side":(1,2,p[:,0],n[:,0]),"top":(1,0,p[:,2],n[:,2])}[v]
    u,w=p[:,a],p[:,b]; x0,x1,y0,y1=box or LIM[v]; S=wide/(x1-x0); iw,ih=wide,int(round((y1-y0)*S))
    ok=(face>.02)&(u>x0)&(u<x1)&(w>y0)&(w<y1); u,w,dep,c=u[ok],w[ok],dep[ok],c[ok]; o=np.argsort(dep); im=np.full((ih,iw,3),.5,np.float32)
    X=((u-x0)*S).astype(int)[o]; Y=((y1-w)*S).astype(int)[o]; c=c[o]; r=max(1,int(S*.0025))
    for dy in range(-r,r+1):
        for dx in range(-r,r+1): im[np.clip(Y+dy,0,ih-1),np.clip(X+dx,0,iw-1)]=c
    st=.1 if x1-x0>1.3 else .05; lab=[]
    for t in np.arange(np.ceil(x0/st-1e-6)*st,x1,st): q=min(iw-1,int((t-x0)*S)); f=.45 if round(t/st)%5==0 else .2; im[:,q]=im[:,q]*(1-f)+np.array((0,.9,0))*f; lab.append((q+2,12,"%.2f"%t))
    for t in np.arange(np.ceil(y0/st-1e-6)*st,y1,st): q=min(ih-1,int((y1-t)*S)); f=.45 if round(t/st)%5==0 else .2; im[q]=im[q]*(1-f)+np.array((0,.9,0))*f; lab.append((2,q+12,"%.2f"%t))
    for x,y,t in lab: text(im,x,max(0,y-11),t)
    B=oi.ImageBuf(np.ascontiguousarray(im))
    return B
if __name__=="__main__":
    car,v=sys.argv[1:3]; k=[a for a in sys.argv[3:] if a in("c","r")]; b=[float(a) for a in sys.argv[3:] if a not in("c","r")]
    B=view(np.load(W+"pos_"+car+".npz"),v,b or None,k[0] if k else "c"); B.write(W+"o_%s_%s.png"%(car,v)); print(B.geterror())
