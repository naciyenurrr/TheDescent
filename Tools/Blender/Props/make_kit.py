"""Set dressing for the seven floors of THE DESCENT: original models, built by script.
blender -b --factory-startup --python make_kit.py -- <Environment/Models folder> <preview folder>
Origin = middle of the footprint on the floor (wall pieces: middle of the back, ceiling pieces: top).
Blender -Y is the front and becomes Unity +Z. All sizes in metres. Optional env KIT="CRT,Gurney" builds only those."""
import sys, os
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from proplib import *
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
ONLY=[x for x in os.environ.get('KIT','').split(',') if x]; MADE=[]
def model(f):
    n='SM_'+f.__name__
    if not ONLY or f.__name__ in ONLY:
        p=Prop(n); f(p,random.Random(sum(map(ord,n)))); p.done(); MADE.append(n)
    return f
def flat(p,mn,mx,mat): p.box(mn,mx,mat,0)                              # cheap box without bevel: books, files, small parts
def screws(p,pts,axis='Y',r=.008):
    for q in pts: p.cyl(q,r,.006,'M_Dark',6,bevel=0,axis=axis)
def bottle(p,x,y,z,r,h,mat): lathe(p,(x,y,z),[(r,0),(r,h*.62),(r*.42,h*.78),(r*.42,h*.9)],mat,8); p.cyl((x,y,z+h*.94),r*.5,h*.1,'M_Dark',8,bevel=0)
def label(p,x,y,z,w,h): flat(p,(x-w/2,y-.002,z-h/2),(x+w/2,y,z+h/2),'M_Paper')

# =============================================================== offices, control rooms
def crt(p,x,y,z,s,screen):
    p.box((x-.24*s,y-.02,z+.05*s),(x+.24*s,y+.16*s,z+.44*s),'M_Plastic',.02*s,3)
    t=bmesh.new(); f=[(-.19,0,.09),(.19,0,.09),(.19,0,.40),(-.19,0,.40)]; b=[(-.12,.42,.13),(.12,.42,.13),(.12,.42,.34),(-.12,.42,.34)]
    a=[t.verts.new((x+q[0]*s,y+.15*s,z+q[2]*s)) for q in f]; c=[t.verts.new((x+q[0]*s,y+q[1]*s,z+q[2]*s)) for q in b]
    for i in range(4): t.faces.new((a[i],a[(i+1)%4],c[(i+1)%4],c[i]))
    t.faces.new(c); bmesh.ops.recalc_face_normals(t,faces=t.faces); p.add(t,'M_Plastic')
    p.box((x-.205*s,y-.034*s-.004,z+.095*s),(x+.205*s,y-.012*s,z+.41*s),'M_Dark',.012*s,2)
    t=bmesh.new(); n=6; g={}; uv=t.loops.layers.uv.new()
    for i in range(n+1):
        for j in range(n+1):
            u,v=i/n*2-1,j/n*2-1; g[i,j]=t.verts.new((x+u*.17*s,y-.0365*s-.006-.018*s*(1-u*u)*(1-v*v),z+.2525*s+v*.13*s))
    for i in range(n):
        for j in range(n):
            q=[(i,j),(i+1,j),(i+1,j+1),(i,j+1)]
            for l,k in zip(t.faces.new([g[a] for a in q]).loops,q): l[uv].uv=(k[0]/n,k[1]/n)
    p.add(t,screen,True)
    for i in range(3): p.cyl((x+(.10+i*.04)*s,y-.026*s,z+.072*s),.011*s,.02*s,'M_Dark',8,bevel=0,axis='Y')
    p.box((x-.16*s,y+.02*s,z),(x+.16*s,y+.3*s,z+.055*s),'M_Plastic',.008*s,2)
    for i in range(6): flat(p,(x-.15*s,y+.17*s+.03*i*s,z+.30*s-.012*i*s+.09*s),(x+.15*s,y+.18*s+.03*i*s,z+.305*s-.012*i*s+.09*s),'M_Dark')
def keyboard(p,x,y,z,s=1):
    p.box((x-.22*s,y-.09*s,z),(x+.22*s,y+.09*s,z+.028*s),'M_Plastic',.008,2)
    for r in range(4):
        for k in range(12): flat(p,(x+(-.2+k*.034)*s,y+(.05-r*.034)*s,z+.028*s),(x+(-.173+k*.034)*s,y+(.077-r*.034)*s,z+.039*s),'M_Dark' if (k+r)%7 else 'M_Paper')
    p.box((x-.1*s,y-.082*s,z+.026),(x+.1*s,y-.058*s,z+.036),'M_Dark',.002,1)
@model
def CRT(p,r): crt(p,0,-.1,0,1,'M_Monitor')
@model
def Terminal(p,r): crt(p,0,0,0,1.15,'M_TermScreen'); keyboard(p,0,-.24,0); p.tube([(.2,-.2,.012),(.33,-.08,.012),(.28,.2,.012)],.006,'M_Dark',6)
@model
def MonitorWall(p,r):
    """Rack of nine tubes, 2.9 m wide, 2.7 m tall: the heart of the surveillance room."""
    for x in(-1.45,-.485,.485,1.45): p.box((x-.035,-.05,0),(x+.035,.55,2.85),'M_Dark',.006)
    for z in(.72,1.40,2.08,2.76): p.box((-1.45,-.04,z-.03),(1.45,.55,z+.01),'M_Dark',.005)
    for i in range(3):
        for j in range(3): crt(p,-.967+i*.967,.06,.73+j*.68,1.28,f'M_Feed{[0,1,2,3,4,5,2,0,3][i*3+j]}')
    p.box((-1.45,-.02,.05),(1.45,.5,.69),'M_Plastic',.01)
    for i in range(3):
        p.box((-1.38+i*.967,-.035,.12),(-.52+i*.967,-.015,.62),'M_Dark',.006)
        for k in range(8): flat(p,(-1.30+i*.967,-.041,.18+k*.05),(-.60+i*.967,-.034,.195+k*.05),'M_Steel')
    for k in range(7): p.tube([(-1.3+k*.4,.5,2.8),(-1.3+k*.4,.52,3.0),(-1.1+k*.35,.5,3.3)],.018,'M_Dark',6)
@model
def ControlConsole(p,r):
    """Sloped operator desk, 1.8 m."""
    for x in(-.88,.88): p.box((x-.02,-.4,0),(x+.02,.4,.74),'M_Plastic',.008)
    p.box((-.9,-.42,.72),(.9,.4,.76),'M_Plastic',.01); p.box((-.86,.32,.05),(.86,.36,.72),'M_Dark',.004)
    p.box((-.86,-.02,.78),(.86,.42,.80),'M_Dark',.004,2,rot('X',28)); p.box((-.88,.30,.74),(.88,.42,1.02),'M_Plastic',.01)
    R=rot('X',28); O=V((0,.2,.79))
    def on(x,y,w,h,d,m):
        t=bmesh.new(); bmesh.ops.create_cube(t,size=1)
        for v in t.verts: v.co=V((x+v.co.x*w,y+v.co.y*d,.012+h/2+v.co.z*h))
        t.transform(Matrix.Translation(O)@R); p.add(t,m)
    for i in range(14):
        for j in range(3): on(-.78+i*.06,.12-j*.055,.036,.018,.036,['M_Dark','M_LampRed','M_Amber','M_LampGreen','M_Paper'][0 if r.random()<.62 else r.randrange(1,5)])
    for i in range(8): on(.16+i*.075,.06,.008,.004,.2,'M_Black'); on(.16+i*.075,-.02+r.random()*.15,.03,.026,.022,'M_Steel')
    for i in range(4): on(-.7+i*.2,-.12,.1,.004,.06,'M_Paper')
    keyboard(p,-.35,-.24,.76); p.tube([(.42,-.12,.76),(.42,-.12,.80),(.44,-.16,.93),(.44,-.23,.98)],.007,'M_Dark',6); p.cyl((.44,-.245,.985),.018,.05,'M_Dark',8,axis='Y')
@model
def ServerRack(p,r):
    p.box((-.3,-.3,0),(.3,.35,2.05),'M_Dark',.01)
    for i,(z0,z1) in enumerate([(.12,.52),(.56,.76),(.80,1.0),(1.04,1.24)]):
        p.box((-.265,-.32,z0),(.265,-.29,z1),'M_Plastic' if i%2 else 'M_Steel',.004)
        for k in range(6 if i else 0): p.cyl((-.22+k*.035,-.324,(z0+z1)/2+.05),.007,.006,['M_LampGreen','M_LampRed','M_Amber','M_IndOff'][r.randrange(4)],6,bevel=0,axis='Y')
        for k in range(5): flat(p,(-.02,-.324,z0+.04+k*.03),(.23,-.319,z0+.05+k*.03),'M_Black')
        screws(p,[(x,-.322,z) for x in(-.25,.25) for z in(z0+.02,z1-.02)])
    p.box((-.265,-.32,1.28),(.265,-.29,1.95),'M_Steel',.004)
    for x in(-.125,.125): ring(p,(x,-.335,1.72),.105,.008,'M_Dark',18,5,'Y'); p.cyl((x,-.33,1.72),.07,.02,'M_Bottle',16,bevel=0,axis='Y'); p.cyl((x,-.34,1.72),.022,.03,'M_Steel',10,bevel=0,axis='Y')
    p.box((-.09,-.345,1.36),(.09,-.31,1.48),'M_Dark',.006)
@model
def TapeRecorder(p,r):
    p.box((-.22,-.17,0),(.22,.17,.12),'M_Dark',.012); p.box((-.21,-.16,.115),(.21,.16,.128),'M_Steel',.003)
    for x in(-.1,.1):
        p.cyl((x,.04,.142),.088,.006,'M_Steel',20,bevel=0); p.cyl((x,.04,.150),.06,.012,'M_Bottle',18,bevel=0); p.cyl((x,.04,.16),.018,.02,'M_Dark',8,bevel=0)
    for i in range(6): p.box((-.17+i*.05,-.14,.126),(-.135+i*.05,-.1,.145),'M_LampRed' if i==1 else 'M_Paper',.003,1)
    p.cyl((.17,-.12,.14),.018,.025,'M_Black',10,bevel=0); p.box((.05,-.175,.03),(.15,-.168,.08),'M_Paper',.002,1)
@model
def SecurityCam(p,r):
    """Wall camera: origin at the wall plate, looks along the front and slightly down."""
    p.box((-.07,-.02,-.09),(.07,0,.09),'M_Steel',.006); p.tube([(0,-.01,0),(0,-.16,.01),(0,-.24,.06)],.018,'M_Steel',8); T=rot('X',14)
    p.box((-.07,-.52,.06),(.07,-.14,.2),'M_Plastic',.012,2,T); p.box((-.085,-.58,.205),(.085,-.12,.222),'M_Steel',.004,1,T)
    p.cyl((0,-.56,.075),.045,.08,'M_Black',14,axis='Y'); p.cyl((0,-.602,.075),.033,.01,'M_Glass',14,bevel=0,axis='Y'); p.cyl((.05,-.545,.15),.008,.02,'M_CamLED',6,bevel=0,axis='Y'); p.tube([(0,-.14,.12),(.04,-.06,.06),(.03,-.01,-.06)],.008,'M_Dark',6)
@model
def CamPole(p,r):
    """Yard camera mast 3.6 m: base plate, junction box, conduit, twin-hood camera."""
    p.box((-.22,-.22,0),(.22,.22,.03),'M_Steel',.004)
    for x in(-.17,.17):
        for y in(-.17,.17): p.cyl((x,y,.045),.018,.03,'M_Rust',6,bevel=0)
    lathe(p,(0,0,.03),[(.1,0),(.085,.25),(.065,.4),(.05,3.45)],'M_Steel',12)
    for a in(0,90,180,270): p.box((.05,-.006,.03),(.18,.006,.22),'M_Steel',.002,1,rot('Z',0)) if a==0 else None
    p.box((-.13,-.2,.85),(.13,-.06,1.2),'M_GenPaint',.012); p.box((-.115,-.212,.865),(.115,-.198,1.185),'M_GenPaint',.004); p.cyl((.085,-.217,1.02),.012,.012,'M_Dark',8,bevel=0,axis='Y')
    p.tube([(.05,-.1,1.2),(.06,-.06,1.35),(.06,-.05,3.2),(.03,-.09,3.42)],.013,'M_Dark',6); p.tube([(-.06,-.12,.85),(-.07,-.14,.3),(-.2,-.2,.03),(-.5,-.26,.015),(-.75,-.2,.012)],.016,'M_Dark',6)
    for z in(1.5,2.1,2.7): p.box((-.062,-.065,z),(.075,.062,z+.03),'M_Steel',.003,1)
    p.box((-.34,-.03,3.40),(.34,.03,3.46),'M_Steel',.004); T=rot('X',16)
    p.box((-.11,-.62,3.45),(.11,-.05,3.66),'M_Plastic',.015,2,T); p.box((-.13,-.70,3.70),(.13,-.02,3.72),'M_Steel',.004,1,T); p.cyl((0,-.63,3.47),.06,.1,'M_Black',14,axis='Y'); p.cyl((0,-.683,3.47),.046,.01,'M_Glass',14,bevel=0,axis='Y'); p.cyl((.075,-.62,3.55),.014,.03,'M_CamLED',8,bevel=0,axis='Y')
    p.box((.22,-.16,3.46),(.36,-.02,3.58),'M_Dark',.01); p.cyl((.29,-.17,3.52),.045,.02,'M_Steel',12,axis='Y')
