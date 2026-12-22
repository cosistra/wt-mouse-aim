"""Standard battery.  python battery.py LAW [BASE] [-p Fighter1,EW1] [-j 1] [-n 25] [--all] [--json out.json]
LAW spec: shipped | shipped:bsGate=1,pullLift=1 | lift | lift:steep=0,wide=0 | path/to/mylaw.py:ClassName[:kw=1]   (BASE default: shipped)
-j: worker processes; keep 1 while NuclearOption.exe is running."""
import sys,json,importlib.util,math,os,argparse
from plantsim import *
def make(spec):
    kw={};parts=spec.split(':')
    if len(parts)>1 and parts[1][:1] in '\\/': parts=[parts[0]+':'+parts[1]]+parts[2:]   # C:\path
    if '=' in parts[-1]: kw={k:float(v) for k,v in (x.split('=') for x in parts.pop().split(','))}
    if parts[0]=='shipped': return ShippedLaw(**kw)
    if parts[0]=='lift': return LiftVectorLaw(**kw)
    sp=importlib.util.spec_from_file_location('ulaw',parts[0]);m=importlib.util.module_from_spec(sp);sys.path.insert(0,HERE);sp.loader.exec_module(m)
    return getattr(m,parts[1])(**kw)
A=19.8
def cases():
    """(name, speed/Vc, start(az,el,bank), marker fn t->(az,el), still-from s or None, duration, tag)"""
    C=[];st=lambda a,e:(lambda t:(a,e))
    for k in(.8,.95,1.5,2.3):
        for n,s,e in(('DR',(0,A),(A,0)),('DL',(0,0),(-A,-A)),('UL',(0,-A),(-A,0)),('UR',(0,0),(A,A))):C.append(('diag28'+n,k,(*s,0),st(*e),0,14,'step'))
    for k in(.95,1.5):
        for d in(10,20,40):
            C.append(('down%d'%d,k,(0,d/2,0),st(0,-d/2),0,12,'step'));C.append(('up%d'%d,k,(0,-d/2,0),st(0,d/2),0,12,'step'))
    for k in(.95,2.3):
        for n,a,e in(('R2',2.5,0),('D4',0,-4),('DL6',-4.2,-4.2),('UR6',4.2,4.2),('R6',6,0),('DR3',2.1,-2.1)):C.append(('small'+n,k,(0,0,0),st(a,e),0,10,'step'))
    for b in(-60,-40,40,60):
        C.append(('bank%+d>DL28'%b,.95,(0,0,b),st(-A,-A),0,12,'entry'));C.append(('bank%+d>D10'%b,1.5,(0,0,b),st(0,-10),0,12,'entry'))
    C.append(('midstallDL',1.4,(0,0,0),st(-A,-A),0,14,'trap'));C.append(('midstallDR',.95,(0,A,0),st(A,0),0,14,'trap'))
    for k in(.95,1.5):
        for w in(2.5,4.5):
            for n,x,y in(('Lvl',1,0),('UR',.7,.7),('DR',.7,-.7)):C.append(('drag%.1f%s'%(w,n),k,(0,0,0),(lambda t,w=w,x=x,y=y:(w*x*t,w*y*t)),None,10,'drag'))
    for n,x,y in(('Lvl',1,0),('DR',.7,-.7),('UL',-.7,.7)):C.append(('stop4.5'+n,.95,(0,0,0),(lambda t,x=x,y=y:(4.5*x*min(t,5),4.5*y*min(t,5))),5,14,'stop'))
    for k in(.95,1.5,2.3):C.append(('turn4.5',k,(0,0,0),lambda t:(4.5*t,0),None,20,'drag'))
    return C
