// MagiKill: Awakening — Boss Second-Phase Transformations (<= 50% HP in live play, or F12)
//   Varkhen      -> BLOODBOUND KNIGHT     (abandons parry, hyper-aggressive crimson greatsword)
//   Grim Knight  -> HEAVEN'S JUDGMENT     (sustained golden lightning, floating spectral weapons)
//   Scourger     -> PRIMAL INSTINCT       (feral low crouch outside staff attacks, intense green aura)
//   King's Demon -> QUEEN OF THE DEPARTED (absorbs fallen undead, giant skeletal limbs & blood volleys)
public partial class EnemyKnight
{
    public bool PhaseTwo { get; private set; }
    public string? CustomTitle { get; set; }
    public string PhaseTitle => CustomTitle ?? (PhaseTwo ? Kind switch
    {
        Role.Varkhen => "VARKHEN  ·  BLOODBOUND COMMANDER",
        Role.Revenant => "AUREVOLT  ·  LIGHTNING GOD",
        Role.Scourger => "SCOURGER  ·  PRIMAL DEMON",
        Role.Demon => "QUEEN OF THE DEPARTED",
        _ => Title
    } : Title);

    private readonly List<Node3D> phaseOrbiters = [];
    private Node3D? boneLimbs;
    private float phaseClock, phaseFireWait;

    internal void ClearPhaseVisuals()
    {
        if (phaseOrbiters.Count > 0)
        {
            foreach (var o in phaseOrbiters) if (GodotObject.IsInstanceValid(o)) o.QueueFree();
            phaseOrbiters.Clear();
        }
        if (boneLimbs != null)
        {
            if (GodotObject.IsInstanceValid(boneLimbs)) boneLimbs.QueueFree();
            boneLimbs = null;
        }
    }

    internal void ResetPhaseTwo()
    {
        PhaseTwo = false;
        phaseClock = 0;
        phaseFireWait = 0;
        LegInjury = 0;
        ArmInjury = 0;
        ClearPhaseVisuals();
        if (Kind == Role.Scourger)
        {
            if (staff != null) staff.Show();
            Rig.Root.Transform = Transform3D.Identity;
        }
    }

    internal bool ForcePhaseTwo()
    {
        if (!Alive || Kind is not (Role.Varkhen or Role.Revenant or Role.Scourger or Role.Demon)) return false;
        if (PhaseTwo) return false;
        Hp = Min(Hp, MaxHp * .49f);
        EnterPhaseTwo();
        return PhaseTwo;
    }

    internal void TryPhaseTwo()
    {
        if (!game.ActiveSession || PhaseTwo || !Alive || Hp > MaxHp * .5f) return;
        if (Kind is not (Role.Varkhen or Role.Revenant or Role.Scourger or Role.Demon)) return;
        EnterPhaseTwo();
    }

    private void EnterPhaseTwo()
    {
        PhaseTwo = true;
        Raging = true;
        phaseClock = 0;
        phaseFireWait = 1.9f;

        string color = VfxManager.Element(Kind);
        game.Fx.Burst(Chest, color, 10.5f);
        game.Fx.Quake(Position);
        game.Fx.ScorchMark(Position, color, 3.1f);
        game.Sound.Play(Cue.Thunder, 1.3f);
        game.Freeze(.11f);
        game.Message($"PHASE II   /   {PhaseTitle}", 2.2f);

        switch (Kind)
        {
            case Role.Varkhen:
                aura = Max(aura, 18f);
                Rig.Halo.LightColor = new("ff0e26");
                Rig.Halo.LightEnergy = 7.4f;
                break;

            case Role.Revenant:
                GodTime = Max(GodTime, 18f);
                Rig.Halo.LightColor = new("ffce27");
                Rig.Halo.LightEnergy = 6.8f;
                SpawnJudgmentWeapons();
                break;

            case Role.Scourger:
                aura = Max(aura, 18f);
                Rig.Halo.LightColor = new("19ff6e");
                Rig.Halo.LightEnergy = 5.5f;
                break;

            case Role.Demon:
                int absorbed = 0;
                foreach (var dead in game.Enemies.Where(e => e.Minion && !e.Alive && e.Position.DistanceTo(Position) < 35))
                {
                    absorbed++;
                    game.Fx.NecroRise(dead.Position, Chest);
                }
                if (absorbed > 0) Hp = Min(MaxHp * .78f, Hp + absorbed * 22);
                SpawnSkeletalLimbs();
                break;
        }
    }

    private void SpawnJudgmentWeapons()
    {
        ClearPhaseVisuals();
        var mat = Glow("ffce27", 4.2f);
        var core = Glow("fff6cc", 5.5f);
        for (int i = 0; i < 4; i++)
        {
            var blade = Pivot(game, Chest);
            Tube(blade, mat, Y(-.45f), Y(1.08f), .028f, .002f, 4);
            Tube(blade, core, Y(-.10f), Y(.95f), .010f, .002f, 4);
            Tube(blade, mat, V(-.20f, -.08f, 0), V(.20f, -.08f, 0), .022f, .010f, 4);
            Tube(blade, mat, Y(-.52f), Y(-.40f), .030f, .016f, 6);
            phaseOrbiters.Add(blade);
        }
    }