@model
def ElectricPanel(p,r):
    """Wall cabinet .8 x 1.2, origin at the middle of the back."""
    p.box((-.4,-.2,-.6),(.4,0,.6),'M_GenPaint',.012); p.box((-.375,-.222,-.575),(.375,-.196,.575),'M_GenPaint',.006); p.box((.29,-.25,-.06),(.33,-.22,.06),'M_Steel',.005)
    for z in(-.42,.42): p.cyl((-.385,-.212,z),.012,.1,'M_Steel',8,bevel=0)
    p.box((-.13,-.227,.18),(.13,-.221,.40),'M_Amber',.001,1); flat(p,(-.02,-.231,.25),(.02,-.226,.36),'M_Black'); flat(p,(-.02,-.231,.21),(.02,-.226,.235),'M_Black')
    for k in range(6): flat(p,(-.2,-.226,-.48+k*.03),(.2,-.221,-.468+k*.03),'M_Dark')
    for x in(-.25,-.1,.12): p.tube([(x,-.1,.6),(x,-.1,1.6)],.024,'M_Steel',8); p.cyl((x,-.1,.62),.034,.04,'M_Steel',8)
    for x in(-.15,.2): p.tube([(x,-.1,-.6),(x,-.1,-1.15)],.02,'M_Dark',6)
@model
def FuseBox(p,r):
    p.box((-.2,-.12,-.28),(.2,0,.28),'M_Steel',.01); p.box((-.16,-.135,-.23),(.16,-.115,.23),'M_Dark',.004)
    for i in range(2):
        for j in range(5): p.box((-.11+i*.13,-.155,-.19+j*.085),(-.03+i*.13,-.13,-.135+j*.085),'M_Paper',.004,1); flat(p,(-.085+i*.13,-.172,-.175+j*.085),(-.055+i*.13,-.15,-.15+j*.085),'M_LampRed' if r.random()<.2 else 'M_Black')
    p.tube([(0,-.06,.28),(0,-.06,1.2)],.02,'M_Steel',8)
@model
def FileCabinet(p,r):
    """Four drawer steel cabinet; the drawer at 1.0 m is a separate model (SM_FileDrawer) so it can open."""
    p.box((-.235,-.29,0),(.235,.31,.06),'M_Dark',.004);
    for x in(-.235,.215): p.box((x,-.31,.06),(x+.02,.31,1.35),'M_Locker',.004)
    p.box((-.235,.29,.06),(.235,.31,1.35),'M_Locker',.004); p.box((-.24,-.315,1.33),(.24,.315,1.36),'M_Locker',.006)
    for k in(0,1,3):
        z=.075+k*.315; p.box((-.212,-.325,z),(.212,.28,z+.3),'M_Locker',.008); p.box((-.07,-.345,z+.17),(.07,-.322,z+.2),'M_Steel',.006); label(p,0,-.326,z+.235,.11,.045)
    for z in(.69,1.005): p.box((-.215,-.30,z-.006),(.215,.29,z),'M_Dark',0)
@model
def FileDrawer(p,r):
    p.box((-.212,-.325,0),(.212,-.305,.3),'M_Locker',.008); p.box((-.07,-.345,.17),(.07,-.322,.2),'M_Steel',.006); label(p,0,-.326,.235,.11,.045)
    for x in(-.205,.193): p.box((x,-.31,.02),(x+.012,.27,.2),'M_Steel',.002,1)
    p.box((-.205,-.31,.015),(.205,.27,.025),'M_Steel',.002,1)
    y=-.27
    while y<.2: d=r.uniform(.012,.03); h=r.uniform(.23,.265); flat(p,(-.18,y,.03),(.18,y+d*.8,h),['M_Card','M_Paper','M_Folder','M_Card'][r.randrange(4)]); y+=d
@model
def FolderStack(p,r):
    z=0
    for i in range(7): h=r.uniform(.012,.035); a=r.uniform(-14,14); p.box((-.12,-.16,z),(.12,.16,z+h),['M_Card','M_Folder','M_Card','M_Paper'][r.randrange(4)],.002,1,rot('Z',a)); z+=h+.001
@model
def ArchiveBox(p,r):
    p.box((-.17,-.2,0),(.17,.2,.24),'M_Card',.004); p.box((-.18,-.21,.19),(.18,.21,.255),'M_Card',.004); label(p,0,-.212,.1,.16,.09); p.box((-.045,-.203,.135),(.045,-.199,.16),'M_Black',.002,1)
def shelf(p,r,W,H,levels,boxy):
    for x in(-W/2,W/2-.04):
        for y in(-.38,.34): flat(p,(x,y,0),(x+.04,y+.04,H),'M_Steel')
    for k in range(levels):
        z=.12+k*(H-.2)/levels; flat(p,(-W/2,-.39,z),(W/2,.39,z+.035),'M_Steel'); top=(H-.2)/levels-.07
        for side in(-1,1):
            x=-W/2+.07; y0=-.36 if side<0 else .03; y1=y0+.33
            while x<W/2-.1:
                q=r.random()
                if q<boxy and x<W/2-.42:
                    w=.34; h=min(top,.29); flat(p,(x,y0,z+.036),(x+w,y1,z+.036+h),'M_Card'); flat(p,(x-.006,y0-.006,z+.036+h*.76),(x+w+.006,y1+.006,z+.04+h),'M_Card'); yy=y0-.003 if side<0 else y1+.003; flat(p,(x+.1,yy-.002,z+.10),(x+.24,yy+.002,z+.17),'M_Paper'); x+=w+.03
                elif q<.94:
                    n=r.randrange(3,8); m=['M_Folder','M_Card','M_Paper','M_Dark','M_Blanket','M_BlanketBlue'][r.randrange(6)]; h=min(top,r.uniform(.26,.34))
                    for _ in range(n):
                        w=r.uniform(.035,.07)
                        if x+w>W/2-.06: break
                        hh=h*r.uniform(.94,1); flat(p,(x,y0+.03,z+.036),(x+w-.004,y1-.02,z+.036+hh),m); yy=y0+.029 if side<0 else y1-.019; flat(p,(x+w*.2,yy-.002,z+.13),(x+w*.8,yy+.002,z+.20),'M_Paper'); x+=w
                    x+=r.choice([0,.02,.09])
                else: x+=.22
@model
def ArchiveShelfA(p,r): shelf(p,r,2.5,3.3,7,.35)
@model
def ArchiveShelfB(p,r): shelf(p,r,2.5,3.3,7,.6)
@model
def WallShelf(p,r):
    """Low shelf for walls and small rooms, 1.2 x 1.9."""
    for x in(-.6,.57): p.box((x,-.16,0),(x+.03,.16,1.9),'M_Steel',.003,1)
    for z in(.1,.55,1.0,1.45,1.86): p.box((-.6,-.17,z),(.6,.17,z+.025),'M_Steel',.003,1)
    for z in(.125,.575,1.025,1.475):
        x=-.54
        while x<.4:
            if r.random()<.4 and x<.18: flat(p,(x,-.15,z),(x+.33,.14,z+.26),'M_Card'); flat(p,(x+.1,-.153,z+.08),(x+.23,-.149,z+.15),'M_Paper'); x+=.36
            else: w=r.uniform(.04,.07); flat(p,(x,-.13,z),(x+w-.004,.12,z+r.uniform(.24,.3)),['M_Folder','M_Card','M_Blanket','M_Dark'][r.randrange(4)]); x+=w
@model
def Telephone(p,r):
    p.box((-.1,-.11,0),(.1,.1,.05),'M_Black',.014,2); p.cyl((0,-.02,.07),.055,.03,'M_Steel',18); p.cyl((0,-.02,.088),.022,.012,'M_Paper',12,bevel=0); p.box((-.12,.03,.075),(.12,.075,.105),'M_Black',.014,2)
    for x in(-.1,.1): p.cyl((x,.052,.075),.032,.04,'M_Black',12)
    p.tube([(-.1,.08,.04),(-.17,.05,.012),(-.16,-.06,.012),(-.22,-.12,.012)],.007,'M_Black',6)
@model
def DeskLamp(p,r):
    p.cyl((0,0,.012),.085,.024,'M_Dark',18); p.tube([(0,0,.02),(-.02,.06,.24),(0,.02,.42)],.009,'M_Brass',8); lathe(p,(0,-.06,.36),[(.095,0),(.09,.03),(.045,.1),(.02,.12)],'M_GenPaint',18); p.cyl((0,-.06,.372),.04,.02,'M_LightPanel',12,bevel=0)
@model
def Typewriter(p,r):
    p.box((-.17,-.17,.01),(.17,.14,.09),'M_Dark',.02,3); p.box((-.16,.0,.08),(.16,.13,.13),'M_Dark',.018,3); p.cyl((0,.09,.145),.022,.38,'M_Black',12,axis='X'); flat(p,(-.105,.095,.15),(.105,.10,.33),'M_Paper')
    for j in range(4):
        for i in range(10): p.cyl((-.13+i*.029,-.145+j*.033,.095+j*.008),.010,.012,'M_Paper' if (i+j)%5 else 'M_LampRed',8,bevel=0)
@model
def Intercom(p,r):
    p.box((-.11,-.07,-.15),(.11,0,.15),'M_Plastic',.012);
    for k in range(7): flat(p,(-.075,-.075,.0+k*.018),(.075,-.069,.009+k*.018),'M_Dark')
    p.cyl((0,-.075,-.08),.022,.02,'M_LampRed',12,bevel=0,axis='Y')
@model
def Horn(p,r):
    """Loudspeaker horn on a bracket."""
    p.box((-.05,-.02,-.06),(.05,0,.06),'M_Steel',.004); p.tube([(0,0,0),(0,-.12,0)],.014,'M_Steel'); lathe(p,(0,-.12,0),[(.05,0),(.055,.08),(.09,.18),(.17,.27),(.175,.28)],'M_Plastic',18,'Y'); p.cyl((0,-.39,0),.045,.02,'M_Dark',12,axis='Y')
@model
def NoticeBoard(p,r):
    """Cork board 1.4 x .9 with pinned sheets, origin middle of the back."""
    p.box((-.7,-.03,-.45),(.7,0,.45),'M_Card',.002,1)
    for a,b in(((-.72,-.04,-.47),(.72,0,-.43)),((-.72,-.04,.43),(.72,0,.47)),((-.72,-.04,-.47),(-.68,0,.47)),((.68,-.04,-.47),(.72,0,.47))): p.box(a,b,'M_Wood',.004,1)
    for i in range(9):
        x,z=-.52+(i%5)*.26+r.uniform(-.03,.03),(.17 if i<5 else -.2)+r.uniform(-.04,.04); w,h=r.uniform(.09,.11),r.uniform(.12,.15); p.box((x-w,-.0345,z-h),(x+w,-.032,z+h),'M_Paper',0,1,rot('Y',r.uniform(-6,6))); p.cyl((x,-.038,z+h*.85),.009,.008,'M_LampRed',6,bevel=0,axis='Y')
        for k in range(5): flat(p,(x-w*.75,-.0362,z+h*.5-k*.035),(x+w*r.uniform(.2,.75),-.0355,z+h*.5-k*.035+.008),'M_Dark')
@model
def WallClock(p,r):
    p.cyl((0,-.03,0),.17,.06,'M_Dark',28,axis='Y'); p.cyl((0,-.062,0),.15,.006,'M_Paper',28,bevel=0,axis='Y')
    for k in range(12): a=k*math.pi/6; p.box((-.004+math.sin(a)*.125,-.068,-.014+math.cos(a)*.125),(.004+math.sin(a)*.125,-.065,.014+math.cos(a)*.125),'M_Black',0,1)
    p.box((-.006,-.071,-.01),(.006,-.068,.085),'M_Black',0,1,rot('Y',0)); p.box((-.01,-.073,-.006),(.11,-.07,.006),'M_Black',0,1)
@model
def Bin(p,r):
    lathe(p,(0,0,0),[(.12,0),(.13,.01),(.165,.42),(.175,.43),(.165,.425),(.12,.05)],'M_Steel',16)
    for i in range(6): p.blob((r.uniform(-.07,.07),r.uniform(-.07,.07),.34+r.uniform(0,.08)),r.uniform(.04,.06),'M_Paper',1,.8,.25,r)
@model
def EmergencyLamp(p,r):
    """Caged bulkhead light for walls."""
    p.cyl((0,-.02,0),.1,.04,'M_Dark',16,axis='Y'); lathe(p,(0,-.04,0),[(.07,0),(.068,.06),(.04,.11),(.0,.12)],'M_LampRed',14,'Y'); ring(p,(0,-.08,0),.085,.006,'M_Steel',16,5,'Y')
    for a in(0,90): R=rot('Y',a); pts=[R@V((-.085,-.04,0)),R@V((-.08,-.12,0)),R@V((0,-.175,0)),R@V((.08,-.12,0)),R@V((.085,-.04,0))]; p.tube(pts,.006,'M_Steel',5)
