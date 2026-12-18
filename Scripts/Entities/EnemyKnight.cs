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
    private static readonly string[] sword = ["Attack1_HeavySlash", "Attack2_DoubleSweep", "Attack3_OverheadSlam", "Attack4_ThrustLunge"];
    private static readonly string[] martial = ["HandSignCast", "TeleportPunch", "MartialCombo", "LiverStrike", "Roundhouse", "SupermanPunch",
        "SpinKickCombo", "EnhancedMagicPunch", "SpinningBackfist", "FlyingKnee", "SummonSpearFromSpace"];
    private static readonly string[] undead = ["Attack1_SlashCombo", "Attack2_LungingCleave", "Slash"];
    private static readonly string[] beast = ["Plunge Attack", "Rear Attack", "Attack3_WhirlwindCleave"];
    public void Spawn(GameRoot g, Vector3 at, Role role)
    {
        game = g; Position = at + Y(.06f); Rotation = Y(Pi);
        capsule.Height = CharacterModel.Height(role);
        if (role == Role.Scourger) capsule.Radius = .63f;
        MaxHp = role switch { Role.Varkhen => 280, Role.Revenant => 245, Role.Demon => 235, Role.Scourger => 290, Role.Soldier => 75, _ => 88 };
        Hp = MaxHp; CollisionLayer = 4; CollisionMask = 23; FloorSnapLength = .4f;
        Add(g, this); Collider(this, capsule, Y(capsule.Height / 2));
        Rig = new(this, role); g.Enemies.Add(this);
        if (role == Role.Varkhen) lastTip = Rig.Tip;
    }
    private void EndEffects()
    {
        sign?.Cancel(); sign = null;
        charge?.QueueFree(); charge = null;
        foreach (var a in arrows) a.QueueFree();
        arrows.Clear();
        if (Kind == Role.Revenant && Rig.Spear.Visible)
        {
            var basePoint = Rig.At("SpearSocket_R");
            for (int j = -2; j <= 4; j++) game.Fx.Sparks(basePoint + Rig.Spear.GlobalBasis.Y * (j * .43f), "9e79ff", 5);
            Rig.Spear.Visible = false;
        }
    }
    public void Stagger(float seconds)
    {
        if (!Alive) return;
        Begin("Stagger"); recovery = seconds;
    }
    public void Hurt(Hit hit)
    {
        if (!Alive) return;
        alerted = true; Hp = Max(0, Hp - hit.Damage);
        game.Fx.Sparks(hit.Point, hit.Type == DamageType.Lightning ? "9edaff" : "ffae54", 8);
        game.Sound.Play(Cue.Impact);
        if (!Alive)
        {
            EndEffects(); Action = ""; Mode = State.Dead; CollisionLayer = CollisionMask = 0;
            Rig.Halo.LightEnergy = 0; game.Fx.Mist(Chest, true);
            death = rise = flinch = 0; gait = default; Rig.Model.Play("Death", 0, 1, true); return;
        }
        if (hit.Type == DamageType.Lightning) Stagger(1.15f);
        else if (hit.Damage >= 58) Stagger(.54f);
        else if (Action == "" && rise <= 0)
        {
            recoilClip = Motion.Reaction(this, hit.Direction);
            flinch = .255f; Rig.Model.Play(recoilClip, 0, 1, true);
        }
    }
    private float death, flinch, rise;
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
            dead.Position = p; dead.Velocity = default; dead.Hp = dead.MaxHp; dead.Show();
            dead.Rig.Root.Transform = Transform3D.Identity; dead.CollisionLayer = 4; dead.CollisionMask = 23;
            dead.alerted = true; dead.Mode = State.Recover; dead.recovery = .6f; dead.retreat = 0;
            dead.rise = 1.1f; dead.Rig.Model.Play("Rise", 0, 1, true); Raises++;
            game.Fx.NecroRise(from, p); break;
        }
    }
    public bool Deflect()
    {
        if (Action != "Parry" || Elapsed < .1f || Elapsed > .34001f || Front.Dot(ToHero.Normalized()) < .05f) return false;
        var p = Kind == Role.Soldier ? Rig.At("ParryAnchor") : Rig.At("ClawAnchor_R");
        game.Fx.Parry(p, Front); if (Kind == Role.Scourger) game.Fx.Sparks(p, "19ff6e");
        game.Sound.Play(Cue.Parry); game.Freeze(.07f); Deflections++; return true;
    }
    public bool Evade(Vector3 from, Vector3 direction, float distance)
    {
        if (Kind != Role.Scourger || !Alive || Vulnerable || blinkWait > 0 || Action == "RapidBlinkDodge") return false;
        float along = (Chest - from).Dot(direction);
        if (along < 0 || along > distance || Chest.DistanceTo(from + direction * along) > 1.42f || !Clear) return false;
        alerted = true; Chain = 0; blinkWait = 7; Begin("RapidBlinkDodge"); return Dodge();
    }
    private bool Dodge()
    {
        if (Chain >= 7) return false;
        var to = ToHero.Normalized(); var side = to.Cross(Vector3.Up) * (Chain % 2 == 0 ? 1 : -1);
        foreach (var axis in new[] { side, -side })
        {
            var next = Warp.Destination(this, capsule, Position + axis * 1.72f + to * Clamp(ToHero.Length() - 1.6f, 0, 2.15f));
            if (Flat(next - Position).Length() < .94f) continue;
            game.Fx.Shadow(Rig, Position, next, true); Position = next; Rotation = Y(Heading(ToHero)); Warps++; Chain++; return true;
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
            if (escape) game.Fx.Shadow(Rig, Position, next, false); else game.Fx.Teleport(Rig, Position, next, false);
            Position = next; Rotation = Y(Heading(ToHero)); Warps++; game.Sound.Play(Cue.Blink); break;
        }
    }
    internal void Begin(string clip)
    {
        if (clip != "SpearThrustCombo") EndEffects();
        Action = clip; Elapsed = 0; recovery = flinch = rise = 0; gait = default;
        Mode = clip switch
        {
            "Stagger" => State.Staggered,
            "HandSignCast" or "CastRedOrb" or "CastBloodArrows" or "SummonUndead" or "SummonSpearFromSpace" => State.Casting,
            "RapidBlinkDodge" or "BlinkEscape" => State.Fading,
            "ShootRecoil" => State.Recover,
            _ => State.Windup
        };
        if (clip != "Stagger") Rotation = Y(Heading(ToHero));
        if (clip == "CastBloodArrows")
            for (int i = 0; i < 4; i++) arrows.Add(game.Fx.BloodSeed());
        if (clip == "EnhancedMagicPunch") charge = Oval(Rig.Socket("FistAnchor_R"), Glow("9d74ff", 5), default, Vector3.One * .03f);
        Rig.Model.Play(clip, 0, 1, true);
        if (Mode == State.Windup) game.Sound.Play(Cue.Click, .37f);
    }
    private Vector3 Decide(float d, Vector3 dir)
    {
        bool clear = Clear;
        if (Kind == Role.Demon)
        {
            if (d < 8 && escapeWait <= 0) { escapeWait = 4.5f; Begin("BlinkEscape"); return default; }
            if (summonDue) { summonDue = false; Begin("SummonUndead"); return default; }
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
        var cycle = Kind switch { Role.Varkhen => sword, Role.Revenant => martial, Role.Soldier => undead, _ => beast };
        var move = cycle[pattern % cycle.Length];
        float range = move switch
        {
            "HandSignCast" => 16,
            "TeleportPunch" => 10,
            "SupermanPunch" => 3.62f,
            "FlyingKnee" => 2.93f,
            "LiverStrike" => 1.85f,
            "SpinningBackfist" or "Roundhouse" => 2.23f,
            "Plunge Attack" => 6.8f,
            "Attack4_ThrustLunge" or "Attack2_LungingCleave" => 4.8f,
            "SummonSpearFromSpace" => 5,
            "EnhancedMagicPunch" or "Attack3_OverheadSlam" => 3.8f,
            "MartialCombo" or "SpinKickCombo" or "Slash" => 2.12f,
            _ => 2.62f
        };
        if (Kind != Role.Marksman && d <= range && clear) { pattern++; Begin(move); return default; }
        if (Kind == Role.Revenant && clear && d < 4.65f)
            return dir * 2.04f + dir.Cross(Vector3.Up) * (pattern % 2 == 0 ? .64f : -.64f);
        if (!clear) dir = dir.Rotated(Vector3.Up, 1.14f);
        return dir * (Kind switch { Role.Scourger => Infused ? 7.4f : 3.7f, Role.Varkhen => Infused ? 3.28f : 2.37f, Role.Revenant => 3.8f, _ => 2.33f });
    }
    private void Hit(float reach, float damage, Vector3 point, bool radial = false, bool parry = true)
    {
        Strikes++; Mode = State.Strike;
        if (Kind == Role.Revenant) game.Fx.MartialImpact(point, Front);
        if (ToHero.Length() <= reach && (radial || Front.Dot(ToHero.Normalized()) > .14f) && Clear)
            Hero.Receive(this, damage * (Infused && Kind == Role.Varkhen ? 1.38f : 1), parry);
    }
    private Vector3 Advance(float dt)
    {
        string move = Action;
        float before = Elapsed;
        float rate = move switch
        {
            "RapidBlinkDodge" => 2.5f,
            "Parry" or "Stagger" => 1,
            _ => Infused ? (Kind == Role.Scourger ? 1.82f : 1.26f) : 1
        };
        Elapsed += dt * rate;
        bool At(float t) => before < t && Elapsed >= t;
        if (move is "AimFire" or "CastBloodArrows" or "CastRedOrb" or "HandSignCast" || (Elapsed < .17f && move != "Stagger"))
            Rotation = Y(Heading(ToHero));
        Rig.Model.Play(move, dt, rate);
        Rig.MotionRig.Finish(dt);
        float speed = Motion.Speed(move, before, Elapsed, dt);
        if (move is "SupermanPunch" or "FlyingKnee") speed = Min(speed, Max(0, (ToHero.Length() - .94f) / dt));
        Vector3 Joint(string name) => Rig.Model.Bones.ToGlobal(Rig.Model.Bones.GetBoneGlobalPose(Rig.Model.Bones.FindBone(name)).Origin);
        switch (move)
        {
            case "AuraCharge":
            case "GreenAuraSurge":
                if (At(.68f)) { aura = 8; game.Fx.Burst(Chest, Kind == Role.Scourger ? "19ff6e" : "ffae34", 3.8f); }
                break;
            case "Attack1_HeavySlash":
                if (At(.62f)) Hit(3.05f, 23, Rig.Tip); break;
            case "Attack2_DoubleSweep":
                if (At(.43f) || At(.93f)) Hit(3.15f, 14, Rig.Tip); break;
            case "Attack3_OverheadSlam":
                if (At(.95f))
                {
                    game.Fx.Burst(Position + Y(.18f), "ffae34", 8);
                    Hit(4, 27, Rig.Tip, true, false);
                    foreach (var b in game.Props.Where(b => b.Alive && b.Closest(Position).DistanceTo(Position) < 3))
                        b.Damage(new(105, DamageType.Physical, b.Position, (b.Position - Position).Normalized()));
                }
                break;
            case "Attack4_ThrustLunge":
                if (At(.65f)) Hit(3.2f, 26, Rig.Tip); break;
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
                if (At(.26f) || At(.59f)) Hit(2.68f, 13, Position + Front + Y(1), true); break;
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
                if (At(.85f)) { Rig.Spear.Visible = true; game.Fx.Sparks(Rig.At("SpearSocket_R"), "86ffff"); }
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
                if (At(.48f)) { game.Fx.BloodShot(Rig.At("CastAnchor_L"), Hero.Chest); Shots++; }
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
                if (At(.54f)) game.Fx.Rifle(Rig.At("MuzzleAnchor"), Hero.Chest, ++Shots % 3 == 0); break;
            case "BayonetStab":
                if (At(.44f)) Hit(3.22f, 14, Rig.At("BayonetTip")); break;
            case "Attack1_SlashCombo": if (At(.46f) || At(.94f)) Hit(2.74f, 10, Rig.RightFist); break;
            case "Attack2_LungingCleave":
                if (At(.58f)) Hit(2.74f, 17, Rig.RightFist); break;
            case "Slash": if (At(.78f)) Hit(2.55f, 11, Rig.RightFist); break;
            case "Plunge Attack":
                if (At(2.06f)) { game.Fx.Burst(Position, "19ff6e", 6); Hit(3, 22, Rig.At("ClawAnchor_R"), true); }
                break;
            case "Rear Attack": if (At(1.35f)) Hit(3.64f, 20, Rig.At("TailTipAnchor"), true); break;
            case "Attack3_WhirlwindCleave": if (At(.3f) || At(.66f)) Hit(3.8f, 14, Rig.At("ClawAnchor_L"), true); break;
        }
        if (Kind == Role.Revenant && Rig.Spear.Visible)
            Rig.Spear.GlobalBasis = GlobalBasis * Basis.FromEuler(V(-Pi / 2, move == "SpearThrustCombo" ? 1.3f * Sin(Max(0, Elapsed - .45f) * 9) : .3f, 0));
        if (Action == move && (move == "Stagger" ? recovery <= 0 : Elapsed >= Rig.Model.Length(move) - .0001f))
        {
            if (move == "RapidBlinkDodge" && Chain < 7 && ToHero.Length() > 2.3f && Dodge()) Begin(move);
            else if (move == "SummonSpearFromSpace") { sign = null; Begin("SpearThrustCombo"); }
            else if (move == "AimFire") Begin("ShootRecoil");
            else
            {
                if (move == "BayonetStab") retreat = .94f;
                EndEffects(); Action = ""; Mode = State.Recover;
                recovery = move switch { "CastBloodArrows" or "CastRedOrb" => 1.81f, "ShootRecoil" => 1.37f, "RapidBlinkDodge" => .06f, _ => Infused ? .28f : .53f };
            }
        }
        return Front * speed;
    }
    public void Tick(float dt)
    {
        if (!Alive)
        {
            death += dt; Rig.Model.Play("Death", dt);
            if (death > Rig.Model.Length("Death") + .85f) Hide(); return;
        }
        if (rise > 0) { rise -= dt; Rig.Model.Play("Rise", dt); return; }
        if (flinch > 0) { flinch -= dt; Rig.Model.Play(recoilClip, dt); Rig.MotionRig.Finish(dt); return; }
        float d = ToHero.Length(); var dir = ToHero.Normalized();
        recovery -= dt; guardWait -= dt; retreat -= dt; escapeWait -= dt; boostWait -= dt; blinkWait -= dt; aura -= dt;
        if (Kind == Role.Demon && (summonClock += dt) >= 14.9999f)
        {
            summonClock -= 15; summonDue = game.Enemies.Any(e => e.Minion && !e.Alive);
        }
        if (d < (Kind == Role.Demon ? 26 : Minion ? 17 : 14) || summonDue) alerted = true;
        if (!alerted && Action == "") { Rig.Model.Play("Idle", dt); return; }
        if (!Vulnerable && Kind == Role.Marksman && d < 3.2f && (Action is "AimFire" or "ShootRecoil") && Clear) Begin("BayonetStab");
        if ((Kind is Role.Soldier or Role.Scourger) && !Vulnerable && (Action == "" || Mode == State.Windup && Elapsed < .2f) &&
            guardWait <= 0 && d < 3.55f && Hero.IncomingSlash && Clear) { guardWait = 3.3f; Begin("Parry"); }
        Vector3 motion = default;
        if (Action == "")
        {
            Mode = State.Chase; Rotation = Y(LerpAngle(Rotation.Y, Heading(dir), 1 - Exp(-dt * 9)));
            motion = Decide(d, dir);
            if (Action == "") { gait = gait.MoveToward(motion, dt * (Kind == Role.Scourger ? 52 : 24)); motion = gait; }
        }
        bool travelFrame = Action == "";
        if (!travelFrame) motion = Advance(dt);
        Velocity = motion + Y(IsOnFloor() ? -.45f : Velocity.Y - 22 * dt); MoveAndSlide();
        if (travelFrame) Rig.MotionRig.Travel(Rig.Root, GetRealVelocity(), dt);
        if (Kind == Role.Varkhen)
        {
            Rig.Infuse(Infused, Infused, dt); if (Infused) game.Fx.Aura(Rig, Chest, dt);
            if (Action.StartsWith("Attack")) game.Fx.Slash(lastTip, Rig.Tip, Rig.BladeBase, Infused);
            lastTip = Rig.Tip;
        }
        if (Kind == Role.Revenant && !Vulnerable) game.Fx.Fists(Rig);
        if (Kind == Role.Scourger && Infused) game.Fx.Emerald(Rig);
    }
}
