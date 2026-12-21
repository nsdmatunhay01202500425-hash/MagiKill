"""Additional move curves and skinned knuckles. Inputs are the edited motion tracks."""
import numpy as np
from scipy.spatial.transform import Rotation as R
from kinetics import step
from poise_motion import grip_arms

def moves(role,results,names,nodes):
    library={
      'player':{
        'ShoulderDrive':('Idle',.55),'LowSweep':('Backhand',.72),'Pommel':('Parry',.46),
        'Boot':('StoneLift',.62),'ReverseFang':('Backhand',.59),'LowRat':('RisingCut',.75),
        'BrokenTempo':('SwordSlash',.84),'CatchSteel':('DeflectPoint',.58),'Desperate':('WheelCut',.63),
        'Scavenge':('Riposte',.82),'PalmRush':('StepThrust',.88),'DrawSteel':('Idle',.52),'StreetGuard':('Idle',1.68),
        'CrossDraw':('AimRevolver',.41),'Pounce':('StoneFall',.94),'SpearForm':('StepThrust',.81)},
      'varkhen':{'Cataclysm':('Attack3_OverheadSlam',1.87),'WolfPursuit':('VaultBreaker',2.28),'BloodMoon':('WolfReturn',1.24),
        'OathWrath':('AuraCharge',1.03),'ExecutionGrip':('Attack4_ThrustLunge',1.3),'Aftershock':('Attack1_HeavySlash',1.42)},
      'grim':{'ThunderCage':('HandSignCast',1.54),'Judgement':('SummonSpearFromSpace',1.78),'LightningClone':('SpinKickCombo',1.33),
        'Reversal':('CatchLeft',.87),'HeavenPiercer':('FlyingKnee',1.54),'HundredFists':('MagicBarrage',2.22)},
      'scourger':{'PredatorVault':('SkyTackle',1.23),'Impale':('DashStaff',1.21),'Cyclone':('Attack3_WhirlwindCleave',1.68),
        'Recall':('StaffCombo',1.6),'WildHunt':('Bound',1.86),'Frenzy':('GreenAuraSurge',1.17),'WingGust':('GreenAuraSurge',1.04)},
      'kings':{'CorpseBurst':('CastRedOrb',1.31),'Tether':('CastBloodArrows',1.8),'Possess':('SummonUndead',1.11),
        'BoneArmor':('Idle',1.1),'Sacrifice':('SummonUndead',1.45),'Grasp':('CastBloodArrows',1.65)}}
    for name,(base,duration) in library.get(role,{}).items():
        old,data=results[base]
        t=np.linspace(0,duration,round(50*duration)+1);u=t/duration
        ratio={'WolfPursuit':3,'HundredFists':2,'WildHunt':3,'PalmRush':3}.get(name,1)
        f=(u*ratio)%1;f[-1]=1
        if name=='BrokenTempo':f=np.interp(u,[0,.16,.53,.69,1],[0,.24,.27,.59,1])
        if name=='Recall':f=np.interp(u,[0,.28,.48,.76,1],[0,.39,.49,.63,1])
        if name=='Cataclysm':f=np.interp(u,[0,.48,1],[0,.514,1])
        pose={}
        for (i,p),a in data.items():
            a=np.asarray(a)
            if a.ndim==1:a=np.tile(a,(len(old),1))
            if p=='rotation':
                a=a.copy();a[1:]*=np.cumprod(np.where((a[:-1]*a[1:]).sum(1)<0,-1,1))[:,None]
            pose[i,p]=np.column_stack([np.interp(f*old[-1],old,b) for b in a.T])
        z=u*0
        def V(x=0,y=0,a=0):return np.column_stack((x+z,y+z,a+z))
        def E(x=0,y=0,r=0):return R.from_euler('YXZ',V(y,x,r),degrees=True)
        def turn(n,x=0,y=0,r=0,replace=False):
            i=names[n];k=i,'rotation';q=E(x,y,r)
            pose[k]=(q if replace else R.from_quat(pose.get(k,nodes[i].get('rotation',[0,0,0,1])))*q).as_quat()
        pulse=np.sin(np.pi*u)**2
        beat=np.sin(2*np.pi*u)
        if role=='player':
            h=names['Hips'],'translation'
            if h not in pose:pose[h]=np.tile(nodes[h[0]]['translation'],(len(t),1))
            if name in ('Boot','LowRat','LowSweep','Pommel','CatchSteel','ShoulderDrive'):
                depth={'Boot':.033,'LowRat':.254,'LowSweep':.19,'Pommel':.06,'CatchSteel':.086,'ShoulderDrive':.117}[name]
                pose[h]+=V(.075*beat,-depth*pulse,.043*pulse)
                turn('Spine',(-31 if name=='Boot' else 23)*pulse,21*beat)
                if name=='Boot':
                    chamber=step(u,.08,.33)*(1-step(u,.64,.94))
                    turn('Thigh_R',-97*chamber,-7*chamber,-10*chamber,True)
                    turn('Shin_R',84*chamber-72*pulse,replace=True)
                    turn('Foot_R',-14*chamber,replace=True)
                elif name=='LowRat':
                    for side in ('L','R'):
                        turn('Thigh_'+side,-38*pulse);turn('Shin_'+side,75*pulse)
                elif name=='ShoulderDrive':
                    drive=step(u,.15,.46)*(1-step(u,.51,.92))
                    turn('Chest',-9*drive,-42*drive,16*drive)
                    turn('Head',-18*drive,29*drive,-14*drive)
                    turn('UpperArm_L',-32*drive,-24*drive,-13*drive,True)
                    turn('Forearm_L',-67-37*drive,16*drive,replace=True)
                    turn('Thigh_L',-39*drive);turn('Shin_L',49*drive)
                    grip_arms(t,pose,names,nodes,V(-.31-.05*drive,.91-.16*drive,.29-.27*drive),E(110,-39-46*drive,-18),z,z,pulse)
                elif name=='LowSweep':
                    turn('Thigh_L',-49*pulse);turn('Shin_L',64*pulse)
                    turn('Thigh_R',-16*pulse);turn('Shin_R',31*pulse)
                    turn('Chest',8*pulse,23*beat,-12*pulse)
                    turn('Head',-25*pulse,-13*beat,9*pulse)
                elif name=='Pommel':
                    grip_arms(t,pose,names,nodes,V(-.13,1.13+.17*pulse,.32+.38*pulse),E(-74*pulse,32*beat),z,z,pulse)
            if name in ('ReverseFang','Desperate'):
                flip=step(u,.055,.28)*(1-step(u,.7,.95))
                turn('Forearm_R',-9*flip,-24*flip,13*flip)
                turn('Hand_R',0,0,19*flip)
                turn('UpperArm_L',30*pulse,-47*pulse)
            if name=='StreetGuard':
                turn('Spine',9+2*beat,12+3*beat,-7)
                turn('Head',-6,15*beat,4)
                pose[h]+=V(.032*beat,-.03-.014*pulse,.01*beat)
                grip_arms(t,pose,names,nodes,V(-.31+.025*beat,.91+.043*beat,.29+.047*beat),
                          E(113+4*beat,-32+7*beat,-18),1+z,z,.82+.12*beat)
            if name in ('DrawSteel','CrossDraw'):
                lift=step(u,.04,.84)
                grip_arms(t,pose,names,nodes,V(-.31+.2*lift,.86+.24*lift,.018+.44*lift),
                          E(104-44*lift,-147+162*lift,-18*beat),1-step(u,.55,.93),z,pulse)
            if name=='Pounce':
                turn('Thigh_R',-52*pulse);turn('Shin_R',81*pulse)
            if name=='SpearForm':turn('Spine',8*pulse,-18*beat)
        if role in ('varkhen','grim','kings'):
            turn('Chest',6*beat,(-19 if role=='grim' else 17)*pulse,8*beat)
            if name in ('Grasp','Judgement','ThunderCage','BoneArmor','OathWrath','Sacrifice'):
                for s,d in [('R',-1),('L',1)]:turn('UpperArm_'+s,-61*pulse,16*beat,d*39*pulse)
            if name=='ExecutionGrip':
                turn('UpperArm_L',-96*pulse,-12,12,True);turn('Forearm_L',-12-47*step(u,.45,.65),replace=True)
        if role=='scourger':
            turn('Chest_161',-19*beat,27*pulse)
            turn('UpperArm.R_136',-54*pulse,36*beat)
            for s,d,n in [('L',1,76),('R',-1,110)]:turn('Wing1.'+s+'_'+str(n),-25*beat,d*28*pulse,d*16*beat)
        results[name]=t,pose

