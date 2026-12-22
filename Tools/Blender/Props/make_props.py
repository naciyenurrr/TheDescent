"""Furniture, plants and decor for THE DESCENT, modelled by script.
blender -b --factory-startup --python make_props.py -- <Environment/Models folder> <preview.png>
Replaces boxy models with ones of the same footprint and pivot; older models (doors, lift, pipes) only get bevelled
edges and metre-based UVs. Blender -Y is Unity +Z (the front of a cabinet)."""
import bpy, bmesh, sys, os, math, random
from mathutils import Vector, Matrix
OUT,PREVIEW=sys.argv[-2:]; V=Vector
class Prop:
    def __init__(s,name): s.name=name; s.bm=bmesh.new(); s.uv=s.bm.loops.layers.uv.new('UVMap'); s.mats=[]; s.own=set()
    def m(s,mat):
        if mat not in s.mats: s.mats.append(mat)
        return s.mats.index(mat)
    def box(s,mn,mx,mat,bevel=.006,seg=2,rot=None):
        t=bmesh.new(); bmesh.ops.create_cube(t,size=1); mn,mx=V(mn),V(mx); d=mx-mn; c=(mn+mx)/2
        for v in t.verts: v.co=V((v.co.x*d.x,v.co.y*d.y,v.co.z*d.z))
        b=min(bevel,min(d)*.45)
        if b>0: bmesh.ops.bevel(t,geom=t.edges[:],offset=b,segments=seg,profile=.5,affect='EDGES')
        if rot: t.transform(rot)
        t.transform(Matrix.Translation(c)); s.add(t,mat); return s
    def add(s,t,mat,keep=False):
        i=s.m(mat); vm={v:s.bm.verts.new(v.co) for v in t.verts}; src=t.loops.layers.uv.active
        for f in t.faces:
            try: n=s.bm.faces.new([vm[v] for v in f.verts])
            except ValueError: continue
            n.material_index=i; n.smooth=True
            if keep and src:
                for a,b in zip(n.loops,f.loops): a[s.uv].uv=b[src].uv
                n.tag=True
        t.free()
    def tube(s,pts,r,mat,seg=8,cap=True,taper=1):
        pts=[V(p) for p in pts]; t=bmesh.new(); rings=[]; up=None
        for i,p in enumerate(pts):
            d=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized()
            if up is None: up=d.orthogonal().normalized()
            up=(up-d*up.dot(d)).normalized(); sd=d.cross(up); k=r*(1+(taper-1)*i/max(1,len(pts)-1)); rings.append([t.verts.new(p+(up*math.cos(a)+sd*math.sin(a))*k) for a in [2*math.pi*j/seg for j in range(seg)]])
        for a,b in zip(rings,rings[1:]):
            for j in range(seg): t.faces.new((a[j],a[(j+1)%seg],b[(j+1)%seg],b[j]))
        if cap: t.faces.new(rings[0][::-1]); t.faces.new(rings[-1])
        bmesh.ops.recalc_face_normals(t,faces=t.faces); s.add(t,mat); return s
    def cyl(s,c,r,h,mat,seg=16,r2=None,bevel=.004,axis='Z'):
        t=bmesh.new(); bmesh.ops.create_cone(t,cap_ends=True,segments=seg,radius1=r,radius2=r if r2 is None else r2,depth=h)
        if bevel: bmesh.ops.bevel(t,geom=[e for e in t.edges if len(e.link_faces)==2 and e.calc_face_angle(0)>.8],offset=bevel,segments=1,affect='EDGES')
        if axis!='Z': t.transform(Matrix.Rotation(math.pi/2,4,'Y' if axis=='X' else 'X'))
        t.transform(Matrix.Translation(V(c))); s.add(t,mat); return s
    def leaf(s,base,yaw,pitch,length,width,mat,bend=.5,fold=.25,nl=4):
        """Bent, folded leaf blade with real leaf outline, both sides."""
        for side in (1,-1):
            t=bmesh.new(); u=t.loops.layers.uv.new(); rows=[]
            for i in range(nl+1):
                k=i/nl; w=width*.5*max(.04,math.sin(math.pi*min(1,k**.8))**.9); y=length*k; z=-bend*length*k*k
                rows.append([(t.verts.new((sx*w,y,z+abs(sx)*w*fold)),(.5+sx*.5*(w/width*2),k)) for sx in (-1,0,1)])
            for a,b in zip(rows,rows[1:]):
                for j in (0,1):
                    q=[a[j],a[j+1],b[j+1],b[j]]; q=q if side==1 else q[::-1]; f=t.faces.new([x[0] for x in q])
                    for l,x in zip(f.loops,q): l[u].uv=x[1]
            t.transform(Matrix.Translation(V(base))@Matrix.Rotation(yaw,4,'Z')@Matrix.Rotation(pitch,4,'X')); s.add(t,mat,True)
    def blob(s,c,r,mat,sub=2,squash=1,jitter=0,rnd=None):
        t=bmesh.new(); bmesh.ops.create_icosphere(t,subdivisions=sub,radius=r)
        for v in t.verts: v.co*=1+(rnd.uniform(-jitter,jitter) if rnd else 0); v.co.z*=squash
        t.transform(Matrix.Translation(V(c))); s.add(t,mat); return s
    def done(s):
        s.bm.normal_update()
        for f in s.bm.faces:
            if f.tag: continue
            n=f.normal; wood=s.mats[f.material_index]=='M_Wood'; a=max(range(3),key=lambda i:abs(n[i])); xs=[l.vert.co for l in f.loops]
            i,j=[(1,2),(0,2),(0,1)][a]
            if wood and max(c[j] for c in xs)-min(c[j] for c in xs)>max(c[i] for c in xs)-min(c[i] for c in xs): i,j=j,i
            for l in f.loops: l[s.uv].uv=(l.vert.co[i]+a*.37,l.vert.co[j]+a*.21)
        me=bpy.data.meshes.new(s.name); s.bm.to_mesh(me); s.bm.free()
        for n in s.mats: me.materials.append(mat(n))
        o=bpy.data.objects.new(s.name,me); bpy.context.scene.collection.objects.link(o); finish(o); return o
