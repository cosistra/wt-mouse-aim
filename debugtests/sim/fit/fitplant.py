"""Fit Plant parameters per airframe, open loop, from archived captures. Step 1 of 2; step 2 is refine.py, which writes params.json.

    WTM_ARCHIVE=<main checkout>/debugtests/archive python fitplant.py [AIRFRAME ...] && python refine.py 2 [AIRFRAME ...]

A new airframe needs one flown new-lift capture and a line in SRC (which run). The first ten used R96 + R98, shipped law only.
The FBW is the decompiled ControlsFilter.FlyByWire with probed gains; only the airframe behind it is fitted."""
import json,glob,math,os,sys
from load import *
G=9.81
AFS='Fighter1 EW1 FastBomber1 CAS1 Darkreach Multirole1 SmallFighter1 trainer VTOLTrainer1 COIN UCAV1 CargoJet1'.split()
SRC={'UCAV1':('R119','new-lift'),'CargoJet1':('R119','new-lift')}      # airframe -> (run, card); both arms, contiguous flight
def lsq(X,Y,ridge=1e-9):
    n=len(X[0]);A=[[sum(x[i]*x[j] for x in X) for j in range(n)] for i in range(n)];B=[sum(x[i]*y for x,y in zip(X,Y)) for i in range(n)]
    for i in range(n):A[i][i]*=1+ridge
    for i in range(n):
        p=max(range(i,n),key=lambda k:abs(A[k][i]));A[i],A[p]=A[p],A[i];B[i],B[p]=B[p],B[i]
        if A[i][i]==0: A[i][i]=1e-12
        for k in range(i+1,n):
            m=A[k][i]/A[i][i]
            for j in range(i,n):A[k][j]-=m*A[i][j]
            B[k]-=m*B[i]
    s=[0]*n
    for i in reversed(range(n)): s[i]=(B[i]-sum(A[i][j]*s[j] for j in range(i+1,n)))/A[i][i]
    yb=sum(Y)/len(Y);r2=1-sum((y-sum(a*b for a,b in zip(x,s)))**2 for x,y in zip(X,Y))/max(1e-12,sum((y-yb)**2 for y in Y))
    return s,r2
def meta(af):
    j=json.load(open(glob.glob(ARCH+'%s-2026*/*-%s-*%s-*.airframe.json'%((SRC[af][0],af,SRC[af][1]) if af in SRC else ('R98',af,'28')))[0]));p=j['fbwParameters']
    return dict(Vc=j['fbwCornerSpeed'],gl=j['gLimitPositive'],aL=j['alphaLimiter'],aS=j['alphaLimiterStrength'],maxP=j['maxPitchAngularVel'],
        pP=p[9],pD=p[10],rTr=p[11],rTl=p[12],yT=p[13],rT=p[14],mR=j['maxRollAngularVel'],mRS=j['maxRollSpeed'],Vmax=j['infoMaxSpeed'],Vs=j['infoStallSpeed'],mass=j['massKg'])
cl=lambda x,a,b:max(a,min(b,x))
def train_segs(af):
    out=[]
    if af in SRC:
        for p in sorted(files(SRC[af][0],af,SRC[af][1]),key=os.path.getsize,reverse=True):   # longest first: aborted stubs last
            out+=[rows for rows in read(p)[1].values() if len(rows)>30]
            if len(out)>=27: break
        return out
    for R in('R96','R98'):
        for p in files(R,af,'oblique-28' if R=='R96' else 'e15-coord-lift-28'):
            c,s=read(p)
            if c.get('pullLift',0)==0: out+=[rows for rows in s.values() if len(rows)>30]
    return out
DT=1/60.
def surf(rows,M,sr,ax):
    """run FBW + rate-limited servo at 60 Hz on the RECORDED stick and rates -> per-sample mean servo deflection over each interval"""
    d=0.;adj=0.;ep=None;trim=0.;out=[]
    for a,b in zip(rows,rows[1:]):
        n=max(1,round((b['t']-a['t'])/DT));acc=0.
        for k in range(n):
            w=(k+.5)/n;I=lambda c:a[c]+(b[c]-a[c])*w
            V=I('V');qr=V*V*I('airDensity')/(M['Vc']**2*1.225);rm=1/max(qr,1)
            if ax=='roll':
                e=I('rollRate')-I('outR')*M['mR']*cl(qr/M['mRS'],.5,1)      # game sign: + = rolling left, here right-positive
                if abs(I('pitchRate'))<.1: trim=cl(trim-cl(cl(e,-.1,.1),-M['rTr']*DT,M['rTr']*DT),-M['rTl'],M['rTl'])
                c=cl(I('outR')+(-e*M['rT']-I('outR'))*rm+trim*rm,-1,1)
            elif ax=='yaw': c=cl(M['yT']*rm*(I('outY')-I('yawRate')),-1,1)
            else:
                e=cl(-I('fbwTgtPR')-I('pitchRate'),-.25,.25);ep=e if ep is None else ep
                adj+=cl((e*M['pP']+(e-ep)/DT*M['pD'])*rm,-2,2)*DT;ep=e;c=adj
            d+=cl(c-d,-sr*DT,sr*DT);acc+=d
        out.append(acc/n)
    return out
