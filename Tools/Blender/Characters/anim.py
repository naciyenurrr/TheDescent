"""Transfers CMU motion capture onto the T-posed character skeleton and writes looping clips."""
import bpy,sys,os,math,numpy as np
S=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,S)
from bvh import Bvh
from mathutils import Matrix,Vector,Quaternion
A=sys.argv[sys.argv.index('--')+1:]; OUT,BV=A[0],A[1]
bpy.ops.wm.open_mainfile(filepath=f'{OUT}/Player.blend')
arm=next(o for o in bpy.data.objects if o.type=='ARMATURE')
for o in list(bpy.data.objects):
    if o!=arm and not o.name.endswith('LOD2'): bpy.data.objects.remove(o)
bones=[b.name for b in arm.data.bones]; par={b.name:(b.parent.name if b.parent else None) for b in arm.data.bones}
order=[]; 
def walk(b): order.append(b.name); [walk(c) for c in b.children]
for b in arm.data.bones:
    if not b.parent: walk(b)
R0={b.name:np.array(b.matrix_local.to_3x3()) for b in arm.data.bones}; H0={b.name:np.array(b.head_local) for b in arm.data.bones}
MAP=dict(Hips='Hips',Spine='LowerBack',Spine1='Spine',Spine2='Spine1',Neck='Neck',Head='Head')
for s in('Left','Right'):
    for n in('UpLeg','Leg','Foot','ToeBase','Shoulder','Arm','ForeArm','Hand'): MAP[s+n]=s+n
C=np.array([[1,0,0],[0,0,-1],[0,1,0]],float); LEG=H0['Hips'][2]
def rz(a): c,s=math.cos(a),math.sin(a); return np.array([[c,-s,0],[s,c,0],[0,0,1]])
def rx(a): c,s=math.cos(a),math.sin(a); return np.array([[1,0,0],[0,c,-s],[0,s,c]])
def ry(a): c,s=math.cos(a),math.sin(a); return np.array([[c,0,s],[0,1,0],[-s,0,c]])
def orth(M): u,_,v=np.linalg.svd(M); return u@v
class Clip:  # D[bone]: (n,3,3) world rotation relative to the T-pose, hips: (n,3)
    def __init__(s,D,hips): s.D=D; s.hips=hips; s.n=len(hips)
