import bpy,sys,os,importlib,json,glob,math
S=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,S)
from cast import CAST,HEIGHT; import rig; from rig import P
A=sys.argv[sys.argv.index('--')+1:]; NAME,D,OUT=A[0],A[1],A[2]; PREV=len(A)>3
c=CAST[NAME]
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
base=next(m for m in sys.modules if m.endswith('.mpfb') and 'bl_ext' in m)
H=importlib.import_module(base+'.services.humanservice').HumanService; T=importlib.import_module(base+'.services.targetservice').TargetService
TD=os.path.join(os.path.dirname(sys.modules[base].__file__),'data','targets')
r=c['r']; d=dict(gender=c['g'],age=c['a'],muscle=c['m'],weight=c['w'],proportions=c.get('p',.6),height=c['h'],cupsize=.45,firmness=.5,race=dict(asian=r[0],caucasian=r[1],african=r[2]))
body=H.create_human(macro_detail_dict=d); body.name=NAME
for k,v in c['face'].items():
    fs=glob.glob(f'{TD}/{k}.target.gz'); assert fs,k
    for f in fs: T.load_target(body,f,weight=v)
arm=H.add_builtin_rig(body,'mixamo_unity')
def mhmat(f):
    out={}
    for l in open(f,encoding='utf-8',errors='ignore'):
        w=l.split()
        if len(w)>=2 and w[0] in('diffuseTexture','normalmapTexture','aomapTexture'):
            p=os.path.join(os.path.dirname(f),' '.join(w[1:])); 
            if os.path.exists(p): out[w[0][:2]]=os.path.abspath(p)
    return out
mats={}
def material(o,kind,asset,tex,tint):
    n=f'{kind}__{asset}'; m=bpy.data.materials.get(n) or bpy.data.materials.new(n); o.data.materials.clear(); o.data.materials.append(m)
    for p in o.data.polygons: p.material_index=0
    mats[n]=dict(kind=kind,asset=asset,tint=list(tint or (1,1,1)),tex=tex); return m
def mat_of(folder,mhclo):
    for l in open(mhclo,encoding='utf-8',errors='ignore'):
        if l.startswith('material '): return mhmat(os.path.join(folder,l.split(None,1)[1].strip()))
    return {}
material(body,'Skin',c['skin'],mhmat(glob.glob(f"{D}/skins/{c['skin']}/*.mhmat")[0]),None)
parts=[body]
def add(sub,asset,kind,tint=None,tex=None):
    f=glob.glob(f'{D}/{sub}/{asset}/*.mhclo')[0]
    o=H.add_mhclo_asset(f,body,asset_type={'Cloth':'Clothes','Hair':'Hair','Eyes':'Eyes','Brow':'Eyebrows','Lash':'Eyelashes','Teeth':'Teeth'}[kind],subdiv_levels=0,material_type='MAKESKIN')
    material(o,kind,asset if tex is None else tex[0],mat_of(os.path.dirname(f),f) if tex is None else tex[1],tint); parts.append(o); return o
for a,t in c['wear'].items(): add('clothes',a,'Cloth',t)
if c['hair']: add('clothes' if c['hair'][0].startswith('fedora') else 'hair',c['hair'][0],'Cloth' if c['hair'][0].startswith('fedora') else 'Hair',c['hair'][1])
add('eyes','low-poly','Eyes',tex=(c['eyes'],mhmat(f"{D}/eyes/materials/{c['eyes']}.mhmat")))
if c['brow']: add('eyebrows',c['brow'],'Brow',c['hair'][1] if c['hair'] and c['hair'][0][0]!='f' else (.3,.28,.26))
add('eyelashes','eyelashes01','Lash'); add('teeth','teeth_base','Teeth')
T.bake_targets(body)
for o in parts:
    bpy.context.view_layer.objects.active=o
    if o.data.shape_keys: 
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.ops.object.shape_key_remove(all=True,apply_mix=True)
    print('MOD',o.name,[(m.type,m.name) for m in o.modifiers])
    for m in list(o.modifiers):
        if m.type!='ARMATURE':
            if m.type=='SUBSURF': o.modifiers.remove(m)
            else: bpy.ops.object.modifier_apply(modifier=m.name)
    o.parent=None; o.matrix_world=arm.matrix_world
# merge weights of bones Unity does not need
drop={'LeftBreast':'Spine2','RightBreast':'Spine2','LeftButtock':'Hips','RightButtock':'Hips','Root':'Hips'}
for o in parts:
    vg=o.vertex_groups; keep={b.name for b in arm.data.bones}
    for s,t in drop.items():
        g=vg.get(P+s)
        if not g: continue
        tg=vg.get(P+t) or vg.new(name=P+t)
        for v in o.data.vertices:
            for e in v.groups:
                if e.group==g.index: tg.add([v.index],e.weight,'ADD')
        vg.remove(g)
    for g in list(vg):
        if g.name not in keep: vg.remove(g)
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o
    bpy.ops.object.vertex_group_limit_total(limit=4); bpy.ops.object.vertex_group_normalize_all(lock_active=False)
