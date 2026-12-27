"""Second sound set for THE DESCENT: one ambience bed per floor, distant building noises, footsteps per floor surface,
heartbeat and tension layers, container sounds. Everything is synthesised (filtered noise, sines, damped resonators).
Run: python Tools/generate_audio_kit.py"""
import os, wave, numpy as np
SR=44100; ROOT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Assets','_Project','Audio'); R=np.random.default_rng(42)
def T(s): return np.arange(int(SR*s))/SR
def band(n,lo,hi,beta=0.,rng=R):
    """Noise between lo and hi Hz; periodic, so a whole buffer loops without a click."""
    f=np.fft.rfftfreq(n,1/SR); s=np.fft.rfft(rng.standard_normal(n)); g=1/(1+(lo/np.maximum(f,1))**4)/(1+(f/hi)**4)*np.maximum(f,20)**(-beta); x=np.fft.irfft(s*g,n); return x/np.abs(x).max()
def loop_sine(n,hz): k=round(hz*n/SR); return np.sin(2*np.pi*k*np.arange(n)/n)
def slow(n,k,depth,ph=0): return 1-depth*.5*(1+np.cos(2*np.pi*k*np.arange(n)/n+ph))
def modes(s,fs,ds,amps,rng=R): t=T(s); return sum(a*np.sin(2*np.pi*f*t+rng.uniform(0,6))*np.exp(-t/d) for f,d,a in zip(fs,ds,amps))
def room(x,tail=1.2,wet=.35,dark=2500):
    n=int(SR*tail); ir=band(n,120,dark)*np.exp(-np.arange(n)/SR/(tail/5)); N=len(x)+n; y=np.fft.irfft(np.fft.rfft(x,N)*np.fft.rfft(ir,N),N); y/=np.abs(y).max()+1e-9; o=np.zeros(N); o[:len(x)]=x/np.abs(x).max(); return o*(1-wet)+y*wet
def put(buf,x,at,g=1.):
    i=int(at*SR)%len(buf); idx=(i+np.arange(len(x)))%len(buf); np.add.at(buf,idx,x*g)
