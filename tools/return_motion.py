"""Planted pivots, return throws and the exile's moving guard. Angles in degrees."""
import numpy as np
from scipy.spatial.transform import Rotation as R
from kinetics import step,solve,vector,curve
from poise_motion import grip_arms

def author(role,clips,names,nodes):
    if role not in ('grim','player','varkhen'):return
    pos=lambda k:np.array(nodes[names[k]]['translation'])
    def rot(k,q):pose[names[k],'rotation']=q.as_quat()
    def V(x=0,y=0,z0=0):return vector(z,x,y,z0)
    def e(x=0,y=0,r=0):return R.from_euler('YXZ',V(y,x,r),degrees=True)
    def legs(hips,pelvis,yaw,lead,trail,hop,spread=.16):
        for side,sign,phase in [('L',1,lead),('R',-1,trail)]:
            key=lambda k:k+'_'+side
            # Alternate heel lifts. Each planted ankle keeps its world-space anchor.
            foot=e(0,phase*360).apply(V(sign*spread,0,sign*.148))
            lift=np.sin(phase*np.pi)**2
            foot+=V(0,.094+hop*lift,0)
            direction=e(0,yaw).apply(V(.15*sign,0,1))
            a,b,last=solve(pos(key('Shin')),pos(key('Foot')),foot-hips-pelvis.apply(pos(key('Thigh'))),direction,pelvis)
            rot(key('Thigh'),a);rot(key('Shin'),b)
            rot(key('Foot'),last.inv()*e(14*lift,phase*360+sign*9,0))
    heavy=role=='varkhen';quick=role=='grim'
    variants=['Reversal'] if role!='player' else ['ScrambleThrow','ReturnThrow','WhipThrow','PalmThrow']
    for stage,name in enumerate(variants):
        release=.60 if heavy else .43 if quick else [.57,.52,.46,.405][stage]
        length=release+(.22 if heavy else .14 if quick else [.26,.21,.17,.13][stage])
        t=np.linspace(0,length,round(length*96)+1);z=t*0;u=t/release;pose={}
        recoil=curve(u,(0,0),(.205,1),(.37,.68),(.57,0))*(1 if heavy else .48 if quick else 1.15-stage*.23)
        snap=curve(u,(0,0),(.54,0),(.78,.19),(.985,1),(1.07,.83),(1.29,0))
        spin=step(u,.235,.97)
        yaw=360*spin-25*recoil+17*snap
        tilt=curve(u,(0,0),(.32,-1),(.68,.31),(.98,1),(1.31,0))
        hip=e(4+6*tilt,yaw,5*recoil-5*snap)
        base=pos('Hips')
        hips=base+V(.072*recoil-.048*snap,-.091-.064*recoil+.029*np.sin(spin*np.pi)-.042*snap,-.095*recoil+.103*snap)
        pose[names['Hips'],'translation']=hips
        rot('Hips',hip)
        spine=e(6*tilt, -19*recoil-28*np.sin(np.pi*spin)+14*snap,6*recoil-6*snap)
        chest=e(5+7*tilt,-10*recoil-16*np.sin(np.pi*spin)+21*snap,-5*snap)
        rot('Spine',spine);rot('Chest',chest)
        rot('Head',e(-7-9*tilt,26*recoil+54*np.sin(np.pi*spin)-42*snap,4*snap))
        # Right foot arcs out and replants as the lead foot turns through.
        legs(hips,hip,yaw,step(u,.32,.88),step(u,.22,.77),.182 if quick else .122)
        torso=hip*spine*chest
        center=hips+hip.apply(pos('Spine'))+(hip*spine).apply(pos('Chest'))
        for side,sign in [('L',1),('R',-1)]:
            key=lambda k:k+'_'+side
            sh=e(-8*snap,-sign*(6+18*snap),sign*3)
            rot(key('Shoulder'),sh)
            shoulder=center+torso.apply(pos(key('Shoulder')))+(torso*sh).apply(pos(key('UpperArm')))
            wind=np.sin(spin*np.pi)
            if side=='L':
                h=.285 if heavy else -.09 if quick else .11-stage*.03
                catch=1-step(u,.035,.28)
                local=V(.10+.15*wind-.31*snap,-.175+.20*catch+.22*snap+h*wind,.235+.30*catch-.36*wind+.48*snap)
            else:
                local=V(-.165-.19*wind,-.288+.15*wind-.08*snap,.085-.34*wind-.29*snap)
            frame=torso*sh
            reach=torso.apply(local)
            a,b,last=solve(pos(key('Forearm')),pos(key('Hand')),reach,torso.apply(V(.86*sign,-1,-.47)),frame)
            rot(key('UpperArm'),a);rot(key('Forearm'),b)
            if side=='L': palm=last*e(-14-22*snap,7*wind,-13)
            elif role=='player':palm=torso*e(8+13*wind,-30-28*wind,11-8*snap)
            else:palm=last*e(-18,16,-8)
            rot(key('Hand'),last.inv()*palm)
        clips[name]=t,pose
    if role!='player':return
    # Use the captured gait with a shorter stride and a softer one-handed carry.
    for name in ['Run','Walk','StrafeLeft','StrafeRight','ForwardLeft','ForwardRight','BackLeft','BackRight','Retreat']:
        t,pose=clips['Run' if name=='Walk' else name]
        if name=='Walk':t=t/t[-1]*.94;pose={k:v.copy() for k,v in pose.items()}
        z=t*0;a=t/t[-1]*2*np.pi;stride=np.sin(a)
        hips=pose[names['Hips'],'translation']
        if name=='Walk':
            hips[:,1]=.91+(hips[:,1]-np.mean(hips[:,1]))*.38
            for side in ('L','R'):
                for k in ('Thigh_','Shin_','Foot_'):
                    key=(names[k+side],'rotation')
                    pose[key]=R.from_rotvec(R.from_quat(pose[key]).as_rotvec()*.62).as_quat()
        quickstep=name=='Run';sideways=name not in ('Walk','Run')
        for bone,gain in [('Spine',.48),('Chest',.52)]:
            rot(bone,e((10 if quickstep else 5)*gain,(12*stride-(13 if sideways else 0))*gain,2*np.cos(a)*gain))
        rot('Head',e(-6,-9*stride+(11 if sideways else 0),-2*np.cos(a)))
        palm=hips+V(-.32-.015*np.cos(a),.089+.028*np.sin(a*2-.7)+(.085 if sideways else 0),
                    (.21 if sideways else .079)+(.10 if quickstep else .062)*np.sin(a-.33))
        grip_arms(t,pose,names,nodes,palm,e((100 if sideways else 117)+6*np.sin(a-.91),-29+6*np.sin(a-.63),10+4*np.cos(a-.4)),1+z,z,.53-.42*stride)
        # Counter-swing the free arm without a rigid attachment to the weapon.
        rot('Shoulder_L',e(-6-7*stride,-10-7*stride,3))
        rot('UpperArm_L',e((23 if quickstep else 14)*np.sin(a-.17)-2,-5,5+3*np.cos(a)))
        rot('Forearm_L',e((-56 if quickstep else -32)+14*np.sin(a-.46),5,-7))
        rot('Hand_L',e(-5+5*np.sin(a-.74),-7,4))
        clips[name]=t,pose
    # A firm initial catch followed by a looping change of line and weight.
    t=np.linspace(0,2.58,181);z=t*0;pose={}
    a=2*np.pi*np.maximum(0,t-.18)/2.4
    guard=step(t,0,.137);load=np.sin(a)
    hips=pos('Hips')+V(.041*load,-.082-.019*np.sin(2*a)-.015*guard,.018*np.cos(a))
    hip=e(3,10+8*load,-3*load)
    pose[names['Hips'],'translation']=hips;rot('Hips',hip)
    legs(hips,hip,10+8*load,z,z,0,.141)
    rot('Spine',e(6-3*guard,8+5*load,1-3*load))
    rot('Chest',e(3-4*guard+3*np.sin(2*a),-28+7*load,-8*load))
    rot('Head',e(-5,9-18*load,6*load))
    grip_arms(t,pose,names,nodes,V(-.157+.085*guard+.087*load,.926+.19*guard+.061*np.sin(2*a),.321+.105*guard+.043*np.cos(a)),
              e(76-38*guard+9*np.sin(2*a),6+25*load,9+19*load),z,z,.63+.13*load)
    clips['Parry']=t,pose
    for name,(t,pose) in clips.items():
        if not name.startswith(('Block','Deflect')):continue
        z=t*0;u=t/t[-1];sign=-1 if name.endswith(('Right','High','Rip')) else 1
        redirect=name.startswith('Deflect')
        push=curve(u,(0,0),(.21,1),(.63,-.36 if redirect else .52),(1,0))
        k=names['Hips'],'translation'
        pose[k]=pose.get(k,pos('Hips'))+V(.037*push*sign,-(.021 if redirect else .049)*np.abs(push),-(.028 if redirect else .073)*push)
        for bone,amount in [('Spine',.58),('Chest',.42),('Head',-.72)]:
            key=names[bone],'rotation'
            rot(bone,R.from_quat(pose.get(key,[0,0,0,1]))*e((-8 if redirect else -14)*push*amount,sign*push*amount*(23 if redirect else 12),5*sign*amount*push))
