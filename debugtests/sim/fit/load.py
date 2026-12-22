"""Archived captures -> per-leg rows with reconstructed attitude. Never opens captures.db."""
import csv,glob,json,math,os,re
HERE=os.path.dirname(os.path.abspath(__file__)).replace('\\','/')
ARCH=os.environ.get('WTM_ARCHIVE',HERE+'/../../archive')+'/'     # git-ignored: point it at the main checkout from a worktree
CARDS=HERE+'/../../../cards/'
D2R=math.pi/180
NUM='t off azErr elevErr phi bank tBankE outP outR outY pitchRate yawRate rollRate spd aoa g fbwTgtPR fbwPR pEff aoaGU aoaGD aoaRec qSched airDensity velX velY velZ tSeg bSup bWt pErrTerm coordPull iPitch iYaw yawAssistW yawWeak'.split()
def cfg(hdr):
    d={}
    for l in hdr:
        if l.startswith('# config'):
            for k,v in re.findall(r'(\w+)=(\S+)',l):
                try:d[k]=float(v)
                except ValueError:d[k]=v
    return d
def files(run,af,card=''):
    return sorted(glob.glob(ARCH+run+'-2026*/mouseaim-rec-*-%s-??-%s*.csv'%(af,card)))
def card_of(path):
    m=re.search(r'-\d\d-(.+)-2026\d+-\d+\.csv$',path);return m.group(1)
_cards={}
def geom(name):
    if name not in _cards:
        d=json.load(open(CARDS+name+'.json',encoding='utf8'));_cards[name]={s['tag']:(s.get('az',0.),s.get('el',0.),s) for s in d['segments']}
    return _cards[name]
def dirv(az,el): return (math.sin(az*D2R)*math.cos(el*D2R),math.sin(el*D2R),math.cos(az*D2R)*math.cos(el*D2R))
def read(path):
    """-> (config dict, {segTag:[rows]}); each row has world axes f,u,r (nose az relative to entry heading), unit velocity v, alpha, beta (deg, nose right of v)"""
    hdr=[];body=[]
    with open(path,encoding='utf8') as fh:
        for l in fh: (hdr if l[0]=='#' else body).append(l)
    c=cfg(hdr);g=geom(card_of(path));segs={};az0=None
    for r in csv.DictReader(body):
        try: x={k:float(r[k]) for k in NUM if k in r}
        except (ValueError,TypeError): continue
        if az0 is None: az0=math.degrees(math.atan2(x['velX'],x['velZ']))
        if r['segTag'] not in g: continue
        a,e,sg=g[r['segTag']]
        if sg.get('trackAz'): k=min(int(x['tSeg']/sg.get('step',.02)),len(sg['trackAz'])-1);a=sg['trackAz'][k];e=sg['trackEl'][k]
        naz=a-x['azErr'];nel=e-x['elevErr'];b=x['bank']*D2R
        f=dirv(naz,nel);rh=(math.cos(naz*D2R),0.,-math.sin(naz*D2R));uh=cross(f,rh)
        cb,sb=math.cos(b),math.sin(b)
        if abs(x['bank'])>88: pass
        x['f']=f;x['r']=tuple(cb*rh[i]-sb*uh[i] for i in range(3));x['u']=tuple(cb*uh[i]+sb*rh[i] for i in range(3))
        h=math.atan2(x['velX'],x['velZ'])-az0*D2R;hv=math.hypot(x['velX'],x['velZ']);V=math.hypot(hv,x['velY'])
        x['v']=(math.sin(h)*hv/V,x['velY']/V,math.cos(h)*hv/V);x['V']=V
        vf,vr,vu=(sum(p*q for p,q in zip(x['v'],x[k])) for k in 'fru')
        x['al']=math.degrees(math.atan2(-vu,vf));x['be']=math.degrees(math.atan2(-vr,vf));x['aim']=(a,e);x['seg']=r['segTag']
        segs.setdefault(r['segTag'],[]).append(x)
    return c,segs
def cross(a,b):return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
if __name__=='__main__':
    f=files('R98','Fighter1','e15-coord-lift-28')[1];c,s=read(f);print(c)
    for k,rows in s.items():
        for x in rows[5:60:9]: print(k,'%.2f aoa %.2f al %.2f be %.2f bank %.1f g %.2f r %s y %.3f'%(x['tSeg'],x['aoa'],x['al'],x['be'],x['bank'],x['g'],x['rollRate'],x['yawRate']))
    for R in('R66','R78','R96'):
        print(R,[(int(read(p)[0].get('arm',-9)),read(p)[0]['belowSup'],read(p)[0].get('bsGate')) for p in files(R,'Fighter1')])
    print([(c['arm'],c['pullLift']) for c in (read(p)[0] for p in files('R98','Fighter1','e15-coord-lift-28'))])