@model
def Vent(p,r):
    p.box((-.4,-.03,-.25),(.4,0,.25),'M_Steel',.006); p.box((-.35,-.034,-.2),(.35,-.026,.2),'M_Black',.002,1)
    for k in range(8): p.box((-.35,-.05,-.185+k*.048),(.35,-.028,-.178+k*.048),'M_Steel',0,1,rot('X',35))
    screws(p,[(x,-.034,z) for x in(-.375,.375) for z in(-.225,.225)])
@model
def Sign(p,r): p.box((-.75,-.02,-.17),(.75,0,.17),'M_Dark',.008); p.box((-.73,-.024,-.15),(.73,-.019,.15),'M_GenPaint',.004,1); screws(p,[(x,-.026,0) for x in(-.7,.7)])
@model
def DoorPanel(p,r):
    """Sliding steel door leaf, 1.8 x 2.8, ribs on both sides, small wired window."""
    p.box((-.9,-.05,0),(.9,.05,2.8),'M_Steel',.008)
    for s in(-1,1):
        a=.05*s
        def bx(x0,z0,x1,z1,d,m,b=.005): p.box((x0,min(a,a+d*s),z0),(x1,max(a,a+d*s),z1),m,b,1)
        for z in(.18,1.05,1.95,2.62): bx(-.86,z-.05,.86,z+.05,.025,'M_Steel')
        for x in(-.84,.84): bx(x-.045,.1,x+.045,2.72,.022,'M_Steel')
        bx(-.8,.28,.8,.42,.006,'M_Amber',0); bx(-.28,2.08,.28,2.48,.03,'M_Dark'); bx(-.22,2.13,.22,2.43,.033,'M_Glass',0); bx(.60,1.12,.68,1.72,.055,'M_Dark'); bx(-.74,1.15,-.46,1.32,.01,'M_Dark',0)
        for x in(-.84,.84):
            for k in range(7): p.cyl((x,a+.026*s,.3+k*.36),.014,.014,'M_Dark',6,bevel=0,axis='Y')
@model
def DoorFrame(p,r):
    """Frame for a 1.8 x 2.8 opening."""
    for x in(-1,1): p.box((x*.98-.08,-.16,0),(x*.98+.08,.16,2.95),'M_Dark',.012); p.box((x*.905-.012,-.03,0),(x*.905+.012,.03,2.8),'M_Rust',.003,1)
    p.box((-1.06,-.16,2.8),(1.06,.16,2.98),'M_Dark',.012)
    for s in(-1,1): p.box((-.9,s*.165-.012,2.84),(.9,s*.165+.012,2.93),'M_Amber',.003,1)
@model
def Keypad(p,r):
    p.box((-.09,-.05,-.13),(.09,0,.13),'M_Steel',.008); p.box((-.065,-.056,.06),(.065,-.048,.11),'M_TermScreen',.002,1)
    for i in range(3):
        for j in range(4): p.box((-.055+i*.04,-.062,-.105+j*.038),(-.025+i*.04,-.048,-.077+j*.038),'M_Plastic',.003,1)
@model
def Safe(p,r):
    """Small floor safe; the door is SM_SafeDoor."""
    for a,b in(((-.3,-.25,0),(-.26,.3,.7)),((.26,-.25,0),(.3,.3,.7)),((-.3,-.25,0),(.3,.3,.05)),((-.3,-.25,.65),(.3,.3,.7)),((-.3,.26,0),(.3,.3,.7))): p.box(a,b,'M_GenPaint',.006)
    p.box((-.26,-.2,.34),(.26,.26,.355),'M_Steel',.002,1)
    for i in range(3): p.box((-.18,-.12,.055+i*.03),(.1,.14,.08+i*.03),'M_Card',.002,1,rot('Z',i*5))
@model
def SafeDoor(p,r):
    """Pivot on the hinge edge."""
    p.box((0,-.05,0),(.52,0,.6),'M_GenPaint',.01); p.box((.03,-.0,.04),(.49,.03,.56),'M_Steel',.006); ring(p,(.26,-.085,.33),.06,.008,'M_Brass',16,5,'Y'); p.cyl((.26,-.07,.33),.02,.05,'M_Brass',10,axis='Y'); p.cyl((.40,-.06,.42),.04,.025,'M_Black',16,axis='Y'); p.tube([(.40,-.06,.2),(.40,-.1,.2),(.46,-.1,.2)],.011,'M_Steel',6)

# =============================================================== cells, wards, clinic
@model
def SinkUnit(p,r):
    p.box((-.24,-.36,.72),(.24,0,.76),'M_Enamel',.014); lathe(p,(0,-.2,.6),[(.05,0),(.13,.02),(.17,.11),(.175,.165),(.165,.165),(.15,.10)],'M_Enamel',18); p.box((-.24,-.03,.76),(.24,0,.98),'M_Enamel',.01)
    p.tube([(0,-.03,.86),(0,-.11,.90),(0,-.16,.88),(0,-.165,.85)],.011,'M_Steel',8);
    for x in(-.09,.09): p.cyl((x,-.05,.88),.02,.03,'M_Steel',8,axis='Y')
    p.tube([(0,-.2,.62),(0,-.2,.42),(0,-.12,.36),(0,0,.36)],.02,'M_Steel',8); p.box((-.19,-.012,1.25),(.19,0,1.72),'M_Steel',.004,1); p.box((-.17,-.015,1.27),(.17,-.011,1.70),'M_Mirror',0)
    p.box((-.2,-.1,1.12),(.2,0,1.135),'M_Steel',.002,1); lathe(p,(.12,-.05,1.135),[(.028,0),(.032,.09),(.027,.09),(.024,.01)],'M_Enamel',10); p.tube([(.12,-.05,1.15),(.135,-.05,1.28)],.004,'M_LampRed',5)
@model
def Toilet(p,r):
    lathe(p,(0,-.28,0),[(.12,0),(.10,.06),(.11,.2),(.18,.36),(.19,.4),(.16,.4),(.13,.28)],'M_Enamel',18); p.box((-.1,-.22,0),(.1,0,.38),'M_Enamel',.02,2); ring(p,(0,-.28,.41),.165,.022,'M_Black',20,6); p.box((-.2,-.17,.5),(.2,0,.84),'M_Enamel',.018,2); p.cyl((0,-.09,.85),.02,.025,'M_Steel',8)
@model
def Gurney(p,r):
    """Hospital stretcher with side rails and straps, 2.0 m along Y."""
    for x in(-.28,.28):
        p.tube([(x,-.95,.72),(x,.95,.72)],.018,'M_Steel'); p.tube([(x,-.75,.16),(x,.75,.16)],.015,'M_Steel')
        for y in(-.75,.75):
            p.tube([(x,y,.16),(x,y*.55,.70)],.014,'M_Steel'); p.tube([(x,y,.16),(x,y,.10)],.012,'M_Steel'); p.cyl((x,y,.06),.06,.028,'M_Black',14,axis='X'); p.cyl((x,y,.06),.025,.034,'M_Steel',8,bevel=0,axis='X')
        p.tube([(x*1.12,-.45,.74),(x*1.12,-.45,.93),(x*1.12,.45,.93),(x*1.12,.45,.74)],.011,'M_Steel'); p.tube([(x*1.12,0,.74),(x*1.12,0,.93)],.008,'M_Steel',6)
    for y in(-.95,.95,-.75,.75): p.tube([(-.28,y,.72 if abs(y)>.9 else .16),(.28,y,.72 if abs(y)>.9 else .16)],.014,'M_Steel')
    p.box((-.27,-.93,.735),(.27,.5,.81),'M_Black',.03,3); p.box((-.27,.52,.80),(.27,.95,.87),'M_Black',.03,3,rot('X',24)); p.box((-.285,-.9,.80),(.285,.1,.822),'M_Linen',.01,2)
    for y in(-.55,-.05,.4): p.box((-.29,y-.025,.822),(.29,y+.025,.832),'M_Wood',.003,1); p.box((-.03,y-.032,.83),(.03,y+.032,.842),'M_Steel',.003,1)
@model
def Wheelchair(p,r):
    for x in(-.28,.28):
        ring(p,(x,.08,.30),.29,.014,'M_Black',26,6,'X'); ring(p,(x*1.09,.08,.30),.25,.007,'M_Steel',22,5,'X'); p.cyl((x,.08,.30),.03,.05,'M_Steel',10,axis='X')
        for k in range(8): a=k*math.pi/4; p.tube([(x,.08,.30),(x,.08+.28*math.cos(a),.30+.28*math.sin(a))],.0035,'M_Steel',4,False)
        s=.86; p.tube([(x*s,-.34,.10),(x*s,-.34,.48),(x*s,.2,.48),(x*s,.26,.95),(x*s,.37,.96)],.012,'M_Steel'); p.tube([(x*s,-.38,.62),(x*s,.2,.70)],.011,'M_Steel'); p.box((x*s-.03,-.3,.68),(x*s+.03,.08,.71),'M_Black',.01,2); p.tube([(x*s,-.34,.48),(x*s,-.38,.62)],.011,'M_Steel'); ring(p,(x*s,-.36,.08),.065,.014,'M_Black',14,5,'X')
        p.tube([(x*s,-.34,.3),(x*s,-.5,.13)],.01,'M_Steel'); p.box((x*s*.55-.07,-.58,.11),(x*s*.55+.07,-.44,.125),'M_Steel',.004,1)
    p.box((-.23,-.32,.47),(.23,.2,.50),'M_Fabric',.012,2); p.box((-.23,.20,.50),(.23,.235,.90),'M_Fabric',.014,2,rot('X',-6))
@model
def IVStand(p,r):
    for k in range(5): a=k*2*math.pi/5; p.tube([(0,0,.12),(.26*math.cos(a),.26*math.sin(a),.06)],.011,'M_Steel',6); p.cyl((.26*math.cos(a),.26*math.sin(a),.03),.028,.02,'M_Black',8,bevel=0,axis='X')
    p.tube([(0,0,.1),(0,0,1.95)],.012,'M_Steel'); p.tube([(-.14,0,2.02),(-.12,0,1.95),(.12,0,1.95),(.14,0,2.02)],.007,'M_Steel',6); p.box((.06,-.03,1.58),(.18,.03,1.86),'M_GlassClear',.02,3); p.box((.075,-.02,1.6),(.165,.02,1.72),'M_Bottle',.015,2); p.tube([(.12,0,1.58),(.12,0,1.4),(.05,-.05,1.0),(.16,-.12,.75),(.2,-.1,1.05)],.0035,'M_Enamel',5)
@model
def MedCabinet(p,r):
    """Glass-front medicine cabinet .9 x 1.8."""
    for x in(-.45,.42): p.box((x,-.18,.1),(x+.03,.18,1.8),'M_Enamel',.005)
    p.box((-.45,.155,.1),(.45,.18,1.8),'M_Enamel',.004);
    for z in(.1,.62,.95,1.28,1.77): p.box((-.44,-.17,z),(.44,.17,z+.03),'M_Enamel',.004)
    for x in(-.4,.36):
        for y in(-.14,.1): p.box((x,y,0),(x+.04,y+.04,.1),'M_Steel',.003,1)
    p.box((-.43,-.185,.14),(.43,-.165,.61),'M_Enamel',.006); p.cyl((0,-.195,.4),.014,.02,'M_Steel',8,axis='Y')
    for z in(.65,.98,1.31):
        x=-.37
        while x<.38: q=r.uniform(.022,.042); bottle(p,x,r.uniform(-.06,.06),z,q,r.uniform(.12,.22),['M_Bottle','M_PillGreen','M_Enamel','M_Bottle','M_GlassClear'][r.randrange(5)]); x+=q*2+r.uniform(.02,.07)
    for s in(-1,1):
        x0,x1=(-.42,-.01) if s<0 else (.01,.42); p.box((x0+.03,-.181,.68),(x1-.03,-.177,1.72),'M_GlassClear',0)
        for a,b in(((x0,-.19,.65),(x0+.035,-.168,1.76)),((x1-.035,-.19,.65),(x1,-.168,1.76)),((x0,-.19,.65),(x1,-.168,.685)),((x0,-.19,1.725),(x1,-.168,1.76))): p.box(a,b,'M_Enamel',.003,1)
@model
def LabBench(p,r):
    """Laboratory bench 1.8 m: drawers, sink, gas taps, glassware rack."""
    p.box((-.9,-.36,.08),(.9,.36,.86),'M_Enamel',.008); p.box((-.86,-.33,0),(.86,.34,.09),'M_Dark',.004); p.box((-.94,-.40,.86),(.94,.40,.90),'M_Black',.008)
    for i in range(3):
        x=-.86+i*.585
        for z0,z1 in((.12,.58),(.61,.83)): p.box((x,-.378,z0),(x+.55,-.355,z1),'M_Enamel',.006); p.box((x+.2,-.4,z1-.07),(x+.35,-.375,z1-.05),'M_Steel',.004,1)
    p.box((.42,-.24,.897),(.82,.16,.904),'M_Steel',.002,1); p.box((.45,-.21,.902),(.79,.13,.907),'M_Dark',.002,1); p.tube([(.62,.24,.90),(.62,.24,1.2),(.62,.12,1.28),(.62,0,1.22)],.012,'M_Steel')
    for x in(-.75,-.6): p.tube([(x,.3,.9),(x,.3,1.0),(x,.22,1.0)],.01,'M_Brass',6)
    p.box((-.4,.2,.9),(.2,.32,.93),'M_Wood',.004,1); p.box((-.4,.2,1.06),(.2,.32,1.08),'M_Wood',.004,1)
    for x in(-.4,.18): p.box((x,.2,.9),(x+.02,.32,1.08),'M_Wood',.003,1)
    for i in range(9): p.cyl((-.34+i*.062,.26,1.03),.013,.2,['M_PillGreen','M_Bottle','M_GlassClear','M_GlassClear'][r.randrange(4)],8,bevel=0)
