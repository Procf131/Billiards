"""Finds the poses of the bridge hand and writes them into the code.

    python Tools/hand_poses.py            needs Python with numpy, takes about two minutes

The hand is a skeleton with fixed bones (KN, LEN, CMC, TL). For every pose in POSES the solver looks for joint angles at
which the fingertips stand on the table and the cue lies on the hand; cost() says what counts as good. It writes
HandPose.cs (the model, then run Billiards > Rebuild Art) and HandShape.cs (the same bones for finding a free place).

World of a hand, in metres: x right of the cue, y up, z towards the cue ball. The cue lies along z at height H. For the
steep poses it comes down along CUE. The hand in the air is solved as if it lay flat and then turned over (TURN).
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
# The hand in the air: palm up, fingers to the right and a little forward, thumb towards the ball. Rows: where the x, y and z of the flat hand go.
ACROSS=20*D; TURN=np.array([[-np.sin(ACROSS),0,np.cos(ACROSS)],[0,-1,0],[np.cos(ACROSS),0,np.sin(ACROSS)]]); LIFT=.13
def slope(deg): return np.array([0,-np.sin(deg*D),np.cos(deg*D)])
CUE={'Steep':slope(46),'Air':slope(75)@TURN}; LINE=slope(0)
def cued(a,b,H):   # how close a bone comes to the middle of the cue
    s=np.linspace(0,1,9); P=a+np.outer(s,b-a)-np.array([0,H,0]); return np.linalg.norm(P-np.outer(P@LINE,LINE),axis=1).min()
# dirs: where the fingers point on the table, index to little, in degrees from the cue (left = minus). reach: from knuckle to
# tip on the table. bend: in the middle joints. yaw: where the hand comes from. Measured on players with a hand tracker:
# fingers nearly parallel to the cue, hardly bent, only the little one stands off.
# knuckles: their height. Low ones matter most: the player looks along the table, and high knuckles hide the fingers.
POSES={
 'Open':    dict(H=.040,wy=.0225,knuckles=.029,yaw=10,dirs=(4,-2,-10,-25),reach=(.083,.092,.087,.067),bend=12,touch=(0,1,2,3)),
 'HighOpen':dict(H=.055,wy=.036,knuckles=.048,yaw=10,dirs=(4,-2,-10,-25),reach=(.070,.079,.074,.056),bend=20,touch=(0,1,2,3)),
 # Measured on jump shots and masses by Dr. Dave: the fingers stand nearly straight, spread, and bend in the knuckles by about 40
 # degrees. The cue runs down beside the index finger, and the thumb sticks out on its other side without holding it up.
 'Steep':   dict(H=.101,wy=.138,knuckles=None,yaw=24,dirs=(None,)*4,fan=(8,-3,-15,-28),bend=17,touch=(0,1,2,3)),
 # Measured on masses by Florian Kohler: an open, level hand with the palm up, the cue between thumb and index finger.
 'Air':     dict(H=.060,wy=.058,knuckles=None,yaw=0,dirs=(None,)*4,fan=(5,1,-4,-10),bend=14,touch=()),
 'Closed':  dict(H=.036,wy=.0225,knuckles=.031,yaw=34,dirs=(None,2,-6,-20),reach=(None,.090,.085,.066),bend=14,touch=(1,2,3)),
 'Rail':    dict(H=.026,wy=.0225,knuckles=.029,yaw=26,dirs=(None,8,0,-18),reach=(None,.091,.086,.066),bend=12,touch=(0,1,2,3))}
def cost(p,name):
    global LINE
    LINE=CUE.get(name,slope(0))
    c=POSES[name]; H=c['H']; F,T,R=fk(p); e=0
    hinge=lambda v:max(0,v)**2
    for i in range(4):
        sp,a,b,d=p[6+4*i:10+4*i]; tip=F[i][3]; loop=i==0 and name in('Closed','Rail')
        if i in c['touch']: e+=((tip[1]-RF[i]*.85)*400)**2
        for k in range(4): e+=hinge((RF[i]*.9-F[i][k][1])*600)
        # What a real joint can do: 20 degrees to the side with ease, more only for the little finger; the end joint follows the middle one.
        e+=.3*(sp/(12*D))**2+hinge((abs(sp)-(24 if i<3 else 32)*D)/(4*D))+hinge((-20*D-a)/(5*D))+hinge((a-85*D)/(5*D))+hinge((3*D-b)/(3*D))+hinge((b-100*D)/(4*D))+1.5*((d-.6*b)/(10*D))**2+hinge(-d/(2*D))
        if c['dirs'][i] is not None:
            v=tip-F[i][0]; e+=((np.arctan2(v[0],v[2])/D-c['dirs'][i])/4)**2+((np.hypot(v[0],v[2])-c['reach'][i])/.005)**2+(((b-c['bend']*D)/(7*D))**2 if c['bend'] else 0)
        for k in range(3): e+=hinge((RF[i]+RC-cued(F[i][k],F[i][k+1],H))*900)
    if 'fan' in c:
        for i in range(4): e+=((p[6+4*i]/D-c['fan'][i])/3)**2+((p[8+4*i]/D-c['bend'])/5)**2+((p[7+4*i]/D-(38 if name=='Steep' else 6))/8)**2
        for i in range(3): e+=((p[7+4*i]-p[11+4*i])/(6*D))**2   # neighbours bend alike
        e+=(p[24]/(15*D))**2
    for i in range(4): e+=hinge((.0125+RC-cued(p[:3]*.6+F[i][0]*.4,F[i][0],H))*700)+hinge((.023+RC-cued(p[:3],p[:3]*.5+F[i][0]*.5,H))*500)
    if c['knuckles']:
        for i in range(1,4): e+=((F[i][0][1]-c['knuckles']+.002*(i-1))/.003)**2
    if name!='Air': back=p[:3]+np.array([-.065,.057,-.19]); e+=hinge((.036+RC-cued(p[:3],back,H))*500)
    for i in range(3):
        for k in range(3):
            for m in range(3): e+=hinge((RF[i]+RF[i+1]+.0005-segd(F[i][k],F[i][k+1],F[i+1][m],F[i+1][m+1]))*500)
    for k in range(3):
        e+=hinge((RT+RC-cued(T[k],T[k+1],H))*900)+hinge((RT*.9-T[k+1][1])*600)
        for m in range(3): e+=hinge((RT+RF[0]-.002-segd(T[k],T[k+1],F[0][m],F[0][m+1]))*500)
        for i in(1,2):
            for m in range(3): e+=hinge((RT+RF[i]-segd(T[k],T[k+1],F[i][m],F[i][m+1]))*500)
    t=p[22:27]; e+=.3*((t[0]-35*D)/(25*D))**2+.3*((t[1]+5*D)/(25*D))**2+.2*(t[2]/(30*D))**2+hinge((abs(t[3])-45*D)/(5*D))+hinge((abs(t[4])-55*D)/(5*D))
    e+=((p[1]-c['wy'])*(150 if name!='Steep' else 60))**2+.3*(p[5]/(14*D))**2+hinge((p[4]-50*D)/(5*D))+hinge((-45*D-p[4])/(5*D))+((p[3]-c['yaw']*D)/(7*D))**2
    if name in CUE:
        # The cue touches the side of the index finger near the knuckle and the thumb near its root. The end of the thumb leads away from it.
        end=T[3]-np.array([0,H,0]); away=end-(end@LINE)*LINE; thumb=T[3]-T[2]; side=F[0][1]-np.array([0,H,0]); side=side-(side@LINE)*LINE
        e+=((cued(F[0][0],F[0][1],H)-RF[0]-RC)*700)**2+((cued(T[1],T[2],H)-RT-RC)*700)**2+hinge(((.046 if name=='Steep' else .036)-np.linalg.norm(away))*400)+((t[3]/D+12)/8)**2+((t[4]/D+16)/8)**2
        e+=hinge((away@side/(np.linalg.norm(away)*np.linalg.norm(side))+.5)*6)   # on the other side of the cue than the finger
        if name=='Steep':
            e+=(F[0][0][2]*60)**2+hinge((F[0][0][0]+.008)*400)+hinge((H-.012-T[3][1])*300)+hinge((.050-T[3][0])*300)+hinge((T[3][2]+.014)*300)+hinge((T[3][1]-H-.016)*300)   # the thumb points to the side, not at the ball
            e+=0+((p[4]/D+28)/6)**2
            ball=np.array([0,.0286,(H-.0286)/np.tan(50*D)])
            for f in F:
                for k in range(3): e+=hinge((.0286+RF[0]+.003-segd(f[k],f[k+1],ball,ball+1e-6))*700)
            for k in range(3): e+=hinge((.0286+RT+.002-segd(T[k],T[k+1],ball,ball+1e-6))*700)
        else: e+=(p[3]/(4*D))**2+(p[4]/(4*D))**2+(p[5]/(5*D))**2+((F[0][0][2]+.010)*200)**2
    if name in('Open','HighOpen'):
        # The cue lies between the index finger and a thumb that points forward and outwards.
        e+=((cued(F[0][0],F[0][1],H)-RF[0]-RC)*700)**2+((min(cued(T[1],T[2],H),cued(T[2],T[3],H))-RT-RC)*700)**2+hinge((F[0][0][0]+.008)*400)+(F[0][0][2]*25)**2
        e+=((T[3][0]-.028)*150)**2+((T[3][1]-H+.004)*120)**2
    if name=='Closed':
        # Tight: the index finger goes over the cue and down on the other side, its tip on the thumb, and the cue lies against all of them.
        for k in(0,1,2): e+=((cued(F[0][k],F[0][k+1],H)-RF[0]-RC)*700)**2
        e+=hinge((H+.006-F[0][1][1])*900)+hinge((F[0][1][0]+.002)*400)+hinge((.008-F[0][3][0])*600)+((np.linalg.norm(F[0][3]-T[3])-RF[0]-RT+.003)*500)**2
        e+=((cued(T[1],T[2],H)-RT-RC)*500)**2+((cued(T[2],T[3],H)-RT-RC)*500)**2+hinge((.010-T[3][0])*400)+hinge((F[0][3][1]-H)*300)+hinge((-.030-F[0][0][0])*600)+hinge((cued(F[1][0],F[1][1],H)-RF[1]-RC-.006)*400)+(F[0][0][2]*20)**2
    if name=='Rail':
        e+=((F[0][3][0]-.017)*300)**2+hinge((H+RF[0]+RC-F[0][2][1]-.002)*300)+((cued(F[1][0],F[1][1],H)-RF[1]-RC-.002)*300)**2+hinge((T[3][0]+RT+RC)*400)+((T[3][1]-RT*.9)*200)**2+(F[0][0][2]*20)**2+hinge((F[0][0][0]+.019)*600)
    return e
def start(name):
    c=POSES[name]; p=np.zeros(27); p[:3]=(-.03-.0009*c['yaw'],c['wy'],-.09); p[3]=c['yaw']*D; p[4]=3*D
    for i in range(4): p[6+4*i:10+4*i]=(-6*D*i,18*D,(c['bend'] or 30)*D,(c['bend'] or 30)*.6*D)
    if name=='Steep': p[4]=-25*D; p[7]=p[11]=p[15]=p[19]=36*D
    if name=='Air': p[:5]=(-.040,c['wy'],-.095,0,0)
    if name in('Closed','Rail'): p[6:10]=(12*D,-8*D,75*D,45*D)
    p[22:27]=(35*D,-10*D,0,-10*D,-10*D); return p
def solve(name,seed,evals=34000):   # CMA-ES
    r=np.random.default_rng(seed); n=27; sc=np.r_[.012*np.ones(3),.25*np.ones(24)]; m=np.zeros(n); x0=start(name); sig=.5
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

NAMES=('Open','HighOpen','Closed','Rail','Steep','Air')
SEEDS=(1,2)
ARM={'Steep':' Arm = new Vector3(-0.35f, 0.21f, -0.24f),','Air':' Arm = new Vector3(-0.4f, -0.02f, -0.2f),'}   # for a steep cue it comes in from the side
NOTES={'Open':'Low and flat: the cue lies between the thumb and the knuckle of the index finger.','HighOpen':'Up on the fingertips, for hitting high or over a ball.','Closed':'The index finger loops over the cue and meets the thumb.','Rail':'Flat on the wooden rail. The index finger lies over the cue and holds it.','Steep':'The high bridge for a steep cue: it stands on four nearly straight fingers, and the cue runs down beside the thumb.','Air':'For a cue that comes almost straight down: an open hand with the palm up that hangs over the table.'}
def num(x):
    t=('%.4f'%x).rstrip('0').rstrip('.'); return '0' if t in('-0','') else t
def vec(t): return 'new Vector3('+', '.join(num(x)+'f' for x in t)+')'
def pose_code(n,p):
    F,T,_=fk(p); arm='\n           '+ARM[n] if n in ARM else ''
    if n=='Air': arm+=f'\n            Turn = Quaternion.LookRotation({vec(TURN[:,2])}, {vec(TURN[:,1])}),\n            Lift = {num(LIFT)}f,'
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
    F,T,_=fk(p); W=p[:3]; H=POSES[n]['H']
    if n=='Air': turned=lambda v:(v-[0,H,0])@TURN.T+[0,H+LIFT,0]; F=[turned(f) for f in F]; T=turned(T); W=turned(W); H+=LIFT
    rods=[(f[k],f[k+1],RF[i]) for i,f in enumerate(F) for k in range(3)]+[(T[k],T[k+1],.0095) for k in range(3)]+[(W,F[i][0],.0165) for i in (0,3)]
    tips=', '.join(vec(F[i][3]) for i in range(4) if not (n=='Closed' and i==0)) if n!='Air' else ''; lines=',\n'.join(f'                    new Rod({vec(a)}, {vec(b)}, {num(r)}f)' for a,b,r in rods)
    return f"""            new HandShape
            {{
                CueHeight = {num(H)}f,
                Tips = new{'[]' if tips else ' Vector3[0]'}{f' {{ {tips} }}' if tips else ''},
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
