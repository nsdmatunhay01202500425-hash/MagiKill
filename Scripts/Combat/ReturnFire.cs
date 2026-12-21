// C opens a single catch window on press. A successful catch consumes that press,
// so holding it through the throw cannot accidentally spend body aura as well.
public partial class PlayerController
{
    private bool cHeld, cUsed;
    private float cTime,window,miss,throwTime,throwRelease;
    private string throwMove="";
    internal int Returns {get;private set;}
    internal bool Throwing=>throwMove!="";
    internal bool Armed=>window>0;
    internal float ReleaseAt=>throwRelease;
    internal float ReturnTime=>throwTime;
    internal string ReturnCue=>Throwing?"RETURN   /   "+Returns:
        miss>0?"RECOVERING":Armed?"CATCH":game.Fx.CatchIncoming?(Mana<5?"5 MP REQUIRED":"C     RETURN"):"";
    private void ReadCatch(bool down)
    {
        if(!down)
        {
            if(cHeld && !cUsed && window<=0)miss=Max(0,.63f-cTime);
            cHeld=false;return;
        }
        if(cHeld || miss>0 || Throwing && throwTime<throwRelease || Grappler!=null || Broken>0 || roll>0 || stun>0 || Hp<=0 || CastingArt)return;
        cHeld=true;cUsed=false;cTime=0;
        window=.18f;
    }
    internal void CancelCatchKey(){cHeld=cUsed=false;window=cTime=0;}
    internal void ReleaseCatch(){throwMove="";throwTime=0;CancelCatchKey();}
    private void CatchClock(float dt)
    {
        miss=Max(0,miss-dt);
        if(Broken>0 || Grappler!=null || Hp<=0 || roll>0){ReleaseCatch();return;}
        if(cHeld)
        {
            cTime+=dt;
            if(!cUsed && cTime>=.49999f)
            {
                cUsed=true;
                if(!Gunner && !Throwing && !CastingArt && stun<=0)Aura.Reinforce();
            }
        }
        if(window>0 && (window-=dt)<=0 && !cHeld && !cUsed)miss=.45f;
    }
    internal bool TryReturn(Vector3 incoming)
    {
        if(!Armed || Mana<5 || Broken>0 || stun>0 || Grappler!=null || Hp<=0 || roll>0 || CastingArt)return false;
        if(Throwing && throwTime<throwRelease)return false;
        window=miss=0;cUsed=true;Mana-=5;
        attack=comboTime=shot=0;queued=left=right=guardHeld=false;
        ClearGuardMotion();Parry.Reset();Cylinder.Cancel();pendingWarp=null;
        int level=Returns<10?0:Returns<25?1:Returns<50?2:3;
        throwMove=level switch {0=>"ScrambleThrow",1=>"ReturnThrow",2=>"WhipThrow",_=>"PalmThrow"};
        throwRelease=level switch {0=>.57f,1=>.52f,2=>.46f,_=>.405f};
        Returns++;
        if(game.ActiveSession && !Practice)
        {
            var record=new ConfigFile();record.SetValue("counter","count",Returns);
            record.Save("user://return-practice.cfg");
        }
        throwTime=0;travel=default;
        Rotation=Y(Heading(-incoming));
        rig.Model.Play(throwMove,0,1,true);
        Shake(.031f);return true;
    }
    private bool ThrowStep(float dt)
    {
        if(!Throwing)return false;
        if(stun>0){ReleaseCatch();return false;}
        View(dt);throwTime+=dt;Velocity=Y(ExileGravity(dt));MoveAndSlide();
        rig.Model.Play(throwMove,dt);rig.MotionRig.Finish(dt);
        rig.Gun.Visible=Gunner;rig.Sword.Visible=!Gunner;
        rig.Sword.Rotation=V(DegToRad(113),0,0);
        if(Gunner)rig.Gun.Rotation=V(-1.1f,0,.1f);
        // Close the off hand around the captured core, then open it through release.
        bool clutch=throwTime>.065f && throwTime<throwRelease-.063f;
        rig.MotionRig.Grip(dt,Gunner,clutch,false);
        if(Dual && holster!=null)holster.Show();
        if(throwTime>=rig.Model.Length(throwMove)-.0001f)
        {
            throwMove="";
            if(Dual)holster?.Hide();
        }
        keys.Clear();left=right=lockPressed=false;
        return true;
    }
}