@model
def Glassware(p,r):
    """Flasks, beakers, a burner: a finished-looking work place on a table."""
    lathe(p,(-.2,.03,0),[(.07,0),(.075,.01),(.02,.12),(.02,.18),(.026,.185)],'M_GlassClear',14); lathe(p,(-.2,.03,.002),[(.066,0),(.068,.01),(.045,.06)],'M_PillGreen',12); lathe(p,(0,.05,.10),[(.02,0),(.06,.02),(.075,.07),(.06,.12),(.018,.15),(.018,.22)],'M_GlassClear',14); lathe(p,(0,.05,.104),[(.02,0),(.055,.02),(.068,.06)],'M_Bottle',12)
    ring(p,(0,.05,.10),.05,.005,'M_Steel',14,5);
    for k in range(3): a=k*2.094; p.tube([(.05*math.cos(a),.05+.05*math.sin(a),.1),(.08*math.cos(a),.05+.08*math.sin(a),0)],.004,'M_Steel',5)
    p.cyl((0,.05,.03),.02,.05,'M_Brass',10); lathe(p,(.17,-.02,0),[(.045,0),(.045,.11),(.05,.115)],'M_GlassClear',14); lathe(p,(.27,.06,0),[(.03,0),(.03,.08),(.033,.085)],'M_GlassClear',12); p.box((-.05,-.17,0),(.17,-.09,.004),'M_Paper',0); p.box((-.22,-.15,0),(-.1,-.07,.012),'M_Steel',.002,1); p.cyl((.3,-.1,.012),.045,.012,'M_GlassClear',14,bevel=0)
@model
def Microscope(p,r):
    p.box((-.07,-.1,0),(.07,.09,.03),'M_Black',.01,2); p.box((-.02,.03,.03),(.02,.07,.24),'M_Black',.008,2); p.box((-.05,-.07,.11),(.05,.04,.12),'M_Steel',.002,1); p.cyl((0,-.02,.27),.02,.16,'M_Black',12); p.cyl((0,-.02,.37),.016,.06,'M_Steel',10); p.cyl((0,-.02,.165),.012,.05,'M_Brass',8); p.box((-.018,-.03,.22),(.018,.06,.25),'M_Black',.006,1)
    for x in(-.03,.03): p.cyl((x,.05,.1),.02,.02,'M_Steel',10,axis='X')
@model
def SurgicalLamp(p,r):
    """Ceiling pivot at the origin, the head hangs 1.9 m below."""
    p.cyl((0,0,-.03),.12,.06,'M_Enamel',18); p.tube([(0,0,0),(0,0,-.9)],.025,'M_Steel'); p.tube([(0,0,-.9),(.1,0,-1.0),(.75,0,-1.05),(.8,0,-1.15),(.8,0,-1.55)],.02,'M_Steel'); lathe(p,(.8,0,-1.72),[(.36,0),(.37,.03),(.3,.12),(.1,.17),(.05,.18)],'M_Enamel',28)
    for k in range(6): a=k*math.pi/3; p.cyl((.8+.2*math.cos(a),.2*math.sin(a),-1.725),.065,.015,'M_LightPanel',12,bevel=0)
    p.cyl((.8,0,-1.725),.06,.015,'M_LightPanel',12,bevel=0); p.tube([(.8,0,-1.74),(.8,0,-1.86)],.014,'M_Steel')
@model
def InstrumentTrolley(p,r):
    for x in(-.3,.3):
        for y in(-.2,.2): p.tube([(x,y,.06),(x,y,.88)],.011,'M_Steel'); p.cyl((x,y,.035),.035,.02,'M_Black',10,axis='X')
    for z in(.25,.82): p.box((-.31,-.21,z),(.31,.21,z+.015),'M_Steel',.004,1);
    for a,b in(((-.31,-.21,.835),(.31,-.2,.87)),((-.31,.2,.835),(.31,.21,.87))): p.box(a,b,'M_Steel',.002,1)
    p.box((-.24,-.14,.836),(.12,.12,.842),'M_Linen',0)
    for i in range(6): p.box((-.2+i*.05,-.11,.843),(-.192+i*.05,.02+r.random()*.07,.85),'M_Steel',.001,1)
    lathe(p,(.21,.02,.835),[(.05,0),(.075,.05),(.08,.055),(.07,.05)],'M_Steel',14); bottle(p,-.18,.0,.265,.04,.2,'M_Bottle'); bottle(p,-.05,.05,.265,.035,.17,'M_PillGreen'); p.box((.06,-.12,.265),(.24,.1,.36),'M_Card',.004,1)
@model
def Bunk(p,r):
    """Two-tier bunk along Y, 1.95 m long, with ladder and worn bedding."""
    for x in(-.44,.44):
        for y in(-.96,.96): p.tube([(x,y,0),(x,y,1.85)],.024,'M_Locker'); p.cyl((x,y,1.86),.028,.03,'M_Dark',8)
        for z in(.40,1.35): p.box((x-.015,-.96,z-.04),(x+.015,.96,z+.02),'M_Locker',.004,1)
        p.tube([(x,-.3,1.62),(x,.96,1.62)],.013,'M_Locker')
    for y in(-.96,.96):
        for z in(.40,.62,1.35,1.72): p.tube([(-.44,y,z),(.44,y,z)],.014,'M_Locker')
    for z in(.42,1.37):
        for k in range(7): flat(p,(-.43,-.85+k*.27,z-.01),(.43,-.8+k*.27,z),'M_Steel')
    for z,mm in((.43,'M_Fabric'),(1.38,'M_Fabric')):
        p.box((-.42,-.93,z),(.42,.93,z+.12),mm,.035,3); p.box((-.3,.58,z+.11),(.3,.9,z+.2),'M_Linen',.04,3); m='M_Blanket' if z<1 else 'M_BlanketBlue'; p.box((-.435,-.9,z+.085),(.435,.22,z+.14),m,.02,3); p.box((-.44,.16,z+.12),(.44,.34,z+.165),m,.018,3)
    for x in(-.17,.17): p.tube([(x,-1.0,.05),(x,-1.0,1.75),(x,-.96,1.78)],.012,'M_Locker',6)
    for k in range(5): p.tube([(-.17,-1.0,.3+k*.29),(.17,-1.0,.3+k*.29)],.010,'M_Locker',6)
@model
def LockerBody(p,r):
    """Open-front locker 1.1 x 2.0 x .6; origin at the back edge middle, front at -.6."""
    for a,b in(((-.55,-.6,0),(-.52,0,2)),((.52,-.6,0),(.55,0,2)),((-.55,-.03,0),(.55,0,2)),((-.55,-.6,0),(.55,0,.06)),((-.55,-.6,1.96),(.55,0,2)),((-.52,-.57,1.58),(.52,-.03,1.6))): p.box(a,b,'M_Locker',.004,1)
    p.tube([(-.52,-.3,1.5),(.52,-.3,1.5)],.012,'M_Steel'); p.box((-.3,-.42,.06),(-.02,-.12,.16),'M_Black',.02,2); p.box((.02,-.45,.9),(.12,-.15,1.46),'M_BlanketBlue',.03,2); p.box((.18,-.42,.95),(.27,-.18,1.46),'M_Fabric',.03,2); p.box((.05,-.45,1.6),(.35,-.15,1.78),'M_Card',.004,1)
@model
def LockerDoor(p,r):
    """Pivot on the hinge edge, extends along +X here (Unity -X)."""
    p.box((0,-.02,-.95),(1.04,.02,.95),'M_Locker',.006);
    for z in(.62,.68,.74,.80,-.80,-.74,-.68): p.box((.3,-.03,z),(.74,-.018,z+.022),'M_Dark',.003,1)
    p.box((.9,-.05,-.08),(.95,-.018,.08),'M_Steel',.005,1); p.box((.1,-.024,.28),(.94,-.019,.45),'M_Dark',0)
@model
def Washer(p,r):
    p.box((-.68,-.5,.06),(.68,.5,1.25),'M_Enamel',.02,3); p.box((-.64,-.46,0),(.64,.46,.07),'M_Dark',.004); p.box((-.66,-.515,1.02),(.66,-.49,1.22),'M_Steel',.006); ring(p,(0,-.515,.56),.32,.035,'M_Steel',30,8,'Y'); lathe(p,(0,-.50,.56),[(.29,0),(.27,.03),(.17,.07),(.0,.085)],'M_GlassPort',26,'Y'); p.box((.31,-.56,.50),(.37,-.51,.62),'M_Steel',.01,2)
    for i in range(3): p.cyl((.2+i*.14,-.525,1.12),.035,.03,'M_Black',14,axis='Y')
    p.box((-.6,-.52,1.06),(-.25,-.512,1.18),'M_Black',.003,1); p.cyl((-.12,-.52,1.12),.016,.015,'M_LampGreen',8,bevel=0,axis='Y'); p.tube([(-.5,.45,1.25),(-.5,.45,1.9)],.035,'M_Steel',10); p.tube([(-.35,.45,1.25),(-.35,.45,1.9)],.02,'M_Rust',8)
@model
def LaundryBasket(p,r):
    """Canvas trolley full of dirty linen."""
    for x in(-.42,.42):
        for y in(-.28,.28): p.tube([(x,y,.09),(x,y,.82)],.013,'M_Steel'); p.cyl((x,y,.045),.045,.025,'M_Black',10,axis='X')
    for a,b in(((-.42,-.28),(.42,-.28)),((-.42,.28),(.42,.28)),((-.42,-.28),(-.42,.28)),((.42,-.28),(.42,.28))): p.tube([(*a,.82),(*b,.82)],.013,'M_Steel'); p.tube([(*a,.14),(*b,.14)],.011,'M_Steel')
    p.box((-.41,-.27,.2),(.41,.27,.80),'M_Fabric',.04,3)
    for i in range(9): p.blob((r.uniform(-.28,.28),r.uniform(-.16,.16),.82+r.uniform(-.02,.1)),r.uniform(.11,.17),['M_Linen','M_Fabric','M_BlanketBlue','M_Linen'][r.randrange(4)],2,.55,.2,r)
@model
def ClothesPile(p,r):
    for i in range(10): a=r.uniform(0,6.28); d=r.uniform(0,.35); p.blob((d*math.cos(a),d*math.sin(a),.06+.12*(1-d/.35)),r.uniform(.12,.2),['M_Linen','M_Fabric','M_Blanket','M_Linen'][r.randrange(4)],2,.45,.22,r)
@model
def ClothesLine(p,r):
    """3 m line with hanging sheets; origin at the line's middle, hangs down."""
    p.tube([(-1.5,0,.05),(-.75,0,0),(0,0,-.02),(.75,0,0),(1.5,0,.05)],.004,'M_Paper',5)
    for x,w,h,m in((-1.05,.7,1.1,'M_Linen'),(-.25,.55,.8,'M_Fabric'),(.45,.62,1.0,'M_Linen'),(1.12,.42,.7,'M_BlanketBlue')):
        t=bmesh.new(); g={}; n=8; ph=r.uniform(0,6)
        for i in range(n+1):
            for j in range(5): v=j/4; g[i,j]=t.verts.new((x-w/2+w*i/n,.03*math.sin(i*1.9+ph)*(.3+v)+.02*math.sin(i*.8+v*2),-.01-h*v))
        for i in range(n):
            for j in range(4): t.faces.new((g[i,j],g[i+1,j],g[i+1,j+1],g[i,j+1]));
        G=bmesh.ops.duplicate(t,geom=t.verts[:]+t.edges[:]+t.faces[:])['geom']; F=[f for f in G if isinstance(f,bmesh.types.BMFace)]; bmesh.ops.reverse_faces(t,faces=F)
        for v in G:
            if isinstance(v,bmesh.types.BMVert): v.co.y+=.004
        p.add(t,m)
        for q in(-.4,.4): p.box((x+w*q-.008,-.015,-.05),(x+w*q+.008,.015,.03),'M_Wood',.002,1)