rig.tpose(arm,parts)
# the body under the clothes is never seen: remove it, so skin cannot poke through the cloth
import bmesh
from mathutils.bvhtree import BVHTree
SHORT={'namuhekam_male_polo_shirt','toigo_basic_tucked_t-shirt'}
sleeveless=bool(SHORT&set(c['wear'])) or 'male_worksuit01' in c['wear']; openfoot=any(k in c['wear'] for k in('toigo_mj_cloth_shoes','toigo_flats'))
bz=lambda n:arm.data.bones[P+n].head_local; tail=lambda n:arm.data.bones[P+n].tail_local
neck=bz('Neck').z; elbow=abs(bz('LeftForeArm').x); wrist=abs(bz('LeftHand').x); shoulder=abs(bz('LeftArm').x); ankle=bz('LeftFoot').z
bm=bmesh.new(); bm.from_mesh(body.data)
def keep(co):
    x=abs(co.x)
    if co.z>neck-.075 and x<.13: return True
    if x>(shoulder+.35*(elbow-shoulder) if sleeveless else wrist-.09) and co.z>neck-.35: return True
    return openfoot and co.z<ankle+.09
bmesh.ops.delete(bm,geom=[v for v in bm.verts if not keep(v.co)],context='VERTS'); bm.to_mesh(body.data); bm.free()
# tops hang over trousers: push the hem out where the two pieces would cross
def push(o,under,gap):
    dg=bpy.context.evaluated_depsgraph_get(); tree=BVHTree.FromObject(under,dg); hem=min(v.co.z for v in o.data.vertices)
    for v in o.data.vertices:
        if v.co.z>hem+.22 or abs(v.co.x)>.35: continue
        p,n,_,dist=tree.find_nearest(v.co)
        if p is None or dist>.06: continue
        s=(v.co-p).dot(n)
        if s<gap: v.co+=n*(gap-s)
by={o.name.split('.',1)[-1]:o for o in parts}
top=next((by[k] for k in by if k in('toigo_fisherman_sweater','namuhekam_male_polo_shirt')),None); low_=next((by[k] for k in by if k.endswith('pants')),None)
if top and low_:
    for _ in range(2): push(top,low_,.014)
    # the hem follows the same bones as the trousers below it, and trousers hidden under the top are removed
    from mathutils.kdtree import KDTree
    hem=min(v.co.z for v in top.data.vertices); kd=KDTree(len(low_.data.vertices)); [kd.insert(v.co,v.index) for v in low_.data.vertices]; kd.balance(); ln={g.index:g.name for g in low_.vertex_groups}
    for v in top.data.vertices:
        f=1-min(1,max(0,(v.co.z-hem-.08)/.10))
        if f<=0 or abs(v.co.x)>.35: continue
        w={}
        for g in v.groups: n=top.vertex_groups[g.group].name; w[n]=w.get(n,0)+g.weight*(1-f)
        near=kd.find_n(v.co,4)
        for _,i,_d in near:
            for g in low_.data.vertices[i].groups: w[ln[g.group]]=w.get(ln[g.group],0)+g.weight*f/len(near)
        for g in list(v.groups): top.vertex_groups[g.group].remove([v.index])
        for n,x in sorted(w.items(),key=lambda q:-q[1])[:4]: (top.vertex_groups.get(n) or top.vertex_groups.new(name=n)).add([v.index],x,'REPLACE')
    for v in top.data.vertices:
        tot=sum(g.weight for g in v.groups)
        if tot>0:
            for g in v.groups: g.weight/=tot
    bm=bmesh.new(); bm.from_mesh(low_.data); bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.co.z>hem+.13],context='VERTS'); bm.to_mesh(low_.data); bm.free()
bpy.context.view_layer.objects.active=arm; bpy.ops.object.mode_set(mode='EDIT')
for s in('LeftBreast','RightBreast','LeftButtock','RightButtock','Root'):
    b=arm.data.edit_bones.get(P+s)
    if b: arm.data.edit_bones.remove(b)
for b in arm.data.edit_bones: b.name=b.name.replace(P,'')
bpy.ops.object.mode_set(mode='OBJECT')
low=min((o.matrix_world@v.co).z for o in parts for v in o.data.vertices); top=max((o.matrix_world@v.co).z for o in parts for v in o.data.vertices)
k=HEIGHT[NAME]/(top-low); top=low+HEIGHT[NAME]
arm.name=NAME+'_Rig'
for o in parts:
    for v in o.data.vertices: v.co.z-=low; v.co*=k