public partial class EnemyKnight
{
    private float catchRest;
    internal enum AnswerShot { None, Catch, Blink }
    internal static AnswerShot ChooseSpell(Role role,float roll,bool available)
    {
        float cutoff=available?.4f:0;
        if(roll<cutoff)return AnswerShot.Catch;
        return roll<cutoff+(role==Role.Varkhen?.20f:.25f)?AnswerShot.Blink:AnswerShot.None;
    }
    internal float CastOff=>Kind==Role.Varkhen?.60f:.43f;
    internal Vector3 OpenPalm=>Kind==Role.Revenant?Rig.LeftFist:
        Rig.Model.Bones.ToGlobal(Rig.Model.Bones.GetBoneGlobalPose(Rig.Model.Bones.FindBone("Hand_L"))*V(0,-.085f,.036f));
    internal bool AnswerFire(Vector3 direction,bool sameExchange,float roll)
    {
        if(!Alive || Vulnerable || Elusive || Muted>0 || !Clear || rise>0 || flinch>0 ||
           Action is "RainingSpears" or "ForgeGreatsword" or "SkyReaver" or "EvadeRoll" or "Backspring" or "VaultBreaker" ||
           Action=="Reversal" && Elapsed<CastOff || Front.Dot(-Flat(direction).Normalized())<-.05f)return false;
        switch(ChooseSpell(Kind,roll,catchRest<=0 || sameExchange))
        {
            case AnswerShot.Catch:
                Begin("Reversal");catchRest=3;return true;
            case AnswerShot.Blink:
                if(Kind==Role.Varkhen)NightBlink(direction,0);else Slip(direction,true,true);
                break;
        }
        return false;
    }
}