@model
def KitchenCounter(p,r):
    """Serving counter 2.2 m with food wells and heat lamps hood."""
    p.box((-1.1,-.4,0),(1.1,.4,.9),'M_Steel',.01); p.box((-1.13,-.45,.9),(1.13,.42,.95),'M_Steel',.008);
    for i in range(4): p.box((-1.0+i*.51,-.22,.945),(-.53+i*.51,.25,.958),'M_Dark',.004,1); p.box((-.97+i*.51,-.19,.95),(-.56+i*.51,.22,.965),['M_Card','M_Rust','M_Steel','M_Folder'][i],.004,1)
    for x in(-1.05,1.05): p.tube([(x,.3,.95),(x,.3,1.55)],.018,'M_Steel')
    p.box((-1.1,-.28,1.5),(1.1,.34,1.54),'M_Steel',.006); p.box((-1.08,-.30,1.22),(1.08,-.29,1.5),'M_GlassClear',0)
    for x in(-.6,.6): p.box((x-.3,-.05,1.47),(x+.3,.05,1.5),'M_Sodium',.004,1)
    for k in range(3): p.tube([(-1.1,-.5-k*.06,.88),(1.1,-.5-k*.06,.88)],.012,'M_Steel',6)
@model
def Stove(p,r):
    p.box((-.45,-.35,0),(.45,.35,.88),'M_Dark',.012); p.box((-.38,-.37,.15),(.38,-.345,.62),'M_Black',.01); p.tube([(-.33,-.40,.66),(.33,-.40,.66)],.012,'M_Steel'); p.box((-.46,-.36,.88),(.46,.36,.9),'M_Steel',.004)
    for x in(-.22,.22):
        for y in(-.16,.16): ring(p,(x,y,.91),.09,.01,'M_Black',16,5); p.cyl((x,y,.905),.03,.015,'M_Dark',10,bevel=0)
    for i in range(5): p.cyl((-.32+i*.16,-.36,.77),.022,.03,'M_Black',10,axis='Y')
    lathe(p,(-.22,.16,.92),[(.13,0),(.14,.02),(.14,.22),(.145,.225),(.135,.22),(.13,.03)],'M_Steel',18); lathe(p,(.22,-.14,.92),[(.10,0),(.11,.02),(.11,.12),(.115,.125),(.105,.12)],'M_Rust',16)
    p.box((-.46,.33,.9),(.46,.36,1.3),'M_Steel',.004)
@model
def Pots(p,r):
    lathe(p,(-.28,0,0),[(.17,0),(.18,.02),(.18,.30),(.19,.305),(.175,.30),(.17,.03)],'M_Steel',20); p.cyl((-.28,0,.315),.18,.015,'M_Steel',20); p.cyl((-.28,0,.335),.02,.03,'M_Black',8); lathe(p,(.12,.03,0),[(.13,0),(.14,.02),(.14,.2),(.15,.205),(.135,.2)],'M_Rust',18); lathe(p,(.4,-.02,0),[(.07,0),(.13,.07),(.135,.075),(.12,.07)],'M_Enamel',16); lathe(p,(.4,-.02,.025),[(.07,0),(.13,.07),(.135,.075),(.12,.07)],'M_Enamel',16); p.tube([(.12,.03,.18),(.2,-.06,.34)],.008,'M_Steel',6)
@model
def Tray(p,r):
    p.box((-.2,-.14,0),(.2,.14,.008),'M_Steel',.003,1)
    for a,b in(((-.2,-.14,.0),(.2,-.13,.02)),((-.2,.13,.0),(.2,.14,.02)),((-.2,-.14,0),(-.19,.14,.02)),((.19,-.14,0),(.2,.14,.02))): p.box(a,b,'M_Steel',.002,1)
    lathe(p,(-.08,.01,.008),[(.035,0),(.07,.04),(.075,.042),(.062,.038)],'M_Enamel',14); p.cyl((-.08,.01,.036),.06,.006,'M_Folder',14,bevel=0); lathe(p,(.12,.06,.008),[(.03,0),(.033,.08),(.029,.08),(.026,.01)],'M_Enamel',12); p.box((.03,-.09,.008),(.15,-.03,.035),'M_Card',.012,2); p.box((.17,-.1,.009),(.178,.04,.013),'M_Steel',.001,1)
@model
def Shoes(p,r):
    for x,a in((-.07,6),(.07,-10)): p.box((x-.045,-.13,0),(x+.045,.12,.02),'M_Black',.008,2,rot('Z',a)); p.box((x-.04,-.12,.02),(x+.04,.02,.06),'M_Wood',.018,3,rot('Z',a)); p.box((x-.04,.0,.02),(x+.04,.115,.10),'M_Wood',.018,3,rot('Z',a))
@model
def Books(p,r):
    z=0
    for i in range(5): h=r.uniform(.018,.04); w=r.uniform(.07,.09); a=r.uniform(-20,20); p.box((-w,-.11,z),(w,.11,z+h),['M_Blanket','M_BlanketBlue','M_Folder','M_Dark'][r.randrange(4)],.003,1,rot('Z',a)); z+=h+.001
@model
def Radio(p,r):
    p.box((-.15,-.05,0),(.15,.05,.19),'M_Wood',.012,2); p.box((-.135,-.056,.02),(.02,-.048,.17),'M_Fabric',.004,1); p.box((.035,-.056,.10),(.135,-.048,.165),'M_Paper',.003,1)
    for x in(.06,.115): p.cyl((x,-.06,.055),.02,.02,'M_Brass',12,axis='Y')
    p.tube([(.1,.03,.19),(.16,.03,.52)],.003,'M_Steel',5)
@model
def Mug(p,r): lathe(p,(0,0,0),[(.036,0),(.04,.01),(.04,.09),(.036,.09),(.034,.02)],'M_Enamel',14); ring(p,(.045,0,.048),.024,.005,'M_Enamel',12,5,'Y'); p.cyl((0,0,.075),.034,.004,'M_Black',12,bevel=0)
@model
def PhotoFrame(p,r): T=rot('X',-14); p.box((-.07,-.008,.0),(.07,.008,.18),'M_Wood',.004,1,T); p.box((-.055,-.012,.015),(.055,-.007,.165),'M_Paper',0,1,T); p.box((-.03,-.0135,.03),(.0,-.011,.13),'M_Dark',0,1,T); p.box((.005,-.0135,.03),(.03,-.011,.11),'M_BlanketBlue',0,1,T); p.box((-.01,.0,.0),(.01,.07,.012),'M_Wood',.002,1)
@model
def Doll(p,r): p.blob((0,0,.06),.055,'M_Blanket',2,1.1); p.blob((0,-.005,.15),.042,'M_Linen',2,1); p.tube([(-.05,0,.09),(-.11,-.03,.05)],.014,'M_Linen',6); p.tube([(.05,0,.09),(.11,-.02,.05)],.014,'M_Linen',6); p.tube([(-.025,-.03,.02),(-.035,-.12,.015)],.016,'M_Linen',6); p.tube([(.025,-.03,.02),(.04,-.12,.015)],.016,'M_Linen',6); p.blob((0,.012,.168),.043,'M_Wood',2,.9)
@model
def Bench(p,r):
    for x in(-.7,.7): p.box((x-.05,-.18,0),(x+.05,.18,.42),'M_Concrete',.012)
    for y in(-.13,0,.13): p.box((-.9,y-.055,.42),(.9,y+.055,.46),'M_Wood',.006)

# =============================================================== greenhouse, laboratory
@model
def Planter(p,r):
    """Raised bed 7.0 x 2.6 with iron bands; soil is part of the model."""
    for a,b in(((-3.5,-1.3,0),(3.5,-1.2,.72)),((-3.5,1.2,0),(3.5,1.3,.72)),((-3.5,-1.2,0),(-3.4,1.2,.72)),((3.4,-1.2,0),(3.5,1.2,.72))): p.box(a,b,'M_Concrete',.015)
    for a,b in(((-3.54,-1.34,.70),(3.54,-1.17,.76)),((-3.54,1.17,.70),(3.54,1.34,.76)),((-3.54,-1.2,.70),(-3.37,1.2,.76)),((3.37,-1.2,.70),(3.54,1.2,.76))): p.box(a,b,'M_Rust',.008)
    for x in(-3.0,-1.5,0,1.5,3.0):
        for y in(-1.31,1.31): p.box((x-.04,y-.015,0),(x+.04,y+.015,.70),'M_Rust',.004,1)
    t=bmesh.new(); g={}; nx,ny=28,10
    for i in range(nx+1):
        for j in range(ny+1): g[i,j]=t.verts.new((-3.42+6.84*i/nx,-1.22+2.44*j/ny,.66+.035*math.sin(i*1.3+j*.7)+.03*math.sin(j*2.1+i*.4)+r.uniform(-.012,.012)))
    for i in range(nx):
        for j in range(ny): t.faces.new((g[i,j],g[i+1,j],g[i+1,j+1],g[i,j+1]))
    p.add(t,'M_Soil')
def pot(p,x,y,z,s,mat='M_Terracotta'): lathe(p,(x,y,z),[(.10*s,0),(.15*s,.24*s),(.165*s,.24*s),(.165*s,.29*s),(.145*s,.29*s),(.135*s,.24*s)],mat,16); p.cyl((x,y,z+.25*s),.135*s,.01,'M_Soil',14,bevel=0)
@model
def Pots1(p,r): pot(p,-.25,0,0,1.1); pot(p,.12,.12,0,.8); pot(p,.12,-.18,0,.65); pot(p,.12,.12,.10,.8)
@model
def BrokenPot(p,r):
    pot(p,-.12,0,0,1)
    for i in range(8): a=r.uniform(0,6.28); d=r.uniform(.1,.34); p.box((.12+d*math.cos(a)-.04,d*math.sin(a)-.03,0),(.12+d*math.cos(a)+.04,d*math.sin(a)+.03,.014),'M_Terracotta',.003,1,rot('Z',math.degrees(a)))
    for i in range(5): p.blob((.12+r.uniform(-.12,.12),r.uniform(-.12,.12),.01),r.uniform(.05,.08),'M_Soil',1,.4,.2,r)
@model
def DeadPlant(p,r):
    """Withered plant in a pot: brown bent stems, curled leaves."""
    pot(p,0,0,0,1.2)
    for k in range(7):
        a=k*.9+r.random(); h=r.uniform(.45,.85); l=r.uniform(.15,.4); pts=[(0,0,.28),(.05*math.cos(a),.05*math.sin(a),.28+h*.6),(l*.6*math.cos(a),l*.6*math.sin(a),.28+h),(l*1.1*math.cos(a),l*1.1*math.sin(a),.28+h*.72)]; p.tube(pts,.009,'M_DryLeaf',5,True,.4)
        for q in range(3): c=V(pts[2]).lerp(V(pts[3]),q/2.5); p.leaf(c,a+q*2.1,-1.0,r.uniform(.12,.2),.06,'M_DryLeaf',.9,.5,3)
    for k in range(9): a=r.uniform(0,6.28); d=r.uniform(.15,.45); p.leaf((d*math.cos(a),d*math.sin(a),.008),r.uniform(0,6.28),0,r.uniform(.08,.13),.045,'M_DryLeaf',.06,.15,2)
@model
def DryLeaves(p,r):
    for k in range(46): a=r.uniform(0,6.28); d=1.1*math.sqrt(r.random()); p.leaf((d*math.cos(a),d*math.sin(a),.006+r.uniform(0,.01)),r.uniform(0,6.28),r.uniform(-.1,.25),r.uniform(.07,.15),r.uniform(.04,.06),'M_DryLeaf' if k%5 else 'M_LeafDark',.08,.2,2)
@model
def BrokenGlass(p,r):
    for k in range(34):
        a=r.uniform(0,6.28); d=.7*math.sqrt(r.random()); s=r.uniform(.025,.11); t=bmesh.new(); n=r.randrange(3,6); q=[t.verts.new((s*r.uniform(.5,1)*math.cos(6.28*i/n),s*r.uniform(.5,1)*math.sin(6.28*i/n),0)) for i in range(n)]; f=t.faces.new(q); e=bmesh.ops.extrude_face_region(t,geom=[f])
        for v in e['geom']:
            if isinstance(v,bmesh.types.BMVert): v.co.z+=.005
        bmesh.ops.recalc_face_normals(t,faces=t.faces); t.transform(Matrix.Translation((d*math.cos(a),d*math.sin(a),.003))@rot('Z',r.uniform(0,360))@rot('X',r.uniform(-10,10))); p.add(t,'M_GlassClear')
@model
def WateringCan(p,r): lathe(p,(0,0,0),[(.11,0),(.115,.01),(.10,.24),(.095,.25),(.09,.24)],'M_Steel',16); p.tube([(0,-.10,.06),(0,-.22,.16),(0,-.33,.30)],.018,'M_Steel',8,True,.7); lathe(p,(0,-.33,.30),[(.02,0),(.05,.03),(.05,.035)],'M_Steel',12); p.tube([(0,.10,.05),(0,.19,.13),(0,.14,.26),(0,.0,.33),(0,-.07,.25)],.009,'M_Steel',6)
@model
def GardenTools(p,r):
    """Rake, spade and fork leaning in a rack, wall side = +Y."""
    p.box((-.4,-.04,1.15),(.4,0,1.21),'M_Wood',.006)
    for x,k in((-.28,0),(0,1),(.28,2)):
        p.tube([(x,-.12,.28),(x,-.05,1.55)],.015,'M_Wood',8)
        if k==0:
            p.box((x-.18,-.14,.24),(x+.18,-.11,.27),'M_Rust',.004,1)
            for q in range(8): p.tube([(x-.17+q*.0485,-.125,.25),(x-.17+q*.0485,-.16,.14)],.004,'M_Rust',4)
        elif k==1: p.box((x-.1,-.135,.0),(x+.1,-.12,.30),'M_Steel',.005,1)
        else:
            p.box((x-.09,-.135,.24),(x+.09,-.12,.27),'M_Rust',.003,1)
            for q in range(4): p.tube([(x-.08+q*.053,-.127,.26),(x-.08+q*.053,-.13,.0)],.006,'M_Rust',5)
