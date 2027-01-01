"""Finds the poses of the bridge hand and writes them into the code.

    python Tools/hand_poses.py            needs Python with numpy, takes about two minutes

The hand is a skeleton with fixed bones (KN, LEN, CMC, TL). For every pose in POSES the solver looks for joint angles at
which the fingertips stand on the table and the cue lies on the hand; cost() says what counts as good. It writes
HandPose.cs (the model, then run Billiards > Rebuild Art) and HandShape.cs (the same bones for finding a free place).

World of a hand, in metres: x right of the cue, y up, z towards the cue ball. The cue lies along z at height H.
"""
import argparse, os
from concurrent.futures import ProcessPoolExecutor
import numpy as np
D=np.pi/180
KN=np.array([[.025,.003,.090],[.004,.005,.094],[-.016,.003,.088],[-.034,-.002,.078]])       # knuckles in the palm
LEN=np.array([[.043,.025,.021],[.047,.029,.022],[.043,.027,.022],[.033,.020,.019]])          # finger bones
CMC=np.array([.020,-.010,.026]); TL=np.array([.044,.033,.027])                              # thumb
RF=np.array([.0083,.0083,.0080,.0072]); RT=.0092; RC=.0066
def rx(a): c,s=np.cos(a),np.sin(a); return np.array([[1,0,0],[0,c,-s],[0,s,c]])
def ry(a): c,s=np.cos(a),np.sin(a); return np.array([[c,0,s],[0,1,0],[-s,0,c]])
def rz(a): c,s=np.cos(a),np.sin(a); return np.array([[c,-s,0],[s,c,0],[0,0,1]])
def fk(p):
    W=p[:3]; R=ry(p[3])@rx(-p[4])@rz(p[5]); out=[]
    for i in range(4):
        sp,a,b,c=p[6+4*i:10+4*i]; B=R@ry(sp)@rx(a); q=[W+R@KN[i]]
        for L,t in zip(LEN[i],(0,b,c)): B=B@rx(t); q.append(q[-1]+B@np.array([0,0,L]))
        out.append(np.array(q))
    t=p[22:27]; B=R@ry(t[0])@rx(t[1])@rz(t[2]); q=[W+R@CMC]
    for L,a in zip(TL,(0,t[3],t[4])): B=B@ry(a); q.append(q[-1]+B@np.array([0,0,L]))
    return out,np.array(q),R
def segd(a,b,c,d):
    s=np.linspace(0,1,7); P=a+np.outer(s,b-a); Q=c+np.outer(s,d-c); return np.sqrt(((P[:,None]-Q[None])**2).sum(2)).min()
def cued(a,b,H):
    s=np.linspace(0,1,9); P=a+np.outer(s,b-a); return np.hypot(P[:,0],P[:,1]-H).min()
POSES={ # cue height, wrist height, touching fingers, wished spread of directions in degrees from straight ahead (left = minus)
 'Open':dict(H=.041,wy=.029,dirs=(-6,-22,-38,-54),touch=(0,1,2,3)), 'HighOpen':dict(H=.057,wy=.055,dirs=(-6,-22,-38,-54),touch=(0,1,2,3)),
 'Steep':dict(H=.090,wy=.102,dirs=(-8,-22,-36,-52),touch=(0,1,2,3)),
 'Closed':dict(H=.047,wy=.032,dirs=(None,-16,-34,-52),touch=(1,2,3)), 'Rail':dict(H=.026,wy=.033,dirs=(None,-8,-24,-42),touch=(0,1,2,3))}
