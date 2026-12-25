"""MouseAim rough flight simulator.  Plant (fitted airframe + exact decompiled FBW + rate-limited servos) and Law classes.

  P    = load_params()['Fighter1']                 # params.json, written by fitplant.py + refine.py
  st   = Plant(P, V=190, az=0, el=0, bank=0, rho=.85)
  law  = ShippedLaw(**levers)  |  LiftVectorLaw()  |  your class
  loop = Loop(st, law); loop.step(marker_dir)      # 60 Hz; applies the 6/s output slew, one-tick stick delay

Law interface:  law.step(s, marker_dir, dt) -> (pitch, roll, yaw) stick BEFORE the 6/s slew, clamped to [-1,1].
  marker_dir = world unit vector. Signs as in the C#: nose-up = NEGATIVE pitch, + roll = right, + yaw = right.
  world axes: x = east, y = up, z = north (Unity left-handed; right = up x forward).
  s (State) exposes only what the mod can read:
    s.f s.u s.r (body forward/up/right, world), s.vel (m/s, world), s.V, s.aoa (deg), s.pitchRate s.yawRate s.rollRate (rad/s,
    + = nose up / nose right / roll right), s.Vc s.gLimit s.alphaLimiter s.maxPitchRate (FBW probe), s.rho, s.fbwTgt s.fbwPR (probe signs)
"""
import json,math,os
D2R=math.pi/180;R2D=180/math.pi;G=9.81;DT=1/60.
HERE=os.path.dirname(os.path.abspath(__file__))
dot=lambda a,b:a[0]*b[0]+a[1]*b[1]+a[2]*b[2]
cross=lambda a,b:(a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
add=lambda a,b,k=1.:(a[0]+k*b[0],a[1]+k*b[1],a[2]+k*b[2])
def unit(a):
    s=math.sqrt(dot(a,a));return (a[0]/s,a[1]/s,a[2]/s)
def cl(x,a,b): return a if x<a else b if x>b else x
def c01(x): return 0. if x<0 else 1. if x>1 else x
sgn=lambda x:1. if x>=0 else -1.
def mt(c,t,d): return t if abs(t-c)<=d else c+d*sgn(t-c)
lerp=lambda a,b,t:a+(b-a)*c01(t)
def dang(a,b): return (b-a+180)%360-180
def dirv(az,el): return (math.sin(az*D2R)*math.cos(el*D2R),math.sin(el*D2R),math.cos(az*D2R)*math.cos(el*D2R))
def angle(a,b): return math.acos(cl(dot(a,b),-1,1))*R2D
asind=lambda x:math.asin(cl(x,-1,1))*R2D
def load_params(path=None): return json.load(open(path or os.path.join(HERE,'params.json')))

class Plant:
    """Also IS the State handed to the law (attributes documented above); a law must not touch underscore names."""
    def __init__(s,P,V,az=0.,el=0.,bank=0.,rho=.85,constV=False,thr=1.,trim=True):
        s._P=P;s.Vc=P['Vc'];s.gLimit=P['gl'];s.alphaLimiter=P['aL'];s.maxPitchRate=P['maxP'];s.rho=rho;s._constV=constV;s._thr=thr
        s.V=float(V);f=dirv(az,el);rh=unit((f[2],0.,-f[0]));uh=cross(f,rh);b=bank*D2R
        s.f=f;s.r=add(tuple(math.cos(b)*x for x in rh),uh,-math.sin(b));s.u=cross(f,s.r)
        s.pitchRate=s.yawRate=s.rollRate=0.;s._be=0.;s.aoa=0.;s.n=1.;s.fbwTgt=s.fbwPR=0.
        s._adj=s._ep=s._dp=s._dr=s._dy=s._trim=0.;s._i=0.;s.h=1e5   # height above ground, m (the game's radarAlt)
        s._v=f
        if trim:   # path along the marker line, alpha for the lift that holds it
            al=1.
            for _ in range(60): al+=.5*(math.cos(el*D2R)*max(.2,math.cos(b))-s._cl(al)*rho*V*V/1e4)/max(.02,P['lift'][0]*rho*V*V/1e4)*1.
            al=cl(al,-5,P['alMax']);s._v=unit(add(f,s.u,-math.tan(al*D2R)));s.aoa=al
        s._sync()
    def _cl(s,al):
        a=s._P['lift'];lim=max(s._P['alMax'],8.)      # ponytail: linear-held beyond the fitted alpha range, no stall break
        b=cl(al,-lim,lim);return a[0]*b+a[1]*b**3/100+a[2]
    def _sync(s):
        s.vel=tuple(s.V*x for x in s._v);vf,vu,vr=dot(s._v,s.f),dot(s._v,s.u),dot(s._v,s.r)
        s.aoa=math.atan2(-vu,vf)*R2D;s._be=math.atan2(-vr,vf)*R2D
        q=s.V*s.V*s.rho/(s.Vc**2*1.225)
    # --- FBW + servo, one 60 Hz tick each; shared with refine.py
    @staticmethod
    def fbwRoll(P,o,qr,rm,p,q,trim,d,dt):
        e=p-o*P['mR']*cl(qr/P['mRS'],.5,1)
        if abs(q)<.1: trim=cl(trim-cl(cl(e,-.1,.1),-P['rTr']*dt,P['rTr']*dt),-P['rTl'],P['rTl'])
        if qr>P['mRS']: o*=P['mRS']**2/qr**2
        c=cl(o+(-e*P['rT']-o)*rm+trim*rm,-1,1);sr=P['sr_roll']*dt
        return trim,d+cl(c-d,-sr,sr)
    @staticmethod
    def fbwPitch(P,tgt,rm,q,adj,ep,d,dt):
        """tgt nose-up +"""
        e=cl(tgt-q,-.25,.25);adj=cl(adj+cl((e*P['pP']+(e-ep)/dt*P['pD'])*rm,-2,2)*dt,-1,1);sr=P['sr_pit']*dt
        return adj,e,d+cl(adj-d,-sr,sr)
    @staticmethod
    def dRoll(P,Q,rv,d,p,r,al,be):
        k=P['roll'];return Q*(k[0]*d+k[1]*be+k[4]*be*al+k[5])+rv*(k[2]*p+k[3]*r)
    @staticmethod
    def dYaw(P,Q,rv,d,p,q,r,be):
        k=P['yaw'];return Q*(k[0]*d+k[1]*be+k[5])+rv*(k[2]*r+k[3]*p)+k[4]*p*q
    @staticmethod
    def dPit(P,Q,rv,d,q,p,r,al):
        k=P['pit'];return Q*(k[0]*d+k[1]*al+k[4])+rv*k[2]*q+k[3]*p*r
    def step(s,stick,dt=DT):
        """stick = (pitch, roll, yaw) as written to ControlInputs"""
        P=s._P;oP,oR,oY=stick;V=s.V;p,q,r=s.rollRate,s.pitchRate,s.yawRate
        qr=V*V*s.rho/(s.Vc**2*1.225);rm=1/max(qr,1.);Q=s.rho*V*V/1e4;rv=s.rho*V/100
        t=-oP*s.gLimit*G/max(V,.75*s.Vc)
        if qr<1:
            t*=cl(qr,.3,1.)
            if abs(s.aoa)>s.alphaLimiter and t*s.aoa>0: t*=1-cl(abs(s.aoa)-s.alphaLimiter,0,10)*P['aS']
        s.fbwTgt=-t;s.fbwPR=-q
        s._adj,s._ep,s._dp=s.fbwPitch(P,t,rm,q,s._adj,s._ep,s._dp,dt)
        s._trim,s._dr=s.fbwRoll(P,oR,qr,rm,p,q,s._trim,s._dr,dt)
        c=cl(P['yT']*rm*(oY-r),-1,1);sr=P['sr_yaw']*dt;s._dy+=cl(c-s._dy,-sr,sr)
        p+=dt*s.dRoll(P,Q,rv,s._dr,p,r,s.aoa,s._be);r+=dt*s.dYaw(P,Q,rv,s._dy,p,q,r,s._be);q+=dt*s.dPit(P,Q,rv,s._dp,q,p,r,s.aoa)
        s.rollRate,s.pitchRate,s.yawRate=p,q,r
        f=add(add(s.f,s.u,q*dt),s.r,r*dt);u=add(add(s.u,s.f,-q*dt),s.r,p*dt)
        s.f=unit(f);s.r=unit(cross(u,s.f));s.u=cross(s.f,s.r)
        n=s._cl(s.aoa)*Q;ny=P['side'][0]*s._be*Q;s.n=n
        k=P['drag'];al=cl(s.aoa,-15,15);T=s._thr*k[0]*s.rho*math.cos(s.aoa*D2R)-Q*(k[1]+k[2]*al*al/100+k[3]*s._be**2/100)
        a=add(add((0.,-G,0.),s.u,n*G),s.r,ny*G);a=add(a,s._v,-dot(a,s._v))
        s._v=unit(add(s._v,a,dt/V))
        if not s._constV: s.V=max(40.,V+dt*G*(T-s._v[1]))
        s._sync();s.h+=s.vel[1]*dt;s.z+=s.vel[2]*dt;s.x+=s.vel[0]*dt
    x=z=0.;hill=None    # hill = (m to where it starts, slope deg, which way it climbs, deg: 0 ahead, 90 right): flat ground at 0 plus a ramp
    def ray(s,d,c=0.):
        """distance to the ground raised by c along the unit vector d, and its normal"""
        L=[((s.h-c)/-d[1],(0.,1.,0.))] if d[1]<-1e-4 else []
        if s.hill:
            a=s.hill[1]*D2R;w=s.hill[2]*D2R if len(s.hill)>2 else 0.;e=(math.sin(w),math.cos(w));n=(-math.sin(a)*e[0],math.cos(a),-math.sin(a)*e[1]);k=dot(d,n);x=(s.h-c)*n[1]-(s.x*e[0]+s.z*e[1]-s.hill[0])*math.sin(a)
            if k<-1e-4: L.append((max(0.,x/-k),n))
        return min(L) if L else None
    @property
    def under(s):
        if not s.hill: return s.h
        w=s.hill[2]*D2R if len(s.hill)>2 else 0.;return s.h-max(0.,(s.x*math.sin(w)+s.z*math.cos(w)-s.hill[0])*math.tan(s.hill[1]*D2R))
    @property
    def bank(s): return -asind(s.r[1])

class Loop:
    def __init__(s,plant,law): s.st=plant;s.law=law;s.oP=s.oR=s.oY=0.
    def step(s,aim,dt=DT):
        tP,tR,tY=s.law.step(s.st,aim,dt);k=6*dt
        s.oP=mt(s.oP,tP,k);s.oR=mt(s.oR,tR,k);s.oY=mt(s.oY,tY,k)
        s.st.step((s.oP,s.oR,s.oY),dt)

class Front:
    """The part of ChaseController.Apply every law shares: filters, lead, AoA gates, pEff, bankTR, integrators. Port of v1.0.13."""
    mt=.35   # s, the marker-rate filter within 3 deg of the marker; .35 from 8 deg out (C# SteadyMarkerRate: 1)
    def __init__(s):
        s.pAim=None;s.aimRate=s.aAz=s.hr=s.phR=s.cr=s.yw=0.;s.pph=None;s.pAz=None;s.pF=None;s.aP=0.;s.aR=0.;s.asch=1.;s.pe=1.
        s.iP=s.iY=0.;s.arm=0.;s.rel=0.;s.rrf=0.;s.d={}
        s.upS=None;s.aUp=s.aUpF=0.
    def front(s,S,aim,dt):
        f,u,r=S.f,S.u,S.r;V=S.V;lp=lambda tau:dt/(tau+dt)
        s.lx,s.ly,lz=dot(aim,r),dot(aim,u),dot(aim,f);s.off=off=math.acos(cl(lz,-1,1))*R2D
        q,rr=S.pitchRate,S.rollRate
        qr=V*V*S.rho/(S.Vc**2*1.225);s.rps=S.gLimit*G/max(V,.75*S.Vc)*(cl(qr,.3,1.) if qr<1 else 1.)
        if s.pAim is not None:
            s.aimRate+=lp(.15)*(angle(s.pAim,aim)/dt-s.aimRate)
            s.aAz+=lp(lerp(s.mt,.35,c01((s.off-3)/5)))*(dang(math.atan2(s.pAim[0],s.pAim[2])*R2D,math.atan2(aim[0],aim[2])*R2D)/dt-s.aAz)
            s.upS=unit(add(s.upS,add(u,s.upS,-1),lp(1.)));ru=dot(add(aim,s.pAim,-1),s.upS)/dt
            if abs(ru)<=s.rps: s.aUp+=lp(.35)*(ru-s.aUp)
            s.aUpF+=lp(.3)*(s.aUp-s.aUpF)
        else: s.upS=u
        s.pAim=aim;s.fb=c01(1-off/6.)
        s.phi=math.atan2(s.lx,s.ly)*R2D;s.lat=math.hypot(s.lx,s.ly);s.aF=s.ly/s.lat if s.lat>1e-4 else 1.
        nh=math.hypot(f[0],f[2]);s.nh=nh;s.aH=s.aF
        if nh>.1:
            s.rh=(f[2]/nh,0.,-f[0]/nh);s.uh=cross(f,s.rh);s.yh,s.xh=dot(aim,s.uh),dot(aim,s.rh);lh=math.hypot(s.xh,s.yh);s.aH=s.yh/lh if lh>1e-4 else 1.
        if s.lat>.1:
            if s.pph is not None: s.phR+=lp(.35)*(dang(s.pph,s.phi)/dt-s.phR)
            s.pph=s.phi
        else: s.phR=0.;s.pph=None
        s.bt=c01((off-6)/19.);naz=math.atan2(f[0],f[2])*R2D;s.az=az=dang(naz,math.atan2(aim[0],aim[2])*R2D)
        if s.pF is not None: s.hr+=lp(.35)*(dang(s.pF,naz)/dt-s.hr)
        s.pF=naz
        s.cr+=lp(.2)*(((abs(s.pAz)-abs(az))/dt if s.pAz is not None else 0.)-s.cr);s.pAz=az
        w=1-c01(s.cr/6) if abs(az)>1.5 else 0.;s.yw+=lp(.8 if w>s.yw else 3.2)*(w-s.yw);s.ast=s.yw*(1-s.bt)*.7
        om=s.rps;s.qS=cl(qr,.3,1.)
        # pEff: probe values are last tick's, as in the mod
        pi=c01(S.fbwPR/S.fbwTgt) if abs(S.fbwTgt)>.05 else max(s.pe,.15)
        s.pe=c01(s.pe+lp(.1 if pi<s.pe else 1.)*(pi-s.pe))
        lim=S.alphaLimiter;mg=min(4.,.15*lim);fd=max(4.,min(6.,.25*lim));ce=lim-mg
        a=S.aoa;s.aR+=lp(.15)*((a-s.aP)/dt-s.aR);s.aP=a
        up=a+max(0.,s.aR)*.3;dn=a+min(0.,s.aR)*.3
        s.gU=c01((ce-up)/fd);s.gD=c01((ce+dn)/fd);ut=max(up,-dn)/max(1.,ce)
        sc=lerp(1.,.3,(ut-.6)/.4);s.asch+=lp(.05 if sc<s.asch else 1.)*(sc-s.asch);s.qS=min(s.qS,s.asch)
        ps=a+s.aR*.3;s.rec=(max(0.,ps-ce)-max(0.,-ps-ce))/fd
        om*=max(.3,s.gU);s.fg=1+2.5*s.fb*s.asch
        ap=az-(s.hr-s.aAz)*.65;ap=cl(ap,.3*az,az) if az>=0 else cl(ap,az,.3*az);ap*=nh
        w=ap*c01((abs(az)-.5)/1.5)*D2R*.9+s.aAz*D2R;s.capd=abs(w)>om;s.omd=w=cl(w,-om,om)
        s.bTR=math.atan(w*max(60.,V)/G)*R2D
        s.pdamp=.25+.35*c01(1-off/25.)
        if off<3:s.arm=0.
        elif off>6 and s.arm<=0: s.rel=c01((abs(az)/max(off,1.)-.35)/.2);s.arm=1.
        if s.gU>=1 and s.gD>=1: s.iP=cl(s.iP+(-s.ly*.8*s.fb-s.iP*.5)*dt,-.12,.12)
        if not s.capd: s.iY=cl(s.iY+(s.lx*.8*s.fb-s.iY*.5)*dt,-.12,.12)
        s.rrf+=lp(.06)*(rr-s.rrf)
    def aoaBlock(s,tP):
        tP*=s.gU if tP<0 else s.gD;rec=s.rec*s.pe
        return cl(tP+.5*math.tanh(rec*.5),-1,1) if rec else tP

class ShippedLaw(Front):
    """ApplyEvolvedLegacy v1.0.13 with shipped defaults. Levers: belowSup bsGate pullLift pullFlown turnFF pitchFF (0/1)."""
    name='shipped'
    def __init__(s,belowSup=1,bsGate=0,pullLift=0,pullFlown=0,turnFF=0,pitchFF=0):
        super().__init__();s.L=dict(belowSup=belowSup,bsGate=bsGate,pullLift=pullLift,pullFlown=pullFlown,turnFF=turnFF,pitchFF=pitchFF);s.tb=0.;s.eA=0.
    def step(s,S,aim,dt):
        s.front(S,aim,dt);L=s.L;off=s.off;az=s.az;bt=s.bt;r=S.r
        tB=cl(s.bTR,-72,72)
        if s.aimRate<3 and abs(az)<.5 and abs(tB)<1e-3: tB=cl(8*az,-4,4)*s.nh
        s.tb=tB=mt(s.tb,tB,60*dt)
        pb=tB
        if L['pullFlown']: b=-asind(r[1]);pb=sgn(tB)*min(abs(tB),max(0.,b*sgn(tB)))
        cp=cl(.8*abs(math.sin(pb*D2R))*c01(abs(az)/2)*s.ast,0,.85)
        if L['pullLift']: cp*=c01(1+asind(s.ly))
        pg=lerp(1,c01(s.aF),.9*bt);pe=-s.ly*3*s.fg*pg*(max(.3,s.pe) if s.pe>.15 else s.pe)
        ff=0.;q=S.pitchRate
        if L['pitchFF']: ff=-s.aUpF/s.rps;q-=s.aUpF
        elif L['turnFF']:
            cb=math.sqrt(max(0.,1-r[1]**2)) if S.u[1]>0 else 0.
            if cb>1/max(1.,S.gLimit): w=G*(1/cb-cb)/S.V;ff=-w/s.rps;q-=w
        tP=cl((pe-cp)*s.qS+s.iP+q*s.pdamp+ff,-1,1)
        tY=cl(s.lx*3*s.fg*lerp(1,.35,bt)*(1-s.ast)+s.iY-S.yawRate*.25,-1,1)
        eF=r[1]+math.sin(tB*D2R);pl=s.phR*.1 if abs(s.phi)<=135 else 0.
        et=cl((s.phi+pl)/90,-1.5,1.5) if s.lat>.1 else 0.;s.eA=mt(s.eA,et,(3 if abs(s.phi)>135 else 30)*dt)
        lh=c01(max(0.,abs(az)-2.5)/5);bw=max(bt,lh);tp=c01((1-bt)/.3)
        bs=c01(-s.aH)*tp if L['belowSup'] else c01(-s.aF)*(1-lh)*tp
        if L['bsGate']: bs*=1-s.rel
        bw*=1-bs;tR=cl(lerp(eF,s.eA,bw)-s.rrf*.1,-1,1)
        s.d=dict(tB=tB,cp=cp,pe=pe,bs=bs,bw=bw,phi=s.phi)
        return s.aoaBlock(tP),tR,tY

class LiftVectorLaw(Front):
    """Port of ChaseController.LiftVector + its stick lines (Control/LiftVectorLaw, #82). Change the C# and this together.
    steep=0,wide=0,far=0 is the build the maintainer flew in R108; far=0 the one of R111/R112;
    sink=0 the one of R114; cap=0,sgn0=0,bias=0.7,rel=0,quick=1 the one of R116; rel=0,quick=1 the one of R120;
    own=0,tap=0 the one of R123 to R128; own=0,tap=1 the one of R129 to R131;
    rel=1.5,soft=0,lim=0 the one of R132 to R137, and all of the older ones; rg=0 the one of R138 to R140, and all of the older ones; sf=0 the one of R141 to R143, and all of the older ones;
    vf=0,vl=0 the one of R144 to R146, and all of the older ones;
    vs=1 the one of R147 to R149; rt=0,yn=.25 the one of R150 to R154; yn=1.2 the one of R155 to R158; yf=0 the one of R159 to R162; lo=0,yo=0 the twentieth build (no ground rule, no pilot-inverted hold); yo=0 the one of R165 to R171; yo=9.5 the one of R172, R173.
    .pilot = True: the pilot let go of the stick upside down (C# _lvPilot)."""
    name='lift'
    def __init__(s,steep=1,wide=1,far=1,sink=1,cap=1,sgn0=1,bias=.85,rel=1,quick=0,slew=120,own=.7,tap=2,soft=.6,lim=1,rg=1,sf=6,vf=.8,vl=1,vs=0,rt=1,yn=.8,yf=1,ys=1.15,yo=2,gs=2,gc=15.,ga=.4,gd=.5,gt=1,go=1,mt=.35):
        super().__init__();s.mt=mt;s.kS,s.kW,s.kF,s.kD,s.kC,s.kG,s.kB,s.kR,s.kQ,s.kS2,s.kO,s.kT,s.kZ,s.kL,s.kX,s.kN,s.kV,s.kY,s.kH,s.kJ,s.kU,s.kE,s.kM=steep,wide,far,sink,cap,sgn0,bias,rel,quick,slew,own,tap,soft,lim,rg,sf,vf,vl,vs,rt,yn,yf,ys;s.kNear=yo;s.kG_=gs;s.kC0=gc;s.kGa=ga;s.kGd=gd;s.kGt=gt;s.kGo=go;s.lv=0.;s.dg=0.;s.may=True;s.pilot=False;s.side=0.;s.elP=None;s.elR=s.elH=0.;s.far=False;s.over=s.dn=False;s.T=9.;s.sg=0.;s.ra=2.;s.tb=0.;s.oR=0.;s.mode=0
    def wrap(s,d):
        if abs(d)>120 and s.sg: return abs(d)*s.sg
        s.sg=sgn(d);return d
    def lift(s,S,aim,want,dt):
        """-> bank target (deg), roll error (deg), the turn's own pitch rate (rad/s)"""
        V=S.V;gv=G/V;ml=.6*G;f,u,r=S.f,S.u,S.r;om=s.rps*max(.3,s.gU)
        if abs(s.oR)>.15 and s.rrf*s.oR>0:
            a=abs(s.rrf/s.oR);s.ra+=dt/((.15 if a>s.ra else 1.)+dt)*(a-s.ra)
        pm=cl(s.ra,.5,3.);sl=min(s.kS2,s.kO*pm*R2D if s.kO else 999)*dt;s.T+=dt;lz=dot(aim,f);ac=add(aim,f,-lz);off=math.acos(cl(lz,-1,1));deg=off*R2D
        e=unit(ac) if dot(ac,ac)>1e-10 else u;upP=add((0.,1.,0.),f,-f[1]);cp=math.sqrt(dot(upP,upP));bank=math.atan2(-r[1],u[1])*R2D
        rate=min(1.5*off,om);el=math.asin(cl(aim[1],-1,1))
        if s.elP is not None: s.elR+=dt/(.35+dt)*((el-s.elP)/dt-s.elR)
        s.elH=min(s.elR,s.elH+dt/(s.kR+dt)*(s.elR-s.elH)) if s.kR and s.over else s.elR
        if s.kL: s.elH=max(s.elH,-.5*om*s.kL)
        s.elP=el;fy=cl(s.elH,-.5*om,0.) if s.kD and s.dn else 0.;L=add(tuple(V*rate*x for x in e),upP,G+V*fy);body=lambda v:math.atan2(dot(v,r),dot(v,u))*R2D
        if cp<.1:
            s.tb=cl(bank,-72,72);return s.tb,(s.wrap(body(L)) if deg>6 else 0.),0.
        uh=tuple(x/cp for x in upP);rh=cross(uh,f);ex,ey=dot(e,rh)*off,dot(e,uh)*off;near=1-c01((deg-3)/5)
        ep=ey-(S.pitchRate*dot(u,uh)+S.yawRate*dot(r,uh))*.35;ep=cl(ep,.3*ey,ey) if ey>=0 else cl(ep,ey,.3*ey);ep*=1-.7*near
        lx=G*math.tan(cl(want,-85,85)*D2R);wx=cl(1.5*ex,-om,om)*V*c01((deg-2)/4)
        if abs(wx)>abs(lx): lx=wx
        if s.kC: m=V*(1.5*abs(ex)+abs(s.aAz)*D2R*cp)+.1*G;lx=cl(lx,-m,m)
        mr=cl(s.elR,-.5*om,.5*om)*near;ly=G*cp+V*cl(1.3*ep+fy+s.kY*max(0.,mr),-.7*om,.7*om);climb=ly-G*cp
        if climb>0: ly-=climb*c01(2*(1-s.gU))*c01((ex*ex-ey*ey)/max(off*off,1e-9))*c01(abs(lx)/max(V*om,1e-3))
        bu=cl(math.atan(lx*max(0.,ly)/max(ly*ly,ml*ml))*R2D,-72,72)
        px,py=dot(L,rh),dot(L,uh)
        if abs(lx)>abs(px): L=add(L,rh,lx-px);px=lx
        bo=math.atan2(px,py)*R2D
        to=abs(dang(bank,bo))*D2R/pm+.35+off/max(om,.05)+.5*abs(bo)*D2R/pm
        tu=abs(dang(bank,bu))*D2R/pm+max(0.,-ey)/((2+cp if s.kB>.7 else 3)*gv)+abs(ex)/(1.5*gv);side=abs(px)>ml and abs(px)>-py
        def own():
            if u[1]<=0: return 0.
            c=max(math.cos(min(abs(bank),abs(s.tb))*D2R),1/max(1.,S.gLimit))
            return (1/c-c)*gv*c01(ly/G)*(1-(near if s.kT>1 else s.kT)*c01(-ey*R2D))+.65*min(0.,ep)*math.cos(bank*D2R)
        if s.pilot and (s.dg>0 or ey*R2D>6 or (deg>25 and ey>-abs(ex))): s.pilot=False
        if s.pilot:
            s.over=True;s.T=0.;s.dn=s.far=False;s.sg=0.;s.mode=3;s.tb=cl(bank,-72,72)
            wa=180+cl(math.atan(lx*ly/max(ly*ly,ml*ml))*R2D,-72,72);return dang(0,wa),dang(bank,wa),0.
        C=180.   # crash protection: upright, no steeper than holds height, level at full danger
        if not s.may or s.dg>0:
            C=min(80.,math.acos(cl(max(s.dg,G/max(V*om,G)),-1,1))*R2D)
        up=C<=80;mid=s.dg*s.lv*R2D;lo,hi=(max(mid-C,-80.),min(mid+C,80.)) if up else (-180.,180.)
        if up: s.over=False;s.T=0.;s.sg=0.
        elif s.over:
            if (py>ml and (ly>ml or not side)) or (s.kQ and s.T>2/pm and tu<.7*to and not side): s.over=False;s.T=0.;s.tb=cl(bank,-72,72)
        elif ly<ml and s.T>.3/pm and ((side and deg>s.kN) or (py<ml and deg>6 and to<(s.kB if s.T>2/pm else .7)*tu)): s.over=True;s.T=0.;s.sg=0.
        turn=c01((abs(lx)-.3*G)/(.3*G))
        if s.kS:
            s.dn=(ly<0 and -ey>(1. if s.dn else 1.5)*abs(ex)) if up else -ly>(.4 if s.dn else 1.)*abs(lx)
            if s.dn: turn=0.
        if s.kF:
            s.far=not up and deg>(45 if s.far else 100)
            if s.far: turn=0.;s.over=True;s.T=0.;L=e;bo=math.atan2(dot(e,rh),dot(e,uh))*R2D
        if turn>0 and ly<ml:
            sh=math.atan(lx*max(0.,ly)/(ml*ml))*R2D;di=math.atan2(lx,max(ly,-abs(lx)))*R2D
            wa=cl(sh+turn*(di-sh)+mid,lo,hi) if up else sh+turn*(di-sh)
            if s.kJ and abs(dang(bank,s.tb)+wa-s.tb)>200: s.tb=wa-dang(bank,wa)
            s.over=turn>.5 and not up;s.mode=2 if up else int(s.over);s.tb=mt(s.tb,wa,sl)
            if s.kG: s.sg=0.
            return s.tb,dang(bank,s.tb),(1-turn*(1-near)*(c01((ml-ly)/(s.kZ*G)) if s.kZ else 1.))*own()
        if turn>0: s.over=False
        s.mode=2 if up else int(s.over)
        if up: bu=cl(bu+mid,lo,hi)
        if s.over: s.tb=cl(bank,-72,72);return bo,s.wrap(body(L)),0.
        if s.kG: s.sg=0.
        s.tb=mt(s.tb,bu,sl);return s.tb,dang(bank,s.tb),own()
    def ground(s,S,aim,dt):
        """dg: 0 with gs seconds to spare to roll upright and pull out before the ground, 1 with half of that. Levels the wings, never pulls up."""
        V=S.V;pm=cl(s.ra,.5,3.);a=max(s.kGa*V*s.rps-G,.5*G);om=max(s.rps*max(.3,s.gU),.05);bank=abs(math.atan2(-S.r[1],S.u[1]))
        def steep(H,T):   # V^2/a (1-cos g) + V T sin g = H
            A=V*V/a;B=V*T;x=(H-A)/math.hypot(A,B);return math.pi/2 if x>=1 else math.atan2(A,B)+math.asin(max(x,-1.))
        T=.35+(abs(math.atan2(-S.r[1],S.u[1])-s.lv) if s.kGt else bank)/pm;v=S._v
        def dang(d,hit,flat=0):   # 0..1 for flying on along d; steeper than 45 deg is a wall, what counts there is the flat ground at its foot
            if hit is None or hit[0]>15*V: return 0.,0.
            R,n=hit
            if flat or n[1]<.7 and s.kGo:
                if d[1]>-1e-3: return 0.,0.
                n=(0.,1.,0.);R=(S.under-s.kC0)/-d[1]
            path=math.asin(cl(-d[1],-1,1));nh=math.hypot(d[0],d[2]);up=min(math.pi/2 if s.kGo else math.pi/4,math.atan2(-(n[0]*d[0]+n[2]*d[2]),n[1]*nh)) if nh>.05 else 0.
            most=min(math.pi/4,math.acos(c01(G/max(V*om,G))));l=cl(math.atan2((n[0]*d[2]-n[2]*d[0])/max(nh,.05),max(n[1],.05)),-most,most) if s.kGt else 0.   # level with the ground
            H=R*max(0.,math.sin(path+up));soft=steep(H,s.kG_+T);hard=steep(H,.5*s.kG_+T);return c01((path+up-soft)/max(hard-soft,.02)),l
        hit=S.ray(v,s.kC0);d,lv=dang(v,hit)
        # beyond what the ground straight below accounts for, it counts only as far as the way to the marker ends in the ground too
        if d>0 and s.kGo: d=min(d,max(dang(v,hit,1)[0],dang(aim,S.ray(aim,s.kC0))[0]))
        s.dg=max(d,s.dg-dt*s.kGd);H=S.under-s.kC0;s.lv+=dt/(.3+dt)*(lv-s.lv)   # let go gently
        # the lowest the nose gets on the way round to the marker, which for one behind is much lower than the marker
        g=max(0.,-math.asin(cl(aim[1],-1,1)));Tt=s.off*D2R/om;n=cross(S.f,aim);m=math.sqrt(dot(n,n))
        if m>1e-3:
            n=tuple(x/m for x in n);dn=add((0.,-1.,0.),n,n[1])
            if dot(cross(S.f,dn),n)>0 and dot(cross(dn,aim),n)>0: g=math.acos(c01(abs(n[1])))
        br=abs(math.atan2(dot(aim,(S.f[2],0.,-S.f[0]))/max(.05,math.hypot(S.f[0],S.f[2])),aim[1]-S.f[1]))   # bank with the lift at the marker
        s.may=g<=0 or g<steep(H-.6*V*math.sin(g)*Tt-.5*G*min(Tt,br/pm)**2,s.kG_*.5*(1. if s.may else 1.3)+.35+br/pm)
        if s.over and s.dg>.3: s.may=False
    def step(s,S,aim,dt):
        s.front(S,aim,dt)
        if abs(S.fbwTgt)<=.05: s.pe+=dt/(1+dt)*(1-s.pe)   # no command = no evidence of weakness
        ya=1-s.kE*s.ast*c01((s.kM-s.ra)/(.5*s.kM))*(1-c01((s.off-6)/s.kNear) if s.kNear else 1);s.ast=0.;az=s.az;tB=cl(s.bTR,-72,72)
        if s.aimRate<3 and abs(az)<.5 and abs(tB)<1e-3: tB=cl(8*az,-4,4)*s.nh
        want=s.bTR if abs(s.bTR)>72 else tB
        # near the ground a target far to the side or behind: a level turn first, then down
        if abs(az)<120 or s.side==0: s.side=sgn(az)
        if s.kG_: s.ground(S,aim,dt)
        if not s.may and abs(az)>60 and s.nh>.5:
            aim=dirv(math.atan2(S.f[0],S.f[2])*R2D+60*s.side,cl(asind(aim[1]),min(0.,asind(S.f[1])),20));want=abs(want)*s.side
            s.lx,s.ly=dot(aim,S.r),dot(aim,S.u);s.off=angle(S.f,aim)
        tB,d,w=s.lift(S,aim,want,dt);om=s.rps*max(.3,s.gU)
        ld=s.kV*(1-c01((s.off-3)/5))*cl(s.elR,-.5*om,.5*om)*max(0.,S.u[1]);w+=ld if s.kH else max(0.,ld);w*=s.asch
        pe=-s.ly*3*s.fg*(max(.3,s.pe) if s.pe>.15 else s.pe)
        if s.kW and pe>0: pe*=lerp(1.,c01(math.cos(d*D2R)),c01((s.off-60)/30))
        tP=pe*s.qS+s.iP+(S.pitchRate-w)*s.pdamp-w/s.rps
        if (s.dg>0 or not s.may) and not s.pilot and S.u[1]<0: tP=max(tP,-c01(1+2*S.u[1]))   # rolling back upright near the ground: no pulling at it
        tP=cl(min(tP,max(0.,2+S.u[1])*G/S.V/s.rps),-1,1)
        tY=cl(s.lx*3*s.fg*lerp(1,.35,s.bt)*ya+s.iY-S.yawRate*lerp(s.kU,.25,c01((s.off-6)/19)),-1,1)
        near=(1-c01((s.off-3)/5))*(1-s.kX*c01((abs(d)-45)/45));tR=cl((cl(d*D2R,-1.5,1.5)-s.rrf*.3)*cl((2.5-1.1*near)/cl(s.ra,.5,10),.3,2),-1,1);s.oR=mt(s.oR,tR,6*dt)
        s.d=dict(tB=tB,mode=s.mode,pe=pe,phi=s.phi);return s.aoaBlock(tP),tR,tY
