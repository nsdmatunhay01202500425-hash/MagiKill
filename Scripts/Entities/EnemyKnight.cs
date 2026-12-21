public partial class EnemyKnight : CharacterBody3D
{
    public enum State { Patrol, Chase, Windup, Strike, Recover, Staggered, Casting, Fading, Dead }
    public State Mode { get; private set; }
    public float Hp { get; private set; }
    public float MaxHp { get; private set; }
    public bool Alive => Hp > 0;
    public bool Vulnerable => Mode == State.Staggered;
    public Role Kind => Rig.Kind;
    public bool Minion => Kind is Role.Soldier or Role.Marksman;
    public bool Infused => aura > 0 && Alive;
    public Vector3 Chest => Position + Y(capsule.Height * .61f);
    public KnightRig Rig { get; private set; } = null!;
    public string Title => Kind switch
    {
        Role.Varkhen => "VARKHEN",
        Role.Revenant => "GRIM KNIGHT",
        Role.Demon => "KING'S DEMON",
        Role.Crimson => "CRIMSON MAGUS",
        Role.Soldier => "CURSED SOLDIER",
        Role.Marksman => "MARKSMAN",
        _ => "THE SCOURGER"
    };
    public int Warps, Strikes, Raises, Shots, Deflections;
    public string Action { get; private set; } = "";
    public float Elapsed { get; private set; }
    public int Chain { get; private set; }
    private GameRoot game = null!;
    private PlayerController Hero => game.Player;
    private readonly CapsuleShape3D capsule = new() { Radius = .36f };
    private Vector3 lastTip;
    private float blinkIdle;
    private float recovery, aura, boostWait, escapeWait, guardWait, summonClock, retreat, blinkWait;
    private bool alerted, summonDue;
    private int pattern;
    private Node3D? charge;
    private ArcaneSeal? sign;
    private readonly List<Node3D> arrows = [];
    public int FormingArrows => arrows.Count;
    private Vector3 Front => Facing(Rotation.Y);
    private Vector3 ToHero => Flat(Hero.Position - Position);
    private bool Clear => DamageSystem.Ray(this, Chest, Hero.Chest, 2).Body == null;
    private static readonly string[] sword = ["CrimsonWave","VaultBreaker","ScarletSeven","SkyReaver","EvadeRoll","Attack1_HeavySlash", "Attack2_DoubleSweep", "Attack5_Eclipse", "Attack3_OverheadSlam", "Attack4_ThrustLunge"];
    private static readonly string[] martial = ["SummonSpearFromSpace","HandSignCast", "TeleportPunch", "MartialCombo", "RainingSpears", "LiverStrike","SummonSpearFromSpace", "Roundhouse", "MagicBarrage", "ForgeGreatsword", "SupermanPunch","SummonSpearFromSpace",
        "SpinKickCombo", "EnhancedMagicPunch", "SpinningBackfist", "FlyingKnee", "SummonSpearFromSpace"];
    internal static readonly float[] BarrageHits = [.22f, .33f, .44f, .55f, .66f, .77f, .88f, 1.10f];
    private static readonly string[] undead = ["SwiftArts","Attack1_SlashCombo", "Attack2_LungingCleave", "Slash"];
    private static readonly string[] beast = ["Plunge Attack", "Rear Attack", "Attack3_WhirlwindCleave"];
    public void Spawn(GameRoot g, Vector3 at, Role role)
    {
        nextLegend=role==Role.Demon?4:7;
        game = g; Position = at + Y(.06f); Rotation = Y(Pi);
        capsule.Height = CharacterModel.Height(role);
        if (role == Role.Scourger) capsule.Radius = .63f;
        MaxHp = role switch { Role.Varkhen => 280, Role.Revenant => 245, Role.Crimson => 155, Role.Demon => 235, Role.Scourger => 290, Role.Soldier => 75, _ => 88 };
        Hp = MaxHp; CollisionLayer = 4; CollisionMask = 23; FloorSnapLength = .4f;
        Add(g, this); Collider(this, capsule, Y(capsule.Height / 2));
        Rig = new(this, role); g.Enemies.Add(this);
        if (role==Role.Scourger)StaffPose();
        if (role == Role.Varkhen) lastTip = Rig.Tip;
        if (role == Role.Revenant)
        {
            // Match the normal spatial summon to the weapon used by its follow-up combo.
            var weapon = game.Fx.Weapons.Instance(Rig.Spear,false);
            weapon.Position=Y(2.18f);
        }
    }
    private void EndEffects()
    {
        ReleaseFan();
        portal?.Cancel(); portal=null;
        if (greatsword != null && BladeTime <= 0) { greatsword.QueueFree(); greatsword=null; }
        sign?.Cancel(); sign = null;
        charge?.QueueFree(); charge = null;
        foreach (var a in arrows) a.QueueFree();
        arrows.Clear();
        if (Kind == Role.Revenant && Rig.Spear.Visible)
        {
            var basePoint = Rig.At("SpearSocket_R");
            for (int j = -2; j <= 4; j++) game.Fx.Sparks(basePoint + Rig.Spear.GlobalBasis.Y * (j * .43f), "ffae19", 5);
            Rig.Spear.Visible = false;
        }
    }
    public void Stagger(float seconds)
    {
        if (!Alive) return;
        seconds=Max(seconds,Exposure); Begin("Stagger"); recovery = seconds;
    }
    public void Hurt(Hit hit,bool guardedHit=false)
    {
        if (!Alive) return;
        if (Elusive)return;
        if(!guardedHit)Rig.MotionRig.Weather(hit.Damage/108f,.064f);
        if(Armor>0)hit=hit with {Damage=hit.Damage*.35f};
        alerted = true; Hp = Max(0, Hp - hit.Damage);
        TryPhaseTwo();
        game.Fx.Sparks(hit.Point, hit.Type == DamageType.Lightning ? "9edaff" : "ffae54", 8);
        game.Sound.Play(Cue.Impact);
        if (!Alive)
        {
            ClearPhaseVisuals();
            Rig.Root.Transform=Transform3D.Identity; staff?.Hide(); EndEffects(); Action = ""; Mode = State.Dead; ClearMagic(); CollisionLayer = CollisionMask = 0;
            Rig.Halo.LightEnergy = 0; game.Fx.Mist(Chest, true);
            death = rise = flinch = 0; gait = default; Rig.Model.Play("Death", 0, 1, true); return;
        }
        if (guardedHit || Marked) return;
        Rig.MotionRig.Wound(hit.Direction,hit.Damage);
        if (hit.Type == DamageType.Lightning) Stagger(1.15f);
        else if (hit.Damage >= 58) Stagger(.54f);
        else if (Action == "" && rise <= 0)
        {
            recoilClip = Motion.Reaction(this, hit.Direction);
            flinch = .255f; Rig.Model.Play(recoilClip, 0, 1, true);
        }
    }
    private float death, flinch, rise, pursuit, recoilDrive, recoilYaw;
    private string recoilClip = "HitFront";
    private Vector3 gait;
    private void Raise()
    {
        // Each minion owns exactly one slot. Revive an existing dead body only.
        var dead = game.Enemies.FirstOrDefault(e => e.Minion && !e.Alive);
        if (dead == null) return;
        var from = Rig.At("SummonAnchor");
        for (int i = 0; i < 12; i++)
        {
            var at = from + Facing(i * 2.39996f + Raises) * 3;
            var floor = DamageSystem.Ray(this, at + Y(3), at - Y(4), 1);
            if (floor.Body == null) continue;
            var p = floor.Point + Y(.04f);
            var query = new PhysicsShapeQueryParameters3D { Shape = dead.capsule, Transform = new(Basis.Identity, p + Y(dead.capsule.Height / 2)), CollisionMask = 22 };
            if (GetWorld3D().DirectSpaceState.IntersectShape(query, 1).Count > 0) continue;
            dead.ResetDefense(); dead.Position = p; dead.Velocity = default; dead.Hp = dead.MaxHp; dead.Show();
            dead.Rig.Root.Transform = Transform3D.Identity; dead.CollisionLayer = 4; dead.CollisionMask = 23;
            dead.alerted = true; dead.Mode = State.Recover; dead.recovery = .6f; dead.retreat = 0;
            dead.Escapes = 0; dead.escapeWait = dead.escapeCharge = dead.biteWait = 0;
            dead.rise = 1.1f; dead.Rig.Model.Play("Rise", 0, 1, true); Raises++;
            game.Fx.NecroRise(from, p); break;
        }
    }
    public bool Deflect()
    {
        if (Action != "Parry" || Elapsed < .1f || Elapsed > .34001f || Front.Dot(ToHero.Normalized()) < .05f) return false;
        var p = ClashPosition(); game.Fx.Leak(p,Front,Kind,true,0);
        game.Fx.Parry(p, Front); if (Kind == Role.Scourger) game.Fx.Sparks(p, "19ff6e");
        game.Sound.Play(Cue.Parry); game.Freeze(.07f); Deflections++; return true;
    }
    public bool Evade(Vector3 from, Vector3 direction, float distance, bool elemental = false)
    {
        if (Action is "SkyTackle" or "MountStrike" || GodTime>0 || Kind is not (Role.Scourger or Role.Revenant or Role.Varkhen) || !Alive || Vulnerable || blinkWait > 0 || Chain >= 7) return false;
        float along = (Chest - from).Dot(direction);
        if (along < 0 || along > distance || Chest.DistanceTo(from + direction * along) > 1.42f || !Clear) return false;
        if (Action=="Reversal")return false;
        if (Kind == Role.Varkhen) return CanNightBlink(game.Rng.Randf(),elemental) && NightBlink(direction,0);
        if (Kind == Role.Revenant) return Slip(direction, elemental);
        // Only a new threat can trigger a step. Failed destinations cost nothing.
        var to = ToHero.Normalized(); var side = to.Cross(Vector3.Up) * (Chain % 2 == 0 ? 1 : -1);
        foreach (var axis in new[] { side, -side })
        {
            var next = Warp.Destination(this, capsule, Position + axis * 1.72f + to * Clamp(ToHero.Length() - 1.6f, 0, 2.15f));
            if (Flat(next - Position).Length() < .94f) continue;
            if (Flat(next - (from + direction * (next - from).Dot(direction))).Length() < .77f) continue;
            game.Fx.Shadow(Rig, Position, next, true);
            Position = next; Velocity = default; alerted = true;
            Begin("RapidBlinkDodge");
            Warps++; Chain++; blinkIdle = 0;
            if (Chain == 7) blinkWait = 7;
            return true;
        }
        return false;
    }
    private void WarpAway(bool escape)
    {
        var away = -ToHero.Normalized(); var side = Hero.Forward.Cross(Vector3.Up);
        foreach (var dir in escape ? new[] { away, away.Rotated(Vector3.Up, .72f), away.Rotated(Vector3.Up, -.72f) } :
            new[] { -Hero.Forward, side, -side })
        {
            var goal = escape ? Position + dir * 12 : Hero.Position + dir * 1.54f;
            var next = Warp.Destination(this, capsule, goal);
            if (next.DistanceTo(Position) < (escape ? 10 : 1) || Flat(next - goal).Length() > (escape ? 2 : .48f)) continue;
            if (escape) game.Fx.Shadow(Rig, Position, next, false); else game.Fx.BoltStep(Rig, Position, next);
            Position = next; Rotation = Y(Heading(ToHero)); Warps++; game.Sound.Play(Cue.Blink); break;
        }
    }
    internal void Begin(string clip)
    {
        if(Action=="EvadeRoll") Rig.Root.Transform=Transform3D.Identity;
        if(clip=="EvadeRoll")Rig.MotionRig.Weather(0,.16f);
        counterRollPending=false;
        if(clip=="SummonSpearFromSpace")summonRest=10;
        ResetString(clip);
        if (clip=="ForgeGreatsword") landed=false;
        if (clip=="RainingSpears" || clip=="SummonSpearFromSpace") DismissSpear();
        if (clip == "SwiftArts") lastTip=SoldierTip;
        if (clip != "SpearThrustCombo") EndEffects();
        if(clip=="RainingSpears")fan=new Node3D[10];
        Action = clip; Elapsed = 0; recovery = flinch = rise = 0; gait = default;
        Mode = clip switch
        {
            "Stagger" => State.Staggered,
            "HandSignCast" or "CastRedOrb" or "CastBloodArrows" or "SummonUndead" or "SummonSpearFromSpace" => State.Casting,
            "RapidBlinkDodge" or "BlinkEscape" => State.Fading,
            "ShootRecoil" => State.Recover,
            "UmbralBlink" or "EscapeStep" or "AirDash" or "SlipStep" => State.Fading,
            "BiteHold" => State.Strike,
            _ => State.Windup
        };
        if (clip != "Stagger") Rotation = Y(Heading(ToHero));
        if (clip == "CastBloodArrows")
            for (int i = 0; i < 4; i++) arrows.Add(game.Fx.BloodSeed());
        if (clip == "EnhancedMagicPunch") charge = Oval(Rig.Socket("FistAnchor_R"), Glow("ffae19", 5), default, Vector3.One * .03f);
        Rig.Model.Play(clip, 0, 1, true);
        if(IsLegend(clip)){dashAxis=Front;Telegraph(clip);}
        Hero.Book.Observe(this,clip,game);
        if (Mode == State.Windup) game.Sound.Play(Cue.Click, .37f);
    }
    private Vector3 Decide(float d, Vector3 dir)
    {
        bool clear = Clear;
        if(Muted>0 && Kind is Role.Crimson or Role.Demon or Role.Revenant)
        {
            if(Kind==Role.Revenant && d<2.2f && recovery<=0)Begin("MartialCombo");
            return dir*(Kind==Role.Revenant?3:-2.4f);
        }
        if(Kind==Role.Soldier && d<7 && !Hero.CanBeBitten)
        {
            var pack=game.Enemies.Where(e=>e.Kind==Role.Soldier&&e.Alive && e.ToHero.Length()<7)
                .OrderBy(e=>e.ToHero.Length()+(e.Action=="SwiftArts"?-3:0)).ToList();
            int rank=pack.IndexOf(this);
            if(d<4.55f && (rank>=2 || pack.Any(other=>other!=this && other.Action is "SwiftArts" or "Attack1_SlashCombo" or "Attack2_LungingCleave" or "Slash")))
                return dir.Cross(Vector3.Up)*(rank%2==0?2.1f:-2.1f)+dir*(d-3.64f)*1.4f;
        }
        if(Adapt(d,dir,clear) is Vector3 plan)return plan;
        if (Kind == Role.Crimson) return MagePlan(d,dir);
        if (Kind == Role.Marksman && d < 5.2f && EscapeRifle(dir)) return default;
        if (Kind == Role.Demon)
        {
            if (d < 8 && escapeWait <= 0) { escapeWait = 4.5f; Begin("BlinkEscape"); return default; }
            if (summonDue) { summonDue = false; Begin("SummonUndead"); return default; }
            if(recovery<=0 && Technique(d,clear))return default;
            if (d < 14) return -dir * 4.1f;
            if (d > 26) return dir * 3.1f;
            if (recovery <= 0 && clear) Begin(pattern++ % 2 == 0 ? "CastRedOrb" : "CastBloodArrows");
            else return dir.Cross(Vector3.Up) * 1.4f;
            return default;
        }
        if (Kind == Role.Marksman)
        {
            if (retreat > 0) return -dir * 3.8f;
            if (d < 3.2f && clear) { Begin("BayonetStab"); return default; }
            if (d < 9) return -dir * 2.3f;
            if (d <= 23 && clear) { if (recovery <= 0) Begin("AimFire"); return default; }
        }
        if (lastSpear!=null && SpearTime<=0) return FetchSpear();
        if (BladeTime>0 || SpearTime>0) return ArmedPlan(d,dir,clear);
        if (recovery > 0)
        {
            if (d < 1.3f) return -dir * 1.27f;
            if (d < 4 && recovery > .20f) return dir.Cross(Vector3.Up) * (pattern % 2 == 0 ? 1.45f : -1.45f);
            return default;
        }
        if ((Kind is Role.Varkhen or Role.Scourger) && boostWait <= 0 && clear && d < 13)
        {
            Begin(Kind == Role.Varkhen ? "AuraCharge" : "GreenAuraSurge"); boostWait = 13; return default;
        }
        if(Technique(d,clear))return default;
        if (Kind==Role.Scourger) return Hunt(d,dir,clear);
        var cycle = Kind switch { Role.Varkhen => sword, Role.Revenant => martial, Role.Soldier => undead, _ => beast };
        var move = cycle[pattern % cycle.Length];
        if(Kind==Role.Revenant && clear && summonRest<=0 && move!="SummonSpearFromSpace" && ExtraSummon(d,game.Rng.Randf()))
        { Begin("SummonSpearFromSpace");return default; }
        if(move=="EvadeRoll" && d<5 && clear)
        {
            pattern++;
            if(!StepAway(false,true))Begin("WolfReturn");
            return default;
        }
        float range = move switch
        {
            "VaultBreaker"=>8,"SkyReaver"=>12,
            "RainingSpears" => 18,
            "CrimsonWave"=>15, "ScarletSeven"=>3.15f,
            "Attack5_Eclipse" => 3.52f,
            "ForgeGreatsword" => 8,
            "SwiftArts" => 2.44f,
            "HandSignCast" => 16,
            "TeleportPunch" => 10,
            "SupermanPunch" => 3.62f,
            "FlyingKnee" => 2.93f,
            "LiverStrike" => 1.85f,
            "SpinningBackfist" or "Roundhouse" => 2.23f,
            "Plunge Attack" => 6.8f,
            "Attack4_ThrustLunge" or "Attack2_LungingCleave" => 4.8f,
            "SummonSpearFromSpace" => 8.3f,
            "EnhancedMagicPunch" or "Attack3_OverheadSlam" => 3.8f,
            "MartialCombo" or "SpinKickCombo" or "MagicBarrage" or "Slash" => 2.12f,
            _ => 2.62f
        };
        if (Kind != Role.Marksman && d <= range && clear) { pattern++; Begin(move); return default; }
        if (Kind == Role.Revenant && clear && d < 4.65f)
            return dir * 2.04f + dir.Cross(Vector3.Up) * (pattern % 2 == 0 ? .64f : -.64f);
        if (!clear) dir = dir.Rotated(Vector3.Up, 1.14f);
        if(Kind==Role.Soldier)
        {
            float cadence=Sin(pursuit*4.8f+game.Enemies.IndexOf(this)*1.7f);
            float closing=SmoothStep(2.44f,3.78f,d);
            return dir*(3.7f+closing*(1.14f+.48f*cadence))+
                dir.Cross(Vector3.Up)*.32f*closing*Sin(pursuit*2.61f);
        }
        return dir * (Kind switch { Role.Scourger => Infused ? 7.4f : 3.7f, Role.Varkhen => Infused ? 3.28f : 2.37f, Role.Revenant => 3.8f, Role.Soldier => 4.75f, _ => 2.33f });
    }
    private void Hit(float reach, float damage, Vector3 point, bool radial = false, bool parry = true, bool light = false)
    {
        contacts++; Strikes++; Mode = State.Strike;
        ContactAt=Position+Y(.08f);ContactYaw=Rotation.Y;ContactRadius=reach;Omni=radial;ContactLife=.23f;
        if (Kind == Role.Revenant && !light) game.Fx.MartialImpact(point, Front);
        damage *= (1f - ArmInjury * .30f);
        // Keep ground swings and radial impacts below a flying target. A raised weapon
        // can still reach the hurt capsule if the striking segment actually crosses it.
        float lower=Min(Position.Y+.2f,point.Y)-.31f;
        float upper=Max(Chest.Y+.42f,point.Y+.32f);
        if (ToHero.Length() <= reach && Hero.Position.Y<upper && Hero.Position.Y+1.78f>lower &&
            (radial || Front.Dot(ToHero.Normalized()) > .14f) && Clear)
        {
            impact=point;
            Hero.Receive(this, damage * (Infused && Kind == Role.Varkhen ? 1.38f : Possessed>0?1.36f:1), parry, light);
            impact=null;
        }
        if (!Vulnerable && contacts>=expected && expected>1 && guarded*2>expected) Expose();
    }
    private Vector3 Advance(float dt)
    {
        string move = Action;
        float before = Elapsed;
        float rate = move switch
        {
            "EvadeRoll" or "Backspring" or "VaultBreaker" or "SkyReaver" or "WolfReturn"=>1,
            "SpearRush" or "SpearOrbit" or "SpearVault"=>1.38f,
            "SpearTrinity" or "SpearFlurry" when SpatialMode=>1.43f,
            "RapidBlinkDodge" => 2.5f,
            "Parry" or "Stagger" or "LeanLeft" or "LeanRight" or "CrossLeft" or "CrossRight" or "CatchLeft" or "CatchRight"
                or "ScarletSeven" or "CrimsonWave" or "RainingSpears" or "GoldThrust" or "ForgeGreatsword" or "SkyTackle"
                or "DashStaff" or "StaffCombo" or "BiteHold" or "BiteLaunch" or "EscapeStep" or "AirDash" => 1,
            "SpearPickup"=>2.8f,
            "SpearTrinity" or "SpearFlurry" when GodTime>0=>1.65f,
            "SummonSpearFromSpace" or "AuraCharge" or "GreenAuraSurge" or "SummonUndead" or "BlinkEscape" or "UmbralBlink"=>1,
            "Plunge Attack" or "Rear Attack" or "Attack3_WhirlwindCleave" when Infused=>1.82f,
            _ when Kind == Role.Revenant => Motion.AttackRate(move)*1.18f,
            _ => Infused ? 1.34f : 1.2f
        };
        if(move=="Reversal")rate=GodTime>0?1.32f:1;
        else if(IsLegend(move))rate=1;
        else if((Raging || Possessed>0) && move is not ("CrimsonWave" or "SkyTackle" or "ScarletSeven" or "SkyReaver" or "EvadeRoll" or "Backspring"))
            rate*=1.19f;
        if(Kind==Role.Soldier && move is "SwiftArts" or "Slash" or "Attack1_SlashCombo" or "Attack2_LungingCleave")rate*=1+.28f*(1-Hp/MaxHp);
        Elapsed += dt * rate;
        bool At(float t) => before < t && Elapsed >= t;
        if (move is not ("SpearPickup" or "SkyTackle") && (move is "AimFire" or "CastBloodArrows" or "CastRedOrb" or "HandSignCast" || (Elapsed < .17f && move != "Stagger")))
            Rotation = Y(Heading(ToHero));
        Rig.Model.Play(move, dt, rate);
        Rig.MotionRig.Finish(dt);
        float speed = Motion.Speed(move, before, Elapsed, dt);
        if (move is "SupermanPunch" or "FlyingKnee") speed = Min(speed, Max(0, (ToHero.Length() - .94f) / dt));
        Vector3 Joint(string name) => Rig.Model.Bones.ToGlobal(Rig.Model.Bones.GetBoneGlobalPose(Rig.Model.Bones.FindBone(name)).Origin);
        var displacement = VariantMove(move,before,dt,speed);
        switch (move)
        {
            case "ScarletSeven":
                for(int i=0;i<7 && Action==move;i++)
                    if(At(.23f+i*.27f))
                    {
                        game.Sound.Play(Cue.Swing);
                        Hit(3.42f,7,Rig.Tip,light:true);
                    }
                break;
            case "CrimsonWave":
                if(At(.83f)) game.Fx.Crescent(this,Front);
                break;
            case "GoldThrust":
                if(At(.21f) && GodTime>0) Hit(3.6f,8,Rig.RightFist+Front*1.64f,light:true);
                break;
            case "AuraCharge":
            case "GreenAuraSurge":
                if (At(.68f)) { aura = 8; game.Fx.Burst(Chest, Kind == Role.Scourger ? "19ff6e" : "ff1a2e", 3.8f); }
                break;
            case "Attack1_HeavySlash":
                if (At(.62f)) Hit(3.05f, 23, Rig.Tip); break;
            case "Attack2_DoubleSweep":
                if (At(.43f) || At(.93f)) Hit(3.15f, 14, Rig.Tip); break;
            case "Attack3_OverheadSlam":
                if (At(.95f))
                {
                    game.Fx.Quake(Position);
                    Hit(4, 27, Rig.Tip, true);
                    foreach (var b in game.Props.Where(b => b.Alive && b.Closest(Position).DistanceTo(Position) < 3))
                        b.Damage(new(105, DamageType.Physical, b.Position, (b.Position - Position).Normalized()));
                }
                break;
            case "Attack4_ThrustLunge":
                if (At(.65f)) Hit(3.2f, 26, Rig.Tip); break;
            case "MagicBarrage":
                for (int i = 0; i < BarrageHits.Length && Action == move; i++)
                {
                    if (!At(BarrageHits[i])) continue;
                    bool finish = i == BarrageHits.Length - 1;
                    var fist = (i & 1) == 0 ? Rig.LeftFist : Rig.RightFist;
                    game.Fx.Barrage(fist, Front, i);
                    Hit(finish ? 2.64f : 2.24f, finish ? 8 : 3, fist, light: !finish);
                }
                break;
            case "MartialCombo":
                if (At(.24f)) Hit(2.16f, 6, Rig.LeftFist);
                if (At(.51f)) Hit(2.25f, 8, Rig.RightFist);
                if (At(.84f)) Hit(2.14f, 10, Rig.LeftFist);
                break;
            case "LiverStrike": if (At(.42f)) Hit(1.95f, 14, Rig.LeftFist); break;
            case "SpinningBackfist": if (At(.64f)) Hit(2.35f, 16, Rig.RightFist); break;
            case "SupermanPunch": if (At(.63f)) Hit(2.17f, 19, Rig.RightFist); break;
            case "FlyingKnee": if (At(.50f)) Hit(1.92f, 17, Joint("Shin_R")); break;
            case "Roundhouse": if (At(.56f)) Hit(2.45f, 16, Joint("Foot_R")); break;
            case "SpinKickCombo":
                if (At(.26f) || At(.59f)) Hit(2.68f, 13, Joint("Foot_R")); break;
            case "TeleportPunch":
                if (At(.22f)) WarpAway(false);
                if (At(.54f)) Hit(2.52f, 17, Rig.RightFist); break;
            case "EnhancedMagicPunch":
                if (charge != null) charge.Scale = Vector3.One * Lerp(.04f, .32f, SmoothStep(0, .46f, Elapsed));
                if (At(.58f)) { charge?.QueueFree(); charge = null; game.Fx.Cone(Rig.RightFist, Front); Hit(4.2f, 28, Rig.RightFist); }
                break;
            case "SummonSpearFromSpace":
                if (At(.44f)) sign = game.Fx.Rift(Rig.At("SpatialRiftAnchor"), Front);
                sign?.Face(Rig.At("SpatialRiftAnchor"), Front);
                if (At(.85f)) { Rig.Spear.Visible = true; game.Fx.Sparks(Rig.At("SpearSocket_R"), "ffe997"); }
                break;
            case "SpearThrustCombo":
                if (At(.36f) || At(.78f)) Hit(3.8f, 18, Rig.At("SpearSocket_R") + Front * 1.84f); break;
            case "HandSignCast":
                if (At(.28f)) sign = game.Fx.Sign(Rig.At("HandSignAnchor"), Front);
                if (sign != null) sign.Face(Rig.At("HandSignAnchor"), Front);
                if (At(.76f) && sign != null) { game.Fx.Cast(sign.Center, (Hero.Chest - sign.Center).Normalized()); sign = null; }
                break;
            case "SummonUndead": if (At(.65f)) Raise(); break;
            case "BlinkEscape": if (At(.24f)) WarpAway(true); break;
            case "CastRedOrb":
                if (At(.48f)) { game.Fx.BloodShot(Rig.At("CastAnchor_L"), Hero.Chest,null,this); Shots++; }
                break;
            case "CastBloodArrows":
                for (int i = 0; i < arrows.Count; i++)
                {
                    var p = Rig.At("BloodOrbAnchor") + Front.Cross(Vector3.Up) * ((i - 1.5f) * .64f) + Y(i is 1 or 2 ? .61f : .24f);
                    game.Fx.FormArrow(arrows[i], p, Hero.Chest, SmoothStep(0, .66f, Elapsed));
                    if (At(.82f)) { game.Fx.BloodShot(p, Hero.Chest + Front.Cross(Vector3.Up) * ((i - 1.5f) * .31f), arrows[i]); Shots++; }
                }
                if (At(.82f)) arrows.Clear(); break;
            case "AimFire":
                if (At(.54f)) game.Fx.Rifle(Rig.At("MuzzleAnchor"), (Shots+1)%3==0?LeadAim(Min(.34f,ToHero.Length()/32)):Hero.Chest, ++Shots % 3 == 0,this); break;
            case "BayonetStab":
                if (At(.44f)) Hit(3.22f, 14, Rig.At("BayonetTip")); break;
            case "Attack1_SlashCombo": if (At(.46f) || At(.94f)) Hit(2.74f, 10, Rig.RightFist); break;
            case "Attack2_LungingCleave":
                if (At(.58f)) Hit(2.74f, 17, Rig.RightFist); break;
            case "Slash": if (At(.78f)) Hit(2.55f, 11, Rig.RightFist); break;
            case "Plunge Attack":
                if (At(2.06f)) { game.Fx.Scar(Position,1.86f,true);game.Fx.Burst(Position, "19ff6e", 6); Hit(3, 22, Rig.At("ClawAnchor_R"), true); }
                break;
            case "Rear Attack": if (At(1.35f)) Hit(3.64f, 20, Rig.At("TailTipAnchor"), true); break;
            case "Attack3_WhirlwindCleave": if (At(.3f) || At(.66f)) Hit(3.8f, 14, Rig.At("ClawAnchor_L"), true); break;
        }
        if (Kind == Role.Revenant && Rig.Spear.Visible)
            Rig.Spear.GlobalBasis = GlobalBasis * Basis.FromEuler(V(-Pi / 2, move == "SpearThrustCombo" ? 1.3f * Sin(Max(0, Elapsed - .45f) * 9) : .3f, 0));
        if (Action == move && move != "BiteHold" && (move == "Stagger" ? recovery <= 0 : Elapsed >= Rig.Model.Length(move) - .0001f))
        {
            if(move=="EvadeRoll" && counterRollPending)
            { Begin(ToHero.Length()>3.7f?"VaultBreaker":"WolfReturn"); }
            else if (move == "SummonSpearFromSpace") { sign = null; Begin("SpearThrustCombo"); }
            else if (move=="SpearThrustCombo")
            {
                // The spatial spear retains the original sweep and rapid thrust arts.
                lastSpear=game.Fx.RainSpear(Rig.RightFist,false); SpearTime=5.9f; lanceBeat=0;
                thrustNext=true; hasEdge=false; Begin(ToHero.Length()>4.2f?"SpearRush":"SpearTrinity");
            }
            else if (move == "AimFire") Begin("ShootRecoil");
            else if (move=="ForgeGreatsword" && landed && BladeTime>0 && ToHero.Length()<4.35f) Begin("SwordTrinity");
            else
            {
                if (move == "BayonetStab") retreat = .94f;
                if (move == "RapidBlinkDodge") Rotation = Y(Heading(ToHero));
                if(move=="EvadeRoll")Rig.Root.Transform=Transform3D.Identity;
                EndEffects(); Action = ""; Mode = State.Recover;
                recovery = move switch { "SpearRush" or "SpearOrbit" or "SpearVault"=>.09f, "GoldThrust" or "DashStaff"=>.045f, "LeanLeft" or "LeanRight" or "CatchLeft" or "CatchRight" or "CrossLeft" or "CrossRight"=>.09f, "SpearPickup" or "ForgeGreatsword" => 0, "SwordTrinity" or "SpearTrinity" or "SpearFlurry" => .12f, "CastBloodArrows" or "CastRedOrb" => 1.81f, "ShootRecoil" => 1.37f, "RapidBlinkDodge" => .28f, _ when Kind == Role.Revenant => .39f, _ => Infused ? .28f : .53f };
            }
        }
        return displacement;
    }
    public void Tick(float dt)
    {
        if (!Alive)
        {
            death += dt; Rig.Model.Play("Death", dt);
            if (death > Rig.Model.Length("Death") + .85f) Hide(); return;
        }
        ContactLife-=dt;
        catchRest-=dt;LegendTimers(dt);if(!Alive)return;
        Think(dt);pursuit+=dt;evadeRest-=dt;summonRest-=dt;DefenseTick(dt); UpdateTimers(dt);
        if (Action=="MountStrike") { Ride(); return; }
        if (rise > 0) { rise -= dt; Rig.Model.Play("Rise", dt); return; }
        if (flinch > 0)
        {
            flinch -= dt; Rig.Model.Play(recoilClip, dt); Rig.MotionRig.Finish(dt);Rig.MotionRig.Flow(dt,default);
            if (Kind == Role.Crimson) { Velocity=Y(Vertical(dt)); MoveAndSlide(); }
            PlaceWeapon(); AimWard();if(Kind==Role.Scourger)StaffPose(); return;
        }
        float d = ToHero.Length(); var dir = ToHero.Normalized();
        recovery -= dt; guardWait -= dt; retreat -= dt; escapeWait -= dt; boostWait -= dt; blinkWait -= dt; aura -= dt;
        if (Kind == Role.Scourger && Chain > 0 && (blinkIdle += dt) >= 7 && blinkWait <= 0) Chain = 0;
        if (Kind == Role.Demon && (summonClock += dt) >= 14.9999f)
        {
            summonClock -= 15; summonDue = game.Enemies.Any(e => e.Minion && !e.Alive);
            if(summonDue && !Vulnerable && Action!="" && Action!="SummonUndead")
            {
                summonDue=false;Begin("SummonUndead");
            }
        }
        if (d < (Kind == Role.Demon ? 26 : Minion ? 17 : 14) || summonDue) alerted = true;
        if (!alerted && Action == "") { Rig.Model.Play("Idle", dt); if(Kind==Role.Scourger)StaffPose();return; }
        if(game.Arena?.Restricted!=true)
        {
        if (!Vulnerable && Kind == Role.Marksman && d < 5.2f && (Action is "AimFire" or "ShootRecoil") && Clear)
        {
            if (!EscapeRifle(dir) && d < 3.2f) Begin("BayonetStab");
        }
        if (Kind == Role.Soldier && !Vulnerable && Action is not ("BiteHold" or "BiteLaunch") &&
            (Action != "SwiftArts" || Elapsed >= .87f) && biteWait <= 0 && d <= 5.35f && Clear && Hero.ClaimBite())
        { biteWait = 6; Begin("BiteLaunch"); }
        if (Action == "BiteHold" && Hero.Grappler != this) Stagger(.44f);
        if ((Kind is Role.Soldier or Role.Scourger) && !Vulnerable && (Action == "" || Mode == State.Windup && Elapsed < .2f && Action!="SkyTackle") &&
            guardWait <= 0 && d < 3.55f && Hero.IncomingSlash && Clear) { guardWait = 3.3f; Begin("Parry"); }
        TryFootwork(d);
        }
        Vector3 motion = default;
        if (Action == "")
        {
            Mode = State.Chase; Rotation = Y(LerpAngle(Rotation.Y, Heading(dir), 1 - Exp(-dt * 9)));
            motion = game.Arena is {Restricted:true} drill && (!ArmedSequence || drill.Idle) ? default : Decide(d, dir);
            if (Action == "") { gait = gait.MoveToward(motion, dt * (Kind == Role.Scourger ? 52 : 24)); motion = gait; }
        }
        bool travelFrame = Action == "";
        if (!travelFrame) motion = Advance(dt);
        if(travelFrame && Kind==Role.Varkhen)motion*=1+.57f*closing;
        if(travelFrame && Kind==Role.Soldier)motion*=1+.29f*(1-Hp/MaxHp);
        if(travelFrame && (Possessed>0 || Raging))motion*=1.23f;
        motion *= (1f - LegInjury * .35f);
        TickInjuries(dt);
        TickPhaseTwo(dt);
        Velocity = motion + Y(Vertical(dt)); MoveAndSlide();
        LandSword();
        if(shoveTime>0)Shove(dt);
        if(recoilDrive>.006f && !travelFrame)
            Rig.MotionRig.Impact(recoilDrive,recoilYaw);
        recoilDrive*=Exp(-dt*19);
        if (travelFrame && Flight > 0) { Rig.Model.Play("CrimsonHover",dt); Rig.MotionRig.Finish(dt); }
        else if (travelFrame) Rig.MotionRig.Travel(Rig.Root, GetRealVelocity(), dt);
        if(travelFrame && Rig.MotionRig.Landing is Vector3 step && d<14 && motion.LengthSquared()>3)
            game.Fx.Footfall(step,motion);
        if(Action is not ("EvadeRoll" or "SkyTackle" or "MountStrike" or "BiteHold") && Flight<=0)
        {
            Rig.MotionRig.Flow(dt,GetRealVelocity());Rig.MotionRig.BraceFeet();
        }
        TickPhasePose(dt);
        PlaceWeapon(); AimWard();
        if (Kind == Role.Varkhen)
        {
            if(darkAura>0)game.Fx.NightAura(Rig);
            Rig.Infuse(true,true,dt); game.Fx.Crimson(Rig,Chest,Infused);
            if (IsLegend(Action) || Action is "Attack5_Eclipse" or "SkyReaver" or "WolfReturn" or "VaultBreaker")
            {
                game.Fx.Slash(lastTip,Rig.Tip,Rig.BladeBase,true,"ff1a2e");
                game.Fx.Slash(lastTip.Lerp(Rig.BladeBase,.24f),Rig.Tip.Lerp(Rig.BladeBase,.24f),Rig.BladeBase,false,"ff8490");
            }
            else if (Action.StartsWith("Attack") || Action is "ScarletSeven" or "CrimsonWave" or "CrossLeft" or "CrossRight") game.Fx.Slash(lastTip,Rig.Tip,Rig.BladeBase,true,"ff1a2e");
            lastTip = Rig.Tip;
        }
        if (Kind == Role.Revenant && !Vulnerable && GodTime<=0)
        {
            game.Fx.Fists(Rig);
            arcWait-=dt;
            if(arcWait<=0 && Action!="")
            {
                bool kick=Action is "Roundhouse" or "SpinKickCombo" or "FlyingKnee";
                var bones=Rig.Model.Bones;
                var end=kick ? bones.ToGlobal(bones.GetBoneGlobalPose(bones.FindBone("Foot_R")).Origin) :
                    Action is "SwordTrinity" or "SpearTrinity" ? previousEdge : Rig.RightFist;
                if(end.DistanceTo(Chest)<3.9f)game.Fx.Lightning(kick?Position+Y(.77f):Rig.LeftFist,end,.009f);
                arcWait=Action is "MagicBarrage" or "EnhancedMagicPunch" ? .073f:.176f;
            }
        }
        if(Kind==Role.Crimson)Rig.MotionRig.Grip(dt,false,false,false,empty:true);
        if(travelFrame || Action=="Parry")Rig.MotionRig.Watch(Hero.Chest,dt,.72f);
        if (Kind==Role.Scourger) StaffPose();
        if (Kind == Role.Scourger && Infused) game.Fx.Emerald(Rig);
    }
}