def fly(P,spec,c,trace=0):
    nm,k,(a0,e0,b0),mk,still,dur,tag=c;V=k*P['Vc']
    law=make(spec);first=ShippedLaw() if tag=='trap' else law
    S=Plant(P,V,a0,e0,b0);L=Loop(S,first);m0=dirv(a0,e0)
    if b0:
        for _ in range(60): law.front(S,m0,DT) if hasattr(law,'front') else law.step(S,m0,DT)
    else:
        S._constV=True
        for _ in range(180): L.step(m0)
        S._constV=False
    if tag=='trap':
        for i in range(240): L.step(dirv(*mk(0)))
        for _ in range(60): law.front(S,dirv(*mk(0)),DT) if hasattr(law,'front') else law.step(S,dirv(*mk(0)),DT)
        L.law=law
    off=[];bk=[];n1=9.;n2=-9.;aoa=0.;rv=[0,0];ls=[0,0];mf=0;pm=None;over=0.;t2=None;inv=0
    for i in range(int(dur/DT)):
        t=i*DT;aim=dirv(*mk(t));L.step(aim);o=angle(S.f,aim);off.append(o);b=math.atan2(-S.r[1],S.u[1])*R2D   # true bank about the nose; -asin(r.y) (S.bank, the C# 'bank') is wrong once pitched
        if S.u[1]<0: inv+=1
        bk.append(bk[-1]+dang(bk[-1],b) if bk else b);n1=min(n1,S.n);n2=max(n2,S.n);aoa=max(aoa,abs(S.aoa))
        for j,x in enumerate((L.oP,L.oR)):
            z=1 if x>.05 else -1 if x<-.05 else 0
            if z:
                if ls[j] and z!=ls[j]: rv[j]+=1
                ls[j]=z
        md=getattr(law,'mode',None)
        if pm is not None and md!=pm: mf+=1
        pm=md
        if still is not None and t>=still:
            if t2 is None:
                if o<2: t2=t-still
            elif t<still+t2+5: over=max(over,o)
        if trace and i%int(trace/DT)==0: print('%5.2f off %6.2f bank %6.1f oP %5.2f oR %5.2f oY %5.2f n %5.2f aoa %5.1f V %4.0f '%(t,o,b,L.oP,L.oR,L.oY,S.n,S.aoa,S.V)+' '.join('%s %.2f'%z for z in getattr(law,'d',{}).items()))
    N=int(1/DT);i0=int((still or 0)/DT);stall=sum(1 for i in range(i0,len(off)-N) if off[i]>6 and off[i]-off[i+N]<2)*DT if still is not None else 0.
    tl=bk[-300:];M=len(tl);mx=(M-1)/2;my=sum(tl)/M;sl=sum((i-mx)*(y-my) for i,y in enumerate(tl))/sum((i-mx)**2 for i in range(M))
    d=[y-my-sl*(i-mx) for i,y in enumerate(tl)]
    return dict(t2=(t2 if t2 is not None else dur-(still or 0)) if still is not None else 0.,hit=t2 is not None,stall=stall,over=max(0.,over-2) if t2 is not None else 0.,osc=(max(d)-min(d))/2,revR=rv[1],revP=rv[0],
        nmin=n1,nmax=n2,aoa=aoa,lag=sum(off[-180:])/180,maxbank=max(min(abs(x),180.) for x in bk),inv=inv*DT,modes=mf,tag=tag)
KEYS=(('t2','%5.1f'),('stall','%4.1f'),('over','%4.1f'),('osc','%4.1f'),('revR','%2d'),('revP','%2d'),('nmin','%5.1f'),('nmax','%4.1f'),('aoa','%4.1f'),('lag','%4.1f'),('maxbank','%4.0f'),('modes','%2d'))
def judge(a,b):
    """badness of a relative to b -> (score, reasons)"""
    s=0.;w=[]
    def add(c,v,t):
        nonlocal s
        if c: s+=v;w.append(t)
    still=a['tag'] not in('drag',)
    if still: add(a['t2']>1.1*b['t2']+.2,2*(a['t2']/max(.3,b['t2'])-1)+.5,'SLOWER');add(not a['hit'] and b['hit'],5,'NEVER-2deg')
    else: add(a['lag']>1.2*b['lag']+.3,a['lag']-b['lag'],'LAGS')
    add(a['stall']>b['stall']+.3,a['stall']-b['stall'],'STALLS');add(a['over']>b['over']+1.,(a['over']-b['over'])/2,'REBOUND')
    add(a['osc']>max(3.,1.5*b['osc']+1),min(6,(a['osc']-b['osc'])/5),'HUNTS');add(a['revR']>b['revR']+2,(a['revR']-b['revR'])/3,'ROLL-CHATTER');add(a['revP']>b['revP']+2,(a['revP']-b['revP'])/3,'PITCH-CHATTER')
    add(a['modes']>4,a['modes']/4,'MODE-FLIPS');add(a['nmin']<min(-1.5,b['nmin']-.5),abs(a['nmin']-b['nmin']),'NEG-G');add(a['maxbank']>max(90,b['maxbank']+10),(a['maxbank']-b['maxbank'])/30,'OVERBANK');add(a['aoa']>b['aoa']+3,(a['aoa']-b['aoa'])/4,'AOA')
    return s,w
