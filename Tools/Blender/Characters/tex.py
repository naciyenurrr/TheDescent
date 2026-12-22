"""Resizes the used textures and turns recoloured cloth / hair into neutral grey, so the material colour sets the final colour."""
import bpy,sys,os,glob,json,numpy as np
O,DST=sys.argv[-2:]; os.makedirs(DST,exist_ok=True); done={}
KEEP={'shoes01','shoes02','shoes03','toigo_ankle_boots_male','toigo_mj_cloth_shoes','toigo_flats','toigo_male_double-breasted_suit','male_elegantsuit01','namuhekam_male_polo_shirt_','fedora01','cortu_cargo_pants','toigo_wool_pants'}
def rd(p,s,data=False):
    im=bpy.data.images.load(p); im.colorspace_settings.name='Non-Color' if data else 'sRGB'; al=im.depth in(32,64)
    if im.size[0]>s or im.size[1]>s: im.scale(s,s)
    a=np.array(im.pixels[:],np.float32).reshape(im.size[1],im.size[0],4); bpy.data.images.remove(im); return a,al
def wr(a,p,alpha):
    o=bpy.data.images.new('o',a.shape[1],a.shape[0],alpha=alpha); o.pixels=np.clip(a,0,1).ravel(); o.filepath_raw=p; o.file_format='PNG' if alpha else 'JPEG'; sc=bpy.context.scene; o.save(quality=92) if not alpha else o.save(); bpy.data.images.remove(o)
for f in glob.glob(O+'/*.json'):
    j=json.load(open(f))
    for n,m in j['mats'].items():
        if n in done: continue
        t=m['tex']; k=m['kind']; al=k in('Hair','Brow','Lash','Eyes'); e={}; grey=k in('Hair','Brow') or(k=='Cloth' and m['asset'] not in KEEP)
        if 'di' in t:
            a,_=rd(t['di'],2048 if k=='Skin' else 1024)
            if 'ao' in t and k=='Cloth': b,_=rd(t['ao'],a.shape[0],True); a[...,:3]*=(.35+.65*b[...,:1]) if b.shape==a.shape else 1
            if grey:
                l=a[...,:3]@np.array([.3,.59,.11],np.float32); w=a[...,3]>.5; mean=l[w].mean(); l=np.clip(l/mean*(.62 if k=='Cloth' else .7),0,1); a[...,:3]=l[...,None]
            e['d']=f"T_{m['asset']}_D.{'png' if al else 'jpg'}"; wr(a,f"{DST}/{e['d']}",al)
        if 'no' in t and k=='Cloth' : a,_=rd(t['no'],1024,True); e['n']=f"T_{m['asset']}_N.jpg"; wr(a,f"{DST}/{e['n']}",False)
        done[n]=e; print('DOKU',n,e,'gri' if grey else '')
chars=[]
for f in sorted(glob.glob(O+'/*.json')):
    j=json.load(open(f)); chars.append(dict(name=j['name'],height=round(j['height'],3),materials=[dict(slot=n,kind=m['kind'],color=m['tint'],diffuse=done[n].get('d',''),normal=done[n].get('n','')) for n,m in j['mats'].items()]))
json.dump(dict(characters=chars),open(DST+'/../characters.json','w'),indent=1)