def mat(n): return bpy.data.materials.get(n) or bpy.data.materials.new(n)
def finish(o):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o
    try: bpy.ops.object.shade_auto_smooth(angle=math.radians(40))
    except Exception: bpy.ops.object.shade_smooth_by_angle(angle=math.radians(40))
    for m in list(o.modifiers): bpy.ops.object.modifier_apply(modifier=m.name)
    w=o.modifiers.new('wn','WEIGHTED_NORMAL'); w.keep_sharp=True; bpy.ops.object.modifier_apply(modifier='wn')
    bpy.ops.export_scene.fbx(filepath=f'{OUT}/{o.name}.fbx',use_selection=True,object_types={'MESH'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',bake_space_transform=True,mesh_smooth_type='OFF',add_leaf_bones=False,bake_anim=False)
    tri=sum(len(p.vertices)-2 for p in o.data.polygons); b=[V(c) for c in o.bound_box]; print('MODEL',o.name,'ucgen',tri,[round(min(c[i] for c in b),3) for i in range(3)],[round(max(c[i] for c in b),3) for i in range(3)])
def arc(c,r,a0,a1,n,ax=(0,1)):
    out=[]
    for i in range(n+1):
        a=a0+(a1-a0)*i/n; p=V(c); p[ax[0]]+=r*math.cos(a); p[ax[1]]+=r*math.sin(a); out.append(p)
    return out
H=math.pi/2
# ---------------------------------------------------------------- bed: welded tube frame, sagging mattress, pillow, folded blanket
p=Prop('SM_Bed')
for y,h in((.985,.9),(-.975,.62)):
    p.tube([(-.45,y,0),(-.45,y,h-.08)]+arc((-.37,y,h-.105),.08,math.pi,H,4,(0,2))+arc((.37,y,h-.105),.08,H,0,4,(0,2))+[(.45,y,0)],.025,'M_Rust',10)
    p.tube([(-.45,y,.30),(.45,y,.30)],.016,'M_Rust')
    for i in range(5): p.tube([(-.3+i*.15,y,.30),(-.3+i*.15,y,h-.03)],.009,'M_Rust',6)
    for x in(-.45,.45): p.cyl((x,y,.012),.03,.024,'M_Dark',10)
for x in(-.44,.44): p.box((x-.02,-.97,.30),(x+.02,.98,.36),'M_Rust',.004)
for i in range(9): p.box((-.43,-.85+i*.21,.335),(.43,-.81+i*.21,.35),'M_Steel',.002,1)
def cushion(p,mn,mx,mat,amp,seed,nx=10,ny=20):
    r=random.Random(seed); t=bmesh.new(); mn,mx=V(mn),V(mx); g={}; ph=[r.uniform(0,6) for _ in range(6)]
    def pt(i,j,top):
        u,v=i/nx,j/ny; e=min(1,min(u,1-u)*7)**.5*min(1,min(v,1-v)*(7*(mx.y-mn.y)/(mx.x-mn.x)))**.5; mid=(mn.z+mx.z)/2; h=(mx.z-mn.z)/2; w=amp*(math.sin(u*7+ph[0]+v*3)+.7*math.sin(v*13+ph[1])+.5*math.sin(u*17+v*9+ph[2])); x=mn.x+(mx.x-mn.x)*u; y=mn.y+(mx.y-mn.y)*v
        return (x,y,mid+(h*(.45+.55*e)+w*e if top else -h*(.6+.4*e)))
    for top in(1,0):
        for i in range(nx+1):
            for j in range(ny+1): g[top,i,j]=t.verts.new(pt(i,j,top))
        for i in range(nx):
            for j in range(ny): q=[g[top,i,j],g[top,i+1,j],g[top,i+1,j+1],g[top,i,j+1]]; t.faces.new(q if top else q[::-1])
    rim=[(i,0) for i in range(nx)]+[(nx,j) for j in range(ny)]+[(i,ny) for i in range(nx,0,-1)]+[(0,j) for j in range(ny,0,-1)]
    for a,b in zip(rim,rim[1:]+rim[:1]): t.faces.new((g[0,a[0],a[1]],g[0,b[0],b[1]],g[1,b[0],b[1]],g[1,a[0],a[1]]))
    p.add(t,mat)
cushion(p,(-.43,-.93,.35),(.43,.95,.52),'M_Fabric',.006,1); cushion(p,(-.31,.52,.51),(.31,.90,.65),'M_Paper',.007,2,12,8)
p.done()
# ---------------------------------------------------------------- chair: bent tubes, pressed steel seat and back
p=Prop('SM_Chair')
for x in(-.2,.2):
    p.tube([(x,.20,0),(x,.195,.44),(x,.205,.6),(x,.215,.9)],.0125,'M_Rust'); p.tube([(x,-.20,0),(x,-.19,.4)]+arc((x,-.155,.4),.035,math.pi,H,3,(1,2))+[(x,.19,.435)],.0125,'M_Rust'); p.tube([(x,-.195,.16),(x,.195,.16)],.008,'M_Rust',6)
    for y in(-.2,.2): p.cyl((x,y,.01),.018,.02,'M_Dark',8,bevel=0)
p.tube([(-.2,.197,.16),(.2,.197,.16)],.008,'M_Rust',6); p.tube([(-.2,.195,.44),(.2,.195,.44)],.0125,'M_Rust')
p.box((-.22,-.222,.445),(.22,.205,.47),'M_Steel',.011,3); p.box((-.205,.20,.66),(.205,.225,.92),'M_Steel',.011,3)
for x in(-.2,.2):
    for z in(.70,.88): p.cyl((x,.198,z),.009,.008,'M_Dark',8,bevel=0,axis='Y')
p.done()
# ---------------------------------------------------------------- table
p=Prop('SM_Table')
p.box((-.7,-.4,.73),(.7,.4,.765),'M_Steel',.008,3); p.box((-.64,-.35,.665),(.64,-.325,.732),'M_Rust',.004); p.box((-.64,.325,.665),(.64,.35,.732),'M_Rust',.004)
for x in(-.64,.64):
    p.box((x-.0125,-.34,.665),(x+.0125,.34,.732),'M_Rust',.004)
    for y in(-.335,.335): p.box((x-.022,y-.022,.0),(x+.022,y+.022,.70),'M_Rust',.005); p.box((x-.028,y-.028,0),(x+.028,y+.028,.02),'M_Dark',.004)
    p.tube([(x,-.33,.14),(x,.33,.14)],.012,'M_Rust')
p.tube([(-.64,0,.14),(.64,0,.14)],.012,'M_Rust'); p.done()
# ---------------------------------------------------------------- filing cabinet
p=Prop('SM_Cabinet')
p.box((-.25,-.285,.05),(.25,.30,1.3),'M_Steel',.008); p.box((-.235,-.27,0),(.235,.29,.055),'M_Dark',.004)
for i in range(3):
    z=.075+i*.41; p.box((-.232,-.31,z),(.232,-.27,z+.395),'M_Dark',.008,3); p.box((-.07,-.316,z+.265),(.07,-.305,z+.325),'M_Steel',.003); p.box((-.06,-.319,z+.275),(.06,-.312,z+.315),'M_Amber',.001,1)
    p.tube([(-.075,-.308,z+.19),(-.075,-.332,z+.185),(.075,-.332,z+.185),(.075,-.308,z+.19)],.0075,'M_Steel',8); p.cyl((.19,-.313,z+.335),.011,.012,'M_Steel',12,bevel=.002,axis='Y')
p.done()
# ---------------------------------------------------------------- crate: planks, battens, corner irons
p=Prop('SM_Crate'); r=random.Random(3); p.box((-.46,-.46,.04),(.46,.46,.955),'M_Dark',0)
for side in range(4):
    R=Matrix.Rotation(side*H,4,'Z')
    for i in range(6):
        z=.002+i*.1605; t=bmesh.new(); bmesh.ops.create_cube(t,size=1); [setattr(v,'co',V((v.co.x*.965,v.co.y*.028,v.co.z*.152))) for v in t.verts]; bmesh.ops.bevel(t,geom=t.edges[:],offset=.005,segments=1,affect='EDGES'); t.transform(R@Matrix.Translation((0,-.472-r.uniform(0,.003),z+.076))@Matrix.Rotation(r.uniform(-.004,.004),4,'Y')); p.add(t,'M_Wood')
    for x in(-.43,.43): t=bmesh.new(); bmesh.ops.create_cube(t,size=1); [setattr(v,'co',V((v.co.x*.09,v.co.y*.022,v.co.z*.96))) for v in t.verts]; bmesh.ops.bevel(t,geom=t.edges[:],offset=.004,segments=1,affect='EDGES'); t.transform(R@Matrix.Translation((x,-.496,.5))); p.add(t,'M_Wood')
    for z in(.06,.94):
        t=bmesh.new(); bmesh.ops.create_cube(t,size=1); [setattr(v,'co',V((v.co.x*.16,v.co.y*.006,v.co.z*.05))) for v in t.verts]; t.transform(R@Matrix.Translation((-.425,-.5075,z))); p.add(t,'M_Rust')
for i in range(6): x=-.5+i*.1675; p.box((x,-.5,.965),(x+.16,.5,1.0),'M_Wood',.005,1)
p.done()
# ---------------------------------------------------------------- plants
r=random.Random(11); p=Prop('SM_PlantFern')
for i in range(15):
    a=i*2.4+r.uniform(-.2,.2); L=r.uniform(.42,.62); pit=r.uniform(.5,1.15); dr=V((-math.sin(a),math.cos(a),0)); pts=[V((0,0,0))+dr*(L*k*math.cos(pit*(1-k*.9)))+V((0,0,L*(math.sin(pit)*k-.45*k*k))) for k in [j/7 for j in range(8)]]; p.tube(pts,.005,'M_LeafDark',4,taper=.3)
    for k in range(1,8):
        q=pts[k]; w=.17*math.sin(math.pi*(k+.6)/8.6)
        for sd in(1,-1): p.leaf(q,a+sd*1.15,r.uniform(-.1,.2),w,.045,'M_Leaf',.35,.2,2)
p.done()
p=Prop('SM_PlantClimber'); p.tube([(0,0,0),(0,0,1.25)],.012,'M_Wood',6); st=[(math.sin(i*.9)*.035,math.cos(i*.9)*.035,i*.085) for i in range(15)]; p.tube(st,.007,'M_LeafDark',5)
for i in range(1,15):
    for q in range(2):
        a=i*2.1+q*2.9; ln=r.uniform(.05,.09); b=V(st[i]); e=b+V((-math.sin(a)*ln,math.cos(a)*ln,.03)); p.tube([b,e],.003,'M_LeafDark',4)
        for d in(-.7,0,.7): p.leaf(e,a+d,r.uniform(-.2,.4),r.uniform(.11,.17),.085,'M_Leaf',.6,.25,3)
for i in range(5): a=i*2.3; p.blob((math.sin(a)*.07,math.cos(a)*.07,.35+i*.16),.027,'M_Blanket',2)
p.done()
p=Prop('SM_PlantGround')
for i in range(46):
    x,y=r.uniform(-.34,.34),r.uniform(-.2,.2)
    for q in range(3): p.leaf((x,y,0),r.uniform(0,6.28),r.uniform(.35,1.1),r.uniform(.09,.17),.075,'M_LeafDark',.6,.25,2)
p.done()
p=Prop('SM_PlantTree'); p.tube([(0,0,0),(.015,.01,.3),(-.01,.02,.6),(.01,0,.85)],.03,'M_Wood',8,taper=.6)
for i in range(9):
    a=i*2.4; b=V((0,.01,.6+i*.045)); L=r.uniform(.2,.32); e=b+V((math.cos(a)*L,math.sin(a)*L,r.uniform(.12,.34))); p.tube([b,(b+e)/2+V((0,0,.03)),e],.011,'M_Wood',5,taper=.4)
    for q in range(15): k=r.uniform(.35,1.05); o=V((r.gauss(0,.06),r.gauss(0,.06),r.gauss(0,.06))); p.leaf(b.lerp(e,k)+o,r.uniform(0,6.28),r.uniform(-.5,.9),r.uniform(.11,.17),.065,'M_LeafDark' if q%3==0 else 'M_Leaf',.4,.25,2)
    if i%2==0: p.blob(e+V((0,0,-.05)),.034,'M_Amber',2)
p.done()
p=Prop('SM_Vine'); st=[(math.sin(i*.55)*.035,math.cos(i*.7)*.03,-i*.1) for i in range(21)]; p.tube(st,.008,'M_LeafDark',5,taper=.4)
for i in range(1,21):
    for q in range(2): p.leaf(st[i],r.uniform(0,6.28),r.uniform(-1.1,.1),r.uniform(.12,.2),.09,'M_LeafDark' if i%3==0 else 'M_Leaf',.7,.25,3)
p.done()
# ---------------------------------------------------------------- decor
p=Prop('SM_Extinguisher'); p.cyl((0,0,.23),.075,.42,'M_Blanket',20,bevel=.02).blob((0,0,.44),.07,'M_Blanket',2,.6).cyl((0,0,.505),.02,.05,'M_Steel',12); p.box((-.012,-.09,.53),(.012,.05,.55),'M_Dark',.004); p.box((-.012,-.085,.565),(.012,.04,.58),'M_Steel',.004); p.tube([(.02,0,.51),(.075,0,.49),(.1,-.01,.38),(.095,-.02,.2)],.009,'M_Dark',8); p.cyl((.095,-.02,.16),.02,.09,'M_Dark',10,.012); p.box((-.05,-.079,.18),(.05,-.07,.32),'M_Paper',.003); p.box((-.05,.07,.1),(.05,.09,.45),'M_Steel',.004); p.done()
p=Prop('SM_Bucket'); t=bmesh.new(); R=[(.0,.01),(.105,.0),(.14,.27),(.147,.275),(.147,.285),(.135,.283),(.1,.015),(0,.018)]; seg=20; g=[[t.verts.new((q*math.cos(2*math.pi*j/seg),q*math.sin(2*math.pi*j/seg),z)) for j in range(seg)] if q else [t.verts.new((0,0,z))] for q,z in R]
for a,b in zip(g,g[1:]):
    for j in range(seg): k=(j+1)%seg; q=[a[j%len(a)],a[k%len(a)],b[k%len(b)],b[j%len(b)]]; t.faces.new(list(dict.fromkeys(q)))
bmesh.ops.recalc_face_normals(t,faces=t.faces); p.add(t,'M_Steel'); p.tube([(-.145,0,.26)]+[(-.145*math.cos(a),-.1*math.sin(a),.26+.03*math.sin(a)) for a in [i*math.pi/8 for i in range(1,8)]]+[(.145,0,.26)],.005,'M_Dark',6); p.done()
p=Prop('SM_Papers')
for i in range(9): a=r.uniform(-1.5,1.5); c=V((r.uniform(-.35,.35),r.uniform(-.35,.35),.002+i*.0012)); p.box(c-V((.105,.1485,.0004)),c+V((.105,.1485,.0004)),'M_Paper',0,rot=Matrix.Rotation(a,4,'Z'))
p.done()
p=Prop('SM_Duct'); p.box((-1,-.2,-.2),(1,.2,.2),'M_Steel',.01)
for x in(-.985,-.33,.33,.985): p.box((x-.015,-.225,-.225),(x+.015,.225,.225),'M_Steel',.004)
p.done()
p=Prop('SM_Clipboard'); p.box((-.12,-.012,-.17),(.12,0,.17),'M_Wood',.004); p.box((-.1,-.016,-.155),(.1,-.012,.12),'M_Paper',.001,1); p.box((-.05,-.024,.12),(.05,-.012,.16),'M_Steel',.004); p.done()
# ---------------------------------------------------------------- lift, doors, pipes, lamp, desk: keep the shape, soften edges, metre UVs
for n in 'CeilingLamp CellDoor ElevatorCabin ElevatorCallPanel ElevatorControlPanel ElevatorDoor Pipe RegistrarDesk ShaftFrame'.split():
    before=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f'{os.path.dirname(os.path.abspath(__file__))}/source/SM_{n}.fbx'); o=[x for x in bpy.data.objects if x not in before and x.type=='MESH'][0]
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o; bpy.ops.object.transform_apply(location=False)
    names=[m.name.split('.')[0] for m in o.data.materials]; bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=.0002)
    bmesh.ops.bevel(bm,geom=[e for e in bm.edges if len(e.link_faces)==2 and e.calc_face_angle(0)>1.2 and e.calc_length()>.05],offset=.004,segments=1,affect='EDGES',clamp_overlap=True)
    q=Prop('SM_'+n); q.bm.free(); q.bm=bm; q.uv=bm.loops.layers.uv.active or bm.loops.layers.uv.new('UVMap'); q.mats=names
    for f in bm.faces: f.tag=False; f.smooth=True
    bpy.data.objects.remove(o); q.done()
