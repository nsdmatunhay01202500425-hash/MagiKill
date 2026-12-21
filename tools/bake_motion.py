"""Build motion GLBs from the original MagiKill rig pack. Python 3.10+, numpy, scipy.
Usage: python tools/bake_motion.py path/to/original/models assets/models path/to/capture
Edits movement tracks, weights and fighter pivot alignment on copies. Source and destination
must be distinct, and the generated output must never be used as the input.
"""
from pathlib import Path
from functools import lru_cache
from kinetics import apply_boxing, gait
import sys, json, struct, zipfile
import numpy as np
from scipy.spatial.transform import Rotation as R, Slerp
from scipy.interpolate import PchipInterpolator
from numpy import sin, cos, pi

def smooth(a,b,x):
    t=np.clip((x-a)/(b-a),0,1)
    return t*t*(3-2*t)

def curve(t,*keys):
    x,y=zip(*keys)
    return PchipInterpolator(x,y)(np.clip(t,x[0],x[-1]))

def build(src,dest):
    raw=src.read_bytes()
    size=struct.unpack_from('<I',raw,12)[0]
    doc=json.loads(raw[20:20+size])
    assert 'MagiKill Motion' not in doc['asset']['generator']
    data=bytearray(raw[28+size:])
    nodes=doc['nodes']
    role=src.stem.split('_')[0]
    hero,knight,mage,witch,rifle,soldier,beast=[role==k for k in ('player','varkhen','grim','kings','undead','cursed','scourger')]
    simple=hero or knight or mage or witch
    if hero or knight or mage:
        from skin_motion import calibrate
        calibrate(doc,data,role)
    names={n.get('name',''):i for i,n in enumerate(nodes)}
    parent={c:i for i,n in enumerate(nodes) for c in n.get('children',[])}
    clips={a['name']:a for a in doc['animations']}
    def read(acc):
        a=doc['accessors'][acc]; v=doc['bufferViews'][a['bufferView']]
        dim={'SCALAR':1,'VEC3':3,'VEC4':4}[a['type']]
        return np.frombuffer(data,'<f',count=a['count']*dim,offset=v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,dim).astype(float)
    def tracks(a):
        return {(c['target']['node'],c['target']['path']):(read(a['samplers'][c['sampler']]['input']).ravel(),read(a['samplers'][c['sampler']]['output'])) for c in a['channels']}
    source={name:tracks(a) for name,a in clips.items()}
    lengths={name:max(t[-1] for t,v in channels.values()) for name,channels in source.items()}
    def matrix(i):
        nd=nodes[i]
        if 'matrix' in nd:return np.array(nd['matrix']).reshape(4,4).T
        m=np.eye(4)
        m[:3,:3]=R.from_quat(nd.get('rotation',[0,0,0,1])).as_matrix()*nd.get('scale',[1,1,1])
        m[:3,3]=nd.get('translation',[0,0,0])
        return m
    # Animated targets must be TRS nodes.
    for i in {i for a in source.values() for i,p in a}:
        if 'matrix' in nodes[i]:
            m=matrix(i);del nodes[i]['matrix']
            scale=np.linalg.norm(m[:3,:3],axis=0)
            nodes[i].update(rotation=R.from_matrix(m[:3,:3]/scale).as_quat().tolist(),translation=m[:3,3].tolist(),scale=scale.tolist())
    def base(i,p):
        if (i,p) in source['Idle']:return source['Idle'][i,p][1][0]
        return np.array(nodes[i].get(p,dict(rotation=[0,0,0,1],translation=[0,0,0],scale=[1,1,1])[p]))
    @lru_cache(None)
    def world(i):
        m=matrix(i)
        if 'matrix' not in nodes[i]:
            m[:3,:3]=R.from_quat(base(i,'rotation')).as_matrix()*base(i,'scale')
            m[:3,3]=base(i,'translation')
        return world(parent[i])@m if i in parent else m
    hips='Hips' if simple else 'Pelvis_163' if beast else 'Pelvis_52' if soldier else 'pelvis_94'
    chest='Chest' if simple else 'Chest_161' if beast else 'Torso_49' if soldier else 'chest_85'
    head='Head' if simple else 'Head_153' if beast else 'Head_47' if soldier else 'HeadIK_20'
    root='Root Bone_94' if soldier else hips
    mass={'player':1,'grim':.91,'varkhen':1.23,'scourger':1.12,'kings':1.32,'cursed':.89,'undead':.94}[role]
    def sample(name,seconds):
        out={}
        for (i,p),(t,v) in source[name].items():
            u=np.clip(seconds,t[0],t[-1])
            if len(t)==1:res=np.tile(v[0],(len(u),1))
            elif p=='rotation':res=Slerp(t,R.from_quat(v))(u).as_quat()
            else:res=np.stack([np.interp(u,t,x) for x in v.T],axis=1)
            out[i,p]=res
        return out
    def xyz(x,y,z):
        return np.column_stack([zero+x,zero+y,zero+z])
    def turn(name,x=0,y=0,z=0,absolute=False):
        i=names[name]; k=i,'rotation'
        rot=R.from_euler('YXZ',xyz(y,x,z),degrees=True)
        if not absolute:
            p=world(parent[i])[:3,:3]
            ref=R.from_matrix(p/np.linalg.norm(p,axis=0))
            rot=ref.inv()*rot*ref*R.from_quat(out.get(k,base(*k)))
        out[k]=rot.as_quat()
    def shift(name,x=0,y=0,z=0):
        i=names[name]; k=i,'translation'
        out[k]=out.get(k,base(*k))+xyz(x,y,z)@np.linalg.inv(world(parent[i])[:3,:3]).T
    def lean(x=0,y=0,z=0):
        if simple:
            turn('Spine',x*.59,y*.55,z*.5);turn(chest,x*.41,y*.45,z*.5)
        else:turn(chest,x,y,z)
        turn(head,-x*.48,-y*.55,-z*.38)
    def cloth(wave,wind):
        if simple and not witch:
            for j,key in enumerate(('Cloak_Top','Cloak_Mid','Cloak_Bot')):
                lag=np.interp(t-.046*j,t,wave)
                turn(key,wind*(.48-.1*j)+2*lag,lag*(3+j),-lag*(1+j*.6))
        elif witch:
            for j,key in enumerate(['Skirt_Mid','Skirt_Bot','Cloak_Back_Mid','Cloak_Back_Bot']):
                turn(key,wind*.32,5*wave,4*np.interp(t-.08*(j%2),t,wave))
        elif beast:
            for j in range(1,16,2):
                turn('Tail.%03d_%d'%(j,42-j),1.7*sin(t*6-j*.4),wave*3.4,0)
            for side,sign,end in [('L',1,76),('R',-1,110)]:
                turn('Wing1.'+side+'_'+str(end),.27*wind,sign*wave*4,sign*(wave*8+wind*.2))
        elif rifle:
            for j in range(3):turn('Scarf%d_%d'%(j+1,52-j),wind*.3,wave*6,wave*4)
    def bend(k):
        if simple and not witch:
            for s in 'RL':
                turn('Thigh_'+s,-k*.53);turn('Shin_'+s,k);turn('Foot_'+s,-k*.47)
        if rifle or soldier:
            for thigh,shin in ([('thigh.L_6','lowerleg.L_4'),('thigh.R_14','lowerleg.R_12')] if rifle else [('Thigh.L_17','Lower Leg.L_14'),('Thigh.R_25','Lower Leg.R_22')]):
                turn(thigh,-k*.43);turn(shin,k*.88)
    def locomotion(dx,dz):
        a=2*pi*u
        w=sin(a);bounce=-cos(2*a)
        if witch:
            shift(hips,.043*w,.115+.044*bounce,.025*cos(a))
            lean(dz*13+2*bounce,8*w,-14*dx)
            for s,sign in [('R',-1),('L',1)]:
                turn('UpperArm_'+s,16*dz+7*sign*w,8*dx,sign*(17+8*cos(a)))
            cloth(w+dx,17*dz);return
        if beast:
            shift(hips,.052*w,.09*bounce,.085*sin(2*a))
            lean(10+5*bounce,-8*w,-13*dx)
            for sign,arm in [(-1,'UpperArm.R_136'),(1,'UpperArm.L_101')]:
                turn(arm,sign*27*w*dz,0,sign*23*dx*w)
            cloth(cos(a),14);return
        side=abs(dx)
        shift(hips,.046*w,-.048+.034*bounce,.02*sin(2*a))
        lean((10 if soldier else 6)*dz,(-9 if not rifle else -4)*w,-dx*10-3*w)
        for j,(s,sign) in enumerate([('R',-1),('L',1)]):
            swing=sign*cos(a); lift=np.maximum(0,-sign*sin(a))**1.6
            stride=dz*swing
            if simple:
                flex=11+lift*(51 if not side else 35)
                turn('Thigh_'+s,-stride*(35 if not knight else 28)-flex*.5,0,-dx*swing*21+sign*3,True)
                turn('Shin_'+s,flex,absolute=True)
                turn('Foot_'+s,-flex*.5+stride*24-9*lift,0,dx*swing*18,True)
                swingArm=(21 if mage else 29 if hero else 13)*stride
                turn('UpperArm_'+s,swingArm,sign*5,sign*9)
                turn('Forearm_'+s,-24*lift-12)
            elif soldier:
                turn(['Thigh.R_25','Thigh.L_17'][j],-24*stride-14*lift,0,-dx*swing*11)
                turn(['Lower Leg.R_22','Lower Leg.L_14'][j],32*lift)
                shift(['LegIK.r_90','LegIK.l_93'][j],-dx*swing*.23,lift*(.115 if j else .055),stride*.36)
                shift(['ArmIK.r_87','ArmIK.l_69'][j],-.04*w,.03*bounce,-stride*.16)
                turn(['Upper Arm.R_41','Upper Arm.L_34'][j],stride*17)
            elif rifle:
                turn(['thigh.R_14','thigh.L_6'][j],-stride*25-18*lift,0,-dx*swing*16)
                turn(['lowerleg.R_12','lowerleg.L_4'][j],34*lift)
        cloth(w,9+5*bounce)
    def strike(mode):
        # Anticipation, acceleration, contact, overshoot and recovery.
        heavy=mode in ('HeavyCleave','ComboFinish')
        reverse=mode=='Backhand'
        stab=mode=='Riposte'
        sign=-1 if reverse else 1
        pull=curve(u,(0,0),(.23,1),(.32,.91),(.455,0),(.6,0))
        snap=curve(u,(0,0),(.25,0),(.38,.39),(.46,1),(.56,1.14),(.68,.89),(1,0))
        weight=curve(u,(0,0),(.24,.42),(.38,.21),(.51,1),(.62,.96),(.83,.38),(1,0))
        swing=curve(u,(0,0),(.235,-1),(.33,-.88),(.456,.14),(.57,1),(.66,.95),(1,0))*sign
        twist=swing*(18 if stab else 28 if heavy else 56)
        shift(hips,-sign*.06*swing,-(.16 if heavy else .091)*weight,.115*snap-.092*pull)
        turn(hips,0,twist*.26,sign*3*snap)
        lean((29 if heavy else 17)*snap-(17 if heavy else 7)*pull,twist*.74,sign*(9*pull-8*snap))
        bend((50 if heavy else 36)*weight)
        turn('Thigh_L',-18*snap);turn('Thigh_R',13*snap)
        reach=curve(u,(0,0),(.24,1),(.34,1),(.46,.71),(.58,.26),(.77,.12),(1,0))
        if stab:
            turn('UpperArm_R',24*pull-89*snap,10*snap,-13*pull,True)
            turn('Forearm_R',-60*pull-8,absolute=True)
        else:
            up=-(119 if heavy else 63)*reach-(38 if heavy else 51)*snap
            turn('UpperArm_R',up,sign*(32*swing),-14+sign*17*swing,True)
            turn('Forearm_R',-12-40*pull+7*snap,absolute=True)
        turn('UpperArm_L',-41*pull+48*snap,-sign*14*snap,sign*19*snap)
        turn('Forearm_L',-29*pull-12*snap)
        turn('Hand_R',-16*pull+17*snap,sign*9*swing)
        cloth(-swing,12*weight)
    def slam():
        def key(*v):return curve(t,*zip([0,.24,.55,.78,.88,.95,1.09,1.39,1.65,1.85],v))
        dip=key(0,.11,.03,.01,.04,.22,.24,.20,.105,0)
        shift(hips,key(0,-.07,-.05,-.04,0,.04,.06,.04,.02,0),-dip,key(0,-.11,-.105,-.09,.04,.18,.195,.16,.065,0))
        lean(key(3,12,-13,-23,3,43,49,43,22,3),key(0,-20,-13,-7,-4,8,12,10,4,0),key(0,6,4,0,-1,-5,-6,-5,0,0))
        bend(dip*243)
        turn('Thigh_L',key(0,9,4,3,-21,-17,-15,-12,-7,0))
        turn('Thigh_R',key(0,-7,-3,-2,12,21,19,14,6,0))
        lift=key(0,-17,-116,-144,-121,-72,-66,-69,-47,0)
        elbow=key(-11,-37,-38,-29,-14,-5,-8,-12,-23,-11)
        for side,s in [('R',-1),('L',1)]:
            turn('UpperArm_'+side,lift,-s*key(0,20,24,24,24,18,16,18,17,0),-s*key(0,3,13,18,12,7,6,7,7,0),True)
            turn('Forearm_'+side,elbow,absolute=True)
        turn('Hand_R',key(0,-8,-12,-13,-6,5,9,6,3,0))
        cloth(key(0,.65,.3,0,.48,1,.5,-.4,.24,0),key(0,4,6,0,13,24,12,6,4,0))
    def reaction(dx,dz):
        strength=curve(u,(0,0),(.105,.61),(.24,1),(.36,.76),(.68,-.12),(1,0))
        lag=curve(u,(0,0),(.10,.12),(.34,1),(.67,.13),(1,0))
        shift(root,dx*.11*strength,-.065*lag,dz*.10*strength)
        lean(dz*25*strength,dx*24*strength,-dx*23*strength)
        turn(head,16*dz*lag,13*dx*lag,-dx*12*lag)
        bend(18*lag)
        if simple:
            for s,sign in [('L',1),('R',-1)]:turn('UpperArm_'+s,18*lag*dz,4*strength,sign*22*lag)
        if beast:turn('Jaw_149',-21*lag)
        if soldier:
            for k in ['ArmIK.l_69','ArmIK.r_87']:shift(k,.08*dx*lag,-.06*lag,.09*dz*lag)
        cloth(dx*lag+dz*strength,11*strength)
    def fall():
        # Knees give way before the shoulders. A second impact settles the head.
        knee=curve(u,(0,0),(.12,.1),(.37,1),(.56,.91),(.84,.34),(1,.29))
        topple=curve(u,(0,0),(.22,.045),(.46,.23),(.73,1),(.79,.91),(.94,1),(1,1))
        side=-1 if witch or rifle or knight else 1
        bottom=.43 if beast else .18 if witch else .21
        sink=(world(names[root])[1,3]-bottom) if not soldier else .7
        shift(root,side*.22*topple,-sink*(.34*knee+.9*topple),-.18*topple)
        lean(-14*sin(pi*u*2)+14*knee,side*13*knee,side*11*knee)
        if soldier:
            # The sword and feet live under separate IK chains on this skeleton.
            shift('Pelvis_52',0,-.12*knee,0)
            for k in ['ArmIK.l_69','ArmIK.r_87']:shift(k,0,-.23*topple,0)
        if witch:turn(hips,9*knee,74*topple,-72*topple)
        elif beast:turn(hips,15*knee,12*knee,-54*topple)
        elif soldier:turn('Pelvis_52',-63*topple,17*knee,-16*topple)
        else:turn(hips,-83*topple,side*18*knee,-side*17*topple)
        bend(73*knee)
        turn(head,19*knee-15*topple,side*24*topple,side*14*topple)
        if simple:
            for s,sign in [('L',1),('R',-1)]:
                turn('UpperArm_'+s,(-53 if witch else -18)*knee-11*topple,0,sign*(31*knee+22*topple))
                turn('Forearm_'+s,-26*knee)
        cloth(side*knee,14*knee)
    def action(name):
        hits={
            'Attack1_HeavySlash':[.62],'Attack2_DoubleSweep':[.43,.93],'Attack4_ThrustLunge':[.65],
            'MartialCombo':[.17,.51],'SpinKickCombo':[.26,.59],'TeleportPunch':[.54],
            'EnhancedMagicPunch':[.58],'HandSignCast':[.76],'SpearThrustCombo':[.36,.78],
            'CastRedOrb':[.48],'CastBloodArrows':[.82],'SummonUndead':[.65],'BlinkEscape':[.24],
            'BayonetStab':[.44],'ShootRecoil':[.083],'Attack1_SlashCombo':[.46,.94],
            'Attack2_LungingCleave':[.58],'Slash':[.78],'Plunge Attack':[2.06],'Rear Attack':[1.35],
            'Attack3_WhirlwindCleave':[.30,.66],'RapidBlinkDodge':[.15],'Parry':[.16],
            'AuraCharge':[.68],'GreenAuraSurge':[.68],'SummonSpearFromSpace':[.44,.85]}
        beats=hits.get(name,[length*.51])
        def pulse(at,width):
            return np.exp(-((t-at)/width)**2)*smooth(0,.067,t)*(1-smooth(length-.085,length,t))
        strike=sum(pulse(h,.107) for h in beats)
        load=sum(pulse(max(.09,h-.227),.155) for h in beats)
        follow=sum(pulse(h+.10,.13) for h in beats)
        twist=sum((-1)**j*(pulse(h+.05,.135)-pulse(h-.16,.13)) for j,h in enumerate(beats))
        if name=='Idle':
            w=sin(u*2*pi);lean(1.4*w,3.3*w,-1.9*cos(u*2*pi))
            shift(hips,.014*w,.009*cos(4*pi*u),.009*w);cloth(.52*w,2*w)
            if beast:turn('Jaw_149',-6*(1+w))
            if rifle:turn('HeadIK_20',-2*w,8*curve(u,(0,0),(.34,0),(.61,1),(.77,.93),(1,0)))
        elif name=='DodgeRoll':
            # Offset the shoulder and tuck the arms before unfolding the legs.
            fold=smooth(.04,.272,u)*(1-smooth(.67,.96,u))
            turn(hips,0,13*sin(2*pi*u),-26*sin(pi*u)**2)
            turn('Spine',19*fold);turn('Chest',14*fold,0,-9*fold)
            turn('Head',28*fold)
            turn('Thigh_R',-21*fold);turn('Thigh_L',-18*fold)
            turn('Shin_R',29*fold);turn('Shin_L',23*fold)
            turn('Forearm_L',-59*sin(pi*u));turn('Forearm_R',-48*sin(pi*u))
            shift(hips,.09*sin(pi*u),.042*sin(pi*u)**2,0)
            cloth(sin(2*pi*u),18*sin(pi*u))
        elif name=='Stagger':reaction(0,-.9)
        elif name in ('Walk','Run'):
            if simple:locomotion(0,1)
            else:
                w=sin(2*pi*u*(3 if beast else 1))
                lean(5+2*w,5*w,4*w)
                cloth(w,10)
                if beast:
                    shift(hips,0,.06*cos(12*pi*u),0)
                    for s,j in [(1,'UpperArm.L_101'),(-1,'UpperArm.R_136')]:turn(j,19*s*w)
                if soldier:turn(head,9*w,5*w)
        elif name in ('AimFire','AimRevolver'):
            h=np.sin(pi*u)**2
            shift(hips,0,-.08-.027*h if rifle else -.043,.033*h)
            bend(27 if rifle else 16);turn(head,4*h,0,4*h)
        elif knight:
            lean(12*strike-9*load,14*twist,-7*twist)
            shift(hips,-.035*twist,-.093*follow-.05*load,.08*strike-.075*load)
            bend(22*follow+12*load)
            if name=='Attack2_DoubleSweep':
                turn('UpperArm_R',-62*strike-30*follow,9*twist,-16*load)
                turn('Forearm_R',-18*load)
            elif name=='Attack1_HeavySlash':
                turn('UpperArm_R',-44*load-59*strike,0,-8*twist)
                turn('Forearm_R',-21*load)
            elif name=='Attack4_ThrustLunge':turn('UpperArm_R',-23*strike,0,-7*load)
            else:
                turn('UpperArm_L',-17*strike,0,32*strike)
                turn('UpperArm_R',-22*strike,0,-23*strike)
            cloth(-twist,17*strike+9*load)
        elif mage:
            shift(hips,-.049*twist,-.083*load+.022*strike,.079*strike-.04*load)
            lean(11*strike-6*load,16*twist,6*twist)
            bend(19*load)
            if name in ('MartialCombo','TeleportPunch','EnhancedMagicPunch'):
                for s in 'LR':
                    reach=sum(pulse(h,.099) for j,h in enumerate(beats) if ('L' if name=='MartialCombo' and j==0 else 'R')==s)
                    turn('Shoulder_'+s,-10*reach,(-1 if s=='L' else 1)*16*reach)
                    turn('UpperArm_'+s,-17*reach+11*load)
            if name=='SummonSpearFromSpace':
                turn('Hand_R',14*load,-24*twist);turn(head,-7*load,16*twist)
            cloth(-twist,19*strike)
        elif witch:
            rise=sin(pi*u)**2
            shift(hips,.058*twist,.148*rise+.05*load,-.108*load)
            lean(12*strike-14*load,19*twist,-8*twist)
            turn('Hand_R',22*load,-39*twist,11*follow)
            turn('Hand_L',-31*strike,41*twist,-12*load)
            turn('Forearm_R',-18*load,4*follow,-9*strike)
            cloth(sin(2*pi*u),18*rise)
        elif beast:
            lean(7*strike-6*load,10*twist,7*twist)
            turn('Jaw_149',-18*strike-9*follow)
            cloth(twist,23*strike-13*load)
            if name=='GreenAuraSurge':shift(hips,0,.13*strike-.09*load,0)
            if name=='Plunge Attack':bend(15*strike)
        elif soldier:
            lean(11*strike-7*load,13*twist,-6*twist)
            shift(root,-.046*twist,-.049*follow,.07*strike-.052*load)
            turn(head,-8*load,7*twist)
            turn('ArmIK.r_87',-12*load,16*twist,13*follow)
            bend(14*follow)
        elif rifle:
            bend(19*load+12*follow)
            shift(hips,.018*twist,-.056*load,.10*strike if name=='BayonetStab' else -.055*strike)
            lean(8*strike if name=='BayonetStab' else -6*strike,4*twist,3*twist)
            cloth(twist,9*follow)
        else:
            lean(-6*strike,7*twist,-4*load)
            bend(14*load);cloth(twist,8*strike)
    extras={'StrafeLeft':.77,'StrafeRight':.77,'Retreat':.78,'Brake':.29*mass,
            'HitFront':.37*mass,'HitBack':.41*mass,'HitLeft':.38*mass,'HitRight':.38*mass,'Death':1.27*mass}
    if hero:extras.update(DeflectLeft=.24,DeflectRight=.24,BlockRecoil=.245,BlockGlance=.26)
    if hero:extras.update(Backhand=.603,ComboFinish=.666,HeavyCleave=.98,Riposte=.65,Reload=1.48,BlinkStep=.24)
    if hero:extras.update(BraceBite=.84,PoiseBreak=1.,CrimsonHover=1.36,CrimsonFire=.85,WindSlice=.76,CrimsonWard=.7,AirDash=.19)
    if soldier:extras.update(Run=.58,SwiftArts=1.09,BiteLaunch=.63,BiteHold=.84)
    if mage:extras.update(RainingSpears=4.46,ForgeGreatsword=1.96,AstralCleave=.91,SlipStep=.32,SwordTrinity=1.88,SpearTrinity=1.88,SpearPickup=.70,SpearFlurry=1.78)
    if rifle:extras.update(EscapeStep=.34)
    if knight:
        lengths['Attack3_OverheadSlam']=1.85
        extras.update(Attack5_Eclipse=2.31,UmbralBlink=.29)
    if rifle or soldier:extras['Rise']=1.1
    extras.update(LeanLeft=.34,LeanRight=.34)
    if knight:extras.update(ScarletSeven=2.,CrimsonWave=1.38,CrossLeft=.33,CrossRight=.33)
    if mage:extras.update(CatchLeft=.33,CatchRight=.33,GoldThrust=.386)
    if beast:extras.update(Bound=.63,DashStaff=.76,StaffCombo=1.05,SkyTackle=1.11,MountStrike=.411111)
    if mage:
        lengths['MartialCombo']=1.24
        extras.update(MagicBarrage=1.39,GuardStep=.68,LiverStrike=.88,SpinningBackfist=1.12,SupermanPunch=1.14,FlyingKnee=.99,Roundhouse=1.04)
    diagonals={'ForwardLeft':(1,1),'ForwardRight':(-1,1),'BackLeft':(1,-1),'BackRight':(-1,-1)}
    extras.update({k:.76*mass for k in diagonals})
    extras.update(TurnLeft=.44*mass,TurnRight=.44*mass)
    if witch:extras['HoverTurn']=.85
    forms=dict(RisingCut=.39,StepThrust=.36,WheelCut=.45,ReturnCut=.34,CrownCut=.48,
               DeflectHigh=.25,DeflectLow=.24,DeflectPoint=.22,DeflectRip=.24,
               BlockHigh=.28,BlockLeft=.24,BlockRight=.24,BlockPoint=.23)
    forms.update(StoneLift=.56,StoneWheel=.67,StoneFall=.79)
    if hero:extras.update(forms,PinnedGuard=.82,KickFree=.62)
    if knight:extras.update(VaultBreaker=1.37,SkyReaver=2.,WolfReturn=.71)
    if mage:extras.update(SpearRush=1.04,SpearOrbit=1.28,SpearVault=1.1)
    extras.update(EvadeRoll=.65,Backspring=.59)
    results={}
    for name,length in {**lengths,**extras}.items():
        t=np.linspace(0,length,round(length*(100 if name in ("DeflectLeft","DeflectRight","BlockGlance","BlockRecoil","RainingSpears","MagicBarrage","Roundhouse","SpinKickCombo") else 40))+1)
        u=t/length;zero=np.zeros_like(u)
        out={}
        if (hero and name in (*forms,'SwordSlash','Backhand','ComboFinish','HeavyCleave','Riposte','Idle')) or (knight and name=='Idle'):
            from weapon_arts import weapon_pose
            weapon_pose(('ReadyBlade' if hero else 'ReadyGreat') if name=='Idle' else name,t,out,names,nodes)
        elif name in ('VaultBreaker','SkyReaver','WolfReturn','SpearRush','SpearOrbit','SpearVault'):
            from weapon_arts import weapon_pose
            weapon_pose(name,t,out,names,nodes)
        elif name in ('EvadeRoll','Backspring'):
            out=sample('Idle',u*lengths['Idle'])
            tuck=sin(pi*u)**2
            if name=='EvadeRoll':
                fold=smooth(.02,.24,u)*(1-smooth(.69,.99,u))
                lean(64*fold,-33*fold,24*tuck)
                bend(121*fold);turn(head,48*fold)
                shift(hips,.076*tuck,-.18*fold,.079*tuck)
                if simple and not witch:
                    for sign,side in [(1,'L'),(-1,'R')]:
                        turn('Thigh_'+side,(-38+sign*23*cos(pi*u))*fold)
                        turn('Foot_'+side,31*fold)
            else:
                load=sin(2*pi*u)**2
                lean(12*load-21*tuck,-21*tuck,9*tuck);bend(41*tuck+16*load)
                shift(hips,0,-.073*load,-.09*tuck)
            if simple:
                for side in 'LR':
                    turn('UpperArm_'+side,-58*tuck if name=='EvadeRoll' else 43*tuck)
                    turn('Forearm_'+side,-44*tuck)
            if beast:
                turn('Thigh.L_19',-53*tuck);turn('Thigh.R_64',-54*tuck)
                turn('UpperArm.L_101',-61*tuck);turn('UpperArm.R_136',-50*tuck)
            cloth(sin(2*pi*u),-21*tuck)
        elif name=='KickFree':
            from poise_motion import escape
            escape(t,out,names,nodes)
        elif name=='PinnedGuard':
            w=sin(2*pi*u)
            lean(8+3*w,3*w,0);turn(head,17+3*w)
            shift(hips,0,.007*w,.014*cos(2*pi*u))
            for side,sign in [('L',1),('R',-1)]:
                turn('UpperArm_'+side,-58-8*sign*w,-sign*13,sign*7,True)
                turn('Forearm_'+side,-91+8*sign*w,-sign*36,0,True)
                turn('Thigh_'+side,-33-sign*10+5*w,0,sign*14,True)
                turn('Shin_'+side,64+sign*16-8*w,0,0,True)
        elif name in ('LeanLeft','LeanRight'):
            sign=1 if name=='LeanLeft' else -1
            out=sample('Idle',t)
            p=smooth(0,.103,t)*(1-smooth(.132,.34,t))
            w=sign*p
            shift(hips,.119*w,-.087*p,.039*p)
            turn(hips,0,14*w,-6*w)
            lean(17*p,21*w,-29*w)
            turn(head,5*p,-9*w,-9*w)
            bend(34*p);cloth(w,16*p)
            for foot in ('Foot_L','Foot_R','Foot.L_5','Foot.R_45','foot.L_3','foot.R_11','Foot.L_92','Foot.R_89'):
                if foot in names:turn(foot,4*p,-18*w)
        elif name in ('StaffCombo','DashStaff','SkyTackle','MountStrike'):
            out=sample('Idle',t)
            def peak(at,width=.15):return np.exp(-((t-at)/width)**2)
            if name=='MountStrike':
                # Recover from the previous impact, chamber the shoulder, then drive down.
                p=1-smooth(0,.17,t)+smooth(.235,.406,t)
                shift(hips,-.105,-.065-.055*p,-.14)
                lean(-28+39*p,12-23*p,-6+11*p)
                turn('UpperArm.R_136',-161+86*p,10+14*p)
                turn('Forearm.R_134',-26+8*p)
                turn('UpperArm.L_101',-77+21*p,-17)
                for thigh,knee,foot,sign in [('Thigh.L_19','Knee.L_7','Main Knee.L_17',1),('Thigh.R_64','Knee.R_47','Main Knee.R_62',-1)]:
                    turn(thigh,-14,0,sign*14);turn(knee,10,0,-sign*12);turn(foot,10,0,-sign*12)
                cloth(1-2*p,-23+11*p)
            elif name=='SkyTackle':
                jump=peak(.28,.17);flight=smooth(.41,.51,t)*(1-smooth(.82,1.08,t))
                lean(17*jump+24*flight,0,8*jump)
                turn(hips,48*flight);turn(head,-38*flight)
                turn('UpperArm.R_136',-60*flight,31*jump)
                turn('UpperArm.L_101',-72*flight,-31*jump)
                cloth(jump-flight,55*flight)
            else:
                a=.41 if name=='DashStaff' else .215
                sweep=smooth(a-.137,a+.13,t)*2-1
                stab=peak(.512,.101) if name=='StaffCombo' else 0
                smash=peak(.825,.106) if name=='StaffCombo' else 0
                k=(1-smooth(a+.13,a+.29,t))*sweep
                shift(hips,.08*k,-.08-.12*smash,.14*stab)
                lean(12+16*stab+27*smash,46*k+21*stab,-11*k)
                turn('UpperArm.R_136',-20-37*stab+45*smash,62*k)
                turn('Forearm.R_134',-12+33*stab,17*k)
                turn('UpperArm.L_101',19,-21*k)
                cloth(k,24*smash)
        elif (hero and name=='Parry') or name in ('DeflectLeft','DeflectRight','BlockRecoil','BlockGlance','RainingSpears','ScarletSeven','CrimsonWave','CrossLeft','CrossRight','CatchLeft','CatchRight','GoldThrust','ForgeGreatsword','SwordTrinity','SpearTrinity','SpearPickup','SpearFlurry','Attack5_Eclipse'):
            from weapon_arts import weapon_pose
            weapon_pose(name,t,out,names,nodes)
        elif name=='UmbralBlink':
            p=sin(pi*u)**2
            lean(26*p,34*sin(2*pi*u),-17*p);shift(hips,.094*sin(2*pi*u),-.17*p,.059*p)
            bend(45*p);turn('UpperArm_R',-48*p,26*p);cloth(sin(2*pi*u),23*p)
        elif soldier and name=='Run':
            out=sample('Walk',u*lengths['Walk'])
            w=sin(2*pi*u)
            shift(hips,.022*w,-.035-.046*cos(4*pi*u),.054)
            # Keep the skull up and shoulders counter-rotating over the sprint.
            lean(-8+4*cos(4*pi*u)+3*sin(2*pi*u),16*w,-4*w)
            turn(head,-15+4*w,5*w+6*sin(2*pi*u-.55))
        elif name=='SwiftArts':
            out=sample('Attack1_SlashCombo',u*lengths['Attack1_SlashCombo'])
            angle=curve(t,(0,0),(.118,-1),(.29,1),(.435,.75),(.59,-1),(.77,-.49),(.9,1),(1.09,0))
            snap=sum(np.exp(-((t-k)/.085)**2) for k in [.233,.538,.869])
            shift(root,0,-.061*snap,.072*snap)
            lean(14*snap,28*angle,9*angle)
            turn('Upper Arm.R_41',-37*snap,36*angle,-21*angle)
            shift('ArmIK.r_87',.38*angle,.11*snap,.35*snap)
            turn('Hand.R_86',-35*snap,42*angle)
        elif name in ('BiteLaunch','BiteHold'):
            out=sample('Idle',u*lengths['Idle'])
            leap=name=='BiteLaunch'
            surge=smooth(.04,.46,u) if leap else 1+.09*sin(4*pi*u)
            air=sin(pi*u)**2 if leap else .08*sin(4*pi*u)
            shift(root,-.16*surge,.37*air,.19*surge)
            lean(22*surge-13*air,6*sin(2*pi*u),-6*surge)
            turn(head,-13*surge+7*sin(4*pi*u),9*surge)
            bend(35*air+13*surge)
            for sign,limb,arm in [(-1,'ArmIK.r_87','Upper Arm.R_41'),(1,'ArmIK.l_69','Upper Arm.L_34')]:
                shift(limb,-sign*.104*surge,.394*surge,.57*surge)
                turn(arm,-65*surge,-12*sign*surge)
        elif name in ('PoiseBreak','BraceBite'):
            w=sin(4*pi*u)
            if name=='PoiseBreak':
                power=curve(u,(0,0),(.12,1),(.57,.8),(.84,.56),(1,0))
                bend(51*power);shift(hips,0,-.178*power,-.064*power)
                lean(37*power,9*power,-7*power);turn(head,17*power)
                turn('UpperArm_R',32*power);turn('UpperArm_L',-17*power)
            else:
                bend(34+6*w);shift(hips,.033*sin(2*pi*u),-.095+.021*w,-.08)
                lean(-14+6*w,7*sin(2*pi*u),5*w)
                for sign,side in [(1,'L'),(-1,'R')]:
                    turn('UpperArm_'+side,-72+7*w,sign*8,sign*8,True)
                    turn('Forearm_'+side,-52+14*w,0,0,True)
            cloth(w,8*w)
        elif name in ('CrimsonHover','CrimsonFire','WindSlice','CrimsonWard','AirDash'):
            w=sin(2*pi*u);wind=sin(pi*u)
            cast=0*wind if name=='CrimsonHover' else wind
            sweep=sin(2*pi*u) if name=='WindSlice' else 0*w
            dash=cast if name=='AirDash' else 0*w
            shift(hips,.025*w,.057*w-.11*dash,.065*cast)
            lean(4*w+44*dash,32*sweep,6*w+6*cast)
            turn(hips,-5+5*w-24*dash,-11-10*sweep,6*wind-7*dash)
            for sign,side in [(1,'L'),(-1,'R')]:
                turn('UpperArm_'+side,-21-59*cast+82*dash,sign*7+52*sweep,sign*(34+8*w+17*cast),True)
                turn('Forearm_'+side,-39+27*cast,0,0,True)
                trail=sin(2*pi*u-.6*sign)
                # The trailing knee and toe lag changes of speed and casting direction.
                thigh=(-32 if sign>0 else 8)+9*trail+sign*11*cast+45*dash
                knee=(53 if sign>0 else 24)-9*sin(2*pi*u-.92*sign)+sign*8*sweep+8*dash
                turn('Thigh_'+side,thigh,-6*sign,sign*(5+4*wind),True)
                turn('Shin_'+side,knee,absolute=True)
                turn('Foot_'+side,47+5*sin(2*pi*u-1.48*sign)-.35*knee,sign*5,sign*3,True)
            cloth(w,18+32*dash)
        elif name in ('AstralCleave','SlipStep','EscapeStep'):
            out=sample('Idle',u*lengths['Idle'])
            wind=sin(pi*u)
            if name in ('SlipStep','EscapeStep'):
                shift(hips,.07*sin(2*pi*u),-.145*wind,0)
                lean(21*wind,8*wind,-17*wind);bend(32*wind)
            elif name=='AstralCleave':
                swing=curve(u,(0,0),(.39,1),(.52,.87),(.68,-.45),(.82,-.52),(1,0))
                lean(17*wind-21*swing,44*swing,11*wind)
                turn('UpperArm_R',-78*wind-88*swing,15*swing,-24*wind,True)
                turn('Forearm_R',-22*wind,0,0,True)
                bend(27*wind);shift(hips,0,-.09*wind,.085*wind)
            cloth(sin(2*pi*u),15*wind)
        elif mage and name in ('Idle','MartialCombo','EnhancedMagicPunch','TeleportPunch','LiverStrike',
                             'SpinningBackfist','SupermanPunch','FlyingKnee','Roundhouse','SpinKickCombo','MagicBarrage'):
            apply_boxing(name,t,out,names,nodes,folder)
        elif name in ('TurnLeft','TurnRight'):
            sign=1 if name=='TurnLeft' else -1
            if not simple:out=sample('Idle',u*lengths['Idle'])
            if mage:apply_boxing('Idle',t,out,names,nodes,folder)
            w=sin(pi*u)
            lean(5*w,sign*24*sin(2*pi*u),-sign*7*w)
            shift(hips,.075*sign*sin(2*pi*u),-.052*w,.03*w)
            turn(hips,0,sign*(-18*sin(2*pi*u)))
            cloth(sign*w,8*w)
            if simple and not witch:
                for side,k in [('L',1),('R',-1)]:
                    lift=np.maximum(0,k*sign*sin(2*pi*u))**2
                    turn('Thigh_'+side,-31*lift,sign*13*w,k*8*lift)
                    turn('Shin_'+side,47*lift);turn('Foot_'+side,-16*lift)
            else:bend(21*w)
        elif name in diagonals or name in ('StrafeLeft','StrafeRight','Retreat','GuardStep','HoverTurn','Bound','Walk','Run'):
            dx={'StrafeLeft':1,'StrafeRight':-1,'HoverTurn':.65}.get(name,0)
            dz=-1 if name=='Retreat' else 1 if name in ('GuardStep','Bound','Walk','Run') else 0
            if name in diagonals:dx,dz=np.array(diagonals[name])/np.sqrt(2)
            if not simple or witch:
                srcclip='Walk' if beast else name if name in ('Run','Walk') and not witch else 'Idle'
                out=sample(srcclip,u*lengths[srcclip])
            if mage:
                apply_boxing('Idle',t,out,names,nodes,folder)
                guard_pose=out.copy()
            if not ((soldier or rifle) and name=='Walk'):locomotion(dx,dz)
            if name=='HoverTurn':turn(hips,0,21*sin(2*pi*u))
            if not witch and not beast:
                run=name=='Run'
                bob,sway,twist,legs=gait(folder,u,run)
                shift(hips,sway*.55,bob*(.93 if run else 1.42),0)
                turn(hips,0,.92*twist,2.7*cos(2*pi*u))
                lean((8 if run else 0)*dz,-1.2*twist,1.7*sin(2*pi*u))
                for side,(fwd,up) in legs.items():
                    if simple:
                        flex=13+up*(185 if run else 228)
                        swing=fwd*dz*79
                        turn('Thigh_'+side,-swing-.58*flex,0,dx*fwd*53,True)
                        turn('Shin_'+side,flex,absolute=True)
                        turn('Foot_'+side,swing-.42*flex+up*74,0,-dx*fwd*53,True)
                        if mage:
                            # Retain the actual guard through every shuffle.
                            for link in ('Shoulder','UpperArm','Forearm','Hand'):
                                key=names[link+'_'+side],'rotation'
                                out[key]=guard_pose[key]
                            turn('UpperArm_'+side,fwd*21)
                        elif run:turn('Forearm_'+side,-31)
                    elif name=='Walk':
                        thigh=('thigh.L_6' if side=='L' else 'thigh.R_14') if rifle else ('Thigh.L_17' if side=='L' else 'Thigh.R_25')
                        turn(thigh,-13*fwd-30*up)
            if beast and name=='Bound':
                leap=np.maximum(0,sin(4*pi*u))**2
                shift(hips,0,.175*leap,.075*sin(4*pi*u))
                lean(9*cos(4*pi*u),0,4*sin(2*pi*u))
        elif name=='Brake':
            strain=curve(u,(0,0),(.32,1),(.57,.66),(1,0))
            lean(-12*strain,10*strain,4*strain);bend(32*strain)
            shift(root,0,-.076*strain,.054*strain);cloth(strain,13*strain)
        elif name.startswith('Hit'):
            reaction(*{'HitFront':(0,-1),'HitBack':(0,1),'HitLeft':(-1,0),'HitRight':(1,0)}[name])
        elif name=='Death' or name=='Rise':
            if name=='Rise':u=1-u
            fall()
        elif name in ('SwordSlash','Backhand','ComboFinish','HeavyCleave','Riposte'):strike(name)
        elif name=='Attack3_OverheadSlam':slam()
        elif name=='Reload':
            cock=sin(pi*u)**.55
            lean(13*cock,-24*cock,5*cock)
            turn('UpperArm_R',-25*cock,32*cock);turn('Forearm_R',-41*cock)
            turn('UpperArm_L',-28*cock,-47*cock);turn('Forearm_L',-(54+8*cos(12*pi*u))*cock)
            turn('Hand_L',15*sin(12*pi*u)*cock,0,-18*cock);turn(head,18*cock)
        elif name=='BlinkStep':
            stretch=sin(pi*u)
            shift(hips,0,-.14*stretch,.06*stretch);lean(27*stretch,15*stretch)
            bend(42*stretch);turn('UpperArm_L',43*stretch);turn('UpperArm_R',-43*stretch)
        else:
            out=sample(name,t)
            action(name)
        if name in diagonals or name in ('Walk','Run','StrafeLeft','StrafeRight','Retreat','GuardStep','HoverTurn','Bound'):
            # Ease out secondary motion at the repeat point, including the tip of the cape.
            for (node,kind),keys in out.items():
                if len(keys)!=len(u):continue
                weight=smooth(.82,1,u)
                if kind=='rotation':
                    delta=(R.from_quat(keys[0])*R.from_quat(keys[-1]).inv()).as_rotvec()
                    keys[:]=(R.from_rotvec(weight[:,None]*delta)*R.from_quat(keys)).as_quat()
                else:keys+=weight[:,None]*(keys[0]-keys[-1])
        # Offset pelvis and shoulder rhythms to keep each profile readable in motion.
        w=sin(2*pi*u);q=cos(2*pi*u)
        if name=='Idle':
            if soldier or rifle:
                lean(6+2*w,-27+5*w,3*q)
                shift(hips,.028*w,-.047+.014*q,.024*q);bend(16+3*w)
                if soldier:
                    shift('ArmIK.r_87',.043*q,.14+.055*w,.13)
                    turn('Upper Arm.R_41',-24-6*w,15+5*q)
            if beast:
                lean(11+4*w,-18+6*w,-6*q)
                shift(hips,.08*w,-.082+.027*q,.038*q)
                turn('UpperArm.R_136',-27-8*w,16*q)
            if witch:
                lean(-5,-19+6*w,3*w);turn('Forearm_L',-38+7*w,12*q)
                turn('Hand_L',12*q,20*w);shift(hips,.047*w,.06+.052*q,0)
        if name in diagonals or name in ('Run','Walk','GuardStep','StrafeLeft','StrafeRight','Retreat','Bound','Brake'):
            lean(3+2*q,-(16 if soldier or knight or hero else 9)+4*w,3*w)
            if soldier:turn('Upper Arm.R_41',-28+9*q,14*w)
            if knight:turn('Forearm_R',-19+5*w,-7*q)
            if beast:turn('Head_153',4*w,10*q);cloth(w,11+6*q)
        if name in ('SwiftArts','Attack1_SlashCombo','Attack2_LungingCleave','BayonetStab','StaffCombo','DashStaff','CastBloodArrows','CastRedOrb','CrimsonFire','WindSlice','CrimsonWard','ShootRecoil','Attack2_DoubleSweep','Attack1_HeavySlash'):
            beats={'SwiftArts':[.22,.54,.88],'StaffCombo':[.21,.49,.81],'BayonetStab':[.44],'Attack2_DoubleSweep':[.43,.93],'Attack1_HeavySlash':[.62],'CastRedOrb':[.48],'CastBloodArrows':[.82]}
            drive=sum((-1)**j*(np.exp(-((t-h-.043)/.107)**2)-np.exp(-((t-h+.114)/.114)**2)) for j,h in enumerate(beats.get(name,[.49*length])))
            drive*=smooth(0,.07,u)*(1-smooth(.86,1,u))
            lean(6*drive,18*drive,6*drive);shift(hips,.032*drive,-.035*abs(drive),.058*drive)
            if soldier:turn('Upper Arm.L_34',22*drive,-19*drive);bend(9*abs(drive))
            if witch or hero:turn('Hand_L',-21*drive,37*drive);cloth(drive,12*drive)
        if soldier and name=='Run':
            # The root-level hand controls do not inherit the shoulder swing.
            # Rebuild their targets by tracing each arm through its rest offsets.
            from kinetics import align
            @lru_cache(None)
            def rest(i):
                return rest(parent[i])@matrix(i) if i in parent else matrix(i)
            @lru_cache(None)
            def sample_pose(i):
                mats=np.tile(matrix(i),(len(t),1,1))
                if (i,'rotation') in out:
                    mats[:,:3,:3]=R.from_quat(out[i,'rotation']).as_matrix()*np.linalg.norm(matrix(i)[:3,:3],axis=0)
                if (i,'translation') in out:mats[:,:3,3]=out[i,'translation']
                return sample_pose(parent[i])@mats if i in parent else mats
            def orient(i,delta,target):
                frame=sample_pose(parent[i])[:,:3,:3]
                basis=R.from_matrix(frame/np.linalg.norm(frame,axis=1)[:,None,:])
                q=R.from_quat(out.get((i,'rotation'),base(i,'rotation')))
                out[i,'rotation']=(basis.inv()*align(delta,target)*basis*q).as_quat()
                sample_pose.cache_clear()
            for sign,A,B,H,C in [(-1,'Upper Arm.R_41','Forearm.R_39','Hand.R_86','ArmIK.r_87'),
                                (1,'Upper Arm.L_34','Forearm.L_32','Hand.L_68','ArmIK.l_69')]:
                arm,elbow,hand,control=[names[k] for k in (A,B,H,C)]
                drive=-sign*sin(2*pi*u-.38)
                lag=-sign*sin(2*pi*u-.87)
                orient(arm,sample_pose(elbow)[:,:3,3]-sample_pose(arm)[:,:3,3],
                    xyz(sign*.135,-.28+.071*drive**2,-.095+.254*drive))
                local=np.linalg.inv(rest(elbow))@rest(hand)[:,3]
                orient(elbow,sample_pose(elbow)[:,:3,:3]@local[:3],
                    xyz(-sign*.074,-.101+.198*lag,.30+.084*drive))
                wrist=sample_pose(elbow)@local
                out[control,'translation']=(np.linalg.inv(sample_pose(parent[control]))@wrist[:,:,None])[:,:3,0]
                sample_pose.cache_clear()
                # Point the leading edge clear of the legs and let the fingers lag the elbow.
                if sign<0:
                    blade=names['Sword_85']
                    tip=sample_pose(blade)@np.array([-143.,148.6,141.84,1.])
                    orient(hand,tip[:,:3]-wrist[:,:3],xyz(-.47,-.19+.41*lag,1))
                else:turn(H,25*lag,-14*drive,-13)
        if hero and name in ('KickFree','DodgeRoll'):
            from poise_motion import support
            support(t,out,names,nodes)
        if hero and (name in diagonals or name in ('Walk','Run','Retreat','StrafeLeft','StrafeRight','Brake','TurnLeft','TurnRight')):
            from poise_motion import carry
            carry(t,out,names,nodes,name)
        results[name]=(t,out)
    from exile import moves,gloves
    moves(role,results,names,nodes)
    from return_motion import author
    author(role,results,names,nodes)
    # Ensure a new action cannot inherit a different clip's unkeyed pose.
    keys=sorted(set().union(*(o.keys() for _,o in results.values())))
    def store(arr,scalar=False):
        arr=np.asarray(arr,dtype='<f')
        assert np.isfinite(arr).all()
        data.extend(bytes(-len(data)%4))
        v={'buffer':0,'byteOffset':len(data),'byteLength':arr.nbytes}
        data.extend(arr.tobytes());doc['bufferViews'].append(v)
        a={'bufferView':len(doc['bufferViews'])-1,'componentType':5126,'count':len(arr),'type':'SCALAR' if scalar else 'VEC'+str(arr.shape[1])}
        if scalar:a.update(min=[float(arr[0])],max=[float(arr[-1])])
        doc['accessors'].append(a)
        return len(doc['accessors'])-1
    doc['animations']=[]
    constants={}
    for name,(t,out) in results.items():
        a={'name':name,'samplers':[],'channels':[]}
        time=store(t,True);short=store(t[[0,-1]],True)
        for (i,p) in keys:
            vals=out.get((i,p))
            if vals is None:vals=np.tile(base(i,p),(2,1))
            if p=='rotation':
                vals=vals/np.linalg.norm(vals,axis=1)[:,None]
                dot=np.sum(vals[:-1]*vals[1:],1)
                vals[1:]*=np.cumprod(np.where(dot<0,-1,1))[:,None]
            static=np.max(np.abs(vals-vals[0]))<1e-6
            if static:
                token=vals[0].astype('<f').tobytes()
                if token not in constants:constants[token]=store(vals[[0,0]])
                track=constants[token]
            else:track=store(vals)
            a['channels'].append({'sampler':len(a['samplers']),'target':{'node':i,'path':p}})
            a['samplers'].append({'input':short if static else time,'output':track,'interpolation':'LINEAR'})
        doc['animations'].append(a)
    if hero:gloves(doc,data)
    # Repack the edited views, omitting superseded tracks and vertex data.
    # Retain original images, inverse bind matrices, indices and material data.
    packed=bytearray()
    for view in doc['bufferViews']:
        offset=view.get('byteOffset',0)
        packed.extend(bytes(-len(packed)%4))
        view['byteOffset']=len(packed)
        packed.extend(data[offset:offset+view['byteLength']])
    data=packed
    doc['buffers'][0]['byteLength']=len(data)
    doc['asset']['generator']+=' + MagiKill Motion'
    desc=json.dumps(doc,separators=(',',':')).encode()
    desc+=b' '*(-len(desc)%4);data.extend(bytes(-len(data)%4))
    dest.mkdir(exist_ok=True,parents=True)
    target=dest/src.name
    target.write_bytes(struct.pack('<4sIIII',b'glTF',2,28+len(desc)+len(data),len(desc),0x4e4f534a)+desc+struct.pack('<II',len(data),0x004e4942)+data)
    if beast:
        import io
        archive=io.BytesIO()
        with zipfile.ZipFile(archive,'w',compression=zipfile.ZIP_DEFLATED) as pack:
            pack.write(target,target.name)
        data=archive.getvalue()
        target.with_suffix('.zip.001').write_bytes(data[:7500000])
        target.with_suffix('.zip.002').write_bytes(data[7500000:])
    print(role,len(results),target.stat().st_size,flush=True)

if __name__=='__main__':
    src,dest,folder=map(Path,sys.argv[1:])
    assert src.resolve()!=dest.resolve()
    for path in sorted(src.glob('*_rigged.glb')):build(path,dest)