@model
def SpecimenJar(p,r):
    """Tall sample cylinder with something grown in it, on a lit base."""
    p.cyl((0,0,.06),.2,.12,'M_Dark',22); p.cyl((0,0,.125),.16,.01,'M_PillGreen',20,bevel=0); p.cyl((0,0,.62),.165,.98,'M_GlassClear',24,bevel=0); p.cyl((0,0,1.15),.2,.1,'M_Dark',22); p.tube([(0,0,1.2),(0,.02,1.32),(0,.16,1.36),(0,.18,.1)],.014,'M_Dark',6)
    p.tube([(0,0,.13),(.02,.01,.4),(-.02,-.02,.7),(.01,0,.98)],.014,'M_LeafDark',6)
    for k in range(9): p.leaf((0,0,.25+k*.08),k*2.4,.3,.13,.06,'M_Leaf' if k%3 else 'M_LeafDark',.4,.2,3)

# =============================================================== machines, pipes
@model
def PipeLen(p,r): p.cyl((0,0,.5),.5,1.0,'M_Rust',16,bevel=0)                      # unit pipe along Z, scaled in Unity
@model
def PipeLenSteel(p,r): p.cyl((0,0,.5),.5,1.0,'M_Steel',16,bevel=0)
@model
def PipeLenBrass(p,r): p.cyl((0,0,.5),.5,1.0,'M_Brass',16,bevel=0)
@model
def PipeFlange(p,r):
    """Flange for a pipe of diameter 1 (scaled with it): also hides the corners of a run."""
    p.cyl((0,0,0),.72,.34,'M_Dark',18,bevel=.03)
    for k in range(8): a=k*math.pi/4; p.cyl((.6*math.cos(a),.6*math.sin(a),0),.06,.46,'M_Steel',6,bevel=0)
@model
def PipeJoint(p,r): t=bmesh.new(); bmesh.ops.create_uvsphere(t,u_segments=16,v_segments=8,radius=.60); p.add(t,'M_Dark')
@model
def ValveWheel(p,r):
    """Hand wheel .58 m, axis along Y (faces the player), hub at the origin."""
    ring(p,(0,0,0),.26,.024,'M_ValveRed',30,8,'Y'); p.cyl((0,0,0),.05,.09,'M_Steel',14,axis='Y'); p.cyl((0,-.05,0),.025,.03,'M_Brass',6,bevel=0,axis='Y')
    for k in range(5): a=k*2*math.pi/5+math.pi/2; p.tube([(.04*math.cos(a),0,.04*math.sin(a)),(.15*math.cos(a),-.012,.15*math.sin(a)),(.25*math.cos(a),0,.25*math.sin(a))],.014,'M_ValveRed',6)
@model
def ValveBody(p,r):
    """Gate valve body sitting on a horizontal pipe (along X), stem towards the front."""
    lathe(p,(-.17,0,0),[(.15,0),(.15,.05),(.11,.06),(.12,.17),(.11,.28),(.15,.29),(.15,.34)],'M_GenPaint',16,'X'); lathe(p,(0,-.06,0),[(.09,0),(.08,.06),(.11,.07),(.11,.10),(.05,.12),(.03,.2)],'M_GenPaint',14,'Y'); p.cyl((0,-.26,0),.016,.16,'M_Steel',8,axis='Y')
    for k in range(6): a=k*math.pi/3; p.cyl((.09*math.cos(a),-.15,.09*math.sin(a)),.012,.05,'M_Steel',6,bevel=0,axis='Y')
@model
def Gauge(p,r):
    """Dial .8 m (scaled down for small gauges); needle is added in Unity."""
    p.cyl((0,-.04,0),.42,.08,'M_Brass',32,axis='Y',bevel=.012); p.cyl((0,-.082,0),.37,.008,'M_Paper',32,bevel=0,axis='Y')
    for k in range(21):
        a=math.radians(-130+k*13); b=k%5==0; t=bmesh.new(); bmesh.ops.create_cube(t,size=1)
        for v in t.verts: v.co=V((v.co.x*(.016 if b else .008),v.co.y*.004,v.co.z*(.07 if b else .04)))
        t.transform(Matrix.Translation((math.sin(a)*.315,-.088,math.cos(a)*.315))@Matrix.Rotation(a,4,'Y')); p.add(t,'M_LampRed' if k>=16 else 'M_Black')
@model
def Boiler(p,r):
    """Fire-tube boiler: drum 4.8 m long along Y, 3 m across, on saddles, with smoke box doors, gauges, manhole and piping."""
    lathe(p,(0,2.4,1.75),[(1.05,0),(1.42,.05),(1.5,.18),(1.5,4.62),(1.42,4.75),(1.05,4.8)],'M_Rust',40,'Y')
    for y in(-2.1,-1.05,0,1.05,2.1): ring(p,(0,y,1.75),1.505,.035,'M_Dark',40,6,'Y')
    for y in(-2.1,2.1):
        for k in range(28): a=k*math.pi/14; p.cyl((1.5*math.cos(a),y+.11,1.75+1.5*math.sin(a)),.028,.03,'M_Dark',6,bevel=0)
    for y in(-1.5,1.5): p.box((-1.15,y-.18,0),(1.15,y+.18,.62),'M_Dark',.02)
    p.cyl((0,-2.44,1.75),1.0,.1,'M_Dark',32,axis='Y');
    for x in(-.42,.42):
        p.box((x-.36,-2.56,.98),(x+.36,-2.47,1.62),'M_Steel',.03,2); p.box((x-.27,-2.575,1.05),(x+.27,-2.55,1.22),'M_Fire',.005,1); p.tube([(x-.12,-2.62,1.45),(x+.12,-2.62,1.45)],.016,'M_Steel')
        for z in(1.08,1.52): p.box((x-.42*(1 if x<0 else -1)-.05,-2.58,z-.05),(x-.42*(1 if x<0 else -1)+.05,-2.5,z+.05),'M_Dark',.008,1)
    for x,z in((-.4,2.2),(0,2.35),(.4,2.2)): p.cyl((x,-2.54,z),.15,.08,'M_Brass',22,axis='Y'); p.cyl((x,-2.585,z),.125,.008,'M_Paper',22,bevel=0,axis='Y'); p.box((x-.006,-2.595,z-.02),(x+.006,-2.59,z+.10),'M_LampRed',0,1,rot('Y',40+x*60))
    lathe(p,(0,.6,3.2),[(.42,0),(.42,.18),(.5,.19),(.5,.26),(.3,.3)],'M_Dark',22); p.tube([(0,-1.2,3.2),(0,-1.2,3.9),(.5,-1.2,4.1),(1.7,-1.2,4.1)],.14,'M_Rust',12); lathe(p,(0,-.3,3.22),[(.09,0),(.08,.2),(.12,.22),(.10,.4),(.02,.42)],'M_Brass',12)
    p.tube([(-1.42,1.6,1.2),(-1.75,1.6,1.2),(-1.75,1.6,.1)],.09,'M_Steel',10); p.tube([(1.42,.4,1.3),(1.72,.4,1.3),(1.72,-1.6,1.3),(1.72,-1.6,.1)],.07,'M_Brass',10)
@model
def GenBody(p,r):
    """Generator housing without the flywheel (that one turns in Unity). 5.6 x 3.8 plinth, shaft along X at 1.8 m; drive side = -X here."""
    p.box((-2.8,-1.9,0),(2.8,1.9,.4),'M_Dark',.03)
    for x in(-2.55,2.55):
        for y in(-1.65,1.65): p.cyl((x,y,.42),.07,.08,'M_Rust',6,bevel=0)
    lathe(p,(-.9,0,1.8),[(1.15,0),(1.42,.06),(1.5,.2),(1.5,2.85),(1.4,3.0),(.9,3.12),(.42,3.2),(.38,3.5)],'M_GenPaint',34,'X')
    for k in range(9): ring(p,(-.55+k*.3,0,1.8),1.51,.028,'M_GenPaint',34,5,'X')
    p.box((-.8,-1.45,.4),(2.3,1.45,1.0),'M_GenPaint',.03); p.box((-.2,-.75,3.1),(1.6,.75,3.62),'M_GenPaint',.03); p.box((-.1,-.8,3.6),(1.5,.8,3.7),'M_Steel',.012)
    for s in(-1,1):
        p.box((.1,s*1.40-.14,1.05),(1.3,s*1.40+.14,2.5),'M_Dark',.02)
        for k in range(9): p.box((.16,s*1.545-.02,1.15+k*.14),(1.24,s*1.545+.02,1.2+k*.14),'M_Steel',.006,1)
    p.tube([(1.9,.7,3.2),(1.9,.7,4.4),(1.9,.7,5.6)],.24,'M_Rust',16); ring(p,(1.9,.7,4.4),.26,.04,'M_Dark',18,6)
    for i,y in enumerate((-.5,-.2,.1)): p.tube([(2.3,y,3.0),(2.62,y,2.6),(2.66,y,.4)],.06,'M_Dark',8)
    p.box((-1.75,-.42,.4),(-1.35,.42,1.45),'M_Dark',.02); p.cyl((-1.55,0,1.8),.36,.5,'M_Steel',22,axis='X')
@model
def Flywheel(p,r):
    """Spoked wheel 2.6 m, axis along Y."""
    ring(p,(0,0,0),1.2,.1,'M_Steel',44,8,'Y'); p.cyl((0,0,0),.24,.34,'M_Steel',22,axis='Y'); p.cyl((0,-.2,0),.12,.1,'M_Amber',14,axis='Y')
    for k in range(6): a=k*math.pi/3; p.tube([(.2*math.cos(a),0,.2*math.sin(a)),(1.14*math.cos(a),0,1.14*math.sin(a))],.075,'M_Dark' if k else 'M_Amber',8)
@model
def CrankHandle(p,r): p.cyl((0,0,0),.07,.12,'M_Steel',14,axis='Y'); p.box((-.04,-.05,-.03),(.44,-.02,.03),'M_Amber',.012,2); p.cyl((.42,-.14,0),.03,.2,'M_Dark',12,axis='Y'); p.cyl((.42,-.245,0),.035,.02,'M_Steel',12,axis='Y')
@model
def Pump(p,r):
    """Motor and pump on a frame, 1.1 m."""
    p.box((-.6,-.25,0),(.6,.25,.08),'M_Dark',.008); lathe(p,(-.52,0,.36),[(.12,0),(.18,.02),(.19,.05),(.19,.5),(.15,.54),(.05,.56)],'M_GenPaint',20,'X')
    for k in range(8): a=k*math.pi/4; p.box((-.45,-.008,.53),(-.05,.008,.58),'M_GenPaint',.002,1) if k==0 else None
    p.box((-.42,-.09,.53),(-.2,.09,.64),'M_Dark',.008); p.cyl((.1,0,.36),.035,.2,'M_Steel',10,axis='X'); lathe(p,(.2,0,.36),[(.08,0),(.2,.03),(.24,.08),(.24,.18),(.2,.24),(.09,.28),(.09,.36),(.13,.37),(.13,.4)],'M_ValveRed',22,'X'); p.tube([(.33,0,.55),(.33,0,.85)],.08,'M_Steel',12); p.cyl((.33,0,.84),.13,.04,'M_Steel',14)
    for x in(-.35,.3): p.box((x-.05,-.2,.08),(x+.05,.2,.2),'M_Dark',.006)
@model
def CableTray(p,r):
    """2 m ceiling tray with a bundle of cables, along X, origin at the top."""
    for y in(-.18,.18): p.box((-1,y-.01,-.30),(1,y+.01,-.2),'M_Steel',.002,1)
    for k in range(9): flat(p,(-.98+k*.24,-.18,-.30),(-.94+k*.24,.18,-.29),'M_Steel')
    for x in(-.7,.7):
        for y in(-.18,.18): p.tube([(x,y,-.25),(x,y,0)],.006,'M_Steel',5)
    for k in range(6): y=-.13+k*.052; w=r.uniform(.013,.024); p.tube([(-1,y,-.285+w),(-.4,y+r.uniform(-.015,.015),-.283+w),(.3,y+r.uniform(-.015,.015),-.283+w),(1,y,-.285+w)],w,['M_Black','M_Dark','M_ValveRed','M_Black','M_BlanketBlue','M_Black'][k],6,False)
@model
def CableFloor(p,r):
    """Loose cables across a floor, 3 m along X."""
    for k in range(5): y=(k-2)*.07; ph=r.uniform(0,6); w=r.uniform(.014,.028); p.tube([(-1.5+i*.25,y+.10*math.sin(i*.8+ph)+.04*math.sin(i*1.9),w+(.02 if (i+k)%5==0 else 0)) for i in range(13)],w,'M_Black' if k%3 else 'M_Dark',6)
