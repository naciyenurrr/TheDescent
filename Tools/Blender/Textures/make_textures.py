"""Original tileable PBR textures for THE DESCENT. Run: blender -b --factory-startup --python make_textures.py -- <output folder>
Every map is computed (Fourier-filtered noise wraps around, so nothing shows a seam):
  T_<name>_D.png colour, T_<name>_N.png normal (OpenGL), T_<name>_M.png metallic (R) + occlusion (G) + smoothness (A)."""
import bpy, sys, os, numpy as np
ONLY=os.environ.get('TEX','')   # optional: write only this surface
OUT=sys.argv[-1]; S=1024; y,x=np.mgrid[0:S,0:S]/S
fx=np.fft.fftfreq(S)[None,:]*S; fy=np.fft.fftfreq(S)[:,None]*S; F=np.hypot(fx,fy); F[0,0]=1
def norm(a): a=a-a.min(); return a/a.max()
def noise(seed,beta,lo=1,hi=512,sx=1,sy=1):
    """Tileable noise: beta = roughness, lo..hi = features per tile, sx/sy stretch it (wood grain, brushed metal)."""
    r=np.random.default_rng(seed); f=np.hypot(fx*sx,fy*sy); f[0,0]=1
    a=np.fft.fft2(r.standard_normal((S,S)))*f**(-beta)*(f>=lo)*(f<=hi); a[0,0]=0; n=np.real(np.fft.ifft2(a)); return np.clip(n/n.std()/6+.5,0,1)
def step(a,b,v): t=np.clip((v-a)/(b-a),0,1); return t*t*(3-2*t)
def cracks(seed,width=.004,scale=3):
    n=noise(seed,1.6,scale,60); m=noise(seed+1,1.8,2,8); return (1-step(0,width,np.abs(n-.5)))*step(.56,.68,m)
def pits(seed,count,rmin,rmax):
    r=np.random.default_rng(seed); h=np.zeros((S,S))
    for _ in range(count):
        cx,cy,rad=r.random(),r.random(),r.uniform(rmin,rmax); dx=np.abs(x-cx); dy=np.abs(y-cy); d=np.hypot(np.minimum(dx,1-dx),np.minimum(dy,1-dy)*r.uniform(.8,1.25)); h=np.maximum(h,1-step(rad*.5,rad,d))
    return h
def lerp(a,b,t): return a+(b-a)*t[...,None]
def col(*c): return np.array(c,float)
def save(name,colour,height,smooth,metal=0,bump=1.0,occ=None):
    if ONLY and name!=ONLY: return
    def wr(a,suffix,data,alpha=False):
        im=bpy.data.images.new(name+suffix,S,S,alpha=alpha); im.colorspace_settings.name='Non-Color' if data else 'sRGB'; b=np.ones((S,S,4),np.float32); b[...,:a.shape[2]]=np.clip(a,0,1); im.pixels=b.ravel(); im.filepath_raw=f'{OUT}/T_{name}{suffix}.png'; im.file_format='PNG'; im.save()
    wr(colour,'_D',False); dx=(np.roll(height,-1,1)-np.roll(height,1,1))*bump*60; dy=(np.roll(height,-1,0)-np.roll(height,1,0))*bump*60; n=np.stack([-dx,-dy,np.ones_like(dx)],-1); n/=np.linalg.norm(n,axis=2,keepdims=True); wr(n*.5+.5,'_N',True)
    o=np.ones((S,S)) if occ is None else occ; m=np.stack([np.full((S,S),float(metal)) if np.isscalar(metal) else metal,o,np.zeros((S,S)),np.clip(smooth,0,1)],-1); wr(m,'_M',True,True); print('DOKU',name,'ort',colour.mean((0,1)).round(2))
