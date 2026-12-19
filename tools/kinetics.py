"""CMU ASF/AMC forward kinematics and retargeting. No raw capture files are bundled."""
import numpy as np
from scipy.spatial.transform import Rotation as R
from scipy.interpolate import CubicSpline, PchipInterpolator
from scipy.ndimage import gaussian_filter1d
from pathlib import Path
from functools import lru_cache

@lru_cache(None)
def capture(folder, trial):
    src=Path(folder)
    text=(src/(trial[:2]+'.asf')).read_text()
    groups=text.split(':bonedata')[1].split(':hierarchy')
    skeleton={}
    for group in groups[0].split('begin')[1:]:
        d={a[0]:a[1:] for line in group.splitlines() if (a:=line.split())}
        skeleton[d['name'][0]]=d
    rows={}
    for ln in (src/(trial+'.amc')).read_text().splitlines():
        a=ln.split()
        if len(a)<2 or a[0].startswith(('#',':')):continue
        rows.setdefault(a[0],[]).append(list(map(float,a[1:])))
    data={k:np.array(v) for k,v in rows.items()}
    n=len(data['root'])
    rot={'root':R.from_euler('xyz',data['root'][:,3:],degrees=True)}
    pos={'root':data['root'][:,:3]*.0254/.45}
    for line in groups[1].splitlines():
        a=line.split()
        if len(a)<2:continue
        for child in a[1:]:
            d=skeleton[child]
            axis=R.from_euler('xyz',np.array(d['axis'][:3],float),degrees=True)
            angles=np.zeros((n,3))
            for j,dof in enumerate(d.get('dof',[])):
                angles[:,'xyz'.index(dof[1])]=data[child][:,j]
            rot[child]=rot[a[0]]*axis*R.from_euler('xyz',angles,degrees=True)*axis.inv()
            pos[child]=pos[a[0]]+rot[child].apply(np.array(d['direction'],float)*float(d['length'][0])*.0254/.45)
    return {k:gaussian_filter1d(p,1.25,axis=0) for k,p in pos.items()},rot

def unit(a):
    return a/np.maximum(np.linalg.norm(a,axis=-1,keepdims=True),1e-8)

def align(a,b):
    v=np.cross(unit(a),unit(b))
    w=1+(unit(a)*unit(b)).sum(-1)
    return R.from_quat(np.column_stack((v,w)))

def step(x,a,b):
    z=np.clip((x-a)/(b-a),0,1)
    return z*z*(3-2*z)

def curve(x,*keys):
    a,b=zip(*keys)
    return PchipInterpolator(a,b)(np.clip(x,a[0],a[-1]))

def vector(zero,x=0,y=0,z=0):
    return np.column_stack((zero+x,zero+y,zero+z))

def solve(first,second,reach,pole,frame):
    # Both elbow and knee targets come from anatomical bend planes.
    n=unit(reach)
    h=unit(pole-n*(pole*n).sum(1)[:,None])
    l1=np.linalg.norm(first);l2=np.linalg.norm(second)
    d=np.clip(np.linalg.norm(reach,axis=1),abs(l2-l1)+.012,l1+l2-.002)
    x=(d*d+l1*l1-l2*l2)/(2*d)
    elbow=x[:,None]*n+np.sqrt(np.maximum(0,l1**2-x**2))[:,None]*h
    upper=align(frame.apply(first),elbow)*frame
    fore=align(upper.apply(second),n*d[:,None]-elbow)*upper
    return frame.inv()*upper, upper.inv()*fore,fore

