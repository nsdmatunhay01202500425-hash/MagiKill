public static class Primal
{
    // Local +X runs along the source spear. Place the rear palm at Y=0.
    public static Node3D Make(Node parent)
    {
        var mount=Pivot(parent,default);mount.Name="PrimalSpear";
        if(!FileAccess.FileExists("res://assets/models/primal_spear.glb"))
        {
            // A built-in polearm uses the same grip, butt and point as the optional local model.
            var iron=Mat("2a3538",.74f,.32f);
            var brass=Mat("bc8d51",.8f,.34f);
            var jade=Glow("28d986",1.72f);
            Tube(mount,iron,Y(-1.26f),Y(1.63f),.031f,.026f);
            Tube(mount,brass,Y(-1.37f),Y(-1.19f),.003f,.055f);
            foreach(float pos in new[]{-1.2f,-.26f,.18f,.54f,1.27f,1.46f,1.55f})
                Tube(mount,brass,Y(pos),Y(pos+.038f),.043f);
            Tube(mount,jade,Y(1.33f),Y(1.46f),.033f);
            Tube(mount,iron,Y(1.53f),Y(1.76f),.046f,.135f,4);
            Tube(mount,brass,Y(1.76f),Y(2.17f),.135f,.001f,4);
            for(int i=0;i<4;i++)
            {
                var side=Facing(i*Pi/2);
                Tube(mount,jade,Y(1.76f)+side*.132f,Y(2.17f),.014f,.001f,5);
                Tube(mount,iron,Y(1.61f),Y(1.44f)+side*.16f,.043f,.001f,5);
            }
            Pivot(mount,Y(2.17f)).Name="PrimalTip";
            return mount;
        }
        var art=Add(mount,Assets.Load("primal_spear"));
        var body=Assets.Part(art,"Object004");
        var root=body.GetParent<Node3D>();
        var from=root.Transform;
        for(var node=root.GetParent<Node3D>();node!=mount;node=node.GetParent<Node3D>())from=node.Transform*from;
        var b=new Basis(Vector3.Back,Pi/2).Scaled(Vector3.One*1.77f);
        art.Transform=new Transform3D(b,Y(.40f))*from.AffineInverse()*art.Transform;
        Pivot(mount,Y(2.17f)).Name="PrimalTip";
        foreach(var part in art.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>())
        {
            if(part.GetActiveMaterial(0) is not StandardMaterial3D src)continue;
            var m=(StandardMaterial3D)src.Duplicate();
            m.EmissionEnabled=true;m.EmissionTexture=m.AlbedoTexture;m.Emission=new Color("69d990");m.EmissionEnergyMultiplier=.46f;
            part.MaterialOverride=m;
        }
        return mount;
    }
}

public sealed partial class BodyMotion
{
    private static readonly string[] digits=["Index","Middle","Ring","Little","Thumb"];
    private float looseLeft,looseRight,focusYaw,focusPitch;
    public void Grip(float dt,bool gun,bool twoHands,bool fire,bool leftGun=false,bool empty=false)
    {
        if(role is not (Role.Assassin or Role.Crimson))return;
        float lerp=dt<=0?1:1-Exp(-dt*37);
        looseLeft=Lerp(looseLeft,twoHands||leftGun?0:1,lerp);
        looseRight=Lerp(looseRight,empty?1:0,lerp);
        foreach(string s in new[]{"L","R"})
        {
            bool left=s=="L", pistol=left?leftGun:gun;
            float spread=left?looseLeft:looseRight;
            var axis=V(0,-.391f,.921f).Normalized()*(left?1:-1);
            for(int i=0;i<digits.Length;i++)
                for(int j=1;j<=3;j++)
                {
                    var bend=spread*(j==1?.41f:.92f);
                    if(i==4)bend=-spread*.43f;
                    if(pistol && i==0)bend=(fire?.36f:.83f)*(j==3?.46f:1);
                    int id=ids[digits[i]+j+"_"+s];
                    B.SetBonePoseRotation(id,new Quaternion(axis,bend));
                }
        }
        model.Sync();
    }
    public void Watch(Vector3 target,float dt,float amount)
    {
        string bone=role switch{Role.Soldier=>"Head_47",Role.Marksman=>"HeadIK_20",Role.Scourger=>"Head_153",_=>"Head"};
        if(!ids.TryGetValue(bone,out var id))return;
        var root=model.Body.GetParent<Node3D>();
        var delta=root.GlobalBasis.Inverse()*(target-B.ToGlobal(Joint(id)));
        float blend=1-Exp(-dt*8);
        focusYaw=Lerp(focusYaw,Clamp(Atan2(-delta.X,-delta.Z),-.53f,.53f)*amount,blend);
        focusPitch=Lerp(focusPitch,Clamp(-Atan2(delta.Y,Max(.05f,Flat(delta).Length())),-.27f,.32f)*amount,blend);
        var q=B.GetBonePoseRotation(id);
        var frame=B.GetBoneGlobalPose(B.GetBoneParent(id)).Basis.Orthonormalized();
        var local=B.GlobalBasis.Inverse()*root.GlobalBasis;
        var rot=(frame.Inverse()*local*Basis.FromEuler(V(focusPitch,focusYaw,0))*local.Inverse()*frame).Orthonormalized();
        B.SetBonePoseRotation(id,(rot.GetRotationQuaternion()*q).Normalized());
        model.Sync();
    }
    public void AimOffhand(Vector3 goal,bool beast=false)
    {
        if(beast)Solve("UpperArm.L_101","Forearm.L_99","Hand.L_98",B.ToLocal(goal),V(.63f,-1,-.38f),.94f);
        else Solve("UpperArm_L","Forearm_L","Hand_L",B.ToLocal(goal),V(.76f,-1,-.33f),1);
        model.Sync();
    }
    public void FitPistol(bool left, Basis barrel)
    {
        string side=left?"L":"R";
        var grip=barrel*Basis.FromEuler(V(.22f,0,0));
        SetFrame("Hand_"+side,(B.GlobalBasis.Inverse()*grip).Orthonormalized());
        model.Sync();
    }
    public void Tension(float hp,float dt)
    {
        if(hp>=35)return;
        float life=(35-hp)/35;
        Offset("Chest",V(.115f+.043f*Sin((float)Time.GetTicksMsec()*.011f),.061f,-.052f)*life);
        Offset("Head",V(-.07f,0,.084f)*life);
        model.Sync();
    }
}