def load(f,t0,t1,fps=30):
    b=Bvh(f'{BV}/{f}.bvh'); idx=np.arange(max(1,int(t0*120)),min(b.n,int(t1*120)),120//fps)
    legs=b.P[idx,b.i('Hips'),1]; sc=LEG/np.percentile(b.P[1:,b.i('Hips'),1]-b.P[1:,b.i('LeftToeBase'),1].min(),95)
    D={k:np.stack([C@b.R[i,b.i(v)]@b.R[0,b.i(v)].T@C.T for i in idx]) for k,v in MAP.items()}
    return Clip(D,(b.P[idx,b.i('Hips')]@C.T)*sc)
def yaw(M): return math.atan2(M[1,0],M[0,0])
def face_forward(c,unspin=False):
    ys=np.unwrap([yaw(c.D['Hips'][i]) for i in range(c.n)])
    travel=c.hips[-1]-c.hips[0]
    a=np.full(c.n,ys.mean()) if not unspin else np.convolve(np.pad(ys,10,'edge'),np.ones(21)/21,'valid')
    for i in range(c.n):
        Z=rz(-a[i])
        for k in c.D: c.D[k][i]=Z@c.D[k][i]
    c.hips=np.stack([rz(-(a[i] if not unspin else a.mean()))@c.hips[i] for i in range(c.n)]); return c
def in_place(c):
    v=(c.hips[-1]-c.hips[0])/(c.n-1); line=np.arange(c.n)[:,None]*v; line[:,2]=0; c.hips=c.hips-line; c.hips[:,:2]-=c.hips[:,:2].mean(0)
    c.speed=float(np.linalg.norm(v[:2])*30); return c
def loop(c,k):  # the last k frames melt into the frames before the first one
    n=c.n-k
    for i in range(k):
        w=1-(i+1)/(k+1); w=w*w*(3-2*w)
        for b in c.D: c.D[b][i]=orth(w*c.D[b][n+i]+(1-w)*c.D[b][i])
        c.hips[i]=w*c.hips[n+i]+(1-w)*c.hips[i]
    for b in c.D: c.D[b]=np.concatenate([c.D[b][:n],c.D[b][:1]])
    c.hips=np.concatenate([c.hips[:n],c.hips[:1]]); c.n=n+1; return c
def fk(c,i):
    Rw={};Pw={}
    for b in order:
        p=par[b]; d=c.D[b][i] if b in c.D else (c.X[b][i] if hasattr(c,'X') and b in c.X else None)
        if p is None: Rw[b]=(d if d is not None else np.eye(3))@R0[b]; Pw[b]=c.hips[i].copy() if b=='Hips' else H0[b]
        else:
            Pw[b]=Pw[p]+Rw[p]@R0[p].T@(H0[b]-H0[p]); Rw[b]=d@R0[b] if d is not None else Rw[p]@R0[p].T@R0[b]
    return Rw,Pw
SOLE=[]
m=next(o for o in bpy.data.objects if o.type=='MESH'); 
for v in m.data.vertices:
    if v.co.z<.03 and v.groups:
        g=max(v.groups,key=lambda e:e.weight); n=m.vertex_groups[g.group].name
        if 'Foot' in n or 'Toe' in n: SOLE.append((n,np.array(v.co)))
SOLE=SOLE[::3]
def lowest(Rw,Pw): return min((Pw[n]+Rw[n]@R0[n].T@(q-H0[n]))[2] for n,q in SOLE)
def ground(c,smooth=2):
    d=np.array([lowest(*fk(c,i)) for i in range(c.n)])
    if smooth: d=np.convolve(np.concatenate([d[-smooth-1:-1],d,d[1:smooth+1]]),np.ones(2*smooth+1)/(2*smooth+1),'valid')
    c.hips[:,2]-=d; return c
def ground_run(c): # flight phases stay in the air
    d=min(lowest(*fk(c,i)) for i in range(c.n)); c.hips[:,2]-=d; return c
def crouch(c,drop,lean):
    """Lowers the hips and re-solves both legs so the feet stay exactly where the motion capture put them."""
    out={k:v.copy() for k,v in c.D.items()}; hips=c.hips.copy()
    for i in range(c.n):
        Rw,Pw=fk(c,i); hips[i]+=np.array([0,.10,-drop])
        for b in('Hips','Spine','Spine1','Spine2','Neck','Head','LeftShoulder','LeftArm','LeftForeArm','LeftHand','RightShoulder','RightArm','RightForeArm','RightHand'):
            f={'Hips':.45,'Spine':.65,'Spine1':.85,'Neck':.7,'Head':.3}.get(b,1.0); out[b][i]=rx(lean*f)@c.D[b][i]
        hipR=rx(lean*.45)@c.D['Hips'][i]
        for s in('Left','Right'):
            h=hips[i]+hipR@(H0[s+'UpLeg']-H0['Hips']); f=Pw[s+'Foot']; l1=np.linalg.norm(H0[s+'Leg']-H0[s+'UpLeg']); l2=np.linalg.norm(H0[s+'Foot']-H0[s+'Leg'])
            v=f-h; d=min(np.linalg.norm(v),l1+l2-.002); u=v/np.linalg.norm(v); a=math.acos(max(-1,min(1,(l1*l1+d*d-l2*l2)/(2*l1*d))))
            fw=np.array([.12 if s=='Left' else -.12,-1,0]); fw=fw-u*fw.dot(u); fw/=np.linalg.norm(fw); knee=h+u*math.cos(a)*l1+fw*math.sin(a)*l1
            def basis(z,front): z=z/np.linalg.norm(z); x=np.cross(front,z); x/=np.linalg.norm(x); return np.stack([x,np.cross(z,x),z],1)
            z1=h-knee; z2=knee-(h+u*d)
            out[s+'UpLeg'][i]=basis(z1,-fw)@np.diag([1,1,1.]) if False else align(z1,fw); out[s+'Leg'][i]=align(z2,fw)
    n=Clip(out,hips); n.speed=getattr(c,'speed',0); return n
def align(z,fw): # rotation that sends T-pose up (0,0,1) to z and keeps the knee pointing along fw (T-pose front is -Y)
    z=z/np.linalg.norm(z); y=-(fw-z*fw.dot(z)); y/=np.linalg.norm(y); x=np.cross(y,z); return np.stack([x,y,z],1)
def arms(c,fn):
    """fn(phase, side) -> world directions of the upper arm and forearm."""
    for i in range(c.n):
        t=i/(c.n-1)
        for s,x in(('Left',1),('Right',-1)):
            r=fn(t,s)
            if r is None: continue
            w=r[2] if len(r)>2 else 1
            for b,d in((s+'Arm',r[0]),(s+'ForeArm',r[1]),(s+'Hand',r[1])):
                d=np.array(d,float); d[0]*=x; q=np.array(Vector((x,0,0)).rotation_difference(Vector(d/np.linalg.norm(d))).to_matrix())
                c.D[b][i]=orth(w*q+(1-w)*c.D[b][i])
    return c
def copy(c): n=Clip({k:v.copy() for k,v in c.D.items()},c.hips.copy()); n.speed=getattr(c,'speed',0); return n
def stride(f):
    """One full stride (two steps), rolled so that every locomotion clip starts with the left foot furthest in front."""
    c=load(f,0,99); d=c.hips[-1]-c.hips[0]; d[2]=0; d/=np.linalg.norm(d); best=None
    for foot in('LeftFoot','RightFoot'):
        fr=np.array([(fk(c,i)[1][foot]-c.hips[i]).dot(d) for i in range(c.n)])
        for sg in(1,-1):
            q=fr*sg; pk=[i for i in range(1,c.n-1) if q[i]==q[max(0,i-7):i+8].max() and q[i]>.4*q.max()]
            for a,b in zip(pk,pk[1:]):
                k=min(5,c.n-1-b); 
                if best is None or k>best[2]: best=(a,b,k,foot,sg)
    a,b,k,foot,sg=best; print(f,'dongu',best,'kare',c.n); e=max(1,k)
    c=Clip({q:v[a:b+e+1] for q,v in c.D.items()},c.hips[a:b+e+1]); face_forward(c); in_place(c); loop(c,e); n=c.n-1
    lf=np.array([fk(c,i)[1]['LeftFoot'][1] for i in range(n)]); s=int(lf.argmin()); idx=np.append(np.arange(s,s+n)%n,s)
    sp=c.speed; c=Clip({q:v[idx] for q,v in c.D.items()},c.hips[idx]); c.speed=sp; return c
def fingers(c): # relaxed curl instead of flat T-pose hands
    c.X={}
    for s,x in(('Left',1),('Right',-1)):
        for i in range(c.n):
            hand=c.D[s+'Hand'][i]
            for fi,am in(('Index',.7),('Middle',.9),('Ring',1.05),('Pinky',1.15)):
                for j,w in((1,.38),(2,.85),(3,1.15)): c.X.setdefault(f'{s}Hand{fi}{j}',[]).append(hand@ry(x*am*w))
            for j,w in((1,.1),(2,.25),(3,.4)): c.X.setdefault(f'{s}HandThumb{j}',[]).append(hand@rz(x*w))
    return c
clips={}
walk_=ground(stride('07_01')); clips['Walk']=walk_
clips['WalkSlow']=ground(stride('07_04')); clips['Run']=ground_run(stride('09_01'))
def still(f,a,b,k,un=False): c=face_forward(load(f,a,b),un); c.hips[:,:2]-=c.hips[:,:2].mean(0); return ground(loop(c,k))
clips['Idle']=still('18_08',3.2,8.6,24); clips['LookAround']=still('40_11',1.6,5.8,24); clips['Talk']=still('18_08',9.6,17.2,24)
clips['Sit']=still('13_04',33.4,37.4,24)
def spin(f,a,b,k):
    c=load(f,a,b); ys=np.unwrap([yaw(c.D['Hips'][i]) for i in range(c.n)]); print('donus derece',round(math.degrees(ys[-1]-ys[0])))
    for i in range(c.n):
        for q in c.D: c.D[q][i]=rz(-ys[i])@c.D[q][i]
    c.hips[:,:2]=0; return ground(loop(c,k))
clips['Turn']=spin('69_10',7.6,9.2,8)
clips['CrouchIdle']=ground(crouch(clips['Idle'],.30,.50)); clips['CrouchWalk']=ground(crouch(clips['WalkSlow'],.28,.55)); clips['CrouchWalk'].speed=clips['WalkSlow'].speed
cap=crouch(clips['Idle'],.10,.12); clips['Captured']=ground(arms(cap,lambda t,s:((.75,-.15,.62),(-.12,-.1,.98))))
al=crouch(clips['Idle'],.07,.16); clips['Alert']=ground(arms(al,lambda t,s:((.32,-.42,-.85),(-.10,-.93,.36+.03*math.sin(t*6.283)))))
rc=copy(clips['Idle']); n=22; rc=Clip({k:v[:n] for k,v in rc.D.items()},rc.hips[:n]); clips['Reach']=ground(arms(rc,lambda t,s:None if s=='Left' else ((.12,-.92,-.22),(.0,-.98,-.05),math.sin(math.pi*t)**.8)))
# ---------------- write actions ----------------
sc=bpy.context.scene; sc.render.fps=30; report=[]
for pb in arm.pose.bones: pb.rotation_mode='QUATERNION'
arm.animation_data_create()
for name,c in clips.items():
    fingers(c); act=bpy.data.actions.new(name); act.use_fake_user=True; arm.animation_data.action=act; prev={}
    lo=[];slide=[]
    for i in range(c.n):
        Rw,Pw=fk(c,i); lo.append(lowest(Rw,Pw)); slide.append((Pw['LeftToeBase'].copy(),Pw['RightToeBase'].copy()))
        for b in order:
            p=par[b]; L=(R0[p].T@R0[b]).T@(Rw[p].T@Rw[b]) if p else R0[b].T@Rw[b]
            q=Matrix(orth(L).tolist()).to_quaternion()
            if b in prev and prev[b].dot(q)<0: q.negate()
            prev[b]=q; pb=arm.pose.bones[b]; pb.rotation_quaternion=q; pb.keyframe_insert('rotation_quaternion',frame=i)
        pb=arm.pose.bones['Hips']; pb.location=Vector((R0['Hips'].T@(c.hips[i]-H0['Hips'])).tolist()); pb.keyframe_insert('location',frame=i)
    act.frame_range=(0,c.n-1); act.use_frame_range=True
    report.append(f"{name}: {c.n-1} kare, {(c.n-1)/30:.2f} s, dogal hiz {getattr(c,'speed',0):.2f} m/s, taban {min(lo)*100:.1f}..{max(lo)*100:.1f} cm")
print('\n'.join(['HAREKET '+r for r in report]))
arm.name='Armature'
bpy.ops.wm.save_as_mainfile(filepath=f'{OUT}/Animations.blend',compress=True)
for o in list(bpy.data.objects):
    if o!=arm: o.select_set(False)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=f'{OUT}/AN_Humanoid.fbx',use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_force_startend_keying=True,bake_anim_simplify_factor=0,apply_scale_options='FBX_SCALE_UNITS',use_armature_deform_only=False)