def apply_boxing(name,t,out,names,nodes,folder):
    z=t*0;V=lambda x=0,y=0,w=0:vector(z,x,y,w)
    def e(x=0,y=0,r=0):return R.from_euler('YXZ',V(y,x,r),degrees=True)
    def pos(k):return np.array(nodes[names[k]]['translation'])
    def rot(k,q):out[names[k],'rotation']=q.as_quat()
    def offset(k,v):out[names[k],'translation']=pos(k)+v
    u=t/t[-1]
    def pulse(at,a=.13,b=.18):
        return np.where(t<at,step(t,at-a,at),1-step(t,at,at+b))
    guard=name=='Idle'
    combo=name=='MartialCombo'
    jump=name in ('SupermanPunch','FlyingKnee')
    spin=name=='SpinningBackfist'
    sweep=name=='SpinKickCombo'
    kick=name in ('FlyingKnee','Roundhouse','SpinKickCombo')
    barrage=name=='MagicBarrage'
    if barrage:
        # Lead and rear hands alternate. Reserve a longer beat for the last cross.
        beats=[.22,.33,.44,.55,.66,.77,.88,1.1]
        series=[pulse(at,.093 if i<7 else .157,.111 if i<7 else .19) for i,at in enumerate(beats)]
        leadHits=sum(series[::2]);rearHits=sum(series[1::2]);finish=series[-1]
    lead=name=='LiverStrike'
    hit={'TeleportPunch':.54,'EnhancedMagicPunch':.58,'LiverStrike':.42,'SpinningBackfist':.64,
        'SupermanPunch':.63,'FlyingKnee':.5,'Roundhouse':.56}.get(name,.52)
    bounce=np.sin(4*np.pi*u) if guard else np.sin(2*np.pi*u)*.5
    jab=step(t,.09,.222)*(1-step(t,.258,.407)) if combo else z
    cross=step(t,.353,.493)*(1-step(t,.531,.70)) if combo else z
    hook=pulse(.84,.2,.22) if combo else z
    drive=pulse(hit,.2,.23) if not guard and not combo else z
    coil=pulse(hit-.215,.25,.19) if not guard and not combo else z
    hip=-16+4*bounce
    shoulder=-22+5*bounce
    lean=8+1.8*bounce
    tilt=-3+2*bounce
    shift=.025*bounce
    drop=-.094+.021*bounce
    advance=.023*bounce
    yaw=0*z
    mocap={}
    if barrage:
        wind=pulse(.112,.112,.1)
        drive=leadHits+rearHits
        hip=-9+15*(rearHits-leadHits)+21*finish-11*wind
        shoulder=-8+35*(rearHits-leadHits)+16*finish-16*wind
        lean=8+6*drive+9*finish
        tilt=4*(leadHits-rearHits)
        shift=.04*(rearHits-leadHits)+.036*finish
        drop-=.066*wind+.033*drive+.034*pulse(.985)
        advance+=.047*drive+.064*finish
    elif combo:
        # CMU 13_17, jab and cross. Keep the observed pelvis/shoulder delay.
        frame=curve(t,(0,1177),(.10,1190),(.24,1209),(.37,1221),(.51,1237),(.72,1258),(.90,1267),(1.24,1275))
        p,r=capture(folder,'13_17')
        idx=np.arange(1160,1290)
        def take(arr):return CubicSpline(idx,arr[idx])(frame)
        def angles(k):return take(r[k].as_euler('YXZ',degrees=True))
        spine=angles('thorax');pelvis=angles('root')
        w=step(t,0,.10)*(1-step(t,.55,.79))
        hip+=w*(pelvis[:,0]+32-hip)*.80-27*pulse(.776,.15,.28)
        shoulder+=w*(spine[:,0]+22-shoulder)-41*pulse(.855,.16,.24)+27*pulse(.69,.12,.14)
        lean+=w*(spine[:,1]-8)+14*hook
        tilt+=w*spine[:,2]*.78+10*hook
        drop+=w*(take(p['root'])[:,1]-1)*.6-.066*pulse(.71)
        shift+=.07*cross-.061*hook
        advance+=.064*jab+.106*cross+.061*hook
        for side in 'lr':mocap[side]=take(p[side+'wrist']-p['thorax'])
    elif not guard:
        hip+=(-1 if lead else 1)*(53*pulse(hit-.075,.17,.26)-18*coil)
        shoulder+=(-1 if lead else 1)*(66*pulse(hit-.02,.16,.26)-21*coil)
        lean+=(-10 if jump else 22 if lead else 16)*drive+(22 if lead else 9)*coil
        tilt+=(-16 if lead else 11)*drive
        shift+=(-.088 if lead else .087)*drive
        drop-=coil*(.155 if jump or name=='TeleportPunch' else .086)
        drop-=pulse(hit+.21,.09,.21)*.091
        advance+=.11*drive-.065*coil
        if jump:drop+=.395*pulse(hit-.055,.27,.28)
        if lead:drop-=.13*drive
        if spin:
            yaw=-360*step(t,.16,.88)
            hip=-16+12*coil;shoulder=-20+18*drive
        if name=='Roundhouse' or sweep:
            # Collect the leg before extending it. Turn the belt ahead of the shoulders.
            first=pulse(.26,.126,.108) if sweep else z
            at=.59 if sweep else .56
            second=pulse(at,.114,.127)
            drive=first+second
            chamber=step(t,.065 if sweep else .21,.185 if sweep else .426)*(1-step(t,at+.102,at+.321))
            support=step(t,.012 if sweep else .04,.174 if sweep else .286)*(1-step(t,at+.186,t[-1]))
            swivel=step(t,at-.213,at+.052)*(1-step(t,at+.075,at+.344))
            yaw=360*step(t,.243,.750) if sweep else z
            hip=-16+45*first+85*swivel if not sweep else -16+40*first+56*second
            shoulder=-22+33*first+45*second
            if sweep:
                # Complete the turn as the second kick comes through the target.
                yaw=360*step(t,.256,.637)
            lean=8-10*chamber-14*drive
            tilt=-3-15*chamber-9*drive
            shift=.118*support
            advance=.095*support
            drop=-.094-.067*pulse(.074 if sweep else .163,.073,.109)+.056*chamber-.07*pulse(at+.248,.095,.12)
    # Cancel the projected controller travel under the planted leg. The other
    # foot advances during its lift. The rear foot catches up under the hips.
    travel={
        'MartialCombo':.14*step(t,.06,.24)+.17*step(t,.35,.51)+.092*step(t,.69,.84),
        'LiverStrike':.28*step(t,.18,.42),'Roundhouse':.16*step(t,.1,.29),
        'TeleportPunch':.6*step(t,.39,.54),'EnhancedMagicPunch':.54*step(t,.39,.61)
    }.get(name,z)
    h=e(0,hip+yaw,0)
    mid=e(lean*.53,(shoulder-hip)*.48,tilt*.6)
    top=e(lean*.47,(shoulder-hip)*.52,tilt*.4)
    torso=h*mid*top
    origin=pos('Hips')+V(shift,drop,advance)
    offset('Hips',V(shift,drop,advance))
    rot('Hips',h);rot('Spine',mid);rot('Chest',top)
    rot('Neck',e(-.25*lean,-.34*shoulder,-.21*tilt))
    rot('Head',e(-.5*lean+3,-.49*shoulder,-.38*tilt))
    chest=origin+h.apply(pos('Spine'))+(h*mid).apply(pos('Chest'))
    for side,sign in [('L',1),('R',-1)]:
        left=side=='L'
        k=lambda prefix:prefix+'_'+side
        active=(jab+hook if left else cross) if combo else drive if (lead==left and not kick) else z
        if barrage:active=leadHits if left else rearHits
        pro=e(-6*active,-sign*24*active,sign*7*active)
        rot(k('Shoulder'),pro)
        joint=chest+torso.apply(pos(k('Shoulder')))+(torso*pro).apply(pos(k('UpperArm')))
        wrist=V(sign*.195,.09+sign*.023*bounce,.275 if left else .205)
        elbow=V(sign*.45,-1,-.09)
        if barrage:
            wrist+=(V(.038*sign,.106+.057*np.sin(t*15),.807+.09*finish)-wrist)*active[:,None]
            wrist+=V(0,.04*(rearHits if left else leadHits),0)
            elbow+=V(sign*.13*active,.38*active,0)
        elif combo:
            extension=jab if left else cross
            captured=mocap[side.lower()]
            aim=.58*captured+.42*V(.035*sign,.10,.79)
            aim[:,2]+=.073
            wrist+=(aim-wrist)*extension[:,None]
            if left:
                arc=curve(t,(0,.2),(.65,.24),(.749,.48),(.84,-.015),(.935,-.31),(1.18,.195))
                wrist+=(V(arc,.128,.547)-wrist)*pulse(.842,.16,.219)[:,None]
                elbow+=V(.75*hook,1.1*hook,.33*hook)
            wrist[:,1]+=.045*(cross if left else jab+hook)
        elif not guard:
            if active.max()>0:
                aim=V(.01,-.15 if lead else .094,.83)
                if lead:
                    aim=V(.26-.46*step(t,.34,.51),-.106,.525)
                    elbow+=V(.73*drive,.69*drive,0)
                elif spin:
                    aim=V(-.81,.05,.1);elbow+=V(0,.7*drive,0)
                else:
                    wrist+=V(-.16*coil,-.18*coil,-.33*coil)
                wrist+=(aim-wrist)*active[:,None]
            elif kick:
                if left:wrist+=V(.06*drive,.045*drive,-.04*drive)
                else:wrist+=V(-.31*drive,-.32*drive,-.55*drive)
            else:wrist+=V(.035*drive,.04*drive,-.04*drive)
        wrist=e(0,yaw).apply(wrist)
        arm,fore,hand=solve(pos(k('Forearm')),pos(k('Hand')),chest+wrist-joint,e(0,yaw).apply(elbow),torso*pro)
        rot(k('UpperArm'),arm);rot(k('Forearm'),fore)
        rot(k('Hand'),e(-8+6*active,sign*10,sign*32*active))
        # Resting stagger, lead step, heel turn, trailing catch and guard recovery.
        stride=0*z;raiseFoot=0*z;toe=0*z;pivot=0*z
        if barrage:
            stride=0*z
            raiseFoot=.054*pulse(.107,.1,.106) if left else .043*pulse(.989,.073,.092)
            if not left:toe=.065*rearHits;pivot=32*rearHits
        elif combo:
            if left:
                stride=.245*step(t,.055,.224)+.157*step(t,.89,1.12)-travel
                raiseFoot=.088*pulse(.132,.085,.088)+.067*pulse(1,.105,.125)
                pivot=-31*hook
            else:
                stride=.294*step(t,.345,.531)+.108*step(t,.76,1.10)-travel
                toe=.095*cross;raiseFoot=.089*pulse(.428,.094,.12)+.067*pulse(.903,.124,.17)
                pivot=47*cross
        elif guard:
            raiseFoot=.042*np.maximum(0,sign*np.sin(4*np.pi*u))**2
            stride=.032*sign*raiseFoot/.042
        else:
            stride=(.11 if left else .32)*drive
            raiseFoot=.09*pulse(hit-(.14 if left else .08))
            if not left:toe=.09*drive;pivot=40*drive
            if travel[-1]>0:
                stepAt=hit-.114 if left else hit+.07
                if name=='Roundhouse':stepAt=.185 if left else .52
                stride=travel[-1]*step(t,stepAt-.11,stepAt+.11)-travel
                raiseFoot=.104*pulse(stepAt,.11,.11)
                if not left and not lead:toe=.13*drive
        legJoint=origin+h.apply(pos(k('Thigh')))
        target=V(sign*.143,.102+raiseFoot+toe,(.245 if left else -.205)+stride)
        kneePole=V(sign*.15,0,1)
        if jump:
            air=pulse(hit-.04,.27,.26)
            target+=V(0,.45*air,(-.31 if left else .24)*air)
            if name=='FlyingKnee' and not left:
                tuck=pulse(.475,.201,.229)
                target+=V(0,.58*tuck,-.134*tuck);kneePole=V(-.05,.63,1)
            if name=='SupermanPunch' and not left:target+=V(0,.15*drive,-.59*drive)
        footPitch=(raiseFoot+toe)*172
        footYaw=yaw+pivot+sign*11
        if name=='Roundhouse' or sweep:
            if left:
                # Ball of support foot stays under the hip during the pivot.
                pivot=yaw+65*first+(43*second if sweep else 101*swivel)
                footYaw=11+pivot
                footPitch=13*chamber
                base=V(.143,.102+.032*chamber,.245+stride)
                target=base+V(0,0,.06)-e(0,pivot).apply(V(0,0,.06))
                kneePole=e(0,pivot*.68 if not sweep else pivot).apply(V(.12,0,1))
            else:
                # Knee leads, shin unfolds into a curved strike and folds back before landing.
                rest=V(-.143,.102,-.205)
                folded=e(0,yaw).apply(V(-.255,.738,.048))
                target=rest+(folded-rest)*chamber[:,None]
                arc=(step(t,at-.107,at+.115)-.5)*1.08
                strike=V(arc,1.34,.97)
                target+=(strike-target)*second[:,None]
                if sweep:target+=(V(-.36+.68*step(t,.18,.34),.84,.955)-target)*first[:,None]
                kneePole=e(0,yaw).apply(V(-.15-.69*chamber,.62*chamber,1))
                footPitch=39*chamber+24*drive
                footYaw=yaw-11+63*drive
        if spin:
            target=e(0,yaw).apply(target);kneePole=e(0,yaw).apply(kneePole)
        thigh,shin,foot=solve(pos(k('Shin')),pos(k('Foot')),target-legJoint,kneePole,h)
        rot(k('Thigh'),thigh);rot(k('Shin'),shin)
        rot(k('Foot'),foot.inv()*e(footPitch,footYaw,0))
    for i,k in enumerate(['Cloak_Top','Cloak_Mid','Cloak_Bot']):
        delay=np.interp(t-.046*(i+1),t,shoulder)
        rot(k,e(4+2*bounce+4*(cross+hook+drive),-.16*(shoulder-delay),2*bounce-tilt*.22))

def gait(folder,u,run):
    """Resample one complete step pair, removing net drift at the loop seam."""
    pos,rot=capture(folder,'02_03' if run else '02_01')
    start,period=(50,90) if run else (0,132)
    def channel(v):
        data=v[start:start+period+1].copy()
        data-=np.linspace(0,1,len(data))*(data[-1]-data[0])
        data-=np.mean(data)
        return CubicSpline(np.linspace(0,1,len(data)),data,bc_type='periodic')(u)
    bounce=channel(pos['root'][:,1]);sway=channel(pos['root'][:,0])
    twist=channel(np.unwrap(rot['root'].as_euler('YXZ')[:,0]))*180/np.pi
    legs={}
    for side in 'lr':
        foot=pos[side+'tibia'];fwd=channel(foot[:,2]-pos['root'][:,2])
        lift=channel(foot[:,1]);lift=np.maximum(lift-lift.min()-.012,0)
        legs[side.upper()]=fwd,lift
    return bounce,sway,twist,legs