    private void SpawnSkeletalLimbs()
    {
        if (boneLimbs != null && GodotObject.IsInstanceValid(boneLimbs)) boneLimbs.QueueFree();
        boneLimbs = Pivot(Rig.Root, Y(1.55f));
        var bone = Mat("d8ccb8", .15f, .62f);
        var vein = Glow("ff1830", 2.4f);
        foreach (int side in new[] { -1, 1 })
        {
            var arm = Pivot(boneLimbs, V(side * .55f, .15f, -.12f));
            arm.Name = side < 0 ? "BoneLimb_L" : "BoneLimb_R";
            var upperEnd = V(side * 1.45f, 1.05f, .15f);
            var elbowEnd = V(side * 1.95f, .15f, .95f);
            Tube(arm, bone, Vector3.Zero, upperEnd, .11f, .085f, 6);
            Tube(arm, bone, upperEnd, elbowEnd, .085f, .06f, 6);
            Tube(arm, vein, upperEnd * .5f, elbowEnd, .022f, .012f, 4);
            for (int c = -1; c <= 1; c++)
                Tube(arm, bone, elbowEnd, elbowEnd + V(c * .22f, -.38f, .52f), .035f, .004f, 4);
        }
    }

    internal void TickPhaseTwo(float dt)
    {
        if (!Alive) { ClearPhaseVisuals(); return; }
        TryPhaseTwo();
        if (!PhaseTwo) return;
        phaseClock += dt;

        switch (Kind)
        {
            case Role.Varkhen:
                aura = Max(aura, 5f);
                if (game.Rng.Randf() < dt * 8f)
                    game.Fx.Sparks(Chest + V(game.Rng.RandfRange(-.6f, .6f), game.Rng.RandfRange(-.5f, .8f), game.Rng.RandfRange(-.6f, .6f)), "ff1a2e", 2);
                break;

            case Role.Revenant:
                GodTime = Max(GodTime, 5f);
                for (int i = 0; i < phaseOrbiters.Count; i++)
                {
                    var o = phaseOrbiters[i];
                    if (!GodotObject.IsInstanceValid(o)) continue;
                    float a = phaseClock * 2.2f + i * Tau / Max(1, phaseOrbiters.Count);
                    o.GlobalPosition = Chest + V(Cos(a) * 1.65f, .72f + .2f * Sin(phaseClock * 3.8f + i), Sin(a) * 1.65f);
                    o.GlobalBasis = new Basis(new Quaternion(Vector3.Up, (Hero.Chest - o.GlobalPosition).Normalized()));
                }
                if ((phaseFireWait -= dt) <= 0 && Clear && Hero.Hp > 0 && ToHero.Length() < 22)
                {
                    phaseFireWait = 3.4f;
                    var src = phaseOrbiters.Count > 0 ? phaseOrbiters[game.Rng.RandiRange(0, phaseOrbiters.Count - 1)].GlobalPosition : Chest;
                    game.Fx.Sparks(src, "ffce27", 12);
                    game.Fx.HostileBolt(src, Hero.Chest);
                }
                break;

            case Role.Scourger:
                aura = Max(aura, 5f);
                bool usingStaff = Action is "StaffCombo" or "Impale" or "DashStaff" or "MountStrike" or "Attack3_WhirlwindCleave" or "Recall";
                if (staff != null) staff.Visible = usingStaff;
                if (game.Rng.Randf() < dt * 9f) game.Fx.Sparks(Chest, "19ff6e", 2);
                break;

            case Role.Demon:
                if (boneLimbs != null && GodotObject.IsInstanceValid(boneLimbs))
                {
                    boneLimbs.Rotation = V(.14f * Sin(phaseClock * 2.4f), .22f * Sin(phaseClock * 1.8f), 0);
                    if ((phaseFireWait -= dt) <= 0 && Clear && ToHero.Length() < 16 && Hero.Hp > 0)
                    {
                        phaseFireWait = 3.8f;
                        var src = Chest + Front * 1.2f + Y(.4f);
                        game.Fx.Sparks(src, "ff1a2e", 14);
                        game.Fx.BloodShot(src, Hero.Chest, caster: this);
                    }
                }
                break;
        }
    }

    // Runs AFTER animation/Travel sampling so posture tilts are visible and never clobber combat root animations.
    internal void TickPhasePose(float dt)
    {
        if (!Alive || !PhaseTwo) return;
        if (Kind == Role.Varkhen)
            Rig.MotionRig.PhaseTilt("Spine", V(.15f, .05f, -.07f));
        else if (Kind == Role.Scourger && Action is "" or "Bound" or "Walk" or "Run")
        {
            Rig.Root.Position = Rig.Root.Position.Lerp(Y(-.24f), 1 - Exp(-dt * 12));
            Rig.Root.Rotation = V(.28f, 0, .05f * Sin(phaseClock * 7));
        }
    }
}