# contact sheet: four moments of every clip
sc.render.engine='BLENDER_WORKBENCH'; sc.display.shading.light='STUDIO'; sc.render.resolution_x=200; sc.render.resolution_y=240; cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); cam.data.type='ORTHO'; cam.data.ortho_scale=2.3; sc.collection.objects.link(cam); sc.camera=cam; cam.location=(3.2,-3.2,1.0); cam.rotation_euler=(math.pi/2,0,math.pi/4)
rows=[]
for name,c in clips.items():
    arm.animation_data.action=bpy.data.actions[name]
    try: arm.animation_data.action_slot=bpy.data.actions[name].slots[0]
    except Exception as e: print(e)
    row=[]
    for j in range(5):
        sc.frame_set(int((c.n-1)*j/5)); sc.render.filepath=f'{OUT}/_f.png'; bpy.ops.render.render(write_still=True); im=bpy.data.images.load(f'{OUT}/_f.png'); row.append(np.array(im.pixels[:],np.float32).reshape(240,200,4)); bpy.data.images.remove(im)
    rows.append(np.concatenate(row,1))
half=(len(rows)+1)//2; rows+= [np.ones_like(rows[0])]*(2*half-len(rows)); img=np.concatenate([np.concatenate([rows[i],rows[i+half]],1) for i in range(half)][::-1],0)
o=bpy.data.images.new('s',img.shape[1],img.shape[0]); o.pixels=img.ravel(); o.filepath_raw=f'{OUT}/anim.png'; o.file_format='PNG'; o.save(); print('SIRA',list(clips))
