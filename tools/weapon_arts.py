"""Full body weapon poses in avatar space. +Z is forward, +X is anatomical left."""
import numpy as np
from scipy.spatial.transform import Rotation as R
from kinetics import curve,step,vector,solve,align

def weapon_pose(name,t,out,names,nodes):
    z=t*0
    V=lambda x=0,y=0,w=0:vector(z,x,y,w)
    def e(x=0,y=0,r=0):return R.from_euler('YXZ',V(y,x,r),degrees=True)
    def pos(k):return np.array(nodes[names[k]]['translation'])
    def rot(k,q):out[names[k],'rotation']=q.as_quat()
    def pulse(at,a=.13,b=.18):
        return np.where(t<at,step(t,at-a,at),1-step(t,at,at+b))
    def K(*v):return curve(t,*zip(times,v))
    vark=name in ('Attack5_Eclipse','ScarletSeven','CrimsonWave','CrossLeft','CrossRight')
    angle=z;lift=z;air=z;spin=z;travel=z;tuck=z
    defend=name in ('Parry','DeflectLeft','DeflectRight','BlockRecoil','BlockGlance')
    if defend:
        # Shoulder-led redirection, then elbow and wrist recovery to the same guard.
        if name=='Parry':
            times=[0,.056,.12,.27,.45]
            twist=K(-12,-24,-17,-20,-18);lean=K(8,16,11,12,11)
            drop=K(.043,.09,.071,.075,.071)
            pitch=K(57,41,46,49,46);yaw=K(0,48,42,40,42)
            grip=V(K(-.27,-.16,-.17,-.18,-.17),K(.98,1.14,1.10,1.08,1.10),K(.27,.48,.44,.43,.44))
        elif name.startswith('Deflect'):
            side=1 if name=='DeflectLeft' else -1
            times=[0,.036,.087,.143,.195,.24]
            twist=K(-18,-18+22*side,-18+51*side,-18+38*side,-18+9*side,-18)
            lean=K(11,18,5,3,9,11);drop=K(.071,.116,.098,.062,.067,.071)
            pitch=K(46,52,72,54,37,46)
            yaw=K(42,side*28,side*89,side*108,24+side*26,42)
            grip=V(-.17+side*K(0,.062,.253,.242,.064,0),
                   K(1.10,1.23,1.36,1.32,1.16,1.10),K(.44,.61,.53,.37,.34,.44))
            lift=K(0,.14,.19,.07,0,0)
        else:
            # Block compresses the stance. A heavier blow also pushes the edge aside.
            heavy=name=='BlockGlance'
            times=[0,.03,.075,.14,.205,.26 if heavy else .245]
            twist=K(-18,-13,6 if heavy else -6,-3 if heavy else -12,-21,-18)
            lean=K(11,4,-8 if heavy else -3,1,13,11)
            drop=K(.071,.088,.144 if heavy else .118,.101,.076,.071)
            pitch=K(46,40,62 if heavy else 36,49,43,46)
            yaw=K(42,54,85 if heavy else 61,58,37,42)
            grip=V(K(-.17,-.14,.015 if heavy else -.115,-.13,-.17,-.17),
                   K(1.1,1.2,1.24,1.19,1.07,1.1),K(.44,.38,.235,.326,.43,.44))
    elif name=='RainingSpears':
        # Direct each volley. Turn to the free shaft, reach out, catch, chamber and throw.
        times=[0,.36,.73,1.02,1.37,1.68,2.01,2.29,2.73,3.02,3.26,3.48,3.65,3.81,3.99,4.12,4.46]
        twist=K(-11,-36,14,-32,15,-35,21,-13,-31,-48,-26,-4,-37,-64,37,57,-12)
        lean=K(7,-8,19,-7,19,-7,22,8,4,12,17,14,-5,-16,26,39,9)
        drop=K(.06,.026,.15,.042,.14,.05,.16,.085,.076,.14,.15,.132,.067,.115,.19,.21,.07)
        pitch=K(41,12,85,14,86,14,89,67,51,75,93,90,81,85,98,117,47)
        yaw=K(-14,-44,8,-38,7,-43,9,-24,-63,-55,-28,0,-8,-6,1,18,-15)
        grip=V(K(-.3,-.49,-.1,-.55,-.09,-.58,-.09,-.46,-.4,-.35,-.59,-.73,-.51,-.43,-.09,.14,-.29),
               K(1.28,1.93,1.46,1.94,1.46,1.94,1.46,1.31,1.18,1.38,1.38,1.23,1.68,1.75,1.53,1.06,1.26),
               K(.3,.21,.84,.24,.85,.23,.85,.41,.21,.39,.25,.11,-.12,-.42,.95,.85,.35))
        lift=pulse(3.79,.2,.2)
    elif name=='ScarletSeven':
        # Cross the centre once per beat. Load the trailing hip on each reversal.
        phase=(t-.23)*np.pi/.27
        load=step(t,0,.104)*(1-step(t,1.91,2.0))
        yaw=111*np.sin(phase)*load-18*(1-load)
        twist=61*np.sin(phase+.26)*load
        lean=10+11*np.cos(phase)**2+6*pulse(1.85)
        drop=.084+.051*np.cos(phase)**2+.064*pulse(1.85)
        pitch=88+19*np.cos(phase+.42)+7*np.sin(phase)
        grip=e(0,yaw*.63).apply(V(-.09,1.23-.21*np.cos(phase),.71+.11*np.cos(phase)**2))
        lift=.45*np.sin(phase)**2*load
    elif name=='CrimsonWave':
        times=[0,.26,.53,.67,.83,.99,1.18,1.38]
        yaw=K(-18,-73,-134,-139,0,143,122,-18)
        pitch=K(51,79,100,106,93,81,65,52)
        lean=K(6,15,21,17,28,19,12,6)
        twist=K(-12,-47,-71,-76,16,81,65,-12)
        drop=K(.06,.14,.22,.23,.14,.07,.13,.06)
        grip=e(0,yaw*.69).apply(V(-.08,1.26-.15*pulse(.66),.78))
        lift=pulse(.65,.18,.18)
    elif name.startswith(('Cross','Catch')):
        sign=-1 if name.endswith('Left') else 1
        times=[0,.062,.11,.198,.33]
        yaw=sign*K(-58,-23,6,76,34)
        pitch=K(68,47,56,72,46)
        lean=K(11,22,6,-8,9)
        twist=sign*K(-41,-26,14,48,7)
        drop=K(.07,.114,.156,.1,.067)
        grip=V(sign*K(-.51,-.29,-.12,.43,.12),K(1.21,1.32,1.47,1.63,1.31),K(.24,.55,.71,.46,.4))
    elif name=='GoldThrust':
        strike=pulse(.21,.109,.157)
        twist=-46+85*strike;lean=9+23*strike;drop=.085+.122*strike
        pitch=57+34*strike;yaw=-38+39*strike
        grip=V(-.4+.31*strike,1.26+.14*strike,.04+1.07*strike)
        lift=pulse(.108,.105,.102)
    elif name=='ForgeGreatsword':
        # Sink, leap, reach into rift, pull, hold over shoulders, drop, brace.
        times=[0,.17,.38,.56,.82,1.02,1.22,1.36,1.44,1.66,1.96]
        drop=K(.06,.23,.08,.03,.05,.07,.025,.11,.24,.18,.07)
        twist=K(-12,-42,-24,26,0,-42,-54,-10,24,20,-14)
        lean=K(7,31,3,-3,-14,-27,-20,15,49,38,8)
        pitch=K(43,50,44,26,3,-32,-53,63,108,107,46)
        yaw=K(-22,-56,-59,-32,-13,0,4,3,2,3,-20)
        grip=V(K(-.26,-.5,-.53,-.43,-.22,-.09,.01,-.04,-.04,-.08,-.32),
               K(1.26,.93,1.48,1.97,1.86,2.07,2.01,1.54,.89,.96,1.36),
               K(.35,.06,.23,.26,.48,.08,-.1,.63,.79,.71,.44))
        air=step(t,.18,.49)*(1-step(t,1.18,1.44))
        tuck=air
        travel=1.05*step(t,.44,1.43)
        lift=pulse(1.31,.16,.13)
    elif name=='SpearPickup':
        times=[0,.11,.28,.39,.55,.7]
        twist=K(-8,10,32,14,-27,-16)
        lean=K(8,27,45,29,-8,7)
        drop=K(.05,.13,.24,.18,.04,.063)
        pitch=K(10,6,3,0,23,52)
        yaw=K(0,0,0,-14,-36,-25)
        grip=V(K(-.28,-.23,-.08,-.14,-.3,-.35),K(1.21,1.09,.88,1.16,1.7,1.32),K(.24,.45,.83,.62,.36,.41))
    elif name=='SpearFlurry':
        beats=[.22,.405,.59,.775,.96,1.145,1.43]
        stabs=sum(pulse(k,.093 if i<6 else .16,.09 if i<6 else .22) for i,k in enumerate(beats))
        final=pulse(1.43,.16,.22)
        lean=8+15*stabs+11*final;twist=-37+62*stabs
        drop=.085+.056*stabs+.057*final
        pitch=88+6*np.sin(t*17)-7*stabs
        yaw=-11+15*stabs+6*np.cos(t*17)
        grip=V(-.38+.29*stabs,1.24+.1*np.sin(t*17)+.07*stabs,.094+.815*stabs+.1*final)
        lift=pulse(.113,.112,.107)+pulse(1.285,.12,.15)
        travel=.23*step(t,.06,.22)+.46*step(t,1.23,1.43)
    elif vark:
        # Wide low cut, reverse rising cut and a complete turning diagonal finisher.
        times=[0,.22,.38,.55,.72,.92,1.07,1.25,1.45,1.65,1.86,2.04,2.31]
        yaw=K(-21,-93,-128,0,125,133,0,-120,-103,0,0,58,0)
        pitch=K(86,96,110,101,84,62,81,122,98,54,92,120,73)
        twist=K(-8,-52,-69,16,79,65,-15,-74,-32,-26,23,52,-8)
        lean=K(6,16,23,29,13,-9,9,27,10,-15,19,34,8)
        spin=360*step(t,1.33,1.86)
        drop=K(.05,.11,.21,.155,.09,.05,.13,.18,.16,.055,.19,.25,.063)
        grip=e(0,yaw*.64).apply(V(-.11,K(1.41,1.24,.91,1.02,1.46,1.75,1.49,.84,1.07,1.78,1.29,.88,1.31),.78))
        lift=pulse(.42,.16,.13)+pulse(1.68,.19,.18)
        travel=.52*step(t,.27,.55)+.45*step(t,.85,1.07)+1.1*step(t,1.44,1.86)
    else:
        # A shoulder-height sweep, reverse diagonal and lunging thrust.
        times=[0,.17,.31,.46,.62,.79,.95,1.1,1.28,1.48,1.59,1.88]
        yaw=K(-19,-85,-118,0,122,98,0,-81,-31,0,2,-22)
        pitch=K(47,75,93,93,99,31,76,109,84,90,90,51)
        twist=K(-13,-44,-64,13,72,49,-12,-58,-51,32,31,-13)
        lean=K(7,16,17,21,11,-12,14,27,12,31,29,7)
        drop=K(.07,.12,.16,.11,.08,.03,.11,.17,.17,.19,.17,.07)
        grip=e(0,yaw*.65).apply(V(-.13,K(1.33,1.24,1.14,1.18,1.25,1.8,1.42,.92,1.1,1.23,1.2,1.34),K(.41,.57,.69,.84,.63,.52,.83,.61,.08,1.09,1.02,.38)))
        lift=pulse(.31,.16,.15)+pulse(1.31,.13,.17)
        travel=.35*step(t,.19,.46)+.27*step(t,.76,.95)+.88*step(t,1.24,1.48)
    sway=.052*np.sin(np.radians(twist))
    advance=.06+lean*.002
    hip=e(0,spin+twist*.4)
    spine=e(lean*.6,twist*.33,-twist*.06)
    top=e(lean*.4,twist*.27,-twist*.05)
    torso=hip*spine*top
    origin=pos('Hips')+V(sway,-drop,advance)
    out[names['Hips'],'translation']=origin
    rot('Hips',hip);rot('Spine',spine);rot('Chest',top)
    rot('Neck',e(-lean*.34,-twist*.25));rot('Head',e(-lean*.52,-twist*.49))
    chest=origin+hip.apply(pos('Spine'))+(hip*spine).apply(pos('Chest'))
    orient=e(pitch,spin+yaw)
    grip=e(0,spin).apply(grip)
    for side,sign in [('R',-1),('L',1)]:
        k=lambda a:a+'_'+side
        shoulder=e(0,-sign*10,sign*5)
        rot(k('Shoulder'),shoulder)
        joint=chest+torso.apply(pos(k('Shoulder')))+(torso*shoulder).apply(pos(k('UpperArm')))
        hand=grip.copy()
        if side=='L':
            hand+=orient.apply(V(0,.24 if name.startswith('Spear') else -.179,0))
            if name=='SpearPickup':hand=chest+V(.41,-.18,.28)
            if defend:hand=grip+orient.apply(V(0,-.12,0))+V(.07,.02,0)
            if name=='RainingSpears':
                point=pulse(3.78,.56,.23)
                call=pulse(.73)+pulse(1.37)+pulse(2.01)
                hand=chest+V(.5-.32*point,-.16+.24*point+.19*call,.25+.46*point-.23*pulse(4.05))
        a,b,frame=solve(pos(k('Forearm')),pos(k('Hand')),hand-joint,e(0,spin).apply(V(sign*.72,-1,-.28)),torso*shoulder)
        rot(k('UpperArm'),a);rot(k('Forearm'),b)
        # The baked obsidian blade points down and forward in the hand bind pose.
        if vark and side=='R':
            vec=pos('BladeTip')-pos('BladeBase')
            ref=align(V(*vec),V(0,1,0))
        else:ref=e()
        rot(k('Hand'),frame.inv()*orient*ref)
        where=origin+hip.apply(pos(k('Thigh')))
        roll=lift if side=='L' else np.interp(t-.21,t,lift)
        if vark and side=='R':roll+=pulse(.92,.16,.14)
        foot=e(0,spin).apply(V(sign*(.14 if defend else .175),(.09 if defend else .105)+.132*roll+(.36 if sign>0 else .24)*tuck,sign*.171+(.1 if sign>0 else -.32)*air))
        # Foot placement follows each timed step. The pelvis moves over the planted foot.
        carried=np.interp(t+sign*.065,t,travel)-travel
        foot[:,2]+=carried
        a,b,frame=solve(pos(k('Shin')),pos(k('Foot')),foot-where,e(0,spin).apply(V(sign*.15,0,1)),hip)
        rot(k('Thigh'),a);rot(k('Shin'),b);rot(k('Foot'),frame.inv()*e(22*roll+32*air,spin+sign*8+twist*.28))
    for j,key in enumerate(['Cloak_Top','Cloak_Mid','Cloak_Bot']):
        lag=np.interp(t-.046*(j+1),t,twist+spin)
        rot(key,e(4+12*air+7*lift,.16*(lag-twist-spin),-twist*.05))