public sealed partial class VfxManager
{
    internal bool CatchIncoming {get;private set;}
    internal bool FinalExchange {get;private set;}
    internal int BossReturns,PlayerReturns,FinalBursts;
    internal float LastReturnSpeed,LastReturnPower;
    // Used only by the scripted reel and deterministic combat checks.
    internal float? ScriptedRoll {get;set;}
    private static bool Duelist(EnemyKnight e)=>e.Kind is Role.Varkhen or Role.Revenant;
    private void Take(Orb s,EnemyKnight? enemy)
    {
        s.Holder=enemy;s.Held=true;s.Warned=false;s.Contact=s.Node.Position;
        s.Tint=enemy==null?"ffe594":Element(enemy.Kind);
        var p=s.Contact;
        Flash(p,s.Tint,5,.14f);Sparks(p,s.Tint,20);Wave(p,s.Velocity.Normalized(),s.Tint,1.4f);
        g.Sound.Play(Cue.Parry,.68f);g.Freeze(.036f);
    }
    private void Hold(Orb s)
    {
        var p=g.Player;var e=s.Holder;
        if(p.Hp<=0 || (e==null?!p.Throwing:!e.Alive || e.Action!="Reversal"))
        {
            Sparks(s.Node.Position,s.Color,8);s.Node.QueueFree();shots.Remove(s);return;
        }
        float time=e?.Elapsed??p.ReturnTime;
        float release=e?.CastOff??p.ReleaseAt;
        var palm=e?.OpenPalm??p.Rig.At("WeaponSocket_L");
        var outDir=e==null?p.Forward:Facing(e.Rotation.Y);
        var old=s.Node.Position;
        var point=s.Contact.Lerp(palm+outDir*.07f,SmoothStep(0,.075f,time));
        float squeeze=SmoothStep(0,.12f,time)*(1-SmoothStep(release-.1f,release,time));
        s.Node.Scale=s.OriginalScale*(1-.38f*squeeze+.09f*Sin(54*time)*squeeze);
        if(time<.17f)
        {
            var wrist=e?.Chest??p.Chest;
            particles.Emit(point.Lerp(wrist,R(.02f,.29f)),Jitter()*1.2f,s.Tint,.04f,.23f,0,1,1);
        }
        if(!s.Planted && time>release*.36f)
        {
            s.Planted=true;
            var foot=(e?.Position??p.Position)+outDir*.12f;
            Footfall(foot,outDir*3.7f);g.Sound.Play(Cue.Swing,.7f);
        }
        s.Node.Position=point;
        var v=V(.19f*Cos(31*time),.17f*Sin(time*31),.08f*Sin(time*19));
        particles.Emit(point+v,-v*8,s.Tint,.065f,.16f,0,2,2);
        if(point.DistanceTo(old)>.01f)Line(old,point,s.Tint,.032f,.09f);
        if(e?.Kind==Role.Revenant)Lightning(point+v,e.Chest,.009f);
        if(!s.Warned && time>=release-.13f)
        {
            s.Warned=true;Flash(point,s.Tint,7,.13f);Rune(point,outDir,.54f,.105f,s.Tint);g.Sound.Play(Cue.Arc,.44f);
        }
        if(e!=null && time>=release-.13f)
        {
            if(s.Turns==2)FinalExchange=true;
            if(time>=release-.08f && point.DistanceTo(p.Chest)<4)CatchIncoming=true;
        }
        if(time<release)return;
        var target=e!=null?p.Chest:s.Sender is {Alive:true}?s.Sender.Chest:point+p.Forward*40;
        var axis=(target-point).Normalized();if(axis.IsZeroApprox())axis=outDir;
        var body=e?.Chest??p.Chest;
        if(DamageSystem.Ray(g,body,point,3).Body!=null)point=body;
        s.Node.Position=point;
        s.Planted=false;s.Node.Scale=s.OriginalScale;s.Held=false;s.Turns++;s.Warned=false;s.Hostile=e!=null;s.Holder=null;
        if(e!=null){s.Sender=e;BossReturns++;}else PlayerReturns++;
        s.Checked.Clear();s.Life=3;
        s.Velocity=axis*Min(s.Initial*2.5f,s.Velocity.Length()*1.5f);
        s.LastPoint=point;
        LastReturnSpeed=s.Velocity.Length();LastReturnPower=s.Power;
        Wave(point,axis,s.Tint,1.63f+s.Turns*.47f);
        if(s.Turns>=2)
        {
            Wave(point-axis*.31f,axis,s.Color,1.3f+.28f*s.Turns);
            Flash(point,s.Tint,1.4f*s.Turns,.13f);
        }
        Sparks(point,s.Color,10+s.Turns*5);g.Sound.Play(Cue.Fire,.63f+.07f*s.Turns);
    }
    private bool Respond(Orb s,Vector3 start,Vector3 end,Node3D? body)
    {
        if(!s.Eligible || s.Turns>=4)return false;
        Vector3 direction=s.Velocity.Normalized();
        if(s.Hostile)
        {
            var p=g.Player;
            float along=(p.Chest-start).Dot(direction);
            float eta=(along-.36f)/s.Velocity.Length();
            if(along>=0 && eta<=.18f && (p.Chest-start-direction*along).Length()<.86f &&
                DamageSystem.Ray(g,start,p.Chest,3).Body==null)
            {
                CatchIncoming=true;
                if(s.Turns==3)FinalExchange=true;
                if(!s.Warned){s.Warned=true;g.Sound.Play(Cue.CatchNotice,.63f);}
            }
            if(body!=p || !p.TryReturn(direction))return false;
            s.Node.Position=end;Take(s,null);return true;
        }
        foreach(var e in g.Enemies)
        {
            if(!e.Alive || !Duelist(e) || s.Checked.Contains(e))continue;
            var near=Geometry3D.GetClosestPointToSegment(e.Chest,start,end);
            if(near.DistanceTo(e.Chest)>.99f || (e.Chest-start).Dot(direction)<0 ||
                DamageSystem.Ray(g,start,e.Chest,3).Body!=null)continue;
            s.Checked.Add(e);
            float roll=(!g.ActiveSession && ScriptedRoll.HasValue)?ScriptedRoll.Value:g.Rng.Randf();
            if(e.AnswerFire(direction,s.Turns==2 && s.Sender==e,roll))
            {s.Node.Position=near;Take(s,e);return true;}
        }
        return false;
    }
    private void EchoTrail(Orb s,Vector3 point)
    {
        if(s.Turns<=0)return;
        float width=.018f+.011f*s.Turns;
        if(point.DistanceTo(s.LastPoint)>.005f)Line(s.LastPoint,point,s.Tint,width,.098f);
        s.LastPoint=point;
        for(int i=0;i<=s.Turns;i++)particles.Emit(point+.12f*Jitter(),Jitter()*3,s.Color,.06f,.18f,0,1,2);
    }
}
