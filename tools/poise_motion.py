"""Anatomical constraints for the player and airborne attack poses (glTF +Z)."""
import numpy as np
from scipy.spatial.transform import Rotation as R
from kinetics import vector,step,solve

def grip_arms(t,pose,names,nodes,center,blade,release,spin,drive):
    # Use the hand sockets as palm centres. Forearms end at the wrist.
    # The Stone Sword's round grip runs from -0.145 m to +0.072 m.
    V=lambda x=0,y=0,z=0:vector(t*0,x,y,z)
    def e(x=0,y=0,r=0): return R.from_euler('YXZ',V(y,x,r),degrees=True)
    def pos(k):return np.array(nodes[names[k]]['translation'])
    def rot(k,q):pose[names[k],'rotation']=q.as_quat()
    def read(k):return R.from_quat(pose.get((names[k],'rotation'),nodes[names[k]].get('rotation',[0,0,0,1])))
    hip=read('Hips');spine=hip*read('Spine');torso=spine*read('Chest')
    chest=pose.get((names['Hips'],'translation'),pos('Hips'))+hip.apply(pos('Spine'))+spine.apply(pos('Chest'))
    parts=[]
    for s,sign in [('R',-1),('L',1)]:
        k=lambda a:a+'_'+s
        sh=e(-3-6*drive,-sign*(11+9*drive),sign*(4-5*drive))
        rot(k('Shoulder'),sh)
        joint=chest+torso.apply(pos(k('Shoulder')))+(torso*sh).apply(pos(k('UpperArm')))
        hand=blade*e(-113,0,sign*4 if s=='L' else 0)
        offset=blade.apply(V(0,-.099 if s=='L' else 0,0))-hand.apply(pos(k('WeaponSocket')))
        upper,fore=pos(k('Forearm')),pos(k('Hand'))
        parts.append((joint,offset,np.linalg.norm(upper)+np.linalg.norm(fore)-.009,torso*sh,hand,s,sign,upper,fore))
    # Project the hilt into the intersection of the two reach envelopes.
    target=center.copy()
    for _ in range(7):
        for joint,offset,radius,_,_,s,*rest in parts[::-1]:
            delta=target+offset-joint
            amount=np.maximum(0,1-radius/np.maximum(.00001,np.linalg.norm(delta,axis=1)))
            if s=='L':amount*=1-release
            target-=delta*amount[:,None]
    for joint,offset,radius,frame,hand,s,sign,upper,fore in parts:
        aim=target+offset
        if s=='L':
            free=joint+e(0,spin).apply(V(.115+.07*drive,-.327+.18*drive,.14-.37*drive))
            aim+=(free-aim)*release[:,None]
            relaxed=torso*e(-32+28*drive,-14,10)
            hand=hand*R.from_rotvec((hand.inv()*relaxed).as_rotvec()*release[:,None])
        pole=e(0,spin).apply(V(sign*(.62+.31*drive),-1,-.34))
        a,b,end=solve(upper,fore,aim-joint,pole,frame)
        rot('UpperArm_'+s,a);rot('Forearm_'+s,b);rot('Hand_'+s,end.inv()*hand)

def carry(t,out,names,nodes,name):
    u=t/t[-1];a=2*np.pi*u
    V=lambda x=0,y=0,z=0:vector(t*0,x,y,z)
    def e(x=0,y=0,r=0):return R.from_euler('YXZ',V(y,x,r),degrees=True)
    hips=out[names['Hips'],'translation']
    amp=1 if name=='Run' else .56
    # Keep the sword low outside the weapon-side thigh. Counter-swing the empty arm.
    palm=hips+V(-.323+.033*np.cos(a),.11+.052*np.sin(2*a-.85),.078+.153*amp*np.sin(a))
    orient=e(100+7*np.sin(a-.9),-153+9*np.cos(a-.65),-12+8*np.sin(a))
    release=np.ones_like(t)
    if name.startswith('Turn') or name=='Brake':
        w=step(u,0,.87) if name=='Brake' else release
        q=e(66+3*np.cos(a),9+6*np.sin(a))
        orient=orient*R.from_rotvec((orient.inv()*q).as_rotvec()*w[:,None])
        palm+=(hips+V(-.055,.23,.43)-palm)*w[:,None]
        release=1-w
    grip_arms(t,out,names,nodes,palm,orient,release,t*0,.46+.52*amp*np.sin(a-.26))