@model
def CableHang(p,r):
    """Cables sagging from a ceiling, 2.4 m along X, up to 1.1 m deep."""
    for k in range(6): d=r.uniform(.35,1.1); y=r.uniform(-.2,.2); w=r.uniform(.010,.022); p.tube([(-1.2+2.4*i/10,y,-d*(1-((i-5)/5)**2)) for i in range(11)],w,'M_Black' if k%4 else 'M_ValveRed',6,False)
    p.tube([(.3,0,0),(.32,.02,-.7),(.28,.05,-1.4),(.33,.0,-1.75)],.014,'M_Black',6)
@model
def Hazard(p,r):
    """Warning beacon, amber dome on a base."""
    p.cyl((0,0,.03),.09,.06,'M_Dark',16); lathe(p,(0,0,.06),[(.075,0),(.075,.08),(.05,.13),(.0,.14)],'M_Sodium',16)
@model
def Ladder(p,r):
    for x in(-.22,.22): p.box((x-.02,-.02,0),(x+.02,.02,4),'M_Steel',.004,1)
    for k in range(13): p.tube([(-.22,0,.2+k*.3),(.22,0,.2+k*.3)],.013,'M_Steel',6)
    for z in(.6,2.0,3.4):
        for x in(-.22,.22): p.tube([(x,0,z),(x,.18,z)],.012,'M_Steel',6)
@model
def Railing(p,r):
    """Guard rail 2 m."""
    for x in(-.98,0,.98): p.tube([(x,0,0),(x,0,1.05)],.02,'M_Steel',8)
    for z in(.55,1.05): p.tube([(-1,0,z),(1,0,z)],.02 if z>1 else .013,'M_Steel',8)
    p.box((-1,-.008,.02),(1,.008,.14),'M_Amber',.002,1)
@model
def ToolBoard(p,r):
    p.box((-.6,-.03,-.4),(.6,0,.4),'M_Wood',.006);
    for i,(x,l) in enumerate(((-.48,.34),(-.36,.28),(-.24,.4),(-.12,.3))): p.tube([(x,-.045,.25),(x,-.045,.25-l)],.012,'M_Steel',6); ring(p,(x,-.045,.28),.028,.009,'M_Steel',10,5,'Y')
    p.tube([(.1,-.045,.28),(.1,-.045,-.1)],.014,'M_Wood',6); p.box((.02,-.07,.24),(.2,-.03,.31),'M_Steel',.006); p.box((.32,-.05,-.12),(.5,-.03,.28),'M_Steel',.003,1); p.box((.36,-.06,-.3),(.46,-.03,-.12),'M_ValveRed',.01,2); p.cyl((-.3,-.06,-.27),.09,.06,'M_Black',16,axis='Y')
@model
def Toolbox(p,r): p.box((-.24,-.11,0),(.24,.11,.18),'M_ValveRed',.012,2); p.box((-.245,-.115,.16),(.245,.115,.2),'M_ValveRed',.012,2); p.tube([(-.1,0,.2),(-.1,0,.26),(.1,0,.26),(.1,0,.2)],.01,'M_Steel',6); p.box((-.02,-.125,.13),(.02,-.11,.19),'M_Steel',.003,1)
@model
def OilDrum(p,r):
    lathe(p,(0,0,0),[(.285,0),(.29,.02),(.28,.03),(.28,.28),(.292,.295),(.28,.31),(.28,.57),(.292,.585),(.28,.6),(.28,.85),(.29,.86),(.29,.88),(.27,.875)],'M_GenPaint',24); p.cyl((.15,0,.88),.03,.02,'M_Steel',10)
# =============================================================== foundation
@model
def EnergyCore(p,r):
    """The thing the building was built around: 7.5 m column of coils and rings with a lit core."""
    lathe(p,(0,0,0),[(1.5,0),(1.5,.25),(1.25,.35),(1.1,.8),(.8,.95)],'M_Dark',28); p.cyl((0,0,4),.34,6.4,'M_CoreGlow',20,bevel=0); lathe(p,(0,0,6.9),[(.75,0),(1.0,.12),(1.05,.45),(.7,.6)],'M_Dark',28)
    for k in range(8): z=1.35+k*.72; ring(p,(0,0,z),.78+.12*math.sin(k*1.3),.11,'M_Copper' if k%2 else 'M_Steel',34,8)
    for k in range(6): a=k*math.pi/3; x,y=1.02*math.cos(a),1.02*math.sin(a); p.box((x-.06,y-.06,.8),(x+.06,y+.06,7.0),'M_Dark',.012,1); p.tube([(x*1.1,y*1.1,.4),(x*1.35,y*1.35,.18),(x*2.0,y*2.0,.1)],.09,'M_Black',8)
    for k in range(3): a=k*2.094+.5; p.box((1.35*math.cos(a)-.25,1.35*math.sin(a)-.25,.1),(1.35*math.cos(a)+.25,1.35*math.sin(a)+.25,.75),'M_GenPaint',.02)
@model
def Transformer(p,r):
    p.box((-.8,-.5,0),(.8,.5,.12),'M_Dark',.01); p.box((-.65,-.4,.12),(.65,.4,1.5),'M_GenPaint',.03)
    for s in(-1,1):
        for k in range(8): p.box((-.6+k*.165,s*.47-.07,.25),(-.57+k*.165,s*.47+.07,1.4),'M_GenPaint',.004,1)
    for x in(-.4,0,.4): lathe(p,(x,0,1.5),[(.09,0),(.06,.04),(.09,.08),(.06,.12),(.09,.16),(.06,.2),(.08,.24),(.03,.28),(.03,.4)],'M_Terracotta',14); p.tube([(x,0,1.88),(x,.2,2.2),(x*1.4,.6,2.35)],.03,'M_Black',6)
    p.box((-.2,-.56,.7),(.2,-.55,.95),'M_Amber',.002,1)
@model
def Projector(p,r):
    """Reel projector on a stand: Director's room."""
    for k in range(3): a=k*2.094; p.tube([(0,0,.75),(.35*math.cos(a),.35*math.sin(a),0)],.014,'M_Dark',6)
    p.box((-.12,-.2,.75),(.12,.2,1.05),'M_Dark',.014,2); p.cyl((0,-.25,.92),.045,.12,'M_Steel',14,axis='Y'); p.cyl((0,-.312,.92),.035,.006,'M_LightPanel',12,bevel=0,axis='Y')
    for y,z in((-.12,1.25),(.18,1.2)): ring(p,(0,y,z),.16,.01,'M_Steel',22,5,'X'); p.cyl((0,y,z),.10,.02,'M_Bottle',18,bevel=0,axis='X'); p.tube([(0,y,z),(0,y*.5,1.04)],.012,'M_Dark',6)
@model
def Armchair(p,r):
    p.box((-.36,-.34,.12),(.36,.34,.42),'M_Leather',.05,3); p.box((-.27,-.36,.40),(.27,.22,.52),'M_Leather',.05,3); p.box((-.36,.20,.30),(.36,.40,1.08),'M_Leather',.07,3,rot('X',-8))
    for x in(-.40,.40): p.box((x-.08,-.36,.12),(x+.08,.34,.64),'M_Leather',.06,3)
    for x in(-.3,.3):
        for y in(-.28,.28): p.cyl((x,y,.06),.03,.12,'M_Wood',10)
@model
def DirectorDesk(p,r):
    """Heavy wooden desk 2.0 x .95."""
    p.box((-1.0,-.48,.74),(1.0,.48,.80),'M_Wood',.012,2);
    for x in(-.96,.44): p.box((x,-.42,.06),(x+.52,.42,.74),'M_Wood',.008)
    p.box((-.44,.34,.2),(.44,.38,.74),'M_Wood',.005)
    for x in(-.93,.47):
        for k in range(3): p.box((x,.415,.1+k*.21),(x+.46,.435,.29+k*.21),'M_Wood',.006,1); p.cyl((x+.23,.445,.2+k*.21),.014,.02,'M_Brass',8,axis='Y')
    p.box((-.5,-.28,.80),(.5,.18,.806),'M_Leather',.002,1)
@model
def MetalDetector(p,r):
    for x in(-1,1): p.box((x*1.2-.12,-.28,0),(x*1.2+.12,.28,2.55),'M_Plastic',.03,3); p.box((x*1.2-.13,-.12,.3),(x*1.2+.13,.12,2.2),'M_Dark',.01,1); [flat(p,(x*1.075-.008,-.2,.5+k*.35),(x*1.075+.008,.2,.52+k*.35),'M_Amber') for k in range(5)]
    p.box((-1.32,-.28,2.5),(1.32,.28,2.82),'M_Plastic',.03,3); p.box((-.35,-.30,2.56),(.35,-.27,2.76),'M_Black',.006,1);
    for i in range(6): p.cyl((-.25+i*.1,-.305,2.66),.022,.015,'M_LampRed' if i<4 else 'M_IndOff',10,bevel=0,axis='Y')
@model
def PendantLamp(p,r):
    """Hangs .9 m from the ceiling (origin at the top)."""
    p.cyl((0,0,-.015),.05,.03,'M_Dark',12); p.tube([(0,0,0),(0,0,-.68)],.006,'M_Black',6); lathe(p,(0,0,-.92),[(.22,0),(.215,.02),(.09,.16),(.045,.22),(.03,.26)],'M_GenPaint',24); p.blob((0,0,-.87),.05,'M_LightPanel',2)
@model
def Rubble(p,r):
    for i in range(16): a=r.uniform(0,6.28); d=.6*math.sqrt(r.random()); s=r.uniform(.04,.16); p.blob((d*math.cos(a),d*math.sin(a),s*.4),s,'M_Concrete',1,.7,.28,r)

# =============================================================== the enemies that are not people
@model
def EyeTrolley(p,r):
    """Floor 6: the carriage that carries the Eye. Origin on the rail (rail runs along Y), the Eye hangs .62 below."""
    for y in(-.2,.2):
        for x in(-.1,.1): p.cyl((x,y,.02),.075,.035,'M_Steel',16,axis='X'); p.cyl((x*1.35,y,.02),.03,.03,'M_Dark',8,axis='X')
        p.box((-.15,y-.05,-.2),(-.115,y+.05,.05),'M_Dark',.006); p.box((.115,y-.05,-.2),(.15,y+.05,.05),'M_Dark',.006)
    p.box((-.16,-.34,-.27),(.16,.34,-.16),'M_GenPaint',.018); p.box((-.12,.1,-.36),(.12,.32,-.27),'M_Dark',.012); lathe(p,(0,0,-.40),[(.05,0),(.05,.08),(.09,.13)],'M_Steel',14)
    for s in(-1,1): p.tube([(s*.10,.22,-.33),(s*.24,.24,-.45),(s*.2,.12,-.60),(s*.08,.16,-.66)],.016,'M_Black',6)
    p.cyl((.1,-.345,-.215),.022,.02,'M_CamLED',10,bevel=0,axis='Y')
@model
def EyeBall(p,r):
    """Origin in the middle, looks along the front. Enamel shell, iron lids, a big glowing iris."""
    prof=[(.02,-.36),(.16,-.33),(.26,-.25),(.33,-.13),(.35,0),(.33,.13),(.285,.21)]
    lathe(p,(0,0,0),prof,'M_Enamel',30,'Y')                                       # lathe 'Y' turns +height into -Y
    ring(p,(0,-.215,0),.285,.03,'M_Dark',30,8,'Y'); ring(p,(0,-.265,0),.215,.022,'M_Steel',28,8,'Y')
    p.cyl((0,-.235,0),.20,.05,'M_Black',28,axis='Y'); p.cyl((0,-.262,0),.135,.012,'M_EyeIris',26,bevel=0,axis='Y'); p.cyl((0,-.270,0),.05,.01,'M_Black',18,bevel=0,axis='Y')
    for k in range(10): a=k*2*math.pi/10; p.tube([(.055*math.cos(a),-.271,.055*math.sin(a)),(.125*math.cos(a+.25),-.271,.125*math.sin(a+.25))],.004,'M_Black',4)
    for s in(-1,1):
        t=bmesh.new(); g={}; n,m=12,5
        for i in range(n+1):
            for j in range(m+1): a=math.pi*i/n; b=.55+.62*j/m; R=.372; g[i,j]=t.verts.new((R*math.cos(a)*math.cos(.35*(1-j/m)),-R*math.sin(a)*math.cos(b),s*R*math.sin(b)*(.35+.65*math.sin(a))))
        for i in range(n):
            for j in range(m): t.faces.new((g[i,j],g[i+1,j],g[i+1,j+1],g[i,j+1]))
        bmesh.ops.recalc_face_normals(t,faces=t.faces); bmesh.ops.solidify(t,geom=t.faces[:],thickness=.014); p.add(t,'M_GenPaint')
        p.cyl((s*.365,0,0),.07,.06,'M_Steel',14,axis='X'); p.box((s*.40-.018,-.05,0),(s*.40+.018,.05,.44),'M_Dark',.006)
    p.box((-.418,-.05,.42),(.418,.05,.46),'M_Dark',.008); p.cyl((0,0,.47),.055,.05,'M_Steel',12)
    for k in range(5): a=k*.5-1.0; p.tube([(.12*math.sin(a),.31,.12*math.cos(a)),(.16*math.sin(a),.44,.05),(.05*math.sin(a),.40,.3),(0,.08,.45)],.011,'M_Black' if k%2 else 'M_LampRed',6)
