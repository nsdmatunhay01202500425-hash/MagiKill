// Deterministic physics-world checks. The harness isolates one encounter at a
// time, using the same actor ticks, input events and damage paths as the game.
public sealed class SmokeTest(GameRoot g)
{
    private const float Dt = 1f / 60;
    private PlayerController P => g.Player;
    private VfxManager Fx => g.Fx;
    private int checks, failures;
    private IEnumerator<int>? suite;
    private ulong drain;
    private void Check(bool ok, string name)
    {
        checks++;
        if (!ok) failures++;
        GD.Print($"{(ok ? "PASS" : "FAIL")} {checks} {name}");
    }
    public void Step()
    {
        try
        {
            if (drain > 0)
            {
                if (Time.GetTicksMsec() < drain) return;
                GD.Print($"SMOKE {(failures == 0 ? "PASS" : "FAIL")} {checks} checks, {failures} failures");
                g.GetTree().Quit(failures == 0 ? 0 : 1); return;
            }
            suite ??= Run().GetEnumerator();
            if (!suite.MoveNext()) { g.Sound.Shutdown(); drain = Time.GetTicksMsec() + 230; }
        }
        catch (Exception e) { GD.PushError(e.ToString()); g.GetTree().Quit(1); }
    }
    private void KeyDown(Key k) => P.Read(new InputEventKey { Keycode = k, Pressed = true });
    private void Click() => P.Read(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true });
    private void PlayerFrames(int frames)
    {
        for (int i = 0; i < frames; i++) { P.Tick(Dt); Fx.Tick(Dt); }
    }
    private void Actor(EnemyKnight e, int frames)
    {
        for (int i = 0; i < frames; i++) { e.Tick(Dt); Fx.Tick(Dt); }
    }
    private void Park(EnemyKnight e) => e.Position = PlainsGenerator.Land(-42 + g.Enemies.IndexOf(e) * 3, 38) + Y(.04f);
    private void Stage(EnemyKnight e, float distance)
    {
        P.Position = PlainsGenerator.Land(-6, 26) + Y(.04f); P.Rotation = default; P.Hp = 100;
        e.Position = PlainsGenerator.Land(-6, 26 - distance) + Y(.04f); e.Rotation = Y(Pi);
    }
    private IEnumerable<int> Run()
    {
        yield return 0;
        var v = g.Enemies[0]; var m = g.Enemies[1]; var d = g.Enemies[2]; var b = g.Enemies[3]; var r = g.Enemies[4]; var s = g.Enemies[5];
        var cast = new[] { P.Rig, v.Rig, m.Rig, d.Rig, r.Rig, s.Rig, b.Rig };
        int[] counts = [28, 23, 31, 23, 22, 23, 25]; int[] bones = [22, 22, 22, 17, 89, 80, 160];
        string[] sockets = ["WeaponSocket_R WeaponSocket_L AuraAnchor","BladeBase BladeTip AuraAnchor",
            "FistAnchor_L FistAnchor_R SpearSocket_R SpatialRiftAnchor HandSignAnchor",
            "CastAnchor_L CastAnchor_R BloodOrbAnchor SummonAnchor","WeaponSocket_R MuzzleAnchor BayonetTip",
            "WeaponSocket_R ParryAnchor","GreenAuraAnchor ClawAnchor_L ClawAnchor_R TailTipAnchor"];
        foreach (var rig in cast)
        {
            var model = rig.Model; int id = (int)rig.Kind;
            Check(model.Bones.GetBoneCount() == bones[id] && model.Player.GetAnimationList().Length == counts[id] &&
                model.Parts.Any(p => p.Skin != null) && model.Parts.SelectMany(p => Enumerable.Range(0, p.Mesh.GetSurfaceCount()).Select(k => p.GetActiveMaterial(k)))
                .OfType<StandardMaterial3D>().Any(mat => mat.AlbedoTexture != null && mat.AlbedoTexture.GetWidth() > 1), $"{rig.Kind} skin, bones, clips and texture");
            Check(sockets[id].Split(' ').All(name => rig.At(name).IsFinite()), $"{rig.Kind} sockets");
            foreach (string clip in model.Player.GetAnimationList())
            {
                model.Play(clip, 0, 1, true);
                int frames = CeilToInt(model.Length(clip) * 60);
                bool finite = true, moved = false, changed = false;
                var initialPose = new Transform3D[bones[id]];
                for (int k = 0; k < frames; k++)
                {
                    model.Play(clip, Dt);
                    if (k == 3) moved = model.Player.CurrentAnimationPosition > 0;
                    for (int j = 0; j < bones[id]; j++)
                    {
                        var pose = model.Bones.GetBoneGlobalPose(j); finite &= pose.IsFinite();
                        if (k == 6) initialPose[j] = pose;
                        if (k > 6 && !pose.IsEqualApprox(initialPose[j])) changed = true;
                    }
                }
                Check(moved && finite && changed, $"{rig.Kind} {clip} full playback / finite bone poses");
            }
            model.Play("Idle", .15f); yield return 0;
        }
        foreach (var e in g.Enemies) Park(e);
        yield return 0;
        Stage(v, 2);
        KeyDown(Key.Tab); PlayerFrames(1); Check(P.Target == v, "target acquisition"); KeyDown(Key.Tab); PlayerFrames(1);
        KeyDown(Key.Space); PlayerFrames(4); Check(!P.Invincible && P.Stamina < 80, "roll startup and stamina");
        PlayerFrames(2); P.Receive(v); Check(P.Invincible && P.Hp == 100, "roll invulnerability");
        PlayerFrames(22); Check(!P.Invincible, "roll recovery"); PlayerFrames(16);
        Stage(v, 1.8f); KeyDown(Key.F); PlayerFrames(4); Check(!P.Parry.Open, "parry startup"); PlayerFrames(2);
        P.Receive(v); Check(P.Hp == 100 && v.Vulnerable, "parry stagger"); Click(); PlayerFrames(25); Check(v.Hp == v.MaxHp - 155, "riposte damage"); PlayerFrames(24); Park(v);
        P.Position = PlainsGenerator.Land(-4, 6.72f) + Y(.04f);
        KeyDown(Key.E); KeyDown(Key.C); Click(); PlayerFrames(23);
        Check(!g.Props.OfType<DestructibleTree>().First().Alive && P.Aura.Body > 0 && P.Rig.Glowing && g.Remains.Count > 0, "infused player tree cut, falling top and boost");
        KeyDown(Key.Key2); PlayerFrames(2);
        Check(!P.Cylinder.Select(Ammo.Healing) && !P.Cylinder.Select(Ammo.SanctuaryBarrier) && P.Gunner && !P.Aura.Blade, "whitelist and class switch");
        P.Position = PlainsGenerator.Land(4, 9) + Y(.05f); P.Blink(Vector3.Forward);
        Check(P.Position.Z > 5.18f && P.Position.Z < 8.5f, "capsule stops at fence");
        P.Position = PlainsGenerator.Land(-7, 30) + Y(.05f); P.Mana = 100; PlayerFrames(155);
        Check(P.Blinks.Charges == 3 && P.Blinks.Cost == 15, "3 charges at 15 MP");
        P.Blink(Vector3.Right); var first = P.Position; P.Blink(Vector3.Left); PlayerFrames(6);
        Check(P.Position.DistanceTo(first) < .2f && Abs(first.X - 3) < .1f, "10 m warp and buffer");
        PlayerFrames(3); Check(P.Blinks.Charges == 1, "queued blink");
        PlayerFrames(8); P.Blink(Vector3.Right); Check(P.Blinks.Charges == 0 && P.Blinks.Cost == 25, "overcast begins");
        PlayerFrames(9); P.Blink(Vector3.Left); Check(P.Blinks.Cost == 35, "overcast escalation");
        PlayerFrames(9); var from = P.Position; P.Mana = 1; P.Blink(Vector3.Right); Check(P.ManaFlash > 0 && P.Position == from, "no warp on insufficient MP");
        for (int i = 0; i < 9; i++) { P.Mana = 200; P.Blink(i % 2 == 0 ? Vector3.Right : Vector3.Left); PlayerFrames(8); }
        Check(P.Blinks.Overcasts == 10, "no hard chain limit with replenished mana");
        PlayerFrames(44); Check(P.Blinks.Charges == 1, "independent first charge"); PlayerFrames(20);
        Check(P.Blinks.Charges == 3, "independent recharge complete"); PlayerFrames(31); Check(P.Blinks.Overcasts == 0, "1.5s idle reset");
        P.Mana = 100; Click(); PlayerFrames(9);
        Check(P.Cylinder.Index == 1 && Fx.SpellCircles == 0 && Abs(P.Cylinder.Angle + Tau / 6) < .001f, "lead bypasses sigil and cylinder rotates");
        PlayerFrames(16); Click(); PlayerFrames(4); Check(Fx.SpellCircles == 1 && Fx.SpellsLaunched == 0, "fire sigil buildup");
        PlayerFrames(2); Check(Fx.SpellsLaunched == 1 && Fx.LastSealCenter.IsEqualApprox(Fx.LastShotCenter), "fire launch centered");
        PlayerFrames(20); Click(); PlayerFrames(6);
        Check(Fx.SpellsLaunched == 2 && Fx.LastSealCenter.IsEqualApprox(Fx.LastShotCenter), "lightning launch centered");
        KeyDown(Key.Key5); KeyDown(Key.R); PlayerFrames(20); KeyDown(Key.Key4); PlayerFrames(17);
        Check(P.Cylinder.Slots[3] == Ammo.LightningCartridge && P.Cylinder.Slots[4] == Ammo.FireballCartridge, "mixed cartridge reload");
        KeyDown(Key.Key1); PlayerFrames(5); yield return 0;
        var props = g.Props.OfType<ModularProp>().ToArray();
        var wall = props.Where(x => x.Piece.StartsWith("StoneBlock")).Take(21).ToArray();
        var tower = props.Where(x => x.Piece.StartsWith("StoneBase")).Take(18).ToArray();
        Check(wall.DistinctBy(x => x.Piece).Count() == 21 && tower.DistinctBy(x => x.Piece).Count() == 18, "complete modular stone groups");
        void Damage(DestructibleStructure x, DamageType type, float amount = 110) => x.Damage(new(amount, type, x.Position, Vector3.Right));
        var upper = wall.First(x => x.Supports.Count > 0);
        Damage(upper.Supports[0], DamageType.Lightning); upper.Tick(Dt); Check(!upper.Alive, "unsupported wall collapse");
        Damage(tower[0], DamageType.Physical); tower[9].Tick(Dt); Check(!tower[9].Alive, "unsupported tower rubble");
        var posts = props.Where(x => x.Post).Take(4).ToArray(); foreach (var post in posts) Damage(post, DamageType.AuraSlash);
        var deck = props.First(x => x.Piece == "PlatformDeck"); deck.Tick(Dt);
        Check(posts.All(x => !x.Alive) && !deck.Alive, "four pillars sliced and platform detached");
        var wood = g.Props.Where(x => x.Wooden && x is not ModularProp).ToArray();
        Damage(wood[0], DamageType.Fire, 40); for (int j = 0; j < 101; j++) wood[0].Tick(Dt);
        Check(wood[0].Burning && wood[1].Burning, "ignition and spread");
        for (int j = 0; j < 310; j++) wood[0].Tick(Dt);
        Check(!wood[0].Alive, "burnout and collapse");
        var oak = g.Props.OfType<DestructibleTree>().Last();
        Fx.Shoot(oak.Position + Vector3.Back * 3, Vector3.Forward, g.Spells[Ammo.FireballCartridge]); PlayerFrames(20);
        Check(oak.Burning, "projectile collision ignites tree");
        yield return 0;
        foreach (var (e, move, count) in new (EnemyKnight, string, int)[]{
            (v,"Attack1_HeavySlash",1),(v,"Attack2_DoubleSweep",2),(v,"Attack3_OverheadSlam",1),(v,"Attack4_ThrustLunge",1),
            (m,"MartialCombo",3),(m,"LiverStrike",1),(m,"Roundhouse",1),(m,"SupermanPunch",1),
            (m,"SpinningBackfist",1),(m,"FlyingKnee",1),(m,"SpinKickCombo",2),(m,"TeleportPunch",1),(m,"EnhancedMagicPunch",1),
            (s,"Attack1_SlashCombo",2),(s,"Attack2_LungingCleave",1),(s,"Slash",1),
            (r,"BayonetStab",1),(b,"Plunge Attack",1),(b,"Rear Attack",1),(b,"Attack3_WhirlwindCleave",2)})
        {
            Stage(e, move == "TeleportPunch" ? 5 : 1.79f); int hits = e.Strikes; e.Begin(move);
            Actor(e, CeilToInt(e.Rig.Model.Length(move) * 60) + 1);
            Check(e.Strikes - hits == count && P.Hp < 100, $"{move} {e.Strikes - hits} impacts, HP {P.Hp}");
            if (move == "TeleportPunch") Check(e.Warps == 1, "teleport behind player");
            Park(e); yield return 0;
        }
        Stage(m, 3); m.Begin("SummonSpearFromSpace"); Actor(m, 52); Check(m.Rig.Spear.Visible, "spatial spear drawn");
        int last = m.Strikes; Actor(m, 95); Check(!m.Rig.Spear.Visible && m.Strikes - last == 2, "spear combo and dismissal");
        m.Begin("HandSignCast"); Actor(m, 47); Check(Fx.MageShots == 1, "hand sign projectile"); Park(m);
        Stage(d, 16); d.Begin("CastRedOrb"); Actor(d, 30); Check(Fx.BloodLaunches == 1, "red orb");
        d.Begin("CastBloodArrows"); Actor(d, 41); Check(d.FormingArrows == 4, "four blood arrows form");
        Actor(d, 10); Check(d.FormingArrows == 0 && Fx.BloodLaunches == 5, "arrow volley launches");
        Stage(d, 5); d.Begin("BlinkEscape"); var start = d.Position; Actor(d, 15); Check(d.Position.DistanceTo(start) is >= 10 and <= 14, "crimson blink escape");
        Park(d); Stage(r, 14); for (int i = 0; i < 3; i++) { r.Begin("AimFire"); Actor(r, 39); }
        Check(Fx.RifleShots == 3 && Fx.MagicRounds == 1, "rifle lead, magic and recoil"); Park(r);
        foreach (var e in new[] { s, b })
        {
            Stage(e, 1.92f); e.Begin("Parry"); Actor(e, 5); Check(!e.Deflect(), e.Title + " guard startup"); Actor(e, 5);
            Check(e.Deflect(), e.Title + " deflection"); Actor(e, 12); Check(!e.Deflect(), e.Title + " guard expires"); Park(e);
        }
        Stage(b, 21); Fx.Shoot(P.Chest, (b.Chest - P.Chest).Normalized(), g.Spells[Ammo.StandardBullet]); Actor(b, 69);
        Check(b.Chain == 7 && b.Hp == b.MaxHp, $"seven rapid projectile dodges ({b.Chain})");
        foreach (var e in new[] { v, b })
        {
            Stage(e, 5); e.Begin(e == b ? "GreenAuraSurge" : "AuraCharge"); Actor(e, 48); Check(e.Infused, e.Title + " aura"); Park(e);
        }
        Stage(d, 18); s.Hurt(new(200, DamageType.Physical, s.Chest, Vector3.Right)); r.Hurt(new(200, DamageType.Physical, r.Chest, Vector3.Right));
        for (int i = 0; i < 3; i++)
        {
            for (int j = 0; j < 15; j++) { P.Hp = 100; Actor(d, 60); yield return 0; }
            if (i == 0) Check(d.Raises <= 1, "no multi-raise on one interval");
            Check(d.Raises == Min(2, i + 1) && g.Enemies.Count(x => x.Alive && x.Kind == Role.Soldier) <= 4 &&
                g.Enemies.Count(x => x.Alive && x.Kind == Role.Marksman) <= 1, $"resurrection interval {i + 1}, total raised {d.Raises}");
        }
        // Exercise AI selection without forcing attack clips. Start at close
        // range and keep the target alive through a complete move rotation.
        foreach (var (enemy, expected) in new (EnemyKnight, string)[]{
            (v,"Attack1_HeavySlash Attack2_DoubleSweep Attack3_OverheadSlam Attack4_ThrustLunge"),
            (m,"HandSignCast TeleportPunch MartialCombo LiverStrike SpinningBackfist Roundhouse SupermanPunch FlyingKnee SpinKickCombo EnhancedMagicPunch SummonSpearFromSpace SpearThrustCombo"),
            (s,"Attack1_SlashCombo Attack2_LungingCleave Slash"),
            (b,"Plunge_Attack Rear_Attack Attack3_WhirlwindCleave")})
        {
            Stage(enemy, 1.9f); var missing = expected.Split(' ').ToHashSet();
            for (int k = 0; k < 1870 && missing.Count > 0; k++)
            {
                P.Hp = 100; Actor(enemy, 1); missing.Remove(enemy.Action.Replace(' ', '_'));
                if (k % 60 == 0) yield return 0;
            }
            Check(missing.Count == 0, enemy.Title + " AI rotation" + (missing.Count == 0 ? "" : " missing " + string.Join(',', missing)));
            Park(enemy);
        }
        Stage(r, 12); int priorShots = r.Shots; Actor(r, 150);
        Check(r.Shots > priorShots, "marksman chooses ranged attack");
        Stage(r, 2); Actor(r, 2); Check(r.Action == "BayonetStab", "marksman swaps to stab");
        Actor(r, 58); var separation = r.Position.DistanceTo(P.Position); Actor(r, 24);
        Check(r.Position.DistanceTo(P.Position) > separation + .45f, "marksman backstep");
        Park(r);
        Stage(d, 4); int beforeEscape = d.Warps; Actor(d, 180); Check(d.Warps > beforeEscape && d.Position.DistanceTo(P.Position) > 12, "necromancer AI escapes into casting range");
        Park(d);
        // Input-driven guard reaction and an actual sword contact.
        foreach (var enemy in new[] { s, b })
        {
            Stage(enemy, 2); enemy.Stagger(.05f); Actor(enemy, 5);
            int previous = enemy.Deflections;
            P.Hp = 100; P.Stamina = 100; PlayerFrames(40); Click();
            for (int k = 0; k < 19; k++) { P.Tick(Dt); enemy.Tick(Dt); Fx.Tick(Dt); }
            Check(enemy.Deflections > previous, enemy.Title + " reactive guard catches a player slash");
            Park(enemy); yield return 0;
        }
        Stage(s, 1.7f); P.Hp = 100; P.Stamina = 100; PlayerFrames(40);
        s.Begin("Attack1_SlashCombo"); Actor(s, 18); KeyDown(Key.F);
        for (int k = 0; k < 12; k++) { P.Tick(Dt); s.Tick(Dt); Fx.Tick(Dt); }
        Check(s.Vulnerable && P.Hp == 100, "soldier attack parried into stagger");
        Park(s); PlayerFrames(46);
        var rock = wall[4]; DamageSystem.Blast(g, rock.Position, 86);
        Check(!rock.Alive, "fireball fractures stone on direct blast");
        var brick = wall[2]; var shotStart = brick.Position + Vector3.Back * 2;
        Fx.Shoot(shotStart, Vector3.Forward, g.Spells[Ammo.LightningCartridge]); PlayerFrames(8);
        Check(!brick.Alive, "lightning shot breaks modular block");
        Stage(d, 18); d.Begin("CastBloodArrows"); Actor(d, 29); int countBefore = Fx.BloodLaunches;
        d.Stagger(1); Actor(d, 35); Check(d.FormingArrows == 0 && Fx.BloodLaunches == countBefore, "stagger cancels forming volley");
        Park(d);
        Stage(r, 9); r.Begin("AimFire"); Actor(r, 22);
        var barrel = (r.Rig.At("BayonetTip") - r.Rig.At("MuzzleAnchor")).Normalized();
        Check(barrel.Dot(Facing(r.Rotation.Y)) > .94f && r.Rig.At("MuzzleAnchor").DistanceTo(r.Chest) < 1.75f, "marksman muzzle in front and aligned");
        Park(r);
        P.Position = PlainsGenerator.Land(-6, 26); P.Hp = 100;
        Stage(m, 9); m.Begin("HandSignCast"); Actor(m, 50); int castBefore = Fx.MageShots;
        PlayerFrames(80); yield return 0; Actor(m, 8);
        Check(Fx.MageShots == castBefore, "expired sign cannot relaunch on delayed tick");
        Park(m);
        // Drive the actual input buffer. No clip is selected by the test.
        P.Position = PlainsGenerator.Land(-5, 32) + Y(.04f);
        PlayerFrames(80);
        P.Stamina = 100;
        Click(); PlayerFrames(21);
        Check(P.Rig.Model.Clip == "SwordSlash", "opening strike");
        Click(); PlayerFrames(20);
        Check(P.Rig.Model.Clip == "Backhand", "queued backhand");
        PlayerFrames(17); Click(); PlayerFrames(18);
        Check(P.Rig.Model.Clip == "ComboFinish", "queued finishing cut");
        PlayerFrames(42); P.Stamina = 100;
        P.Read(new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = true });
        PlayerFrames(9); Check(P.Rig.Model.Clip == "HeavyCleave", "independent heavy animation");
        PlayerFrames(60);
        foreach (var rig in cast)
        {
            var bank = rig.MotionRig;
            void Move(Vector3 local) => bank.Travel(rig.Root, rig.Root.GlobalBasis * local, Dt);
            Move(Vector3.Left * 2); bool left = rig.Model.Clip == "StrafeLeft";
            Move(Vector3.Right * 2); bool right = rig.Model.Clip == "StrafeRight";
            Move(Vector3.Back * 2); bool back = rig.Model.Clip == "Retreat";
            Move(V(-1, 0, -1)); bool diag = rig.Model.Clip == "ForwardLeft";
            Move(V(1, 0, 1)); diag &= rig.Model.Clip == "BackRight";
            Check(diag, rig.Kind + " diagonal selection");
            Move(default); Check(left && right && back && rig.Model.Clip == "Brake", rig.Kind + " left, right, reverse and stop selection");
        }
        foreach (var rig in cast)
        {
            var saved = rig.Root.Transform;
            var bank = rig.MotionRig;
            bank.FlatStage = true;
            rig.Root.RotateY(.08f);
            bank.Travel(rig.Root, default, Dt);
            Check(rig.Model.Clip == "TurnLeft", rig.Kind + " planted turn");
            if (rig.Kind is not (Role.Demon or Role.Scourger))
            {
                var sk = rig.Model.Bones;
                foreach (var (direction, label) in new[] { (Vector3.Forward, "forward"), (Vector3.Left, "strafe"),
                    (Vector3.Back, "retreat"), (V(1, 0, -1).Normalized(), "diagonal") })
                {
                    var vel = rig.Root.GlobalBasis * direction * (rig.Kind == Role.Assassin ? 4.7f : 2.05f);
                    float drift = 0, lift = 0;
                    bool[] held = [false, false];
                    int samples = 0;
                    Vector3[] reference = new Vector3[2];
                    int[] feet = rig.Kind switch
                    {
                        Role.Marksman => [sk.FindBone("foot.R_11"), sk.FindBone("foot.L_3")],
                        Role.Soldier => [sk.FindBone("Foot.R_89"), sk.FindBone("Foot.L_92")],
                        _ => [sk.FindBone("Foot_R"), sk.FindBone("Foot_L")]
                    };
                    for (int n = 0; n < 150; n++)
                    {
                        rig.Root.GlobalPosition += vel * Dt;
                        bank.Travel(rig.Root, vel, Dt);
                        if (n < 35) continue;
                        for (int side = 0; side < 2; side++)
                        {
                            var foot = sk.ToGlobal(sk.GetBoneGlobalPose(feet[side]).Origin);
                            if (bank.InStance(side))
                            {
                                if (held[side]) { drift = Max(drift, Flat(foot - reference[side]).Length()); samples++; }
                                else reference[side] = foot;
                            }
                            else lift = Max(lift, foot.Y - rig.Root.GlobalPosition.Y);
                            held[side] = bank.InStance(side);
                        }
                    }
                    Check(samples > 24 && drift < .016f && lift > .19f, $"{rig.Kind} {label} support drift {drift*100:F2} cm, ankle apex {lift:F2} m, {samples} samples");
                }
            }
            rig.Root.Transform = saved; bank.FlatStage = false;
            rig.Model.Play("Idle", .2f); bank.Finish(Dt);
        }
        // Measure the fist anchors in actor space, independently of forward body travel.
        {
            var rig = m.Rig;
            rig.Model.Play("MartialCombo", 0, 1, true);
            float[] reach = new float[5];
            int[] ticks = [14, 22, 31, 40, 50];
            for (int n = 1; n <= 60; n++)
            {
                rig.Model.Play("MartialCombo", Dt); rig.MotionRig.Finish(Dt);
                int key = Array.IndexOf(ticks, n);
                if (key >= 0) reach[key] = -rig.Root.ToLocal(key is 2 or 3 ? rig.RightFist : rig.LeftFist).Z;
            }
            Check(reach[0] - reach[1] > .19f && reach[2] - reach[3] > .19f && reach[4] > .42f,
                "Grim Knight jab, return, cross, return, hook in metres " + string.Join(", ", reach.Select(x => x.ToString("F2"))));
        }
        // The same contact key must trigger once in normal and Aura playback.
        foreach (bool boosted in new[]{false,true})
        {
            Stage(v,2);
            if(boosted) { v.Begin("AuraCharge"); Actor(v,45); }
            else { v.Stagger(8.3f); Actor(v,490); }
            Check(v.Infused==boosted, $"slam playback speed selected, boosted={boosted}");
            var slash = v.Strikes;
            v.Begin("Attack3_OverheadSlam");
            bool beforeContact=true;
            float impact=-1;
            for(int frame=0;frame<115 && v.Action=="Attack3_OverheadSlam";frame++)
            {
                Actor(v,1);
                double at=v.Rig.Model.Player.CurrentAnimationPosition;
                if(v.Elapsed<.95f)beforeContact &= v.Strikes==slash && v.Rig.Tip.IsFinite();
                if(v.Strikes>slash && impact<0)impact=(float)at;
            }
            Check(beforeContact, $"no early damage, boosted={boosted}");
            Check(v.Strikes==slash+1 && impact>=.949f && impact<.973f, $"single slam hit at clip time {impact:F4}, boosted={boosted}");
            Park(v);
        }
        foreach (var (dir, name) in new (Vector3, string)[]{(Vector3.Back,"HitFront"),(Vector3.Forward,"HitBack"),
            (Vector3.Right,"HitLeft"),(Vector3.Left,"HitRight")})
        {
            P.Hp = 100; P.ArcaneDamage(1, P.GlobalBasis * dir); PlayerFrames(2);
            Check(P.Rig.Model.Clip == name, "player " + name); PlayerFrames(23);
        }
        foreach (var name in new[] { "DodgeRoll", "Attack4_ThrustLunge", "Plunge Attack", "ComboFinish", "SupermanPunch", "FlyingKnee", "MartialCombo" })
        {
            float AtRate(int hz)
            {
                float distance = 0;
                for (int n = 0; n < 3 * hz; n++)
                {
                    float stop = name == "DodgeRoll" ? .62f : 3;
                    distance += Motion.Speed(name, Min(stop, (float)n / hz), Min(stop, (float)(n + 1) / hz), 1f / hz) / hz;
                }
                return distance;
            }
            Check(Abs(AtRate(30) - AtRate(120)) < .001f, name + " same displacement at 30 and 120 Hz");
        }
        Check(Fx.LiveParticles <= 1500, "particle budget");
        foreach (var e in g.Enemies) e.Hurt(new(500, DamageType.Physical, e.Chest, Vector3.Left));
        Check(g.Enemies.All(e => !e.Alive), "entire roster defeated");
        foreach (var e in g.Enemies) Actor(e, 24);
        Check(g.Enemies.All(e => e.Rig.Model.Clip == "Death" && e.Rig.Root.Rotation.IsZeroApprox()), "joint-driven enemy deaths");
        P.Hp = 1; P.ArcaneDamage(2); P.Fall(.24f);
        Check(P.Rig.Model.Clip == "Death", "joint-driven player death");
    }
}