def air_legs(name,t,pose,names,nodes):
    # Local knee flexion follows takeoff and ankle extension lags the toes.
    # Cross-fade only the legs. Torso, grip and root timing stay on the attack.
    start,up,extend,touch={
        'ForgeGreatsword':(.17,.50,1.14,1.446),
        'SpearVault':(.12,.35,.515,.746),
        'VaultBreaker':(.16,.375,.633,.897),
        'SkyReaver':(.14,.425,1.475,1.828)
    }[name]
    def V(x=0,y=0,z=0):return vector(t*0,x,y,z)
    def e(x=0,y=0,r=0):return R.from_euler('YXZ',V(y,x,r),degrees=True)
    def mix(k,goal,w):
        i=names[k],'rotation';q=R.from_quat(pose[i])
        pose[i]=(q*R.from_rotvec((q.inv()*goal).as_rotvec()*w[:,None])).as_quat()
    for side,sign in [('L',1),('R',-1)]:
        lead=(sign==1)==(name in ('ForgeGreatsword','VaultBreaker'))
        delay=.046 if lead else 0
        phase=(t-start)/(touch-start)
        weight=step(t,start+delay,up+delay*.45)*(1-step(t,extend+delay,touch))
        hang=np.sin(np.pi*phase)
        if name=='ForgeGreatsword':
            # Drive the knee up, then coil around the increasing weight overhead.
            load=step(t,.56,1.06)
            thigh=-72+27*load if lead else 16-27*load
            knee=93+12*load if lead else 49+35*load
            bank=9+5*load
        elif name=='SpearVault':
            thigh=-84+43*phase if lead else 22-31*phase
            knee=109-39*phase if lead else 33+52*phase
            bank=10
        elif name=='SkyReaver':
            twist=np.sin((t-.56)*np.pi/.33)
            thigh=(-43 if lead else -9)+sign*18*twist
            knee=(84 if lead else 67)-sign*13*twist
            bank=10+sign*5*twist
        else:
            thigh=-71+26*phase if lead else 14-29*phase
            knee=99-18*phase if lead else 49+32*phase
            bank=12
        mix('Thigh_'+side,e(thigh,sign*8,sign*bank),weight)
        mix('Shin_'+side,e(knee),weight)
        # Plantar flexion, with the rear boot carried back by the shin.
        mix('Foot_'+side,e(49+13*hang-thigh-knee,-sign*6,sign*4),weight)
    j=names['Hips'],'translation'
    fall=step(t,extend,touch)
    pose[j][:,1]+=.042*np.sin(np.pi*step(t,start,up))-.061*np.exp(-((t-touch-.042)/.078)**2)
    for index,part in enumerate(('Cloak_Top','Cloak_Mid','Cloak_Bot')):
        key=names[part],'rotation'
        pull=step(t,start+.041*index,up+.08*index)*(1-step(t,extend+.041*index,touch+.095*index))
        lag=step(t,extend,touch)*(1-step(t,touch+.035*index,touch+.16+.05*index))
        pose[key]=(R.from_quat(pose[key])*e(13*pull+21*lag,7*pull*np.sin(t*6-index*.7))).as_quat()

def escape(t,pose,names,nodes):
    """Supine, chamber, kick, rock onto one hip, plant, rise."""
    from kinetics import curve
    def V(x=0,y=0,z=0):return vector(t*0,x,y,z)
    def e(x=0,y=0,r=0):return R.from_euler('YXZ',V(y,x,r),degrees=True)
    def K(*v):return curve(t,*zip([0,.071,.142,.21,.305,.406,.53,.62],v))
    def setrot(name,a):pose[names[name],'rotation']=a.as_quat()
    pose[names['Hips'],'translation']=V(K(0,0,0,.04,.15,.125,.055,0),K(.202,.22,.298,.24,.22,.366,.63,.823),K(-.19,-.17,-.15,-.06,.055,.083,.084,.065))
    setrot('Hips',e(K(-90,-87,-98,-83,-61,-35,-9,0),K(180,175,159,116,52,16,-4,-8),K(0,3,9,12,-11,-15,-6,0)))
    setrot('Spine',e(K(6,15,9,17,33,38,23,5),K(0,0,7,17,16,-8,-5,0)))
    setrot('Chest',e(K(5,12,5,13,21,17,10,3)))
    setrot('Head',e(K(13,21,17,22,7,-4,-17,-4)))
    for sign,side in [(1,'L'),(-1,'R')]:
        def bone(key,x,y=0,z=0):setrot(key+'_'+side,e(x,y,z))
        bone('Thigh',K(-33-10*sign,-97-14*sign,-77-7*sign,-96,-91,-97-25*sign,-58-13*sign,-21-10*sign),sign*8,sign*K(14,11,4,11,21,15,7,3))
        bone('Shin',K(64+16*sign,118,17+sign*6,69,116,136+sign*6,82+sign*14,35))
        bone('Foot',K(-14,-45,11,-12,-30,-42,-25,-14))
        bone('UpperArm',K(-58,-76,-39,-44,-21+47*sign,-27+42*sign,-48,-30),-sign*12,sign*K(7,9,16,27,32,28,17,10))
        bone('Forearm',K(-91,-73,-32,-18,-22,-38,-57,-49),-sign*23)
    for k,part in enumerate(('Cloak_Top','Cloak_Mid','Cloak_Bot')):
        setrot(part,e(10+14*np.sin(t*9-k*.4)))

def support(t,pose,names,nodes):
    # Keep the skull, shoulders and soles above the local floor during a roll.
    world={}
    parent={c:i for i,n in enumerate(nodes) for c in n.get('children',[])}
    def fk(i):
        if i in world:return world[i]
        node=nodes[i]
        p=pose.get((i,'translation'),np.array(node.get('translation',[0,0,0])))
        q=R.from_quat(pose.get((i,'rotation'),node.get('rotation',[0,0,0,1])))
        if i!=names['Hips']:
            a,b=fk(parent[i]);p=a+b.apply(p);q=b*q
        world[i]=(p,q);return p,q
    floor=np.zeros_like(t)
    for name,radius in [('Head',.127),('Chest',.136),('Shoulder_L',.105),('Shoulder_R',.105),
                        ('Foot_L',.072),('Foot_R',.072),('Shin_L',.072),('Shin_R',.072)]:
        p,_=fk(names[name]);floor=np.maximum(floor,radius-p[:,1])
    # Anticipate contact and bleed off height instead of popping up for one sample.
    for i in range(len(t)-2,-1,-1):floor[i]=max(floor[i],floor[i+1]-.068)
    for i in range(1,len(t)):floor[i]=max(floor[i],floor[i-1]-.061)
    pose[names['Hips'],'translation'][:,1]+=floor