@model
def EyeBeam(p,r):
    """Cone of light: starts at the origin, one metre long along the front, radius one at the end. V runs along it."""
    t=bmesh.new(); u=t.loops.layers.uv.new(); n=36; A=[(math.cos(2*math.pi*i/n),math.sin(2*math.pi*i/n)) for i in range(n+1)]; k=.03
    for i in range(n):
        q=[(A[i],k,0),(A[i+1],k,0),(A[i+1],1,1),(A[i],1,1)]; f=t.faces.new([t.verts.new((c[0]*R,-y,c[1]*R)) for c,R,y in q])
        for l,(c,R,y) in zip(f.loops,q): l[u].uv=((i+(c==A[i+1]))/n,y)
    bmesh.ops.remove_doubles(t,verts=t.verts,dist=1e-5); bmesh.ops.recalc_face_normals(t,faces=t.faces); p.add(t,'M_EyeBeam',True)
@model
def VineHeart(p,r):
    """Floor 5: the plant itself. A trunk of plaited roots, 2.1 m, that ends in a cup (origin of the flower at z 2.1)."""
    for k in range(9):
        a0=k*2*math.pi/9; pts=[]
        for i in range(13):
            h=i/12; a=a0+h*3.4; R=.34*(1-.62*h)+.14*math.sin(h*math.pi)+.05*math.sin(k*2+h*7); pts.append((R*math.cos(a),R*math.sin(a),2.1*h))
        p.tube(pts,.085+.02*(k%3),'M_Root',9,True,.55)
    for k in range(13):
        a=k*2*math.pi/13+r.uniform(-.15,.15); L=r.uniform(1.3,2.7); pts=[]
        for i in range(10): h=i/9; w=a+.35*math.sin(h*5+k); d=.2+L*h; pts.append((d*math.cos(w),d*math.sin(w),max(.0,.42*(1-h)**3+.05*math.sin(h*9+k)*(1-h))+.03))
        p.tube(pts,r.uniform(.06,.105),'M_Root',8,True,.18)
        for q in range(3): c=V(pts[3+q*2]); p.leaf(c+V((0,0,.05)),r.uniform(0,6.28),r.uniform(.2,.7),r.uniform(.2,.34),r.uniform(.11,.17),'M_LeafDark',.5,.3,3)
    for k in range(20): h=r.uniform(.25,.95); a=r.uniform(0,6.28); R=.36*(1-.5*h)+.08; p.leaf((R*math.cos(a),R*math.sin(a),2.1*h),a-H,r.uniform(-.2,.6),r.uniform(.22,.4),r.uniform(.12,.2),'M_LeafDark' if k%3 else 'M_Leaf',.7,.3,4)
    for k in range(16): h=r.uniform(.1,.9); a=r.uniform(0,6.28); R=.36*(1-.5*h)+.10; p.tube([(R*.8*math.cos(a),R*.8*math.sin(a),2.1*h),((R+.14)*math.cos(a),(R+.14)*math.sin(a),2.1*h+.05)],.014,'M_DryLeaf',5,True,.1)
    lathe(p,(0,0,2.0),[(.10,0),(.20,.05),(.24,.13),(.20,.17)],'M_LeafDark',18)
@model
def VinePetal(p,r):
    """One petal, .95 long, stands up from the origin and opens toward the front."""
    for s in(1,-1):
        t=bmesh.new(); u=t.loops.layers.uv.new(); g={}; n,m=9,6
        for i in range(n+1):
            for j in range(m+1): k=i/n; q=j/m*2-1; w=.25*math.sin(math.pi*min(1,k**.75*.97+.03))**.8+.015; g[i,j]=(t.verts.new((q*w,-.12*math.sin(k*math.pi)+.10*q*q+.16*k*k*k+(0 if s>0 else .012),.95*k)),(j/m,k))
        for i in range(n):
            for j in range(m):
                q=[g[i,j],g[i,j+1],g[i+1,j+1],g[i+1,j]]; q=q if s>0 else q[::-1]; f=t.faces.new([x[0] for x in q])
                for l,x in zip(f.loops,q): l[u].uv=x[1]
        p.add(t,'M_Petal' if s>0 else 'M_LeafDark',True)
    for k in range(7): z=.25+k*.1; w=.25*math.sin(math.pi*min(1,(z/.95)**.75*.97+.03))**.8; [p.tube([(x*w,.05+.16*(z/.95)**3,z),(x*w*1.15,-.05,z+.03)],.008,'M_Paper',5,True,.1) for x in(-1,1)]
@model
def ArchivistBody(p,r):
    """Floor 2: a creature made of what it guards. Origin in the middle of the body, front = the drawer it eats with."""
    p.box((-.24,-.52,-.16),(.24,.46,-.10),'M_Wood',.012)
    z=-.10
    for k in range(9):
        h=r.uniform(.035,.075); w=.25-.012*abs(k-3)+r.uniform(-.02,.03); l=.46-.02*k+r.uniform(-.03,.03); p.box((-w,-l,z),(w,l*.92,z+h),['M_Folder','M_Card','M_Leather','M_Paper'][k%4],.006,1,rot('Z',r.uniform(-9,9))); z+=h+.003
    for k in range(34):
        a=r.uniform(0,6.28); q=r.uniform(-.08,z-.02); t=bmesh.new(); w=r.uniform(.07,.12); L=r.uniform(.16,.34); g=[]
        for i in range(4): h=i/3; g.append([t.verts.new((s*w,-L*h,-.22*L*h*h*3+.02*math.sin(i*2+k)*s)) for s in(-1,1)])
        for i in range(3): t.faces.new((g[i][0],g[i][1],g[i+1][1],g[i+1][0]))
        t.transform(Matrix.Translation((.17*math.cos(a),.34*math.sin(a),q))@Matrix.Rotation(a+H,4,'Z')@rot('X',r.uniform(-25,25))); b=t.copy(); bmesh.ops.reverse_faces(b,faces=b.faces); [setattr(v,'co',v.co+V((0,0,-.002))) for v in b.verts]; p.add(t,'M_Paper' if k%4 else 'M_Linen'); p.add(b,'M_Paper')
    for y in(-.28,0,.26): p.tube([(-.30,y,-.15),(-.31,y,.12),(-.24,y,z+.02),(0,y,z+.05),(.24,y,z+.02),(.31,y,.12),(.30,y,-.15)],.018,'M_Leather',6)
    p.box((-.2,-.60,-.15),(.2,-.46,.09),'M_Dark',.012); p.box((-.175,-.625,-.13),(.175,-.60,.07),'M_Wood',.008); p.box((-.07,-.632,-.02),(.07,-.624,.045),'M_Brass',.003,1); p.box((-.055,-.636,-.01),(.055,-.63,.035),'M_Paper',.001,1); p.tube([(-.05,-.63,-.08),(-.04,-.665,-.09),(.04,-.665,-.09),(.05,-.63,-.08)],.008,'M_Brass',6)
    for x in(-1,1):
        for y in(-.36,-.02,.32): p.blob((x*.27,y,-.10),.06,'M_Dark',2)
    p.tube([(0,-.30,z),(0,-.36,z+.14),(0,-.42,z+.22)],.035,'M_Brass',10)
@model
def ArchivistHorn(p,r):
    """Its only sense: a gramophone horn. Origin at the neck, opens along the front."""
    t=bmesh.new(); u=t.loops.layers.uv.new(); n=24; prof=[(.03,0),(.034,.10),(.05,.22),(.085,.34),(.15,.45),(.25,.53),(.36,.565),(.375,.56)]; R=[]
    for q,(rad,h) in enumerate(prof): R.append([t.verts.new((rad*(1+.07*math.cos(8*2*math.pi*j/n)*(q/7)**2)*math.cos(2*math.pi*j/n),-h,rad*(1+.07*math.cos(8*2*math.pi*j/n)*(q/7)**2)*math.sin(2*math.pi*j/n))) for j in range(n)])
    for a,b in zip(R,R[1:]):
        for j in range(n): t.faces.new((a[j],a[(j+1)%n],b[(j+1)%n],b[j]))
    bmesh.ops.recalc_face_normals(t,faces=t.faces); bmesh.ops.solidify(t,geom=t.faces[:],thickness=.006); p.add(t,'M_Brass'); p.blob((0,.01,0),.05,'M_Dark',2); p.cyl((0,-.12,0),.012,.02,'M_Black',8,bevel=0,axis='Y')
def limb(p,L,r0,r1,claw):
    p.blob((0,0,0),r0*1.55,'M_Brass',2); p.tube([(0,-.02,0),(.012,-L*.35,.02),(-.008,-L*.7,.012),(0,-L,0)],r0,'M_Dark',8,True,r1/r0)
    for k in range(4): y=-L*(.16+.2*k); p.box((-r0*1.5,y-.05,-r0*1.4),(r0*1.5,y+.05,r0*1.4),'M_Paper' if k%2 else 'M_Card',.004,1,rot('Y',17*k))
    if claw: p.tube([(0,-L*.93,0),(0,-L,0),(0,-L-.02,0)],.014,'M_Steel',6,True,.2)
@model
def ArchivistLegA(p,r): limb(p,.62,.030,.024,False)
@model
def ArchivistLegB(p,r): limb(p,.92,.024,.010,True)

# =============================================================== contact sheets
PAL={'M_EyeIris':(1,.75,.4),'M_EyeBeam':(.7,.8,1),'M_Root':(.22,.17,.1),'M_Petal':(.75,.35,.35),**{f'M_Feed{i}':(.1,.25,.8) for i in range(6)},'M_Rust':(.3,.13,.07),'M_Steel':(.45,.47,.5),'M_Dark':(.09,.09,.11),'M_Black':(.03,.03,.03),'M_Plastic':(.62,.58,.48),'M_Enamel':(.82,.84,.82),'M_Fabric':(.5,.5,.42),'M_Paper':(.85,.82,.72),'M_Amber':(.9,.5,.1),'M_Wood':(.35,.2,.1),'M_Card':(.55,.40,.24),'M_Folder':(.70,.55,.30),'M_Leaf':(.2,.45,.12),'M_LeafDark':(.08,.25,.08),'M_DryLeaf':(.38,.24,.10),'M_Blanket':(.45,.05,.04),'M_BlanketBlue':(.1,.15,.35),'M_Linen':(.8,.78,.7),'M_LightPanel':(1,1,.9),'M_LampRed':(1,.1,.05),'M_LampGreen':(.1,1,.2),'M_CamLED':(1,0,0),'M_Monitor':(.1,.25,.8),'M_MonitorDim':(.04,.08,.2),'M_TermScreen':(.1,.7,.25),'M_GenPaint':(.2,.32,.22),'M_Locker':(.28,.38,.28),'M_Brass':(.7,.5,.2),'M_Bottle':(.25,.12,.04),'M_PillGreen':(.1,.5,.2),'M_GlassClear':(.6,.8,.8),'M_Glass':(.1,.2,.2),'M_GlassPort':(.1,.15,.18),'M_Mirror':(.7,.75,.8),'M_Terracotta':(.6,.25,.13),'M_Soil':(.12,.07,.04),'M_ValveRed':(.6,.06,.04),'M_Copper':(.75,.35,.15),'M_CoreGlow':(.8,.95,1),'M_Fire':(1,.4,.05),'M_Sodium':(1,.6,.15),'M_Concrete':(.5,.5,.48),'M_Leather':(.22,.08,.05),'M_IndOff':(.05,.05,.05)}
for m in bpy.data.materials: m.diffuse_color=(*PAL.get(m.name,(1,0,1)),1); (m.name in PAL) or print('RENK YOK',m.name)
sc=bpy.context.scene; cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.type='ORTHO'
sc.render.engine='BLENDER_WORKBENCH'; sh=sc.display.shading; sh.light='STUDIO'; sh.color_type='MATERIAL'; sh.show_cavity=True; sh.show_shadows=False; sc.render.resolution_x=1600; sc.render.resolution_y=1000
objs=[bpy.data.objects[n] for n in MADE]; per=20
for o in objs: o.hide_render=True
for s in range(0,len(objs),per):
    part=objs[s:s+per]
    for i,o in enumerate(part):
        b=[V(c) for c in o.bound_box]; d=max(max(c[k] for c in b)-min(c[k] for c in b) for k in range(3)); c=sum(b,V())/8; k=1.7/d; o.hide_render=False; o.scale=(k,)*3; R=rot('Z',32); o.rotation_euler=(0,0,math.radians(32)); o.location=V((i%5*2.2,-(i//5)*3.2,0))-(R@(c*k)) if True else 0
    cam.data.ortho_scale=11.2; cam.rotation_euler=(math.radians(64),0,0); cen=V((4.4,-(3.2*1.5),0)); cam.location=cen+rot('X',64)@V((0,0,30)); cam.data.clip_end=100
    sc.render.filepath=f'{PREVIEW}/kit_{s//per}.png'; bpy.ops.render.render(write_still=True); print('ONIZLEME',s//per,[o.name[3:] for o in part])
    for o in part: o.hide_render=True
print('TOPLAM MODEL',len(MADE))