def gloves(doc,data):
    # Add thirty deforming phalanges. Build each gauntlet around the physical hilt axis.
    skin=doc['skins'][0];nodes=doc['nodes'];joints=skin['joints'];acc=doc['accessors']
    def get(i,fmt,dim):
        a=acc[i];b=doc['bufferViews'][a['bufferView']]
        return np.frombuffer(data,fmt,count=a['count']*dim,offset=b.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,dim).copy()
    def store(ar,kind='VEC3',fmt='<f'):
        a=np.asarray(ar,dtype=fmt);data.extend(bytes(-len(data)%4));off=len(data);data.extend(a.tobytes())
        doc['bufferViews'].append(dict(buffer=0,byteOffset=off,byteLength=a.nbytes))
        item=dict(bufferView=len(doc['bufferViews'])-1,componentType={'<f':5126,'<H':5123,'<I':5125}[fmt],count=len(a),type=kind)
        if kind=='VEC3':item.update(min=a.min(0).tolist(),max=a.max(0).tolist())
        acc.append(item);return len(acc)-1
    bind=list(get(skin['inverseBindMatrices'],'<f',16))
    prim=doc['meshes'][0]['primitives'][0];b=prim['attributes']
    orig=get(b['POSITION'],'<f',3);weights=get(b['WEIGHTS_0'],'<f',4);links=get(b['JOINTS_0'],'<H',4)
    points=[];normals=[];bones=[];faces=[[],[]]
    def capsule(a,b,r,j,mat=0):
        axis=b-a;axis/=np.linalg.norm(axis)
        x=np.cross(axis,np.eye(3)[np.argmin(abs(axis))]);x/=np.linalg.norm(x);y=np.cross(axis,x)
        first=len(points)
        for k,(c,angle) in enumerate([(a,-1.56),(a,-.75),(a,0),(b,0),(b,.75),(b,1.56)]):
            for n in range(10):
                q=2*np.pi*n/10;v=(x*np.cos(q)+y*np.sin(q))*np.cos(angle)+axis*np.sin(angle)
                points.append(c+r*v);normals.append(v);bones.append([j,0,0,0])
                if k:
                    i=first+10*k+n;l=first+10*k+(n+1)%10
                    faces[mat].extend([i-10,l-10,i,i,l-10,l])
    axis=R.from_euler('x',113,degrees=True).apply([0,1,0])
    for side,sign in [('R',-1),('L',1)]:
        node=next(i for i in joints if nodes[i]['name']=='Hand_'+side);id=joints.index(node)
        wrist=-bind[id].reshape(4,4).T[:3,3];center=wrist+np.array([0,-.0712,.0356])
        x=np.array([sign,0,0]);y=np.cross(axis,x)*sign
        # Retain the forearm seam and compress the original rigid digits into the palm pad.
        amount=np.clip((((links==id)*weights).sum(1)-.32)/.48,0,1)
        pad=wrist+np.array([.016*sign,-.025,.001])+(orig-wrist)*[.37,.36,.43]
        orig+=(pad-orig)*amount[:,None]
        base=center+x*.016-y*.021
        capsule(wrist,base,.029,id)
        # Padded cuff, two brass welts and overlapping reinforcements on the wrist.
        fore=(base-wrist)/np.linalg.norm(base-wrist)
        capsule(wrist+fore*.004,wrist+fore*.021,.035,id)
        tangent=np.cross(fore,x);tangent/=np.linalg.norm(tangent);normal=np.cross(tangent,fore)
        for pos in [.003,.019,.042]:
            ring=[wrist+fore*pos+(.035 if pos<.03 else .029)*(tangent*np.sin(phi)+normal*np.cos(phi)) for phi in np.linspace(0,2*np.pi,17)]
            for a,z in zip(ring,ring[1:]):capsule(a,z,.00165,id,int(pos<.03))
        capsule(center+x*.022-y*.011-axis*.028,center+x*.022-y*.011+axis*.027,.024,id)
        for f,label in enumerate(('Index','Middle','Ring','Little','Thumb')):
            if f==4:
                path=[center+axis*.036+x*.032,center+axis*.042-y*.026,center-x*.023-y*.019+axis*.019,center-x*.031+axis*.003]
            else:
                h=center+axis*(.033-.022*f)
                path=[h+x*.032-y*.004,h+x*.022+y*.026,h-x*.01+y*.03,h-x*.029+y*.009]
            parent=node;last=wrist
            for k in range(3):
                a=path[k];n=len(nodes)
                nodes[parent].setdefault('children',[]).append(n)
                nodes.append(dict(name=label+str(k+1)+'_'+side,translation=(a-last).tolist()))
                m=np.eye(4);m[:3,3]=-a;bind.append(m.T.flatten())
                joints.append(n);parent=n;last=a
                capsule(a,path[k+1],.0119 if f<3 else .0109,len(joints)-1,int(k==0 and f<4))
    b['POSITION']=store(orig);skin['inverseBindMatrices']=store(bind,'MAT4')
    attrs=dict(POSITION=store(points),NORMAL=store(normals),JOINTS_0=store(bones,'VEC4','<H'),WEIGHTS_0=store([[1,0,0,0]]*len(points),'VEC4'))
    for i,color in enumerate([[.021,.016,.014,1],[.225,.159,.071,1]]):
        doc['materials'].append(dict(name=['Worn leather','Knuckle plates'][i],pbrMetallicRoughness=dict(baseColorFactor=color,roughnessFactor=.69,metallicFactor=.25+i*.51)))
        doc['meshes'][0]['primitives'].append(dict(attributes=attrs,indices=store(faces[i],'SCALAR','<I'),material=len(doc['materials'])-1))