def fit(af,W=24):
    M=meta(af);S=[r[2:] for r in train_segs(af)];P=dict(M);R2={}
    mid=lambda a,b,f:(f(a)+f(b))/2
    for ax,rate in(('roll','rollRate'),('yaw','yawRate'),('pit','pitchRate')):
        best=None
        for sr in(.5,.7,1.,1.4,2.,3.,5.,50.):
            X=[];Y=[]
            for rows in S:
                df=surf(rows,M,sr,ax);xs=[];ys=[]
                for a,b,d in zip(rows,rows[1:],df):
                    dt=b['t']-a['t']
                    if not 0<dt<.15: xs=[];ys=[];continue
                    Q=lambda z:z['airDensity']*z['V']**2/1e4;rv=lambda z:z['airDensity']*z['V']/100
                    if ax=='roll': x=[d*mid(a,b,Q)]+[mid(a,b,f) for f in(lambda z:Q(z)*z['be'],lambda z:rv(z)*z['rollRate'],lambda z:rv(z)*z['yawRate'],lambda z:Q(z)*z['be']*z['al'],Q)]
                    elif ax=='yaw': x=[d*mid(a,b,Q)]+[mid(a,b,f) for f in(lambda z:Q(z)*z['be'],lambda z:rv(z)*z['yawRate'],lambda z:rv(z)*z['rollRate'],lambda z:z['rollRate']*z['pitchRate'],Q)]
                    else: x=[d*mid(a,b,Q)]+[mid(a,b,f) for f in(lambda z:Q(z)*z['al'],lambda z:rv(z)*z['pitchRate'],lambda z:z['rollRate']*z['yawRate'],Q)]
                    xs.append(x);ys.append((b[rate]-a[rate])/dt)
                    if ax=='pit' and len(xs)==W:   # adj known up to a constant: demean per window (drops Q intercept drift)
                        mm=[sum(c)/W for c in zip(*xs)];my=sum(ys)/W
                        X+=[[p-q for p,q in zip(v,mm)] for v in xs];Y+=[y-my for y in ys];xs=[];ys=[]
                if ax!='pit': X+=xs;Y+=ys
            s,r2=lsq(X,Y,1e-7)
            if best is None or r2>best[0]: best=(r2,sr,s)
        R2[ax]=round(best[0],3);P[ax]=best[2];P['sr_'+ax]=best[1]
    Xn,Yn,Xs,Ys,Xd,Yd=[],[],[],[],[],[]
    for rows in S:
        for a,b,c in zip(rows,rows[1:],rows[2:]):
            dt=c['t']-a['t']
            if not 0<dt<.25: continue
            va=[a['V']*z for z in a['v']];vc=[c['V']*z for z in c['v']]
            acc=[(q-p)/dt for p,q in zip(va,vc)];acc[1]+=G;Q=b['airDensity']*b['V']**2/1e4
            d=lambda k:sum(p*q for p,q in zip(acc,b[k]))
            Yn.append(d('u')/G);Xn.append([Q*b['al'],Q*b['al']**3/100,Q]);Ys.append(d('r')/G);Xs.append([Q*b['be']])
            Yd.append(d('v')/G);Xd.append([math.cos(b['al']*D2R)*b['airDensity'],-Q,-Q*b['al']**2/100,-Q*b['be']**2/100])
    P['lift'],r4=lsq(Xn,Yn);P['side'],r5=lsq(Xs,Ys);P['drag'],r6=lsq(Xd,Yd)
    P['r2']=dict(R2,lift=r4,side=r5,drag=r6);P['alMax']=max(x['al'] for s in S for x in s);P['alMin']=min(x['al'] for s in S for x in s)
    return P
if __name__=='__main__':
    out={}
    for af in (sys.argv[1:] or AFS):
        P=out[af]=fit(af);print(af,{k:round(v,3) for k,v in P['r2'].items()},'al %.1f..%.1f'%(P['alMin'],P['alMax']),{k:P[k] for k in P if k[:3]=='sr_'})
        for k in('roll','yaw','pit','lift','side','drag'):print('   ',k,[round(v,4) for v in P[k]])
    json.dump(out,open('params_raw.json','w'),indent=1)
