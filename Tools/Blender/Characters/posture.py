"""Straightens how everybody stands: upright idle on two feet, arms close to the body, palms in, relaxed fingers.
Reads the finished clips (Animations.blend), so the motion capture files are not needed.
blender -b --python posture.py -- OUT SOURCE_DIR   (OUT must hold Player.blend, SOURCE_DIR the old Animations.blend)"""
import os
HERE=os.path.dirname(os.path.abspath(__file__)); __src=open(os.path.join(HERE,'anim.py'),encoding='utf-8').read()
__setup,__rest=__src.split('clips={}\n',1); __derived=__rest[__rest.index("clips['CrouchIdle']"):__rest.index('# ---------------- write')]; __write=__rest[__rest.index('# ---------------- write'):]
exec(__setup)
with bpy.data.libraries.load(f'{BV}/Animations.blend') as (a,b): b.actions=list(a.actions)
arm.animation_data_create(); sc=bpy.context.scene; clips={}
for pb in arm.pose.bones: pb.rotation_mode='QUATERNION'
for act in list(bpy.data.actions):
    if act.name.split('.')[0]!=act.name: continue
    arm.animation_data.action=act
    if act.slots: arm.animation_data.action_slot=act.slots[0]
    n=int(act.frame_range[1])+1; D={k:[] for k in MAP}; hips=[]
    for i in range(n):
        sc.frame_set(i)
        for k in MAP: D[k].append(orth(np.array(arm.pose.bones[k].matrix.to_3x3()))@R0[k].T)
        hips.append(np.array(arm.pose.bones['Hips'].matrix.translation))
    clips[act.name]=Clip({k:np.stack(v) for k,v in D.items()},np.stack(hips))
print('OKUNDU',{k:v.n for k,v in clips.items()})
arm.animation_data.action=None
for act in list(bpy.data.actions): bpy.data.actions.remove(act)
for k,v in dict(Walk=1.40,WalkSlow=.95,Run=3.31).items(): clips[k].speed=v
SIDES=(('Left',1),('Right',-1)); unit=lambda v:np.array(v,float)/np.linalg.norm(v)
def turn(a,b): return np.array(Vector(a).rotation_difference(Vector(b)).to_matrix())
def set_arm(c,i,s,x,up,fore,hand):
    """Arm along three directions without twist, so the palm faces the thigh."""
    a=turn((x,0,0),up); f=turn(up,fore)@a; c.D[s+'Arm'][i]=a; c.D[s+'ForeArm'][i]=f; c.D[s+'Hand'][i]=turn(fore,hand)@f
def stand(c,sway,look=1.0):
    m={k:orth(v.mean(0)) for k,v in c.D.items()}; mean=c.hips.mean(0); out=copy(c)
    def part(k,i,w): return orth(w*(c.D[k][i]@m[k].T)+(1-w)*np.eye(3))
    for i in range(c.n):
        for k in('Hips','Spine','Spine1','Spine2','Neck','Head'): out.D[k][i]=part(k,i,look if k in('Neck','Head') else sway)
        h=np.array([0,H0['Hips'][1],H0['Hips'][2]-.012])+sway*.6*(c.hips[i]-mean)*np.array([1,1,.3]); out.hips[i]=h
        for s,x in SIDES:
            q=part('Spine2',i,sway); out.D[s+'Shoulder'][i]=q@ry(x*.07)
            set_arm(out,i,s,x,q@unit((x*.15,.05,-1)),q@unit((x*.05,-.20,-1)),q@unit((x*.01,-.24,-1)))
            toe=rz(x*.14); foot=np.array([x*.105,H0[s+'Foot'][1]+(.02 if x>0 else -.02),H0[s+'Foot'][2]]); hip=h+out.D['Hips'][i]@(H0[s+'UpLeg']-H0['Hips'])
            l1=np.linalg.norm(H0[s+'Leg']-H0[s+'UpLeg']); l2=np.linalg.norm(H0[s+'Foot']-H0[s+'Leg']); v=foot-hip; d=min(np.linalg.norm(v),l1+l2-.001); u=unit(v); a=math.acos(max(-1,min(1,(l1*l1+d*d-l2*l2)/(2*l1*d))))
            fw=toe@np.array([0,-1.,0]); fw=unit(fw-u*fw.dot(u)); knee=hip+u*math.cos(a)*l1+fw*math.sin(a)*l1
            out.D[s+'UpLeg'][i]=align(hip-knee,fw); out.D[s+'Leg'][i]=align(knee-(hip+u*d),fw); out.D[s+'Foot'][i]=toe; out.D[s+'ToeBase'][i]=toe
    return ground(out)
def tuck(c,upper,fore,untwist=True):
    """Brings the mean sideways angle of the arms down to the given values and keeps the swing."""
    for s,x in SIDES:
        U=np.stack([m@np.array([x,0,0.]) for m in c.D[s+'Arm']]); F=np.stack([m@np.array([x,0,0.]) for m in c.D[s+'ForeArm']]); W=np.stack([m@np.array([x,0,0.]) for m in c.D[s+'Hand']])
        out_=lambda V:math.atan2(x*V[:,0].mean(),abs(V[:,2].mean())+abs(V[:,1].mean()))
        a=max(0,out_(U)-upper); b=max(0,out_(F)-fore) if fore is not None else a
        for i in range(c.n):
            A,B=ry(x*a),ry(x*b)
            if untwist: set_arm(c,i,s,x,unit(A@U[i]),unit(B@F[i]),unit(B@(.6*F[i]+.4*W[i])))
            else: c.D[s+'Arm'][i]=A@c.D[s+'Arm'][i]; c.D[s+'ForeArm'][i]=B@c.D[s+'ForeArm'][i]; c.D[s+'Hand'][i]=B@c.D[s+'Hand'][i]
    return c
def fingers(c):
    c.X={}
    for s,x in SIDES:
        for i in range(c.n):
            hand=c.D[s+'Hand'][i]
            for fi,am in(('Index',.55),('Middle',.7),('Ring',.82),('Pinky',.92)):
                for j,w in((1,.30),(2,.72),(3,.98)): c.X.setdefault(f'{s}Hand{fi}{j}',[]).append(hand@ry(x*am*w))
            for j,w in((1,.30),(2,.42),(3,.55)): c.X.setdefault(f'{s}HandThumb{j}',[]).append(hand@rz(x*w))
    return c
clips['Idle']=stand(clips['Idle'],.7); clips['LookAround']=stand(clips['LookAround'],.55)
for k,u,f in(('Walk',.15,.04),('WalkSlow',.15,.04),('Turn',.16,.05),('Run',.22,-.05)): tuck(clips[k],u,f)
t=clips['Talk']; lean=orth(t.D['Spine2'].mean(0)).T # only the arms of this clip are used, over an upright body
for k in MAP: t.D[k]=np.stack([lean@m for m in t.D[k]])
tuck(t,.24,None,False); tuck(clips['Sit'],.24,None,False)
exec(__derived); exec(__write)
