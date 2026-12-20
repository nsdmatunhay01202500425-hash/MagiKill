public sealed partial class BodyMotion
{
    // Sample once per skeleton type. The comparison happens only on gait transitions.
    private readonly record struct Pose(Vector3 Left,Vector3 Right);
    private static readonly Dictionary<Role,Dictionary<string,Pose[]>> db=[];
    private int lFoot,rFoot;
    private Pose FeetPose()=>new(Joint(lFoot),Joint(rFoot));
    private void PrepareGaits()
    {
        if(role==Role.Demon)return;
        string[] pair=role switch {
            Role.Marksman=>["foot.L_3","foot.R_11"],Role.Scourger=>["LegIK.l_93","LegIK.r_90"],_=>["Foot_L","Foot_R"]};
        if(!ids.TryGetValue(pair[0],out lFoot) || !ids.TryGetValue(pair[1],out rFoot) || db.ContainsKey(role))return;
        var bank=db[role]=[];
        var player=model.Player;
        foreach(string clip in player.GetAnimationList())
        {
            if(clip is not ("Run" or "Walk" or "Bound" or "GuardStep" or "ForwardLeft" or "ForwardRight" or "StrafeLeft" or "StrafeRight" or "Retreat" or "BackLeft" or "BackRight"))continue;
            var poses=bank[clip]=new Pose[20];
            player.Play(clip,0);
            for(int i=0;i<poses.Length;i++){player.Seek(i*player.CurrentAnimationLength/poses.Length,true);poses[i]=FeetPose();}
        }
        player.Stop();model.Play("Idle",0,1,true);
    }
    private float NearestStride(string clip,float t)
    {
        if(!db.TryGetValue(role,out var bank) || !bank.ContainsKey(model.Clip) || !bank.TryGetValue(clip,out var poses))return t;
        Pose now=FeetPose();
        float best=float.MaxValue,choice=t;
        float length=Max(.03f,now.Left.DistanceTo(now.Right));
        for(int i=0;i<poses.Length;i++)
        {
            float sample=i/(float)poses.Length;
            float offset=PosMod(sample-t+.5f,1)-.5f;
            if(Abs(offset)>.13f)continue;
            var p=poses[i];
            float score=(now.Left.DistanceSquaredTo(p.Left)+now.Right.DistanceSquaredTo(p.Right))/(length*length)+9*offset*offset;
            if(score<best){best=score;choice=sample;}
        }
        return choice;
    }
    private Vector3 lastWorld,swing,rate;
    private bool haveWorld;
    private readonly Dictionary<int,(Quaternion original,Quaternion applied)> wraps=[];
    private void Drape(float dt)
    {
        if(dt<=0 || role is Role.Marksman or Role.Soldier)return;
        var world=B.GlobalPosition;
        var v=haveWorld?B.GlobalBasis.Orthonormalized().Inverse()*(world-lastWorld)/dt:default;
        lastWorld=world;haveWorld=true;
        if(v.LengthSquared()>625){swing=rate=v=default;}
        float step=Min(.033f,dt);
        var target=V(-v.Z*.042f-.017f*v.Y,v.X*.017f,v.X*.033f).LimitLength(.46f);
        rate+=((target-swing)*162-rate*18)*step;swing+=rate*step;
        void Layer(string name,float strength)
        {
            if(!ids.TryGetValue(name,out int id))return;
            var q=B.GetBonePoseRotation(id);
            if(wraps.TryGetValue(id,out var last) && q.IsEqualApprox(last.applied))q=last.original;
            var add=(q*Basis.FromEuler(swing*strength).GetRotationQuaternion()).Normalized();
            B.SetBonePoseRotation(id,add);wraps[id]=(q,add);
        }
        if(role==Role.Scourger){Layer("TailBase_42",.61f);Layer("Tail.001_41",.38f);}
        else if(role==Role.Demon){Layer("Cloak_Back_Mid",.47f);Layer("Cloak_Back_Bot",.71f);}
        else {Layer("Cloak_Top",.25f);Layer("Cloak_Mid",.55f);Layer("Cloak_Bot",.72f);}
    }
}
