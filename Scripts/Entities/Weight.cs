public sealed partial class BodyMotion
{
    private readonly Vector3[] plant=[default,default];
    private readonly float[] lockWeight=[0,0];
    private string plantedClip="";
    private float lastPhase;
    private Vector3 velocityBefore,inertia;
    private float readSide,readHeight,flinchWeight,flinchSide,flinchFront;
    internal void Wound(Vector3 vector,float size)
    {
        var actor=model.Body.GetParent<Node3D>();
        var local=actor.GlobalBasis.Inverse()*vector.Normalized();
        flinchWeight=Clamp(size/32,.25f,1);
        flinchSide=local.X;flinchFront=local.Z;
    }
    internal void Flow(float dt,Vector3 velocity)
    {
        var root=model.Body.GetParent<Node3D>();
        var force=(Flat(velocity)-velocityBefore).LimitLength(3.6f);
        velocityBefore=Flat(velocity);
        inertia=(inertia*Exp(-12*dt)+force*.037f).LimitLength(.17f);
        var local=root.GlobalBasis.Inverse()*inertia;
        var chest=role switch {Role.Marksman=>"chest_85",Role.Soldier=>"Torso_49",Role.Scourger=>"Chest_161",_=>"Chest"};
        float carry=role==Role.Varkhen?1.15f:.77f;
        flinchWeight*=Exp(-dt*10);
        if(ids.ContainsKey(chest))
            Offset(chest,V(-local.Z*.54f-.21f*flinchFront*flinchWeight,
                -.17f*flinchSide*flinchWeight,local.X*.68f+.18f*flinchSide*flinchWeight)*carry);
        if(ids.ContainsKey("Shoulder_R") && ids.ContainsKey("Shoulder_L"))
        {
            Offset("Shoulder_R",V(local.Z*.52f,local.X*.24f,local.X*.17f));
            Offset("Shoulder_L",V(local.Z*.34f,-local.X*.17f,local.X*.33f));
        }
        model.Sync();
    }
    // Each boot can anchor independently. A high heel, a long lunge or a
    // change of clip releases the anchor instead of dragging the hip back.
    internal void BraceFeet()
    {
        var clip=model.Clip;
        if(role is not (Role.Assassin or Role.Revenant or Role.Varkhen) ||
            !(clip.StartsWith("Attack") || clip.StartsWith("Turn") || clip.StartsWith("Cross") ||
              clip.StartsWith("Catch") || PlayerController.Cuts.Contains(clip) ||
              clip is "ScarletSeven" or "HeavyCleave" or "StoneLift" or "StoneFall" or "StoneWheel"
              or "MagicBarrage" or "MartialCombo" or "Boot" or "LowSweep" or "ShoulderDrive" or "ReverseFang"
              or "SpearTrinity" or "SwordTrinity" or "SpearFlurry" or "Riposte"))
        {plantedClip="";return;}
        var root=model.Body.GetParent<Node3D>();
        float u=(float)model.Player.CurrentAnimationPosition/model.Length(clip);
        if(clip!=plantedClip || u<lastPhase)Array.Clear(lockWeight);
        plantedClip=clip;lastPhase=u;
        float sole=role==Role.Assassin?.09f:.105f;
        if(!FlatStage && root.GlobalPosition.Y-PlainsGenerator.Ground(root.GlobalPosition.X,root.GlobalPosition.Z)>.21f)return;
        for(int i=0;i<2;i++)
        {
            var s=i==0?"R":"L";
            var end="Foot_"+s;
            var pose=B.GetBoneGlobalPose(ids[end]);
            var p=B.ToGlobal(pose.Origin);
            float lift=p.Y-root.GlobalPosition.Y-sole;
            if(lift>.094f || Flat(plant[i]-p).Length()>.38f || (clip=="Boot" && i==0))
            {lockWeight[i]=0;continue;}
            if(lockWeight[i]==0)
            {
                if(lift>.049f)continue;
                plant[i]=p;
                plant[i].Y=sole+(FlatStage?root.GlobalPosition.Y:PlainsGenerator.Ground(p.X,p.Z));
                lockWeight[i]=1;
            }
            float w=(1-SmoothStep(.032f,.094f,lift))*(1-SmoothStep(.21f,.38f,Flat(plant[i]-p).Length()));
            var target=B.ToLocal(plant[i]);
            Solve("Thigh_"+s,"Shin_"+s,end,target,V(i==0?-.12f:.12f,0,1),w);
            SetFrame(end,pose.Basis.Orthonormalized());
        }
        model.Sync();
    }
    public void ReadGuard(AttackLine? line,float dt)
    {
        float side=line==AttackLine.Left?-1:line==AttackLine.Right?1:0;
        float height=line==AttackLine.Overhead?1:line==AttackLine.Low?-1:line==AttackLine.Thrust?.38f:0;
        readSide=Lerp(readSide,side,1-Exp(-dt*14));readHeight=Lerp(readHeight,height,1-Exp(-dt*14));
        if(model.Clip!="Parry")return;
        Offset("Spine",V(-.048f*readHeight,.14f*readSide,-.07f*readSide));
        Offset("UpperArm_R",V(-.14f*readHeight,.11f*readSide,.06f*readSide));
        Offset("Forearm_R",V(-.12f*readHeight,.096f*readSide,.03f*readSide));
        model.Sync();
    }
}
