"""Shared modelling helpers for make_props.py and make_kit.py (boxes, tubes, lathes, metre UVs, FBX export)."""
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
def lathe(p,c,prof,mat,seg=16,axis='Z'):
    """Turned shape: prof = [(radius, height), ...]."""
    t=bmesh.new(); R=[]
    for r,h in prof: R.append([t.verts.new((max(r,.0008)*math.cos(2*math.pi*j/seg),max(r,.0008)*math.sin(2*math.pi*j/seg),h)) for j in range(seg)])
    for a,b in zip(R,R[1:]):
        for j in range(seg): t.faces.new((a[j],a[(j+1)%seg],b[(j+1)%seg],b[j]))
    t.faces.new(R[0][::-1]); t.faces.new(R[-1])
    if axis!='Z': t.transform(Matrix.Rotation(math.pi/2,4,'Y' if axis=='X' else 'X'))
    bmesh.ops.recalc_face_normals(t,faces=t.faces); t.transform(Matrix.Translation(V(c))); p.add(t,mat); return p
def ring(p,c,R,r,mat,seg=20,rs=6,axis='Z'):
    """Torus: wheel rims, hoops, coils."""
    ax={'Z':(0,1),'X':(1,2),'Y':(0,2)}[axis]; t=bmesh.new(); g=[]
    n={'Z':V((0,0,1)),'X':V((1,0,0)),'Y':V((0,1,0))}[axis]
    for i in range(seg):
        a=2*math.pi*i/seg; d=V((0,0,0)); d[ax[0]]=math.cos(a); d[ax[1]]=math.sin(a)
        g.append([t.verts.new(d*(R+r*math.cos(b))+n*(r*math.sin(b))) for b in [2*math.pi*j/rs for j in range(rs)]])
    for i in range(seg):
        for j in range(rs): t.faces.new((g[i][j],g[(i+1)%seg][j],g[(i+1)%seg][(j+1)%rs],g[i][(j+1)%rs]))
    bmesh.ops.recalc_face_normals(t,faces=t.faces); t.transform(Matrix.Translation(V(c))); p.add(t,mat); return p
def rot(ax,deg): return Matrix.Rotation(math.radians(deg),4,ax)
