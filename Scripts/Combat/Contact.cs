public enum AttackLine { Center, Left, Right, Overhead, Low, Thrust, Rising }
public partial class EnemyKnight
{
    private Vector3? impact;
    internal AttackLine GuardLine=>Incoming!=AttackLine.Center?Incoming:contacts%2==0?AttackLine.Left:AttackLine.Right;
    internal AttackLine Incoming => Action switch
    {
        "VaultBreaker" or "SpearVault" or "Attack1_HeavySlash" or "Attack3_OverheadSlam" or "Attack2_LungingCleave" or "Plunge Attack" => AttackLine.Overhead,
        "SpearRush" or "SpearFlurry" or "GoldThrust" or "BayonetStab" or "Attack4_ThrustLunge" or "EnhancedMagicPunch" or "TeleportPunch" => AttackLine.Thrust,
        "LiverStrike" or "Rear Attack" or "Roundhouse" => AttackLine.Low,
        "FlyingKnee" or "SpinningBackfist" => AttackLine.Rising,
        "StaffCombo" or "SpearThrustCombo" when contacts==2 => AttackLine.Thrust,
        "SwordTrinity" or "SpearTrinity" when contacts==3 => AttackLine.Thrust,
        "ScarletSeven" when contacts==4 => AttackLine.Low,
        "ScarletSeven" when contacts==7 => AttackLine.Rising,
        "SwiftArts" or "Attack5_Eclipse" when contacts==3 => AttackLine.Overhead,
        _ when impact.HasValue => contacts%2==1 ? AttackLine.Left : AttackLine.Right,
        _ => AttackLine.Center
    };
    // Nearest point along the actual guard edge against the striking segment.
    internal Vector3 ClashPosition(Vector3? projectile=null)
    {
        var blade=Hero.Rig;
        var start=blade.BladeBase;var end=blade.Tip;
        if(projectile.HasValue) return projectile.Value;
        if(Incoming==AttackLine.Center && Action=="CrimsonWave")
            return Geometry3D.GetClosestPointToSegment(Hero.Chest+Hero.Forward*.6f,start,end);
        var p=impact ?? Chest+Front*.58f;
        Vector3 a=p,b=p;
        if(Kind==Role.Varkhen) { a=Rig.BladeBase;b=Rig.Tip; }
        else if(Kind==Role.Soldier){a=Rig.RightFist;b=Rig.At("ParryAnchor");}
        else if(Kind==Role.Scourger && staff?.Visible==true){a=staff.ToGlobal(Y(-1));b=staff.ToGlobal(Y(2.17f));}
        else if(Kind==Role.Revenant && (BladeTime>0 || SpearTime>0))
        { a=Palm.Origin; b=a+Palm.Basis.Y.Normalized()*(BladeTime>0?2.92f:2.18f); }
        else if(Kind==Role.Revenant && Rig.Spear.Visible){a=Rig.Spear.GlobalPosition;b=Rig.Spear.ToGlobal(Y(2.13f));}
        else if(Kind==Role.Revenant && impact==null)
            a=b=Rig.RightFist.DistanceTo(end)<Rig.LeftFist.DistanceTo(end)?Rig.RightFist:Rig.LeftFist;
        else if(Kind==Role.Scourger && impact==null) a=b=Rig.At("ClawAnchor_R");
        if(a.DistanceSquaredTo(b)<.00001f)return Geometry3D.GetClosestPointToSegment(a,start,end);
        return Geometry3D.GetClosestPointsBetweenSegments(start,end,a,b)[0];
    }
}

public sealed partial class VfxManager
{
    public int Discharges { get; private set; }
    internal static string Element(Role role)=>role switch {
        Role.Varkhen=>"ff1432",Role.Revenant=>"ffce27",Role.Scourger=>"19ff6e",
        Role.Soldier=>"9af5db",Role.Marksman=>"ff3655",Role.Demon=>"a80f1e",
        Role.Crimson=>"ff4824",_=>"ffad32"
    };
    public void Leak(Vector3 origin,Vector3 direction,Role kind,bool perfect,float heat)
    {
        Discharges++;
        string element=Element(kind);
        float energy=perfect ? 1+.09f*Min(heat,6) : .46f;
        var across=direction.Cross(Vector3.Up).Normalized();
        if(across.IsZeroApprox())across=Vector3.Right;
        // Two sets of fragments spill in opposite directions. Both use the shared particle batches.
        for(int j=0;j<(perfect?6:3);j++)
        {
            float sign=(j&1)==0?1:-1;
            var tint=sign>0?element:"ffac38";
            var jet=across*sign*R(1.3f,3.6f)+Y(R(.4f,3.5f))+direction*R(-1,1);
            for(int k=0;k<9;k++)
            {
                float u=k/8f;
                var curl=Y(Sin(u*4+j)*1.17f)+direction*Cos(u*4+j);
                particles.Emit(origin+jet*(.038f*u*energy), (jet*(.3f+u)+curl*.61f)*energy,tint,
                    (.086f-.05f*u)*energy,.24f+.17f*u,-1.5f,2.5f,2.7f,opacity:.64f,stretch:1.58f);
            }
        }
        for(int j=0;j<(perfect?14:5);j++)
        {
            var dir=(across*R(-1,1)+Y(R(-.45f,1))+direction*R(-.28f,.28f)).Normalized();
            particles.Emit(origin,dir*R(4,9)*energy,element,.025f,R(.19f,.52f),5,1.9f,1,stretch:1.46f,bounce:true);
        }
        if(!perfect)return;
        // Hot cores at the front of the two expanding streams.
        for(int i=0;i<2;i++)
        {
            var tangent=across*(i==0?1:-1);
            string hue=i==0?element:"ff940d";
            var core=new ImmediateMesh();
            var root=ShowMesh(g,core,ColorMat(hue),origin);
            root.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            for(int j=0;j<2;j++)
            {
                Vector3 Bend(float u)=>tangent*u*(1.34f-.27f*j)+Y(u*(.51f-j*.71f)+.19f*Sin(u*5.2f)) + direction*.13f*Sin(u*4);
                core.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip);
                for(int k=0;k<=14;k++)
                {
                    var point=Bend(k/14f);var width=Y(.016f-.001f*k);
                    core.SurfaceAddVertex(point-width);core.SurfaceAddVertex(point+width);
                }
                core.SurfaceEnd();
            }
            root.Scale=Vector3.One*.09f;
            var expand=root.CreateTween();
            expand.TweenProperty(root,"scale",Vector3.One*energy,.103f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            expand.TweenProperty(root,"scale",Vector3.One*energy*1.25f,.07f);
            expand.TweenCallback(Callable.From(root.QueueFree));
        }
        Vent(origin,across,direction,element,1,energy);
        Vent(origin,across,direction,"ff921c",-1,energy);
        Flash(origin,element,2.3f*energy,.19f,2.78f);
        if(kind==Role.Revenant)Lightning(origin,origin+across*.64f+Y(.58f),.013f);
        g.Sound.Play(kind switch {Role.Revenant=>Cue.Arc,Role.Varkhen=>Cue.Rupture,Role.Scourger=>Cue.Slip,_=>Cue.Fizzle},.52f);
    }
    public void Footfall(Vector3 p,Vector3 travel)
    {
        for(int i=0;i<4;i++)particles.Emit(p+Jitter()*.05f,Y(.28f)-travel*.21f+Jitter()*.32f,"b7a18c",.115f,.32f,-.36f,3,1,true,.34f);
    }
}