def cost(p,name):
    c=POSES[name]; H=c['H']; F,T,R=fk(p); e=0
    hinge=lambda v:max(0,v)**2
    for i in range(4):
        sp,a,b,d=p[6+4*i:10+4*i]; tip=F[i][3]
        if i in c['touch']: e+=((tip[1]-RF[i]*.85)*400)**2
        for k in range(4): e+=hinge((RF[i]*.9-F[i][k][1])*600)
        e+=.15*(sp/(14*D))**2+hinge((-5*D-a)/(4*D))+hinge((a-85*D)/(5*D))+hinge((2*D-b)/(3*D))+hinge((b-105*D)/(4*D))+.8*((d-.55*b)/(14*D))**2+hinge((-d)/(2*D))
        if c['dirs'][i] is not None:
            v=tip-F[i][0]; e+=((np.arctan2(v[0],v[2])/D-c['dirs'][i])/5)**2
        for k in range(3): e+=hinge((RF[i]+RC-cued(F[i][k],F[i][k+1],H))*900)
    for i in range(3):
        for k in range(3):
            for m in range(3): e+=hinge((RF[i]+RF[i+1]-.001-segd(F[i][k],F[i][k+1],F[i+1][m],F[i+1][m+1]))*500)
    for i in range(4): e+=hinge((.0125+RC-cued(p[:3]*.6+F[i][0]*.4,F[i][0],H))*700)+hinge((.023+RC-cued(p[:3],p[:3]*.5+F[i][0]*.5,H))*500)
    back=p[:3]+np.array([-.065,.057,-.19]); e+=hinge((.036+RC-cued(p[:3],back,H))*500)
    for k in range(3):
        e+=hinge((RT+RC-cued(T[k],T[k+1],H))*900)+hinge((RT*.9-T[k+1][1])*600)
        for m in range(3): e+=hinge((RT+RF[0]-.002-segd(T[k],T[k+1],F[0][m],F[0][m+1]))*500)
    t=p[22:27]; e+=.3*((t[0]-35*D)/(25*D))**2+.3*((t[1]+5*D)/(25*D))**2+.2*(t[2]/(30*D))**2+hinge((abs(t[3])-45*D)/(5*D))+hinge((abs(t[4])-55*D)/(5*D))
    reach={'Open':(.076,.084,.078,.061),'HighOpen':(.056,.064,.060,.048),'Steep':(.036,.042,.040,.030),'Closed':(None,.082,.077,.061),'Rail':(None,.084,.080,.062)}[name]
    for i in range(4):
        if reach[i] is not None: d=F[i][3]-F[i][0]; e+=((np.hypot(d[0],d[2])-reach[i])/.004)**2+hinge((p[8+4*i]-50*D)/(6*D))+.3*((p[9+4*i]-15*D)/(12*D))**2
    e+=((p[1]-c['wy'])*150)**2+.2*(p[5]/(12*D))**2+hinge((p[4]-50*D)/(5*D))+hinge((-45*D-p[4])/(5*D))+.4*((p[3]-22*D)/(12*D))**2
    if name in('Open','HighOpen','Steep'):
        e+=((cued(F[0][0],F[0][1],H)-RF[0]-RC)*700)**2+((cued(T[2],T[3],H)-RT-RC)*700)**2+hinge((F[0][1][0]+.008)*400)+hinge((.008-T[3][0])*400)+((T[3][1]-H-.004)*150)**2+(F[0][0][2]*25)**2
    if name=='Closed':
        for k in(1,2): e+=((cued(F[0][k],F[0][k+1],H)-RF[0]-RC)*700)**2
        e+=hinge((H+.010-F[0][1][1])*900)+hinge((H+RC+RF[0]-F[0][2][1]-.003)*900)+hinge((F[0][1][0]+.006)*400)+hinge((.006-F[0][3][0])*400)+((np.linalg.norm(F[0][3]-T[3])-RF[0]-RT+.003)*500)**2+((cued(T[2],T[3],H)-RT-RC)*400)**2+hinge((.004-T[3][0])*400)+hinge((F[0][3][1]-H-.004)*300)+(F[0][0][2]*20)**2
    if name in('Rail','Closed'): e+=hinge((F[0][0][0]+.019)*600)+hinge((p[0]+.050)*400)
    if name=='Rail':
        e+=((F[0][3][0]-.017)*300)**2+hinge((H+RF[0]+RC-F[0][2][1]-.002)*300)+((F[1][2][0]+RF[1]+RC)*200)**2+hinge((T[3][0]+RT+RC)*400)+((T[3][1]-RT*.9)*200)**2+(F[0][0][2]*20)**2
    return e
def start(name):
    c=POSES[name]; p=np.zeros(27); p[:3]=(-.045,c['wy'],-.09); p[3]=22*D; p[4]=3*D
    for i in range(4): p[6+4*i:10+4*i]=(-15*D*i/2,20*D,25*D,15*D)
    if name=='Steep': p[4]=-25*D; p[7]=p[11]=p[15]=p[19]=35*D
    if name in('Closed','Rail'): p[6:10]=(10*D,-5*D,80*D,50*D)
    if name=='Closed': p[:3]=(-.057,.035,-.089); p[5]=20*D; p[7:10]=(-5*D,54*D,32*D); p[11:14]=(14*D,25*D,14*D); p[15:18]=(1*D,32*D,17*D); p[19:22]=(-5*D,31*D,16*D)
    p[22:27]=(35*D,-10*D,0,-10*D,-10*D); return p
