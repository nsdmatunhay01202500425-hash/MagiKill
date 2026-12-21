// Simultaneous weapon contacts have priority over a normal hit. Keep the
// overlap short, and resolve it once even if both actors sample this frame.
public partial class EnemyKnight
{
    private static readonly Dictionary<string,float[]> steelBeats=new(){
        ["Attack1_HeavySlash"]=[.62f],["Attack2_DoubleSweep"]=[.43f,.93f],
        ["Attack4_ThrustLunge"]=[.65f],["ScarletSeven"]=[.23f,.5f,.77f,1.04f,1.31f,1.58f,1.85f],
        ["Slash"]=[.78f],["SwiftArts"]=[.23f,.54f,.87f],["Attack1_SlashCombo"]=[.46f,.94f],
        ["Attack2_LungingCleave"]=[.58f],["BayonetStab"]=[.44f],["StaffCombo"]=[.215f,.512f,.825f],
        ["DashStaff"]=[.41f],["SpearThrustCombo"]=[.36f,.78f]
    };
    internal bool InSteelBeat(bool onImpact)
    {
        if(Vulnerable || Marked || !Alive || Front.Dot(ToHero.Normalized())<.14f || !Clear)return false;
        if(onImpact)return steelBeats.ContainsKey(Action) || Action is "SpearTrinity" or "SwordTrinity" or "SpearOrbit" or "SpearRush" or "SpearFlurry" or "Attack5_Eclipse" or "WolfReturn" or "GoldThrust";
        return steelBeats.TryGetValue(Action,out var times) && times.Any(t=>t>Elapsed && t-Elapsed<=.067f);
    }
    internal void Rebound(Vector3 away)
    {
        Stagger(.315f);Strain(19);ShoveAway(away,5.7f);
    }
    internal void BreakGuard()
    {
        if(!Alive||Elusive)return;
        bool guarding=Shielded || Action is "Parry" or "CatchLeft" or "CatchRight" or "CrossLeft" or "CrossRight" or "CrimsonWard";
        if(guarding)
        {
            wardTime=0;ward?.QueueFree();ward=null;Stagger(.85f);Strain(55);
            game.Fx.Sparks(Chest,"fff4ab",22);game.Sound.Play(Cue.Block);game.Message("GUARD BROKEN");
        }
    }
}
public partial class PlayerController
{
    internal int Clashes,PerfectSteps;
    internal bool CanRecover=>airWindow>0 && !recovered && !IsOnFloor() && Hp>0 && Stamina>=15;
    private float kickWindow,airWindow,evadeCounter;
    private bool recovered;
    private void BeatTick(float dt)
    {
        kickWindow-=dt;airWindow-=dt;evadeCounter-=dt;
        if(airWindow>0 && keys.Contains(Key.Space) && Grappler==null && Hp>0 && !recovered
           && Position.Y>PlainsGenerator.Ground(Position.X,Position.Z)+.32f && Spend(15))
        {
            recovered=true;airWindow=0;Broken=stun=snared=held=0;knocked=default;captor=null;
            roll=.44f;rollDir=GlobalBasis.X*(Input.IsKeyPressed(Key.A)?-1:1);kickFree=true;
            blinkSafe=.28f;Velocity=Y(1.8f);keys.Remove(Key.Space);
            rig.Model.Play("KickFree",0,1,true);game.Fx.Slip(rig,Chest,rollDir);
            game.Message("AIR RECOVERY",.52f);game.Sound.Play(Cue.Roll);
        }
    }
    private void PerfectStep()
    {
        if(roll is <.422f or >.54f || kickFree || evadeCounter>0)return;
        PerfectSteps++;counterTime=evadeCounter=.86f;
        Stamina=Min(100,Stamina+10);
        game.Fx.Slip(rig,Chest,rollDir);game.Sound.Play(Cue.Slip);
        game.Message(Gunner?"PERFECT DODGE":"PERFECT DODGE    /    LMB   Counter",.78f);
        game.Freeze(.033f);
    }
    private bool Clash(EnemyKnight opponent,bool onImpact)
    {
        if(attack<=0 || Gunner || victim!=null || struck.Contains(opponent) || !opponent.InSteelBeat(onImpact))return false;
        float u=1-attack/attackLength;
        var d=opponent.Chest-Chest;
        if(u is <.235f or >.61f || d.Length()>(heavy?2.85f:2.53f) || Flat(d).Normalized().Dot(Forward)<.24f)return false;
        var p=opponent.ClashPosition();
        Clashes++;attack=comboTime=0;queued=hit=heavyBuffer=false;
        guardSlide=7.4f;stun=.195f;reaction="BlockGlance";rig.Model.Play(reaction,0,1,true);
        kickWindow=.76f;opponent.Rebound(Forward);
        game.Fx.Parry(p,Forward);game.Fx.Leak(p,Forward,opponent.Kind,true,1);
        game.Sound.Play(Cue.Parry);Shake(.065f);game.Freeze(.073f);
        game.Message("CLASH    /    K   Kick",.68f);
        return true;
    }
    private bool StreetInput()
    {
        if(!keys.Contains(Key.K) || Gunner || Broken>0 || Grappler!=null || Throwing || roll>0)return false;
        if(kickWindow>0)stun=0;
        if(!BeginArt(Art.Kick))return false;
        kickWindow=0;return true;
    }
    private void Boot()
    {
        foreach(var e in Arc(2.38f,.30f))
        {
            if(e.Elusive)continue;
            e.BreakGuard();
            e.Hurt(new(17,DamageType.Physical,e.Chest,Forward));e.Strain(28);e.ShoveAway(Forward,12);
            game.Fx.CutContact(e.Chest,Forward,false,false);
            game.Freeze(.052f);Shake(.039f);
        }
    }
}
