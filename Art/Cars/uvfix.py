# Separates parts of the surface that landed on the same place in the texture.
import bpy, numpy as np, math
from collections import deque
def tris(me,R):
    me.calc_loop_triangles(); n=len(me.loop_triangles)
    co=np.empty(len(me.vertices)*3,np.float32); me.vertices.foreach_get("co",co); co=co.reshape(-1,3)
    vi=np.empty(n*3,np.int32); me.loop_triangles.foreach_get("vertices",vi); li=np.empty(n*3,np.int32); me.loop_triangles.foreach_get("loops",li)
    uv=np.empty(len(me.loops)*2,np.float32); me.uv_layers[0].data.foreach_get("uv",uv); uv=uv.reshape(-1,2)
    return co[vi].reshape(-1,3,3),uv[li].reshape(-1,3,2),li.reshape(-1,3),uv,vi.reshape(-1,3)
def cells(t,R):
    a,b,c=t*R-.5; det=(b[0]-a[0])*(c[1]-a[1])-(c[0]-a[0])*(b[1]-a[1])
    if abs(det)<1e-9: return None
    x0,x1=math.floor(min(a[0],b[0],c[0])),math.ceil(max(a[0],b[0],c[0])); y0,y1=math.floor(min(a[1],b[1],c[1])),math.ceil(max(a[1],b[1],c[1]))
    X,Y=np.meshgrid(np.arange(x0,x1+1),np.arange(y0,y1+1)); v=((X-a[0])*(c[1]-a[1])-(c[0]-a[0])*(Y-a[1]))/det; w=((b[0]-a[0])*(Y-a[1])-(X-a[0])*(b[1]-a[1]))/det; u=1-v-w
    k=(u>=-.001)&(v>=-.001)&(w>=-.001); return (Y[k]%R,X[k]%R,u[k],v[k],w[k]) if k.any() else None
def layers(me,R=1024,far=.03):
    """Layer number per triangle: triangles of one layer never cover each other. Follows neighbours, so pieces stay whole."""
    P,U,L,uv,V=tris(me,R); n=len(P); C=[cells(U[i],R) for i in range(n)]; edge={}; nb=[[] for _ in range(n)]
    for i in range(n):
        for j in range(3):
            a,b=j,(j+1)%3; ka=(V[i][a],*np.round(U[i][a],5)); kb=(V[i][b],*np.round(U[i][b],5)); k=(ka,kb) if ka<kb else (kb,ka)
            if k in edge: nb[i].append(edge[k]); nb[edge[k]].append(i)
            else: edge[k]=i
    lay=np.full(n,-1); left=list(range(n)); cur=0
    while left and cur<12:
        own=np.full((R,R,3),np.nan,np.float32); todo=set(left); refused=set()
        for s in left:
            if s not in todo: continue
            q=deque([s]); todo.discard(s)
            while q:
                i=q.popleft(); c=C[i]; ok=True
                if c:
                    p=c[2][:,None]*P[i][0]+c[3][:,None]*P[i][1]+c[4][:,None]*P[i][2]; o=own[c[0],c[1]]; ok=not (np.linalg.norm(o-p,axis=1)>far).any()
                    if ok: own[c[0],c[1]]=p
                if not ok: refused.add(i); continue
                lay[i]=cur
                for m in nb[i]:
                    if m in todo: todo.discard(m); q.append(m)
        left=sorted(refused); cur+=1
    return lay,L,uv
