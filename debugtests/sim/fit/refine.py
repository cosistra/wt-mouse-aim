"""Output-error refinement: replay the RECORDED stick through FBW+servo+moment equations per axis (recorded alpha/beta), match rates over whole legs.
Coordinate/pattern search, shipped-law captures only. params_raw.json -> ../params.json (other airframes kept)"""
import json,math,sys,random
from multiprocessing import Pool
import os;SIM=os.path.dirname(os.path.dirname(os.path.abspath(__file__)));sys.path.append(SIM)
from load import *
from plantsim import Plant,cl,DT
import fitplant
def legs(af,cap=9.,nf=4):
    S=fitplant.train_segs(af);S=S[:5*nf];out=[]   # R96 first
    for rows in S:
        rows=[x for x in rows if .05<x['tSeg']<cap]
        T=rows[0]['t'];grid=[]
        for a,b in zip(rows,rows[1:]):
            n=max(1,round((b['t']-a['t'])/DT))
            for k in range(n):
                w=(k+1)/n;I=lambda c:a[c]+(b[c]-a[c])*w
                V=I('V');rho=I('airDensity')
                grid.append((rho*V*V/1e4,rho*V/100,V,I('outP'),I('outR'),I('outY'),-I('fbwTgtPR'),I('al'),I('be'),I('pitchRate'),I('rollRate'),I('yawRate'),k==n-1))
        out.append(grid)
    return out
def legs_hs(af):
    S=[x[2:] for x in read(files('R67',af,'slew-r06-hs')[1])[1].values() if len(x)>40];S=[[x for x in r if abs(x['be'])<8] for r in S]
    old=fitplant.train_segs;fitplant.train_segs=lambda a:S;L=legs(af,cap=20);fitplant.train_segs=old;return L*3
def cost(P,L,ax):
    E=0;N=0;Vc2=P['Vc']**2*1.225
    for g in L:
        Q,rv,V,oP,oR,oY,tg,al,be,q,p,r,_=g[0]
        d=adj=ep=trim=0.
        if ax=='pit':
            k=P['pit'];adj=d=cl(-(Q*(k[1]*al+k[4])+rv*k[2]*q)/(Q*k[0]),-1,1);ep=cl(tg-q,-.25,.25)
        elif ax=='roll': k=P['roll'];d=cl(-(rv*k[2]*p+Q*k[1]*be)/(Q*k[0]),-1,1)
        x={'pit':q,'roll':p,'yaw':r}[ax]
        for Q,rv,V,oP,oR,oY,tg,al,be,q,p,r,m in g:
            qr=Q*1e4/Vc2;rm=1/max(qr,1.)
            if ax=='pit':
                adj,ep,d=Plant.fbwPitch(P,tg,rm,x,adj,ep,d,DT);x+=DT*Plant.dPit(P,Q,rv,d,x,p,r,al);y=q
            elif ax=='roll':
                trim,d=Plant.fbwRoll(P,oR,qr,rm,x,q,trim,d,DT);x+=DT*Plant.dRoll(P,Q,rv,d,x,r,al,be);y=p
            else:
                c=cl(P['yT']*rm*(oY-x),-1,1);s=P['sr_yaw']*DT;d+=cl(c-d,-s,s);x+=DT*Plant.dYaw(P,Q,rv,d,p,q,x,be);y=r
            if x!=x or abs(x)>50: return 1e9
            if m: E+=min((x-y)**2,1.);N+=1
    return E/N
def refine(af):
    P=json.load(open('params_raw.json'))[af];L=legs(af);rep={}
    if af in('Fighter1','SmallFighter1'): L+=legs_hs(af)   # 2.2 Vc reversal train (R67, one shipped capture) pins the speed scaling
    scale=dict(pit=[1,.05,.5,.5,.05],roll=[1,.02,.5,.5,.005,.005],yaw=[.2,.02,.2,.03,.3,.003])
    for ax in('roll','yaw','pit'):
        if ax=='pit': P['pit']=[max(2.,abs(P['pit'][0])),-.05,-1.,0.,0.];P['sr_pit']=2.
        if ax=='roll' and P['sr_roll']>5: P['sr_roll']=5.
        if ax=='roll': P['roll'][2]=min(P['roll'][2],-.2)
        if ax=='yaw': P['yaw'][1]=min(P['yaw'][1],-.01);P['yaw'][2]=min(P['yaw'][2],-.1)
        v=P[ax]+[math.log(P['sr_'+ax])];st=[max(.3*abs(a),b*.3) for a,b in zip(P[ax],scale[ax])]+[.5]
        def ev(v):
            Z=dict(P);Z[ax]=v[:-1];Z['sr_'+ax]=math.exp(cl(v[-1],-1.5,4))
            if v[0]<=0: return 1e9
            if ax=='pit' and (v[1]>-.005 or v[2]>-.05 or v[-1]<math.log(1.5) or abs(v[3])>1.5): return 1e9   # statically stable, damped: unconstrained fits went unstable outside the flown alpha range
            if ax=='roll' and v[2]>-.05 or ax=='yaw' and (v[1]>-.002 or v[2]>-.01): return 1e9
            return cost(Z,L,ax)
        b=ev(v);c0=b
        for it in range(14):
            for i in range(len(v)):
                for sg in(1,-1):
                    w=list(v);w[i]+=sg*st[i];c=ev(w)
                    if c<b: b,v=c,w;st[i]*=1.6;break
                else: st[i]*=.5
        P[ax]=v[:-1];P['sr_'+ax]=math.exp(cl(v[-1],-1.5,4));rep[ax]=(round(c0**.5,4),round(b**.5,4))
    P['rmsRate']=rep;return af,P
if __name__=='__main__':
    n=int(sys.argv[1]) if len(sys.argv)>1 else 1;afs=sys.argv[2:] or fitplant.AFS
    try: out=json.load(open(SIM+'/params.json'))
    except Exception: out={}
    it=map(refine,afs) if n==1 else Pool(n).imap_unordered(refine,afs)
    for af,P in it:
        out[af]=P;json.dump(out,open(SIM+'/params.json','w',newline='\n'),indent=1)
        print(af,P['rmsRate'],{k:[round(x,3) for x in P[k]] if isinstance(P[k],list) else round(P[k],2) for k in('roll','sr_roll','yaw','sr_yaw','pit','sr_pit')},flush=True)