# ---------------------------------------------------------------- preview
C={'M_Rust':(.3,.13,.07),'M_Steel':(.45,.47,.5),'M_Dark':(.05,.05,.06),'M_Fabric':(.5,.5,.42),'M_Paper':(.85,.82,.72),'M_Amber':(.9,.5,.1),'M_Wood':(.35,.2,.1),'M_Leaf':(.2,.45,.12),'M_LeafDark':(.08,.25,.08),'M_Blanket':(.45,.05,.04),'M_LightPanel':(.9,.9,.8)}
for k,c in C.items(): mat(k).diffuse_color=(*c,1)
N='Bed Chair Table Cabinet Crate PlantFern PlantClimber PlantGround PlantTree Vine Extinguisher Bucket Papers Duct Clipboard CellDoor RegistrarDesk'.split(); sc=bpy.context.scene
for o in list(bpy.data.objects):
    k=o.name[3:].split('.')[0]
    if k in N and o.type=='MESH': i=N.index(k); o.location=(i%6*2.3-(.6 if k=='CellDoor' else 0),-(i//6)*3,1.9 if k=='Vine' else .5 if k in('Duct','Clipboard') else 0); o.rotation_euler=(0,0,-.5)
    else: o.hide_render=True
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.type='ORTHO'; cam.data.ortho_scale=14.5; cam.location=(5.7,-19,12.5); cam.rotation_euler=(math.radians(58),0,0)
sc.render.engine='BLENDER_WORKBENCH'; sc.display.shading.light='STUDIO'; sc.display.shading.color_type='MATERIAL'; sc.display.shading.show_cavity=True; sc.display.shading.show_shadows=True; sc.render.resolution_x=1600; sc.render.resolution_y=1050; sc.render.filepath=PREVIEW; bpy.ops.render.render(write_still=True)
