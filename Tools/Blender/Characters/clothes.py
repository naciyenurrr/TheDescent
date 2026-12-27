"""Removes cloth that lies hidden under other cloth and pokes through it: trousers under the top, socks and boot shafts inside the trouser legs.
blender -b --python clothes.py -- SOURCE_DIR OUT NAME..."""
import bpy,sys,bmesh,math
A=sys.argv[sys.argv.index('--')+1:]; SRC,OUT=A[0],A[1]
for NAME in A[2:]:
    bpy.ops.wm.open_mainfile(filepath=f'{SRC}/{NAME}.blend'); lods=[o for o in bpy.data.objects if o.type=='MESH' and '_LOD' in o.name]; arm=next(o for o in bpy.data.objects if o.type=='ARMATURE')
    for o in lods:
        names=[(m.name if m else '') for m in o.data.materials]; pick=lambda f:{i for i,n in enumerate(names) if f(n)}
        top=pick(lambda n:'sweater' in n or 'polo_shirt' in n); low=pick(lambda n:'pants' in n); shoe=pick(lambda n:'shoes02' in n or 'boots' in n or 'shoes03' in n)
        bm=bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table(); bm.normal_update()
        def verts(ms): return {v for f in bm.faces if f.material_index in ms for v in f.verts}
        T,L,B=verts(top),verts(low),verts(shoe); kill=set(); moved=0; fold=[]
        if T and L:
            # the hem becomes one smooth ring outside the trousers; its inner fold is removed
            hem=min(v.co.z for v in T); BAND=.085; ring=[v for v in T if v.co.z<hem+BAND]; cx=sum(v.co.x for v in ring)/len(ring); cy=sum(v.co.y for v in ring)/len(ring)
            pol=lambda c:(math.atan2(c.y-cy,c.x-cx),math.hypot(c.x-cx,c.y-cy)); N=48; slot=lambda a:int((a+math.pi)/(2*math.pi)*N)%N
            fold=[f for f in bm.faces if f.material_index in top and f.calc_center_median().z<hem+BAND and f.normal.x*(f.calc_center_median().x-cx)+f.normal.y*(f.calc_center_median().y-cy)<-.02]
            R=[0]*N
            for v in ring:
                if v.co.z<hem+.05: a,r=pol(v.co); R[slot(a)]=max(R[slot(a)],r)
            for v in L:
                if hem-.02<v.co.z<hem+.06: a,r=pol(v.co); R[slot(a)]=max(R[slot(a)],r+.010)
            for q in range(N):
                if R[q]==0: R[q]=max(R[q-1],R[(q+1)%N])
            R=[max(R[q-1],R[q],R[(q+1)%N]) for q in range(N)]
            for _ in range(3): R=[(R[q-1]+2*R[q]+R[(q+1)%N])/4 for q in range(N)]
            def radius(a): u=(a+math.pi)/(2*math.pi)*N-.5; q=math.floor(u); w=u-q; return R[q%N]*(1-w)+R[(q+1)%N]*w
            for v in ring:
                a,r=pol(v.co); f=min(1,(hem+BAND-v.co.z)/(BAND*.6)); f=f*f*(3-2*f); r+=(radius(a)-r)*f; v.co.x=cx+math.cos(a)*r; v.co.y=cy+math.sin(a)*r; moved+=1
            kill|={v for v in L if v.co.z>hem+.05}
        if L and B:
            foot=min(v.co.z for v in L); kill|={v for v in B if v.co.z>foot+.05}
        # a face goes only when all of its corners are hidden, the rest keeps a closed edge under the cloth
        dead=[f for f in bm.faces if all(v in kill for v in f.verts)]; dead=list(set(dead)|set(fold))
        bmesh.ops.delete(bm,geom=dead,context='FACES'); 
        if T and L: # even lower edge
            E={v for e in bm.edges if e.is_boundary for v in e.verts if v in T and v.co.z<hem+.045}; Z=[9]*N
            for v in E: q=slot(pol(v.co)[0]); Z[q]=min(Z[q],v.co.z)
            Z=[min(Z[q-1],Z[q],Z[(q+1)%N]) for q in range(N)]; Z=[hem+.01 if z==9 else z for z in Z]
            for _ in range(8): Z=[(Z[q-1]+2*Z[q]+Z[(q+1)%N])/4 for q in range(N)]
            for v in E: v.co.z=Z[slot(pol(v.co)[0])]
        bm.to_mesh(o.data); bm.free(); print('KIYAFET',o.name,'silinen yuz',len(dead),'cekilen nokta',moved)
    bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True)
    for o in lods: o.hide_set(False); o.hide_render=False; o.select_set(True)
    bpy.context.view_layer.objects.active=arm
    bpy.ops.export_scene.fbx(filepath=f'{OUT}/CH_{NAME}.fbx',use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,bake_anim=False,apply_scale_options='FBX_SCALE_UNITS',mesh_smooth_type='FACE',use_armature_deform_only=False)
