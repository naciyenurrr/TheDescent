"""Screen contents and paper sheets (original, drawn by script). Run: python Tools/generate_screens.py <out folder>"""
import sys, numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
OUT=sys.argv[1]; r=np.random.default_rng(9)
def font(n,s):
    for f in(n,'consola.ttf','arial.ttf'):
        try: return ImageFont.truetype(f,s)
        except OSError: pass
def crt(im):
    a=np.asarray(im.convert('RGB'),float); a[1::3]*=.62; h,w=a.shape[:2]; y,x=np.mgrid[-1:1:h*1j,-1:1:w*1j]; a*=np.clip(1.15-.45*(x*x+y*y),0,1)[...,None]; return Image.fromarray(np.clip(a,0,255).astype(np.uint8))
im=Image.new('RGB',(512,384),(2,10,4)); d=ImageDraw.Draw(im); f=font('consola.ttf',19)
for i,l in enumerate(['TORTU PROGRAMI / TERMINAL','--------------------------','HAT 1 ........ AKTIF','HAT 2 ........ AKTIF','HAT 3 ........ SINYAL YOK','','DENEK ........ 41','INIS ......... 41','DURUM ........ IZLENIYOR','','KOD GIRIN > _']): d.text((36,44+i*27),l,font=f,fill=(120,255,150))
g=im.filter(ImageFilter.GaussianBlur(3)); crt(Image.fromarray(np.maximum(np.asarray(im),np.asarray(g)))).save(OUT+'/T_ScreenTerminal.png')
# paper sheet used by the document viewer: fibres, stains, folded edges
h,w=1024,1024
def noise(b):
    F=np.hypot(np.fft.fftfreq(h)[:,None]*h,np.fft.fftfreq(w)[None]*w); F[0,0]=1; n=np.real(np.fft.ifft2(np.fft.fft2(r.standard_normal((h,w)))*F**-b)); n-=n.min(); return n/n.max()
n1,n2=noise(2.1),noise(.7); y,x=np.mgrid[0:1:h*1j,0:1:w*1j]; edge=np.minimum(np.minimum(x,1-x),np.minimum(y,1-y)); base=np.array([226,215,190.])[None,None]*np.ones((h,w,1))
base*=(.93+.09*n1+.05*n2)[...,None]; base*=(1-.30*np.exp(-edge/.03)*(.5+n1))[...,None]
for c in(.5,): k=np.exp(-((y-c)/.0025)**2); base*=(1-.10*k)[...,None]; k2=np.exp(-((y-c-.004)/.003)**2); base*=(1+.05*k2)[...,None]
ring=np.hypot(x-.86,y-.9); s=np.exp(-((ring-.075)/.004)**2)*(.4+.6*n1); base*=1-s[...,None]*np.array([.18,.26,.38])
Image.fromarray(np.clip(base,0,255).astype(np.uint8)).save(OUT+'/T_PaperSheet.png')
# soft dark panel with grain for the interface, fading to the right
W,H=512,128; X=np.linspace(0,1,W)[None].repeat(H,0); Y=np.linspace(0,1,H)[:,None].repeat(W,1); a=np.clip((1-X)**.8,0,1)*np.clip(np.minimum(Y,1-Y)*9,0,1); Image.fromarray(np.dstack([np.full((H,W),10),np.full((H,W),12),np.full((H,W),15),(a*175)]).astype(np.uint8),'RGBA').save(OUT+'/T_PanelFade.png')
N=64; Y,X=np.mgrid[-1:1:N*1j,-1:1:N*1j]; q=np.hypot(X,Y); a=np.exp(-((q-.72)/.12)**2); Image.fromarray(np.dstack([np.full((N,N),255)]*3+[(a*255)]).astype(np.uint8),'RGBA').save(OUT+'/T_FocusRing.png')
# radial vignette for danger
N=256; Y,X=np.mgrid[-1:1:N*1j,-1:1:N*1j]; a=np.clip(np.hypot(X,Y)-.55,0,1)**1.3; Image.fromarray(np.dstack([np.full((N,N),255)]*3+[np.clip(a*330,0,255)]).astype(np.uint8),'RGBA').save(OUT+'/T_Vignette.png')