def save(name,x,peak=.8,fade=True):
    x=np.asarray(x,float); x=x/np.abs(x).max()*peak
    if fade: k=int(.004*SR); x[:k]*=np.linspace(0,1,k); k=min(len(x)//4,int(.05*SR)); x[-k:]*=np.linspace(1,0,k)
    p=os.path.join(ROOT,name); os.makedirs(os.path.dirname(p),exist_ok=True)
    with wave.open(p,'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x*32767).astype(np.int16).tobytes())
    print(name,f'{len(x)/SR:.1f}s')
# ---- single events, reused inside the beds
def knock(f=210): return room(modes(.5,[f,f*2.3,f*3.9,f*5.1],[.10,.06,.04,.02],[1,.6,.4,.2]),1.6,.55)
def creak(rng):
    t=T(2.2); f=rng.uniform(90,160)*(1+.35*np.sin(2*np.pi*rng.uniform(.3,.7)*t)); ph=np.cumsum(f)/SR; saw=(ph%1)-.5; gate=np.clip(np.sin(np.pi*t/2.2),0,1)**2*(.5+.5*band(len(t),2,14,rng=rng)); F=np.fft.rfft(saw*gate); q=np.fft.rfftfreq(len(t),1/SR); g=sum(np.exp(-((q-c)/60)**2) for c in(420,730,1180)); return room(np.fft.irfft(F*g,len(t)),2,.5)
def drip(f): t=T(.12); return room(np.sin(2*np.pi*(f*t+900*t*t))*np.exp(-t/.02),1.5,.5,5000)
def bed(name,sec,parts,peak):
    n=int(SR*sec); x=np.zeros(n)
    for p in parts: x=x+p(n)
    save(f'Music/{name}.wav',x,peak,False)
hum=lambda hz,a:(lambda n:a*(loop_sine(n,hz)+.5*loop_sine(n,hz*2)+.25*loop_sine(n,hz*3)))
air=lambda lo,hi,a,k=2,d=.4:(lambda n:a*band(n,lo,hi)*slow(n,k,d))
def events(fn,times,g):
    def f(n):
        b=np.zeros(n)
        for t in times: put(b,fn(),t*n/SR,g)
        return b
    return f
rg=np.random.default_rng(3)
bed('AMB_F7',24,[air(60,420,.35,2),hum(50,.10),hum(100,.05),events(lambda:knock(rg.uniform(150,260)),[.22,.71],.10)],.5)           # sterile hall: neon and air handling
bed('AMB_F6',24,[air(80,300,.22,3),hum(60,.10),lambda n:.05*loop_sine(n,7600)*slow(n,5,.8),lambda n:.10*band(n,2500,6000)*slow(n,7,.95),events(lambda:drip(1500),[.31,.83],.05)],.45)  # tube monitors, tape hiss
bed('AMB_F5',24,[air(120,900,.22,3,.6),events(lambda:drip(rg.uniform(900,2100)),np.linspace(.02,.97,17)+rg.uniform(-.02,.02,17),.16),hum(100,.04),lambda n:.05*band(n,3000,5200)*slow(n,40,1)],.5)  # drips, damp air, insect-like lamps
bed('AMB_F4',24,[hum(41,.35),hum(62,.18),air(40,240,.5,4),lambda n:.22*band(n,300,1400)*(.5+.5*np.sign(loop_sine(n,2.5))*slow(n,60,.6)),events(lambda:knock(120),np.linspace(.03,.95,12),.16)],.7)  # heavy machinery
bed('AMB_F3',24,[air(90,350,.3,2),hum(50,.06),lambda n:.12*band(n,180,700)*slow(n,9,.9),events(lambda:creak(rg),[.2,.66],.12)],.45)   # sleeping people, old pipes
bed('AMB_F2',24,[air(50,180,.4,2,.7),hum(55,.12),lambda n:.16*loop_sine(n,82.4)*slow(n,3,.9),lambda n:.12*loop_sine(n,87.3)*slow(n,3,.9,1.5),events(lambda:knock(320),[.4],.06)],.5)  # beating minor second
bed('AMB_F1',30,[hum(32,.5),lambda n:.25*loop_sine(n,48.5)*slow(n,4,.8),lambda n:.16*loop_sine(n,65.4)*slow(n,5,.9,2),air(30,120,.4,3,.7),lambda n:.05*loop_sine(n,523)*slow(n,6,1)*slow(n,11,.7)],.6)  # the core
# ---- layers driven by the guards
n=int(SR*1.6); b=np.zeros(n)
for at,g in((.02,1),(.30,.7)): t=T(.22); put(b,np.sin(2*np.pi*(62*t-60*t*t))*np.exp(-t/.055),at,g)
save('SFX/SFX_Heartbeat.wav',b,.9,False)
n=int(SR*16); x=sum(a*loop_sine(n,f)*slow(n,k,.7,p) for f,a,k,p in((55,.5,2,0),(58.3,.4,3,1),(82.4,.3,4,2),(116.5,.18,5,3),(233,.06,8,1)))+.12*band(n,900,3200)*slow(n,16,1); save('Music/MUS_Tension.wav',x,.6,False)
# ---- far away in the building
for i in range(3): save(f'SFX/SFX_Creak_{i+1}.wav',creak(np.random.default_rng(20+i)),.6)
for i,f in enumerate((130,190,260)):
    b=np.zeros(int(SR*3))
    for k in range(2+i): put(b[:],knock(f)[:int(SR*1.2)],.05+k*(.28+.05*i),.9**k)
    save(f'SFX/SFX_PipeKnock_{i+1}.wav',b,.6)
x=np.concatenate([band(int(SR*.9),80,500)*np.linspace(.1,.35,int(SR*.9)),modes(.8,[48,83,140,310],[.25,.2,.1,.05],[1,.7,.5,.4])]); save('SFX/SFX_DistantDoor.wav',room(x,2.5,.6,900),.6)
t=T(3.2); save('SFX/SFX_VentGust.wav',band(len(t),90,700)*np.sin(np.pi*t/3.2)**2,.5)
t=T(2.4); save('SFX/SFX_DistantVoice.wav',room(band(len(t),160,520)*np.clip(np.sin(2*np.pi*2.7*t)*np.sin(2*np.pi*.6*t+1),0,1),2.5,.8,700),.4)
save('SFX/SFX_DripA.wav',drip(1300),.5)
# ---- footsteps: four variations for every surface
for i in range(4):
    q=np.random.default_rng(300+i); t=T(.32)
    heel=lambda lo,hi,d:band(len(t),lo,hi,rng=q)*np.exp(-t/d)
    metal=.55*modes(.32,[q.uniform(380,460),q.uniform(900,1050),q.uniform(1700,2000),q.uniform(2900,3300)],[.07,.05,.035,.02],[1,.7,.45,.25],q)+.6*heel(60,500,.025)+.2*heel(2000,7000,.012); save(f'SFX/SFX_StepMetal_{i+1}.wav',metal,.75)
    tile=.9*heel(140,1300,.014)+.6*heel(1800,6000,.009)+.35*modes(.32,[q.uniform(900,1100)],[.012],[1],q); save(f'SFX/SFX_StepTile_{i+1}.wav',tile,.7)
    grit=sum(np.roll(band(len(t),500,5200,rng=q)*np.exp(-t/.018),int(SR*q.uniform(0,.07)))*q.uniform(.3,1) for _ in range(7)); soil=.55*heel(60,320,.045)+.45*grit*np.exp(-t/.08); save(f'SFX/SFX_StepSoil_{i+1}.wav',soil,.65)
    save(f'SFX/SFX_StepCloth_{i+1}.wav',heel(50,260,.05)+.12*heel(700,2600,.05),.4)
# ---- things that open
t=T(.7); roll=band(len(t),250,2600)*(.6+.4*np.sin(2*np.pi*23*t))*np.sin(np.pi*np.clip(t/.55,0,1))**.7*.5; end=np.zeros(len(t)); m=modes(.16,[170,420,980],[.04,.03,.02],[1,.7,.4]); end[int(.52*SR):int(.52*SR)+len(m)]=m; save('SFX/SFX_Drawer.wav',roll+end,.6)
b=np.zeros(int(SR*1.1))
for k in range(5): put(b,modes(.05,[1900+80*k,3100],[.008,.006],[1,.6]),.04+k*.055,.5)
put(b,modes(.5,[95,210,520,1240],[.12,.1,.06,.03],[1,.8,.5,.3]),.38,1.); save('SFX/SFX_SafeOpen.wav',room(b,.8,.25),.75)
t=T(.45); save('SFX/SFX_PaperPick.wav',band(len(t),1500,8000)*(.3+.7*np.abs(band(len(t),6,30)))*np.sin(np.pi*t/.45)**1.5,.45)
b=np.zeros(int(SR*1.5))
for at,f in((0,392),(.14,466),(.30,587)): put(b,modes(1.1,[f,f*2.01,f*3.02],[.4,.2,.1],[1,.35,.15]),at,.7)
save('SFX/SFX_Deduce.wav',room(b,1.6,.4),.5)
# ---- things that give the player away, and one that leads a guard astray
for i in range(3):
    q=np.random.default_rng(600+i); t=T(.5); x=np.zeros(len(t))
    for _ in range(9):
        k=int(SR*q.uniform(0,.12)); m=modes(.2,[q.uniform(2400,5200),q.uniform(5200,9000)],[.02,.012],[1,.6],q); x[k:k+len(m)]+=m*q.uniform(.3,1)
    save(f'SFX/SFX_GlassCrunch_{i+1}.wav',x+.5*band(len(t),1800,9000,rng=q)*np.exp(-t/.04),.7)
t=T(2.6); save('SFX/SFX_SpeakerTone.wav',room((np.sign(np.sin(2*np.pi*620*t))*.25+.5*np.sin(2*np.pi*930*t))*(np.sin(2*np.pi*1.6*t)>0)*np.minimum(1,(2.6-t)*4)+.1*band(len(t),900,4000),1.2,.3,3000),.7)

# ---- the enemies that are not people: the Eye, the vine, the current, the roll call, the Archivist
n=int(SR*2); save('SFX/SFX_EyeServo.wav',.5*loop_sine(n,184)*slow(n,3,.4)+.25*loop_sine(n,552)*slow(n,7,.8)+.35*band(n,900,3200)*slow(n,9,.8)+.3*loop_sine(n,46),.45,False)
b=np.zeros(int(SR*1.3))
for k in range(3): t=T(.16); put(b,np.sign(np.sin(2*np.pi*(740+190*k)*t))*np.exp(-t/.09),.02+k*.15,.5)
put(b,modes(.6,[92,184,410,960],[.22,.16,.08,.04],[1,.8,.5,.3]),.5,1.1); save('SFX/SFX_EyeLock.wav',room(b,.9,.3),.75)
n=int(SR*2); q=band(n,18,70); save('SFX/SFX_ArcLoop.wav',(np.sign(loop_sine(n,100))*.35+.7*band(n,1500,9000))*np.clip(np.abs(q)*1.6,0,1)+.35*loop_sine(n,100)+.2*loop_sine(n,200),.6,False)
t=T(.7); save('SFX/SFX_Zap.wav',room((band(len(t),900,11000)*np.exp(-t/.07)+.8*np.sign(np.sin(2*np.pi*100*t))*np.exp(-t/.16)*(band(len(t),30,120)>-.1)),.6,.25,6000),.85)
t=T(.28); save('SFX/SFX_ArcTick.wav',modes(.28,[74,148,1210],[.09,.05,.012],[1,.5,.35]),.6)
def vine(rng,s): t=T(s); return sum(np.roll(band(len(t),240,2400,rng=rng)*np.exp(-t/.03),int(SR*rng.uniform(0,s*.8)))*rng.uniform(.3,1) for _ in range(16))
q=np.random.default_rng(71); t=T(1.6); save('SFX/SFX_VineCreep.wav',(vine(q,1.6)+.5*band(len(t),70,320,rng=q))*np.sin(np.pi*t/1.6)**.8,.55)
t=T(.8); x=band(len(t),180,1900)*np.exp(-t/.10)*1.2+np.sin(2*np.pi*(95*t-45*t*t))*np.exp(-t/.14); save('SFX/SFX_VineGrab.wav',room(x,.5,.2),.85)
def rustle(rng):
    b=np.zeros(int(SR*1.5))
    for k in range(7): t=T(rng.uniform(.07,.16)); put(b,band(len(t),1600,9000,rng=rng)*np.sin(np.pi*t/t[-1])**.7,.05+k*.15+rng.uniform(0,.06),rng.uniform(.25,.7))
    for k in range(6): put(b,modes(.06,[rng.uniform(700,1100),rng.uniform(1900,2600)],[.012,.008],[1,.6],rng),.04+k*.17+rng.uniform(0,.05),.8)
    return b
save('SFX/SFX_ArchivistCrawl.wav',rustle(np.random.default_rng(81)),.6)
t=T(1.7); f=160+110*np.sin(np.pi*t/1.7); ph=np.cumsum(f)/SR; x=((ph%1)-.5)*np.sin(np.pi*t/1.7)**.6*(.6+.4*np.sin(2*np.pi*31*t)); F=np.fft.rfft(x); q=np.fft.rfftfreq(len(t),1/SR); x=np.fft.irfft(F*sum(np.exp(-((q-c)/90)**2) for c in(520,980,1750)),len(t)); save('SFX/SFX_ArchivistCall.wav',room(x+.05*rustle(np.random.default_rng(82))[:len(x)].sum()*0,1.2,.45),.75)
t=T(.09); save('SFX/SFX_RollTick.wav',modes(.09,[880,1760],[.02,.012],[1,.4]),.5)