bpy.ops.object.mode_set(mode='EDIT')
for b in arm.data.edit_bones: b.use_connect=False
for b in arm.data.edit_bones: h=b.head.copy(); q=b.tail.copy(); h.z-=low; q.z-=low; b.head=h*k; b.tail=q*k
bpy.ops.object.mode_set(mode='OBJECT')
# one skinned mesh with several material slots, plus two lighter versions
bpy.ops.object.select_all(action='DESELECT')
for o in parts:
    while len(o.data.uv_layers)>1: o.data.uv_layers.remove(o.data.uv_layers[-1])
    o.data.uv_layers[0].name='UVMap'; o.select_set(True)
bpy.context.view_layer.objects.active=body; bpy.ops.object.join(); bpy.ops.object.shade_smooth(); body.name=NAME+'_LOD0'; body.parent=arm
lods=[body]
n0=sum(len(p.vertices)-2 for p in body.data.polygons)
if n0>46000:
    m=body.modifiers.new('D','DECIMATE'); m.ratio=44000/n0; bpy.ops.object.modifier_move_to_index(modifier='D',index=0); bpy.ops.object.modifier_apply(modifier='D')
for i,ra in((1,.45),(2,.16)):
    o=body.copy(); o.data=body.data.copy(); bpy.context.collection.objects.link(o); o.name=f'{NAME}_LOD{i}'
    m=o.modifiers.new('D','DECIMATE'); m.ratio=ra; bpy.context.view_layer.objects.active=o; bpy.ops.object.modifier_move_to_index(modifier='D',index=0); bpy.ops.object.modifier_apply(modifier='D'); lods.append(o)
tri=[sum(len(p.vertices)-2 for p in o.data.polygons) for o in lods]
print('SONUC',NAME,'boy %.2f'%(top-low),'ucgen',tri,'kemik',len(arm.data.bones),'malzeme',len(mats))
json.dump(dict(name=NAME,height=top-low,mats=mats),open(f'{OUT}/{NAME}.json','w'),indent=1)
bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True)
for o in lods: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=f'{OUT}/CH_{NAME}.fbx',use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,bake_anim=False,apply_scale_options='FBX_SCALE_UNITS',mesh_smooth_type='FACE',use_armature_deform_only=False)
bpy.ops.wm.save_as_mainfile(filepath=f'{OUT}/{NAME}.blend',compress=True)
if PREV:
    for o in lods[1:]: o.hide_render=True
    for n,m in mats.items():
        ma=bpy.data.materials[n]; ma.use_nodes=True; nt=ma.node_tree; bs=next(x for x in nt.nodes if x.type=='BSDF_PRINCIPLED'); bs.inputs['Roughness'].default_value=.6
        if 'di' in m['tex']:
            t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(m['tex']['di'],check_existing=True); mx=nt.nodes.new('ShaderNodeVectorMath'); mx.operation='MULTIPLY'; mx.inputs[1].default_value=m['tint']
            nt.links.new(t.outputs['Color'],mx.inputs[0]); nt.links.new(mx.outputs[0],bs.inputs['Base Color'])
            if m['kind'] in('Hair','Brow','Lash','Eyes'): nt.links.new(t.outputs['Alpha'],bs.inputs['Alpha'])
    sc=bpy.context.scene; w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; next(x for x in w.node_tree.nodes if x.type=='BACKGROUND').inputs[0].default_value=(.35,.37,.4,1)
    for p,e in(((2,-3,3),250),((-3,-2,2),90)):
        l=bpy.data.lights.new('l','AREA'); l.energy=e*.7; l.size=1.5; lo=bpy.data.objects.new('l',l); lo.location=p; sc.collection.objects.link(lo); lo.rotation_euler=(rig.Vector((0,0,1.2))-lo.location).to_track_quat('-Z','Y').to_euler()
    cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; h=top-low
    sc.render.film_transparent=False
    for tag,pos,tgt,res,lens in(('b',(0.5,-4.0,1.2),(0,0,h/2),(700,800),60),('f',(.22,-.85,h-.1),(0,0,h-.13),(400,500),60)):
        cam.location=pos; cam.rotation_euler=(rig.Vector(tgt)-cam.location).to_track_quat('-Z','Y').to_euler(); cam.data.lens=lens; sc.render.resolution_x,sc.render.resolution_y=res; sc.render.filepath=f'{OUT}/{NAME}_{tag}.png'; bpy.ops.render.render(write_still=True)
