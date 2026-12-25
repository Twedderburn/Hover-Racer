import numpy as np,OpenImageIO as oi
N=2048; W="D:/Cowork/TetsuTest/work/cars/"
def blur(a,r):
    k=np.exp(-.5*(np.arange(-3*r,3*r+1)/r)**2).astype(np.float32); k/=k.sum()
    for ax in(0,1): a=sum(w*np.roll(a,i-3*r,ax) for i,w in enumerate(k))
    return a
def grow(a,hit,n=10):
    a,hit=a.copy(),hit.copy()
    for _ in range(n):
        for ax,d in((0,1),(0,-1),(1,1),(1,-1)):
            h=np.roll(hit,d,ax)&~hit; a[h]=np.roll(a,d,ax)[h]; hit|=h
    return a
def png(path,a):
    a=(np.clip(a,0,1)*255+.5).astype(np.uint8)[::-1]; s=oi.ImageSpec(N,N,a.shape[2],oi.UINT8); s.attribute("oiio:UnassociatedAlpha",1)
    o=oi.ImageOutput.create(path); o.open(path,s); o.write_image(np.ascontiguousarray(a)); o.close()
