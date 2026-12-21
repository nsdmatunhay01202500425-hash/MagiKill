public partial class EnemyKnight
{
    public float Posture { get; private set; }=100;
    public float Exposure { get; private set; }
    public bool Marked => Alive && Exposure>0;
    private float postureWait, leanWait;
    private int guarded, contacts, expected, leanSide;
    internal static float SlipChance(float fraction) =>
        fraction<=.10001f ? .5f : .40f+.01f*Floor((1-Clamp(fraction,0,1))*10+.0001f);
    private void ResetDefense()
    {
        Exposure=leanWait=postureWait=0; Posture=100;
        guarded=contacts=expected=0;
    }
    private void ResetString(string move)
    {
        // The lightning combination spans several short clips, one teleport per hit.
        if (move=="GoldThrust" && expected==5 && contacts<expected) return;
        guarded=contacts=0;
        expected=move switch {
            "GoldThrust"=>5,
            "HundredFists"=>16,"WolfPursuit" or "Cyclone"=>3,"HeavenPiercer"=>2,
            "MagicBarrage"=>8, "ScarletSeven" or "SpearFlurry"=>7,
            "MartialCombo" or "SwordTrinity" or "SpearTrinity" or "Attack5_Eclipse" or "SwiftArts" or "StaffCombo"=>3,
            "SpearOrbit" or "Attack2_DoubleSweep" or "SpearThrustCombo" or "Attack1_SlashCombo" or "SpinKickCombo" or "Attack3_WhirlwindCleave"=>2,
            _=>1
        };
    }
    private void DefenseTick(float dt)
    {
        leanWait-=dt;
        if (Exposure>0)
        {
            if ((Exposure-=dt)<.0001f) { Exposure=0; Posture=100; }
        }
        else if ((postureWait-=dt)<=0 && !Vulnerable)
            Posture=Min(100,Posture+dt*(5+11*Hp/MaxHp));
    }
    internal void Strain(float amount)
    {
        if (!Alive || Marked) return;
        postureWait=1.45f; Posture=Max(0,Posture-amount);
        if (Posture<=0) Expose();
    }
    internal void Guarded(bool perfect,bool ranged)
    {
        if (!Alive || Marked) return;
        if (!ranged)
        {
            guarded++;
            recoilDrive=perfect?.84f:.37f;
            recoilYaw=contacts%2==0?-1:1;
        }
        float pressure=perfect ? 23 : 3;
        // Resolve the flurry as a full string, reserving its break for the last beat.
        if (!ranged && Action=="ScarletSeven" && contacts<expected)pressure=Min(pressure,Max(0,Posture-1));
        Strain(pressure);
    }
    private void Expose()
    {
        if (Marked || !Alive) return;
        Posture=0; Exposure=2; Stagger(2);
        game.Fx.Flash(Chest,"ff0026",4,.24f);
        game.Sound.Play(Cue.Expose);
    }
    public void CommitExecution()
    {
        Exposure=0; Posture=100; Stagger(.76f);
    }
    public void Execute(Vector3 direction)
    {
        wardTime=0; ward?.QueueFree(); ward=null;
        Hurt(new(MaxHp*(Minion || Kind==Role.Crimson ? 1:.6f),DamageType.Physical,Chest,direction));
    }
    internal bool PlayerHit(Hit hit, float? counterRoll=null, float? slipRoll=null,bool projectile=false,bool pierceArmor=false)
    {
        if (!Alive || Elusive) return false;
        if (pierceArmor && Armor > 0) hit = hit with { Damage = hit.Damage * 1.65f };
        bool ready=!Vulnerable && rise<=0 && Action is not ("EvadeRoll" or "Backspring" or "VaultBreaker" or "SkyReaver" or "BiteHold" or "MountStrike" or "SpearPickup" or "SkyTackle");
        // Phase II Varkhen (Bloodbound Knight) abandons his defensive parry stance!
        bool duelist=(Kind==Role.Varkhen && !PhaseTwo) || Kind==Role.Revenant;
        // Projectile defenses already resolve on approach. Never parry or lean again at impact.
        if(duelist && (projectile || Action=="Reversal"))ready=false;
        float parryRate = (Kind==Role.Varkhen ? .55f : .35f) * (pierceArmor ? .35f : 1f);
        if (ready && duelist &&
            (counterRoll??game.Rng.Randf()) < parryRate)
        {
            bool red=Kind==Role.Varkhen;
            var p=ClashPosition(projectile ? hit.Point : null);
            game.Fx.Leak(p,Front,Kind,true,0);
            // Keep an in-progress summon intact. The gauntlet flash still registers contact.
            if (Action is not ("RainingSpears" or "ForgeGreatsword"))
                Begin((red?"Cross":"Catch")+(Deflections%2==0?"Left":"Right"));
            Deflections++; game.Sound.Play(Cue.Parry,.69f);
            game.Fx.Parry(p,Front); game.Fx.Sparks(p,red?"ff1a2e":"ffd740",24);
            Hurt(hit with { Damage=hit.Damage*.10f },true);
            Strain(6);
            return true;
        }
        if (ready && leanWait<=0 && !(Kind==Role.Scourger && blinkWait>0 && projectile) && Action is not ("ForgeGreatsword" or "RainingSpears" or "RapidBlinkDodge") &&
            (slipRoll??game.Rng.Randf())<(duelist?.50f:SlipChance(Hp/MaxHp)))
        {
            leanWait=.88f; leanSide=leanSide==0 ? (game.Rng.Randf()<.5f?1:-1) : -leanSide;
            Begin(leanSide>0?"LeanLeft":"LeanRight");
            game.Fx.Slip(Rig,Chest,Front.Cross(Vector3.Up)*leanSide);
            game.Sound.Play(Cue.Slip); return false;
        }
        Hurt(hit); Strain(Clamp(hit.Damage*.58f,10,34)); return true;
    }
}
