// Pose layers are evaluated after sampling the clip, before measuring contact.
public sealed partial class BodyMotion
{
    private void Offset(string bone, Vector3 radians)
    {
        int id=ids[bone];
        B.SetBonePoseRotation(id,(B.GetBonePoseRotation(id)*Basis.FromEuler(radians).GetRotationQuaternion()).Normalized());
    }
    private void SetFrame(string bone,Basis frame)
    {
        int id=ids[bone];
        var parent=B.GetBoneGlobalPose(B.GetBoneParent(id)).Basis.Orthonormalized();
        B.SetBonePoseRotation(id,(parent.Inverse()*frame.Orthonormalized()).GetRotationQuaternion().Normalized());
    }
    public void SwordPose(float phase,bool connected,bool heavy,float clash,float side,bool rolling,bool carryingPistol=false)
    {
        string clip=model.Clip;
        // On contact the shoulder yields, while a missed cut continues across the body.
        if(phase>=0)
        {
            var weight=heavy?1f:.38f;
            float coil=SmoothStep(0,.23f,phase)*(1-SmoothStep(.23f,.39f,phase));
            float drag=Sin(Pi*Clamp((phase-.52f)/.46f,0,1));
            Offset("Shoulder_R",V(.12f*coil-.08f*drag,-.07f*coil,.035f*drag)*weight);
            Offset("Forearm_R",V(-.11f*coil+.08f*drag,0,0)*weight);
            var follow=SmoothStep(.49f,.665f,phase)*(1-SmoothStep(.68f,.99f,phase));
            float sign=clip is "Backhand" or "StoneLift" or "RisingCut" or "WheelCut" or "CrownCut"?-1:1;
            float load=follow*(heavy?1.32f:1);
            Offset("Spine",V(connected?-.072f:.102f,sign*(connected?-.145f:.132f),-.045f*sign)*load);
            Offset("Chest",V(connected?-.06f:.036f,sign*(connected?-.085f:.095f),0)*load);
            Offset("Head",V(-.033f,-sign*.078f,0)*load);
        }
        if(clash>0 && (clip.StartsWith("Block") || clip.StartsWith("Deflect")))
        {
            Offset("Spine",V(-.14f,.11f*side,-.078f*side)*clash);
            Offset("Shoulder_R",V(.19f,-side*.14f,.085f)*clash);
            Offset("Forearm_R",V(-.18f,-side*.06f,0)*clash);
            Offset("Hand_R",V(.1f,.045f*side,0)*clash);
        }
        if(rolling || clip=="Death" || clip.StartsWith("Hit") || clip=="BlinkStep")
        {
            // Keep the blade clear of the shoulder during a forward roll.
            float u=(float)model.Player.CurrentAnimationPosition/model.Length(clip);
            var low=Basis.FromEuler(V(rolling?-.24f:-.12f,rolling?-2.57f:-1.76f,-.14f));
            float weight=rolling?SmoothStep(0,.14f,u)*(1-SmoothStep(.81f,1,u)):1;
            var start=B.GetBoneGlobalPose(ids["Hand_R"]).Basis.Orthonormalized();
            SetFrame("Hand_R",start.Slerp(low,weight));
        }
        // Re-seat the lower palm during active guard/combat swings (NOT in relaxed Idle, where the authored pose hangs naturally).
        if(!carryingPistol && (clip=="Parry" || clip.StartsWith("Block") || clip.StartsWith("Deflect") || phase>=0))
        {
            var h=B.GetBoneGlobalPose(ids["Hand_R"]);
            var axis=h.Basis.Orthonormalized()*new Basis(Vector3.Right,DegToRad(113));
            var lower=axis*new Basis(Vector3.Right,DegToRad(-113))*new Basis(Vector3.Back,DegToRad(4));
            float loadGrip=phase<0?0:Sin(Pi*phase);
            float spread=.099f+loadGrip*(heavy?.042f:-.012f);
            var grip=h*model.Sockets["WeaponSocket_R"].Position-axis.Y*spread;
            float release=clip is "WheelCut" or "ReturnCut" or "StoneWheel" or "RisingCut" or "StepThrust" or "Riposte"
                ?SmoothStep(.10f,.32f,phase)*(1-SmoothStep(.68f,.95f,phase)):0;
            float w=(1-release)*SmoothStep(0,.056f,(float)model.Player.CurrentAnimationPosition);
            Solve("UpperArm_L","Forearm_L","Hand_L",grip-lower*model.Sockets["WeaponSocket_L"].Position,V(.74f,-1,-.26f),w);
            var current=B.GetBoneGlobalPose(ids["Hand_L"]).Basis.Orthonormalized();
            SetFrame("Hand_L",current.Slerp(lower,w*.5f));
        }
        model.Sync();
    }

    public void Impact(float amount,float side)
    {
        if(role is Role.Varkhen or Role.Revenant)
        {
            Offset("Spine",V(-.134f,.11f*side,.064f*side)*amount);
            Offset("Shoulder_R",V(.18f,.14f*side,0)*amount);
            Offset("Forearm_R",V(-.23f,0,0)*amount);
        }
        if(role==Role.Soldier)Offset("Torso_49",V(-.21f,.19f*side,.115f*side)*amount);
        if(role==Role.Scourger)Offset("Chest_161",V(-.12f,.14f*side,.08f*side)*amount);
        model.Sync();
    }
    public void Struggle(Vector4 dodge,float cycle,float effort,float kick)
    {
        float tuck=dodge.X, lean=dodge.Y-dodge.W, arch=dodge.Z;
        float breath=Sin(cycle*Pi*4);
        Offset("Spine",V(.48f*tuck-.27f*arch+.022f*breath,.26f*lean,-.48f*lean));
        Offset("Chest",V(.17f*tuck-.19f*arch,.39f*lean,-.21f*lean));
        Offset("Neck",V(.21f*tuck-.09f*arch,-.24f*lean,.083f*lean));
        Offset("Head",V(.17f*tuck-.05f*arch+.034f*breath,-.37f*lean,.12f*lean));
        var chest=Joint(ids["Chest"]);
        foreach(var s in new[]{"L","R"})
        {
            float sign=s=="L"?1:-1;
            float beat=Sin(Tau*cycle+sign*1.4f);
            float push=Max(0,-lean*sign);
            var target=chest+V(sign*(.133f+.048f*beat)+.083f*lean,
                .088f+.11f*tuck-.073f*arch+.034f*sign*breath,
                .274f+.047f*beat+.084f*push-.061f*tuck+.048f*effort);
            Solve("UpperArm_"+s,"Forearm_"+s,"Hand_"+s,target,V(sign,-.52f,-.38f),.96f);
            Offset("Hand_"+s,V(.37f*effort,-sign*.32f,sign*.16f*beat));
            Offset("Thigh_"+s,V(-.18f*beat-.15f*push-.21f*tuck-.87f*kick,0,sign*(.064f*effort-.12f*kick)));
            Offset("Shin_"+s,V(.23f*beat-.68f*kick+.12f*arch,0,0));
            Offset("Foot_"+s,V(-.2f*beat+.25f*kick,0,0));
        }
        model.Sync();
    }
}