def job(x):
    af,spec,i=x;return af,spec,i,fly(PARAMS[af],spec,cases()[i])
PARAMS=load_params()
def run(specs,plants,j=1):
    J=[(af,s,i) for af in plants for s in specs for i,c in enumerate(cases()) if c[1]*PARAMS[af]['Vc']<=1.0*PARAMS[af]['Vmax']]
    if j>1:
        from multiprocessing import Pool
        with Pool(j) as p: R=p.map(job,J,chunksize=8)
    else: R=map(job,J)
    return {(a,s,i):r for a,s,i,r in R}
def main():
    ap=argparse.ArgumentParser();ap.add_argument('law');ap.add_argument('base',nargs='?',default='shipped');ap.add_argument('-p',default='Fighter1,EW1,FastBomber1,CAS1,Darkreach');ap.add_argument('-j',type=int,default=1);ap.add_argument('-n',type=int,default=25);ap.add_argument('--all',action='store_true');ap.add_argument('--json');ap.add_argument('--trace',help='case name[@speed], first plant only')
    a=ap.parse_args();pl=a.p.split(',') if a.p!='all' else list(PARAMS);C=cases()
    if a.trace:
        nm,_,k=a.trace.partition('@')
        for s in(a.law,a.base):
            for c in C:
                if c[0]==nm and (not k or abs(c[1]-float(k))<.01): print('==',s,pl[0],c[0],c[1]);fly(PARAMS[pl[0]],s,c,.25)
        return
    R=run([a.law,a.base],pl,a.j);rows=[]
    for af,s,i in R:
        if s!=a.law: continue
        x,b=R[af,s,i],R[af,a.base,i];rows.append((*judge(x,b),af,C[i],x,b))
    rows.sort(key=lambda r:-r[0]);bad=[r for r in rows if r[1]]
    print('%s vs %s: %d cases, %d flagged. Columns: LAW/BASE. osc = bank half-amplitude last 5 s (deg); lag = mean off last 3 s; n = true body-normal load factor'%(a.law,a.base,len(rows),len(bad)))
    print('%-5s %-12s %-14s %-4s '%('score','plant','case','V/Vc')+' '.join('%-11s'%k for k,_ in KEYS)+'why')
    for sc,w,af,c,x,b in (rows if a.all else bad[:a.n]): print('%5.1f %-12s %-14s %-4s '%(sc,af,c[0],c[1])+' '.join('%-11s'%(f%x[k]+'/'+(f%b[k]).strip()) for k,f in KEYS)+','.join(w))
    med=lambda v:sorted(v)[len(v)//2] if v else 0
    print('\nper plant: median and p90 t2 over still-marker cases, total stalled s, max osc, roll+pitch reversals, never-2deg, flagged')
    for af in pl:
        o=[]
        for s in(a.law,a.base):
            v=[R[k] for k in R if k[0]==af and k[1]==s];q=sorted(z['t2'] for z in v if z['tag']!='drag');o.append('%s: t2 %.1f / %.1f stall %.0f osc %.1f rev %d miss %d'%(s,med(q),q[int(.9*len(q))],sum(z['stall'] for z in v),max(z['osc'] for z in v),sum(z['revR']+z['revP'] for z in v),sum(not z['hit'] for z in v if z['tag']!='drag')))
        print('%-12s '%af+' | '.join(o)+' | flagged %d'%sum(1 for r in bad if r[2]==af))
    print('\nflag counts:',{t:sum(t in r[1] for r in bad) for t in sorted({t for r in bad for t in r[1]})})
    if a.json: json.dump([dict(plant=r[2],case=r[3][0],speed=r[3][1],score=r[0],why=r[1],law=r[4],base=r[5]) for r in rows],open(a.json,'w'),indent=1)
if __name__=='__main__': main()