def solve(name,seed,evals=36000):   # CMA-ES
    r=np.random.default_rng(seed); n=27; sc=np.r_[.012*np.ones(3),.25*np.ones(24)]; m=np.zeros(n); x0=start(name); sig=.25 if name=='Closed' else .6
    lam=18; mu=9; w=np.log(mu+.5)-np.log(np.arange(1,mu+1)); w/=w.sum(); me=1/(w**2).sum()
    cs=(me+2)/(n+me+5); ds=1+cs+2*max(0,np.sqrt((me-1)/(n+1))-1); cc=(4+me/n)/(n+4+2*me/n); c1=2/((n+1.3)**2+me); cm=min(1-c1,2*(me-2+1/me)/((n+2)**2+me)); chi=np.sqrt(n)*(1-1/(4*n)+1/(21*n*n))
    C=np.eye(n); ps=np.zeros(n); pc=np.zeros(n); B=np.eye(n); dd=np.ones(n); best=(1e99,None); k=0
    while k<evals and sig>1e-5:
        if (k//lam)%6==0: C=(C+C.T)/2; ev,B=np.linalg.eigh(C); dd=np.sqrt(np.maximum(ev,1e-14))
        Y=(r.normal(size=(lam,n))*dd)@B.T; X=m+sig*Y; f=np.array([cost(x0+sc*x,name) for x in X]); k+=lam; o=np.argsort(f)
        if f[o[0]]<best[0]: best=(f[o[0]],x0+sc*X[o[0]])
        y=w@Y[o[:mu]]; m=m+sig*y; ps=(1-cs)*ps+np.sqrt(cs*(2-cs)*me)*(B@((B.T@y)/dd)); hs=np.linalg.norm(ps)/np.sqrt(1-(1-cs)**(2*k/lam))<(1.4+2/(n+1))*chi
        pc=(1-cc)*pc+hs*np.sqrt(cc*(2-cc)*me)*y; C=(1-c1-cm)*C+c1*np.outer(pc,pc)+cm*(Y[o[:mu]].T*w)@Y[o[:mu]]; sig*=np.exp(cs/ds*(np.linalg.norm(ps)/chi-1))
    return best

NAMES=('Open','HighOpen','Closed','Rail','Steep')
SEEDS=(1,2,3)
ARM={'Steep':' Arm = new Vector3(-0.38f, 0.17f, -0.24f),'}   # for a steep cue it comes in from the side
NOTES={'Open':'Low and flat: the cue lies between the thumb and the knuckle of the index finger.','HighOpen':'Up on the fingertips, for hitting high or over a ball.','Closed':'The index finger loops over the cue and meets the thumb.','Rail':'Flat on the wooden rail. The index finger lies over the cue and holds it.','Steep':'The high bridge for a steep cue: the hand stands on four fingertips with the palm up in the air.'}
def num(x):
    t=('%.4f'%x).rstrip('0').rstrip('.'); return '0' if t in('-0','') else t
def vec(t): return 'new Vector3('+', '.join(num(x)+'f' for x in t)+')'
def pose_code(n,p):
    F,T,_=fk(p); arm='\n           '+ARM[n] if n in ARM else ''
    fingers=',\n'.join('                new[] { '+', '.join(vec(x) for x in f)+' }' for f in F)
    return f"""        /// <summary>{NOTES[n]}</summary>
        public static readonly HandPose {n} = new HandPose
        {{
            CueHeight = {num(POSES[n]['H'])}f,
            Wrist = {vec(p[:3])},{arm}
            Thumb = new[] {{ {', '.join(vec(x) for x in T)} }},
            Fingers = new[]
            {{
{fingers}
            }}
        }};
"""
def shape_code(n,p):
    F,T,_=fk(p); W=p[:3]
    rods=[(f[k],f[k+1],RF[i]) for i,f in enumerate(F) for k in range(3)]+[(T[k],T[k+1],.0095) for k in range(3)]+[(W,F[i][0],.0165) for i in (0,3)]
    tips=', '.join(vec(F[i][3]) for i in range(4) if not (n=='Closed' and i==0)); lines=',\n'.join(f'                    new Rod({vec(a)}, {vec(b)}, {num(r)}f)' for a,b,r in rods)
    return f"""            new HandShape
            {{
                CueHeight = {num(POSES[n]['H'])}f,
                Tips = new[] {{ {tips} }},
                Wrist = {vec(W)},{ARM.get(n,'')}
                Rods = new[]
                {{
{lines}
                }}
            }}"""
def rewrite(path,start,body):
    with open(path,encoding='utf-8-sig') as f: s=f.read()
    with open(path,'w',encoding='utf-8') as f: f.write(s[:s.index(start)]+body)
def job(a): return a[0],solve(*a)
if __name__=='__main__':
    home=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Assets','Billiards','Scripts')
    a=argparse.ArgumentParser(); a.add_argument('--scripts',default=home,help='the Scripts folder'); root=a.parse_args().scripts
    for v in('OMP_NUM_THREADS','OPENBLAS_NUM_THREADS'): os.environ[v]='1'
    best={}
    with ProcessPoolExecutor(max(1,(os.cpu_count() or 2)-2)) as pool:
        for n,(c,p) in pool.map(job,[(n,s) for n in NAMES for s in SEEDS]):
            if n not in best or c<best[n][0]: best[n]=(c,p)
    for n in NAMES: print(f'{n:9s} cost {best[n][0]:.2f}')
    rewrite(os.path.join(root,'Editor','Models','HandPose.cs'),'        /// <summary>Low and flat','\n'.join(pose_code(n,best[n][1]) for n in NAMES)+'    }\n}\n')
    rewrite(os.path.join(root,'Simulation','HandShape.cs'),'            new HandShape\n',',\n'.join(shape_code(n,best[n][1]) for n in NAMES)+'\n        };\n    }\n}\n')