soft,mid,fine=noise(1,2.2,1,20),noise(2,1.5,4,120),noise(3,.6,60,500)
# plaster wall: smooth render, faint damp stains, hairline cracks, a few chips
ck=cracks(10); chip=step(.90,.93,noise(12,1.7,5,90)); st=step(.5,.85,noise(13,2,1,12))
c=lerp(col(.60,.595,.57),col(.71,.70,.67),soft); c=c*(1-.13*st[...,None])*(.95+.1*mid[...,None])*(.97+.06*fine[...,None]); c=lerp(c,col(.40,.38,.35)*(.8+.4*mid[...,None]),chip*.42); c*=1-.45*ck[...,None]
save('Plaster',c,.5*mid*.05+fine*.012-chip*.05-ck*.035,.20+.08*soft-.1*chip,bump=.8)
# painted wall: the institution's old oil paint, a little worn
wear=step(.90,.94,noise(22,1.6,6,160)); c=lerp(col(.80,.79,.75),col(.88,.87,.83),noise(20,2,1,16)); c*=(.97+.05*noise(21,1,20,300)[...,None]); c=lerp(c,col(.60,.57,.52),wear*.75); c*=1-.3*cracks(24,.003)[...,None]
save('PaintedWall',c,noise(23,1.1,20,200)*.03-wear*.03,.38-.2*wear,bump=.7)
# concrete floor: power-trowelled, polished by feet, expansion joints every half tile
j=np.minimum(np.abs((x*2)%1-.0),1-(x*2)%1); k=np.minimum((y*2)%1,1-(y*2)%1); joint=1-step(.004,.009,np.minimum(j,k)); sw=noise(30,1.9,2,40); sp=step(.72,.80,noise(31,.9,60,300)); pol=noise(32,2.1,1,10)
c=lerp(col(.38,.38,.385),col(.53,.525,.51),sw)*(.95+.1*fine[...,None]); c=lerp(c,col(.28,.27,.26),sp*.45); c*=1-.55*joint[...,None]; c*=1-.4*cracks(33,.0035)[...,None]; c*=1-.22*step(.55,.8,noise(35,2,2,14))[...,None]
save('ConcreteFloor',c,mid*.02+fine*.006-sp*.012-joint*.09,.34+.28*pol-.25*joint-.1*sp,bump=.8)
# ceramic tiles 8 x 8 with grout
n=8; u,v=(x*n)%1,(y*n)%1; e=np.minimum(np.minimum(u,1-u),np.minimum(v,1-v)); g=1-step(.018,.034,e); r=np.random.default_rng(5).random((n,n)); tone=r[(y*n).astype(int),(x*n).astype(int)]
c=lerp(col(.78,.82,.80),col(.88,.91,.89),tone)*(.96+.08*soft[...,None]); dirt=step(.45,.8,mid)*step(.12,.0,e) if False else (1-step(.0,.13,e))*mid; c=lerp(c,col(.45,.44,.40),np.clip(g+dirt*.35,0,1))
save('Tiles',c,step(.015,.06,e)*.10+fine*.002+tone*.01,.78-.55*g-.2*dirt,bump=1,occ=1-.4*g)
# wood boards: 4 boards per tile, grain along x
b=4; row=(y*b).astype(int); gr=noise(40,1.3,3,400,sx=6,sy=1); g2=noise(41,1.0,30,500,sx=14,sy=1); shift=np.array([0,311,617,123]); idx=(np.arange(S)[None,:]+shift[row])%S; gr=np.take_along_axis(gr,idx,1); g2=np.take_along_axis(g2,idx,1); v=(y*b)%1; gap=1-step(.008,.02,np.minimum(v,1-v)); bt=np.array([.0,.6,.25,.9])[row]
rings=.5+.5*np.sin(gr*38); c=lerp(col(.36,.235,.14),col(.56,.39,.245),np.clip(.55*rings+.45*gr,0,1))*(.86+.22*bt[...,None])*(.9+.2*g2[...,None]); c*=1-.7*gap[...,None]
save('Wood',c,rings*.012+g2*.02-gap*.08,.30+.12*gr-.2*gap,bump=.8)
# steel: brushed, fingerprints, light scratches
br=noise(50,.7,8,500,sx=.6,sy=16) if False else noise(50,.7,8,500,sx=16,sy=1); sm=noise(51,2,2,24); c=lerp(col(.60,.61,.63),col(.72,.73,.745),br)*(.93+.12*sm[...,None])
save('Steel',c,br*.012,.50+.2*sm-.1*br,.85,bump=.6)
# painted metal, chipped down to rust at places
cp=step(.80,.82,noise(60,1.5,5,200)); ed=step(.77,.80,noise(60,1.5,5,200))-cp; ru=noise(61,1.2,8,300); c=lerp(col(.80,.80,.79),col(.90,.90,.885),soft)*(.95+.08*mid[...,None]); c=lerp(c,lerp(col(.30,.16,.09),col(.46,.27,.15),ru),cp); c*=1-.35*ed[...,None]
save('PaintedMetal',c,noise(62,.9,40,300)*.01-cp*.035+cp*ru*.03,.46-.3*cp+.06*sm,.12,bump=.8)
# rust
r1,r2=noise(70,1.6,3,200),noise(71,.8,30,500); c=lerp(lerp(col(.24,.12,.07),col(.50,.27,.13),r1),col(.60,.37,.20),step(.55,.8,r2)*.6)*(.8+.4*mid[...,None])
save('Rust',c,r1*.05+r2*.04,.14+.12*r1,.35,bump=1)
# woven cloth
w=96; a=np.sin(x*w*2*np.pi); d=np.sin(y*w*2*np.pi); wv=np.where(np.sign(np.sin(x*w*np.pi))*np.sign(np.sin(y*w*np.pi))>0,np.abs(a),np.abs(d)); fold=noise(80,2.6,1,10); c=lerp(col(.74,.74,.73),col(.96,.96,.95),wv*.6+.4*fold)*(.95+.1*fine[...,None])
save('Fabric',c,wv*.012+fold*.10,.06+0*fold,bump=.7)
# soil
p=pits(90,900,.004,.016); s1=noise(91,1.2,6,300); c=lerp(col(.13,.09,.06),col(.34,.25,.17),s1)*(.75+.5*p[...,None]); save('Soil',c,s1*.12+p*.07,.10+.05*s1,bump=1,occ=.7+.3*s1)
# leaf: midrib and side veins
u=np.abs(x-.5); vein=1-step(.004,.014,u); side=np.abs(((y-u*.9)*9)%1-.5); sv=(1-step(.02,.07,side))*step(.0,.02,u); c=lerp(col(.42,.60,.34),col(.60,.78,.46),noise(95,1.6,3,60)); c=lerp(c,col(.78,.88,.60),np.clip(vein+.45*sv,0,1)*.6); save('Leaf',c,-.05*vein-.02*sv+noise(96,1,10,80)*.02,.40-.1*sv,bump=1)
# walkway plate: steel with staggered raised lozenges, dark dirt between them, rubbed bright on top
n=10; u,v=x*n,y*n; a,b2=np.floor(u).astype(int),np.floor(v).astype(int); q=((a+b2)%2)==0; du,dv=u%1-.5,v%1-.5; p1=(du+dv)*.707; p2=(du-dv)*.707; along,across=np.where(q,p1,p2),np.where(q,p2,p1); loz=1-step(.75,1.0,np.sqrt((along/.44)**2+(across/.13)**2))
c=lerp(col(.16,.155,.15),col(.27,.26,.25),noise(100,1.5,3,120)); c=lerp(c,col(.50,.49,.47),loz*(.5+.5*noise(101,1.6,3,60))); ro=step(.62,.78,noise(102,1.7,3,120)); c=lerp(c,col(.33,.18,.10),ro*.6)
save('TreadPlate',c,loz*.07+fine*.006,.28+.25*loz-.15*ro,.6,bump=1,occ=.75+.25*loz)
