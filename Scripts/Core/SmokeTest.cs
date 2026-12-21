// Deterministic physics-world checks. The harness isolates one encounter at a
// time, using the same actor ticks, input events and damage paths as the game.
public sealed partial class SmokeTest(GameRoot g)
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
            suite ??= (OS.GetCmdlineUserArgs().Contains("--arena-checks")?ArenaChecks(g):OS.GetCmdlineUserArgs().Contains("--return-test")?ReturnChecks(g):Run()).GetEnumerator();
            if (!suite.MoveNext()) { g.Sound.Shutdown(); drain = Time.GetTicksMsec() + 230; }
        }
        catch (Exception e) { GD.PushError(e.ToString()); g.GetTree().Quit(1); }
    }
    private void KeyDown(Key k) => P.Read(new InputEventKey { Keycode = k, Pressed = true });
    private void Guard(bool down=true) => P.Read(new InputEventMouseButton { ButtonIndex=MouseButton.Right,Pressed=down });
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
        P.ResetEncounter();
        P.Position = PlainsGenerator.Land(-6, 26) + Y(.04f); P.Rotation = default; P.Hp = 100;
        e.Position = PlainsGenerator.Land(-6, 26 - distance) + Y(.04f); e.Rotation = Y(Pi);
    }
    private IEnumerable<int> Run()
    {
        yield return 0;
        var v = g.Enemies[0]; var m = g.Enemies[1]; var d = g.Enemies[2]; var b = g.Enemies[3]; var r = g.Enemies[4]; var s = g.Enemies[5];
        var cast = new[] { P.Rig, v.Rig, m.Rig, d.Rig, r.Rig, s.Rig, b.Rig };
        var crimson=g.Enemies.Single(e=>e.Kind==Role.Crimson);
        Check(crimson.Rig.Model.Player.HasAnimation("Stagger") && crimson.Rig.Model.Player.HasAnimation("CrimsonHover") &&
            crimson.Rig.Model.Parts.Any(mesh => mesh.GetActiveMaterial(0) is StandardMaterial3D mat && mat.AlbedoColor.R>mat.AlbedoColor.G*3),
            "crimson variant has tinted materials and flight and stagger tracks");
        Check(DamageSystem.Ray(crimson,crimson.Chest,crimson.Chest+Y(6),2).Body==null,
            "crimson mage has clearance for takeoff");
        var responses = new HashSet<string>();
        foreach(var line in Enum.GetValues<AttackLine>())
            foreach(bool perfect in new[]{true,false})
                foreach(float force in new[]{7f,22f})
                    responses.Add(PlayerController.Response(line,perfect,line!=AttackLine.Right,force));
        Check(responses.Count==12 && responses.All(n=>P.Rig.Model.Player.HasAnimation(n)),"twelve directional contact animations");
        Check(PlayerController.Cuts.Distinct().Count()==8 && PlayerController.Cuts.All(n=>P.Rig.Model.Player.HasAnimation(n)),"eight linked sword animations");
        Check(P.Rig.Sword.Name=="StoneSword" && P.Rig.Sword.FindChild("Object_2",true,false)!=null &&
            Abs(P.Rig.BladeBase.DistanceTo(P.Rig.Tip)-1.246f)<.01f,"Stone Sword mesh and tip reach");
        int[] counts = [82, 43, 56, 33, 27, 31, 40]; int[] bones = [52, 22, 22, 17, 89, 80, 160];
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
        KeyDown(Key.Tab); PlayerFrames(1); Check(P.Target == v, "target acquisition");
        PlayerFrames(45);
        float near=P.Camera.Position.DistanceTo(P.Chest);
        Check(near<3.65f && P.Camera.IsPositionInFrustum(v.Chest) && P.Camera.IsPositionInFrustum(P.Chest), $"duel framing at {near:F2}m");
        var barrier=Add(g,new StaticBody3D{CollisionLayer=2,Position=P.Chest+Vector3.Back*1.2f});
        Collider(barrier,new BoxShape3D{Size=V(5,4,.14f)});
        yield return 0; PlayerFrames(5);
        Check(P.Camera.Position.Z-P.Position.Z<1.1f,"camera retracts before wall");
        barrier.QueueFree();yield return 0;
        v.Begin("Attack3_OverheadSlam"); PlayerFrames(45);
        Check(P.Camera.Position.DistanceTo(P.Chest)>near+.5f && P.Camera.Fov>59,"lock widens for ground slam");
        v.Begin("Idle");KeyDown(Key.Tab); PlayerFrames(1);
        KeyDown(Key.Space); PlayerFrames(4); Check(!P.Invincible && P.Stamina < 80, "roll startup and stamina");
        PlayerFrames(2); P.Receive(v); Check(P.Invincible && P.Hp == 100, "roll invulnerability");
        PlayerFrames(22); Check(!P.Invincible, "roll recovery"); PlayerFrames(16);
        Stage(v,1.8f);yield return 0;
        Click();PlayerFrames(4); Guard();PlayerFrames(1);
        Check(P.GuardFeedback=="GUARD" && P.Rig.Model.Clip=="Parry" && P.Parry.Open && !P.IncomingSlash,"RMB cancels startup");
        PlayerFrames(10);P.Receive(v,24);
        Check(P.GuardFeedback=="DEFLECT" && P.Rig.Model.Clip=="DeflectLeft","timed contact starts left redirect");
        Check(P.Hp==100 && P.Posture==100 && v.Posture==77 && !P.Parry.Open,"press 167 ms before impact deflects, no chip");
        P.Receive(v,24);
        Check(P.GuardFeedback=="BLOCK" && P.Rig.Model.Clip=="BlockGlance","strong untimed hit pushes blade off line");
        Check(P.Hp<100 && P.Hp>95 && P.Posture<67 && P.Broken==0,"held guard only blocks the next hit");
        P.Receive(v,46);
        float low=P.Posture;
        Guard(false);Guard();PlayerFrames(1);P.Receive(v,33);
        Check(P.Rig.Model.Clip=="DeflectRight","second timed hit reverses blade direction");
        Check(low is >0 and <3 && P.Posture==low && P.Broken==0,"perfect deflect at near-empty posture");
        PlayerFrames(13);P.Receive(v,12);
        Check(P.Broken==1.1f && P.Posture==0 && !P.Parry.Active,"late guard breaks for 1.1s");
        Guard(false);PlayerFrames(65);Check(P.Broken>0,"still broken at 65 ticks");
        PlayerFrames(1);Check(P.Broken==0,"unlocked at 66 ticks");
        PlayerFrames(31);float slow=P.Posture;Guard();PlayerFrames(30);
        Check(slow>0 && P.Posture-slow>slow*1.6f,"guard accelerates posture recovery");
        Stage(v,2.43f);v.Begin("ScarletSeven");
        int startSeven=v.Strikes,initialDischarges=Fx.Discharges;
        float leftTip=0,rightTip=0;
        for(int frame=0;frame<120;frame++)
        {
            if(Enumerable.Range(0,7).Any(n=>frame==RoundToInt((.12f+.27f*n)*60))) {Guard(false); Guard();}
            P.Tick(Dt);Actor(v,1);
            if(P.Rig.Model.Clip=="DeflectLeft")leftTip=Min(leftTip,P.ToLocal(P.Rig.Tip).X);
            if(P.Rig.Model.Clip=="DeflectRight")rightTip=Max(rightTip,P.ToLocal(P.Rig.Tip).X);
        }
        Check(Fx.Discharges-initialDischarges==7,"flurry discharges elemental energy");
        Check(leftTip<-.52f && rightTip>.52f,$"wrist-driven blade redirects {leftTip:F2} to {rightTip:F2} m");
        Check(v.Strikes-startSeven==7 && P.Hp==100 && P.Posture==100 && v.Marked,$"all seven deflected in 2s, weakness on final contact, {v.Strikes-startSeven} sweeps, HP {P.Hp}, posture {P.Posture}");
        Guard(false);Click(); PlayerFrames(26);
        Check(IsEqualApprox(v.Hp,v.MaxHp*.4f) && !v.Marked,"lunge strips 60 percent of boss HP");
        PlayerFrames(24); Park(v);P.ResetEncounter(); P.Stamina=100;
        P.Position = PlainsGenerator.Land(-4, 6.72f) + Y(.04f);
        KeyDown(Key.C);PlayerFrames(31);P.Read(new InputEventKey {Keycode=Key.C,Pressed=false});
        KeyDown(Key.E); Click(); PlayerFrames(23);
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
            (v,"Attack1_HeavySlash",1),(v,"Attack2_DoubleSweep",2),(v,"Attack5_Eclipse",3),(v,"Attack3_OverheadSlam",1),(v,"Attack4_ThrustLunge",1),
            (m,"MagicBarrage",8),(m,"MartialCombo",3),(m,"LiverStrike",1),(m,"Roundhouse",1),(m,"SupermanPunch",1),
            (m,"SpinningBackfist",1),(m,"FlyingKnee",1),(m,"SpinKickCombo",2),(m,"TeleportPunch",1),(m,"EnhancedMagicPunch",1),
            (s,"SwiftArts",3),(s,"Attack1_SlashCombo",2),(s,"Attack2_LungingCleave",1),(s,"Slash",1),
            (r,"BayonetStab",1),(b,"Plunge Attack",1),(b,"Rear Attack",1),(b,"Attack3_WhirlwindCleave",2)})
        {
            Stage(e, move == "TeleportPunch" ? 5 : 1.79f); int hits = e.Strikes; e.Begin(move);
            Actor(e, CeilToInt(e.Rig.Model.Length(move) * 60) + 1);
            Check(e.Strikes - hits == count && P.Hp < 100, $"{move} {e.Strikes - hits} impacts, HP {P.Hp}");
            if (move == "MagicBarrage") Check(P.Hp == 71, "seven light punches followed by one finisher");
            if (move == "TeleportPunch") Check(e.Warps == 1, "teleport behind player");
            Park(e); yield return 0;
        }
        Stage(m, 3); m.Begin("SummonSpearFromSpace"); Actor(m, 52); Check(m.Rig.Spear.Visible, "spatial spear drawn");
        int last=m.Strikes; Actor(m,72);
        Check(!m.Rig.Spear.Visible && m.Strikes-last==2 && m.Action=="SpearTrinity","two spatial thrusts flow into sweep sequence");
        var spatial=new HashSet<string>();
        int blinkCount=m.Warps;
        for(int i=0;i<380 && m.SpatialMode;i++) {P.Hp=100;spatial.Add(m.Action);Actor(m,1);}
        Check(m.SpearTime==0 && m.Warps==blinkCount && m.Strikes-last>=12 &&
            new[]{"SpearOrbit","SpearRush","SpearVault","SpearTrinity","SpearFlurry"}.All(spatial.Contains),
            $"spatial arts without teleport, {m.Strikes-last} strikes, {string.Join(",",spatial)}");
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
        // Measure the visible skeleton, since a correct controller yaw alone
        // cannot catch a rotation left on the model by a previous attack.
        float Look()
        {
            var sk = b.Rig.Model.Bones;
            Vector3 Bone(string id) => sk.ToGlobal(sk.GetBoneGlobalPose(sk.FindBone(id)).Origin);
            return Flat(Bone("Head_153") - Bone("Pelvis_163")).Normalized().Dot(Flat(P.Position - b.Position).Normalized());
        }
        Stage(b, 21); b.Begin("Rear Attack"); Actor(b, 138);
        Check(Look() > .85f, $"rear strike recovers facing {Look():F2}");
        b.Begin("Rear Attack"); Actor(b, 84);
        int prior = b.Warps;
        void FireAtBeast(Ammo ammo) => Fx.Shoot(P.Chest, (b.Chest - P.Chest).Normalized(), g.Spells[ammo]);
        FireAtBeast(Ammo.StandardBullet); Actor(b, 46);
        Check(b.Warps == prior + 1 && b.Chain == 1 && b.Hp == b.MaxHp, "one bullet causes one blink even after recovery");
        Check(Look() > .8f && Flat(b.Velocity).Dot(P.Position - b.Position) > 0, $"blink interrupt restores visible forward chase {Look():F2}");
        for (int i = 2; i <= 7; i++)
        {
            Stage(b, 12);
            var ammo = i == 2 ? Ammo.FireballCartridge : i == 3 ? Ammo.LightningCartridge : Ammo.StandardBullet;
            FireAtBeast(ammo);
            Actor(b, i == 2 ? 41 : 13);
            Check(b.Warps == prior + i && b.Chain == i && Look() > .73f, $"shot {i} {ammo} chain {b.Chain}, facing {Look():F2}");
        }
        Stage(b, 4); yield return 0;
        Check(DamageSystem.Ray(P, P.Chest, b.Chest).Body == b, "unobstructed eighth shot");
        float health = b.Hp; FireAtBeast(Ammo.StandardBullet);
        Check(b.Warps == prior + 7 && b.Hp < health, "eighth shot lands during blink cooldown");
        Stage(b, 23); b.Stagger(7.1f); Actor(b, 434);
        FireAtBeast(Ammo.StandardBullet);
        Check(b.Chain == 1 && b.Warps == prior + 8, "blink chain recharges after seven seconds");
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
            (v,"EvadeRoll WolfReturn VaultBreaker SkyReaver ScarletSeven CrimsonWave Attack1_HeavySlash Attack2_DoubleSweep Attack5_Eclipse Attack3_OverheadSlam Attack4_ThrustLunge"),
            (m,"HandSignCast TeleportPunch MartialCombo MagicBarrage RainingSpears SpearPickup GoldThrust SpearTrinity SpearFlurry ForgeGreatsword SwordTrinity LiverStrike SpinningBackfist Roundhouse SupermanPunch FlyingKnee SpinKickCombo EnhancedMagicPunch SummonSpearFromSpace SpearThrustCombo"),
            (s,"SwiftArts Attack1_SlashCombo Attack2_LungingCleave Slash"),
            (b,"Plunge_Attack Rear_Attack Attack3_WhirlwindCleave SkyTackle DashStaff StaffCombo WingGust")})
        {
            Stage(enemy, 1.9f); var missing = expected.Split(' ').ToHashSet();
            for (int k = 0; k < (enemy==b || enemy==m?7800:4100) && missing.Count > 0; k++)
            {
                if (enemy == s || enemy==b)
                {
                    if (P.Grappler != null) KeyDown((Key)P.Prompts[P.Answered]);
                    P.Tick(Dt);
                }
                P.Hp = 100; Actor(enemy, 1); missing.Remove(enemy.Action.Replace(' ', '_'));
                if (k % 60 == 0) yield return 0;
            }
            Check(missing.Count == 0, enemy.Title + " AI rotation" + (missing.Count == 0 ? "" : " missing " + string.Join(',', missing)));
            Park(enemy);
        }
        Stage(r, 12); int priorShots = r.Shots; Actor(r, 150);
        Check(r.Shots > priorShots, "marksman chooses ranged attack");
        for(int i=1;i<=3;i++)
        {
            Stage(r, 2); yield return 0; Actor(r, 2);
            Check(r.Escapes==i && Flat(r.Position-P.Position).Length()>4, $"marksman escape {i}, count {r.Escapes}, action {r.Action}, distance {r.Position.DistanceTo(P.Position):F2}");
            Actor(r,55);
        }
        Stage(r, 2); Actor(r, 2); Check(r.Action == "BayonetStab", "marksman swaps to stab after third escape");
        Actor(r, 58); var separation = r.Position.DistanceTo(P.Position); Actor(r, 24);
        Check(r.Position.DistanceTo(P.Position) > separation + .45f, "marksman backstep");
        Park(r);
        Stage(d, 4); int beforeEscape = d.Warps; Actor(d, 180); Check(d.Warps > beforeEscape && d.Position.DistanceTo(P.Position) > 12, "necromancer AI escapes into casting range");
        Park(d);
        PlayerFrames(200); // Let previously fired shots resolve before isolating melee.
        Guard(); PlayerFrames(55);
        var heldTip=P.Rig.Tip;PlayerFrames(21);
        Check(heldTip.DistanceTo(P.Rig.Tip)>.004f && P.Parry.Held && !P.Parry.Open,"sustained block breathes without rearming");
        Guard(false);
        // Input-driven guard reaction and an actual sword contact.
        foreach (var enemy in new[] { s, b })
        {
            Stage(enemy, 2); yield return 0; enemy.Stagger(.05f); Actor(enemy, 5);
            int previous = enemy.Deflections;
            P.Hp = 100; P.Stamina = 100; PlayerFrames(40); Click();
            for (int k = 0; k < 19; k++) { P.Tick(Dt); enemy.Tick(Dt); Fx.Tick(Dt); }
            Check(enemy.Deflections > previous, enemy.Title + $" reactive guard catches a player slash, {enemy.Action}, {P.Rig.Model.Clip}, {P.Hp}");
            Park(enemy); yield return 0;
        }
        Stage(s, 1.7f); P.Hp = 100; P.Stamina = 100; PlayerFrames(40);
        s.Begin("Attack1_SlashCombo"); Actor(s, 18); Guard();
        for (int k = 0; k < 12; k++) { P.Tick(Dt); s.Tick(Dt); Fx.Tick(Dt); }
        Check(!s.Marked && P.Hp==100,"first soldier hit deflected, second still live");
        Actor(s,13);Guard(false);Guard();PlayerFrames(1);Actor(s,6);
        Check(s.Marked && P.Hp==100,"both soldier attacks individually deflected"); Guard(false);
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
        foreach(var next in PlayerController.Cuts.Skip(3))
        {
            Click();
            for(int step=0;step<36 && P.Rig.Model.Clip!=next;step++) PlayerFrames(1);
            Check(P.Rig.Model.Clip==next,"input buffer reaches "+next);
            PlayerFrames(14);
        }
        PlayerFrames(42); P.Stamina = 100;
        KeyDown(Key.R);
        PlayerFrames(9); Check(P.Rig.Model.Clip == "HeavyCleave", "independent heavy animation");
        PlayerFrames(60);
        var chase=s.Rig.Model;
        chase.Play("Run",0,1,true);
        var skel=chase.Bones;
        Vector3 Bone(string name)=>s.Rig.Root.ToLocal(skel.ToGlobal(skel.GetBoneGlobalPose(skel.FindBone(name)).Origin));
        var wrists=new List<float>();var freeArm=new List<float>();float lowTip=5;
        for(int i=0;i<47;i++)
        {
            chase.Play("Run",Dt);
            if(i<10)continue;
            wrists.Add(Bone("Hand.R_86").Z);freeArm.Add(Bone("Hand.L_68").Z);
            var edge=s.Rig.Socket("Object_90").ToGlobal(V(-143,148.6f,141.84f));
            lowTip=Min(lowTip,s.Rig.Root.ToLocal(edge).Y);
        }
        Check(wrists.Max()-wrists.Min()>.46f && freeArm.Max()-freeArm.Min()>.46f && lowTip>.09f,
            $"soldier chase hand travel {wrists.Max()-wrists.Min():F2} / {freeArm.Max()-freeArm.Min():F2} m, tip clearance {lowTip:F2} m");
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
                    float drift = 0, lift = 0, width = 0;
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
                            if (direction == Vector3.Forward)
                                width = Max(width, Abs((foot - sk.ToGlobal(sk.GetBoneGlobalPose(feet[1 - side]).Origin)).Dot(rig.Root.GlobalBasis.X)));
                            if (bank.InStance(side))
                            {
                                if (held[side]) { drift = Max(drift, Flat(foot - reference[side]).Length()); samples++; }
                                else reference[side] = foot;
                            }
                            else lift = Max(lift, foot.Y - rig.Root.GlobalPosition.Y);
                            held[side] = bank.InStance(side);
                        }
                    }
                    if (direction == Vector3.Forward)
                        Check(width < .27f, $"{rig.Kind} maximum forward step separation {width * 100:F1} cm");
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
        foreach (var (move, contact) in new[] { ("SpinKickCombo", .26f), ("SpinKickCombo", .59f), ("Roundhouse", .56f) })
        {
            var rig = m.Rig;
            var sk = rig.Model.Bones;
            Vector3 Ankle(string side) => rig.Root.ToLocal(sk.ToGlobal(sk.GetBoneGlobalPose(sk.FindBone("Foot_" + side)).Origin));
            rig.Model.Play(move, 0, 1, true);
            // Advance the same blend and speed as the physics loop up to impact.
            float rate = Motion.AttackRate(move);
            void Sample(float duration)
            {
                for (float elapsed = 0; elapsed < duration; elapsed += Dt * rate)
                {
                    float delta = Min(Dt, (duration - elapsed) / rate);
                    rig.Model.Play(move, delta, rate);
                    rig.MotionRig.Finish(delta);
                }
            }
            Sample(contact);
            float height = Ankle("R").Y, support = Ankle("L").Y;
            float reach = -Ankle("R").Z;
            Sample(rig.Model.Length(move) - contact);
            Check(height > .72f && support < .19f && reach > .58f && Ankle("R").Y < .16f,
                $"{move} at {contact:F2} s, boot height {height:F2}, forward {reach:F2}, planted ankle {support:F2}, landing {Ankle("R").Y:F2}");
        }
        // The same contact key must trigger once in normal and Aura playback.
        foreach (bool boosted in new[]{false,true})
        {
            Stage(v,2);
            if(boosted) { v.Begin("AuraCharge"); Actor(v,45); }
            else { v.Stagger(8.3f); Actor(v,490); }
            Check(v.Infused==boosted, $"slam playback speed selected, boosted={boosted}");
            var slash = v.Strikes; int quakes=Fx.Quakes;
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
            Check(Fx.Quakes==quakes+1 && v.Strikes==slash+1 && impact>=.949f && impact<.973f, $"single slam hit at clip time {impact:F4}, boosted={boosted}");
            Park(v);
        }
        P.ResetEncounter();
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
        var boots=r.Rig.Model.Bones;
        float twist=0;
        r.Rig.MotionRig.FlatStage=true;
        foreach(var travel in new[]{Vector3.Forward, Vector3.Back, Vector3.Right})
        {
            for(int step=0;step<85;step++)
            {
                var speed=r.Rig.Root.GlobalBasis * travel * 2.6f;
                r.Rig.Root.GlobalPosition+=speed*Dt; r.Rig.MotionRig.Travel(r.Rig.Root,speed,Dt);
                for(int foot=0;foot<2;foot++)
                {
                    int index=boots.FindBone(foot==0?"foot.R_11":"foot.L_3");
                    var actual=boots.GetBoneGlobalPose(index).Basis.Orthonormalized();
                    var rest=boots.GetBoneGlobalRest(index).Basis.Orthonormalized();
                    if(r.Rig.MotionRig.InStance(foot))twist=Max(twist,actual.GetRotationQuaternion().AngleTo(rest.GetRotationQuaternion()));
                }
            }
        }
        r.Rig.Root.Position=default; r.Rig.MotionRig.FlatStage=false;
        Check(twist<.01f,$"marksman maximum planted boot twist {RadToDeg(twist):F2} degrees");
        P.ResetEncounter(); P.Hp=100;
        P.ArcaneDamage(6); PlayerFrames(122); P.ArcaneDamage(4);
        Check(P.Broken==0 && P.PoiseDamage==4,"old damage expires from rolling poise window");
        P.ArcaneDamage(6);
        Check(P.Broken==1 && P.PoiseDamage==0,"cumulative ten percent breaks poise");
        PlayerFrames(59); Check(P.Broken>0 && P.Rig.Model.Clip=="PoiseBreak","stagger lasts through frame 59");
        PlayerFrames(1); Check(P.Broken==0,"one second poise recovery");
        for(int attempt=0;attempt<3;attempt++)
        {
            var attacker=g.Enemies[6+attempt];
            Stage(attacker,3.2f); yield return 0;
            P.ArcaneDamage(10);
            for(int n=0;n<32;n++) { P.Tick(Dt); Actor(attacker,1); }
            Check(P.Grappler==attacker && attacker.Action=="BiteHold" && P.Prompts.All(c=>"WASD".Contains(c)), $"bite launch {attempt+1} starts hold");
            if(P.Grappler!=null)
            {
                Check(P.CurrentPrompt==P.Prompts[0],"only the active prompt is selected");
                P.Read(new InputEventKey { Keycode=Key.W, Echo=true, Pressed=true }); KeyDown(Key.F);
                Check(P.Answered==0,"ignore held and unrelated keys");
                if(attempt==2) { PlayerFrames(362); }
                else
                {
                    for(int j=0;j<10 && P.Grappler!=null;j++)
                    {
                        char letter=P.Prompts[j];
                        KeyDown((Key)(j<(attempt==0?2:3) ? letter=='W'?'A':'W' : letter));
                    }
                }
                Check(P.Grappler==null && P.Hp==(attempt==0?90:85),$"bite result {attempt+1} HP {P.Hp}");
            }
            Check(P.CurrentPrompt==' ',"no active letter after escape or failure");
            Park(attacker);
        }
        var mage=g.Enemies.Single(e=>e.Kind==Role.Crimson);
        Stage(mage,5); yield return 0;
        int fire=Fx.FlameCasts, wind=Fx.WindCasts;
        Actor(mage,36);
        Check(mage.Shielded && mage.Flight>9 && mage.Position.Y-P.Position.Y>2,"crimson takeoff and shield");
        float hp=mage.Hp;int blocks=Fx.WardBlocks;
        var aim=(mage.Chest-P.Chest).Normalized();
        Fx.Shoot(P.Chest,aim,g.Spells[Ammo.StandardBullet]);
        Check(mage.Hp==hp && Fx.WardBlocks==blocks+1,"palm ward intercepts a frontal shot");
        Check(!mage.WardCast(mage.Chest+aim*2,P.Chest,out _) &&
            !mage.WardCast(P.Chest, mage.Chest+Vector3.Right*3,out _),"rear and wide shots bypass ward");
        Fx.Shoot(P.Chest,aim,g.Spells[Ammo.LightningCartridge]);
        Fx.Shoot(P.Chest,aim,g.Spells[Ammo.FireballCartridge]);
        var arrow=Fx.BloodSeed();
        Fx.BloodShot(P.Chest+aim,mage.Chest,arrow);
        for(int i=0;i<32;i++) Fx.Tick(Dt);
        Check(mage.Hp==hp && Fx.WardBlocks==blocks+4,$"palm ward catches lightning, fireball and blood arrow ({Fx.WardBlocks-blocks} total stops, HP {mage.Hp}/{hp})");
        Actor(mage,82);
        Check(mage.AirSteps is >=1 and <=4,$"first dash chain {mage.AirSteps}");
        Actor(mage,483);
        Check(mage.Flight<=.001f && mage.Position.Y-P.Position.Y<1 && Fx.FlameCasts>fire && Fx.WindCasts>wind,
            $"ten second flight and landing, {Fx.FlameCasts-fire} fireballs, {Fx.WindCasts-wind} wind slices");
        mage.Stagger(3.4f); Actor(mage,184);
        Check(!mage.Shielded,"crimson barrier expires and restores vulnerability");
        Park(mage);
        Stage(m,6);
        bool MatchesSpear(Node3D? shaft,bool tenth)
        {
            if(shaft==null || shaft.GetChildCount()!=1)return false;
            var art=shaft.GetChild<Node3D>(0);
            if(art.Name.ToString()!=(tenth?"EgyptianSpear":"GoldSpear"))return false;
            var parts=art.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>().ToArray();
            if(parts.Length!=(tenth?15:1))return false;
            if(!tenth && parts[0].GetActiveMaterial(0) is not StandardMaterial3D {AlbedoTexture:not null})return false;
            float min=float.PositiveInfinity,max=float.NegativeInfinity;
            foreach(var mesh in parts)
            {
                var frame=shaft.GlobalTransform.AffineInverse()*mesh.GlobalTransform;
                var bounds=frame*mesh.GetAabb();
                min=Min(min,bounds.Position.Y);max=Max(max,bounds.End.Y);
            }
            return Abs(min+SpearModels.Length)<.006f && Abs(max)<.006f;
        }
        bool Trio(int start)=>Enumerable.Range(start,3).All(i=>MatchesSpear(m.DrawnAt(i),false));
        int spears=Fx.RainLaunched, impacts=Fx.RainImpacts;
        m.Begin("RainingSpears");
        int circles=Fx.RainCircles,big=Fx.GoldCircles;
        Actor(m,10);
        Check(Fx.RainCircles==circles+3 && m.DrawnSpears==0 && m.RearGates(0),"vertical runes appear behind Grim before the spear tips");
        Actor(m,26);
        Check(m.DrawnSpears==3 && Fx.RainLaunched==spears,"first three tips emerge horizontally");
        Check(Trio(0),"Gold Spear models 1 to 3 aligned and textured");
        Actor(m,10);Check(Fx.RainLaunched-spears==3,"three launched");
        Actor(m,26);Check(m.DrawnSpears==3 && m.RearGates(3),"second volley horizontal");
        Check(Trio(3),"Gold Spear models 4 to 6 aligned and textured");
        Actor(m,13);Check(Fx.RainLaunched-spears==6,"six launched");
        Actor(m,26);Check(m.DrawnSpears==3 && m.RearGates(6),"third volley horizontal");
        Check(Trio(6),"Gold Spear models 7 to 9 aligned and textured");
        Actor(m,13);Check(Fx.RainLaunched-spears==9 && Fx.RainCircles-circles==10 && Fx.GoldCircles-big==1,"nine launched and one golden gate");
        Actor(m,25); var tenth=m.GoldenDraw;
        Check(MatchesSpear(tenth,true),"Egyptian Spear drawn tenth with all fifteen parts aligned");
        var grip=m.GoldGrip;
        Check(tenth!=null && m.DrawnSpears==1 && (grip-m.Position).Dot(m.GlobalBasis.X)>.6f,"golden spear at right side");
        float reachStart=grip.DistanceTo(m.Palm.Origin);
        bool hover=true;
        for(int frame=0;frame<60;frame++)
        {
            Actor(m,1);
            hover &= m.GoldenDraw==tenth && grip.DistanceTo(m.GoldGrip)<.006f && m.GodTime==0;
        }
        float gap=grip.DistanceTo(m.Palm.Origin);
        Check(hover && reachStart>.29f && gap<.135f,$"one-second hover, reaching hand gap {reachStart:F3} to {gap:F3} m");
        Actor(m,13);
        Check(m.GoldenDraw==tenth && m.Palm.Origin.DistanceTo(m.GoldGrip)<.01f && m.GoldGrip.Y>grip.Y+.28f,"same spear lifted at the animated palm before release");
        int startWarps=m.Warps;
        while(m.GodTime==0 && m.Action=="RainingSpears")Actor(m,1);
        Check(Fx.RainLaunched-spears==10 && m.GodTime==6,"tenth throw triggers 6 seconds");
        Actor(m,8);
        Check(Fx.RainImpacts-impacts==10 && m.Action=="SpearPickup" && m.Warps==startWarps+1 && tenth==m.TenthSpear,$"teleport directly to landed spear, {Fx.RainImpacts-impacts} impacts, {m.Action}, {m.Warps-startWarps} warps, same {tenth==m.TenthSpear}");
        Actor(m,10);
        Check(m.SpearTime>5 && m.TenthSpear==tenth,$"same spear retrieved {m.SpearTime:F2}s");
        Check(MatchesSpear(m.TenthSpear,true),"Egyptian Spear equipped after teleport pickup");
        int contacts=m.Strikes,flashes=Fx.GoldenFlashes;
        var bearings=new HashSet<int>();
        float firstContact=0;
        for(int frame=18;frame<359;frame++)
        {
            int priorStrike=m.Strikes;
            Actor(m,1); P.Hp=100;
            if(m.Strikes!=priorStrike)
            {
                if(firstContact==0)firstContact=m.Elapsed;
                bearings.Add(RoundToInt(Heading(m.Position-P.Position)*3));
            }
        }
        Check(m.GodTime>0 && m.Strikes-contacts>=10 && bearings.Count>=4 && Fx.GoldenFlashes-flashes>=10 && firstContact is >=.18f and <=.24f,
            $"golden strikes {m.Strikes-contacts}, angles {bearings.Count}, first warning {firstContact:F3}");
        Actor(m,1); Check(m.GodTime==0 && m.SpearTime==0 && m.TenthSpear==null,"gold expires at tick 360");
        Stage(m,4);int slamCount=m.GroundSlams; m.Begin("ForgeGreatsword");Actor(m,55);
        Check(m.SlamBlade?.Name=="DemonSword" && m.SlamBlade.FindChild("RootNode",true,false)!=null &&
            m.SlamBlade.GlobalPosition.DistanceTo(m.Palm.Origin)<.01f,"Demon Sword held at the palm during aerial draw");
        Check(m.BladeTime>4.95f && m.Position.Y-P.Position.Y>2,"jump and equip above head height");
        int startHits=m.Strikes;
        Actor(m,44);
        Check(m.GroundSlams==slamCount+1 && m.IsOnFloor() && m.Strikes==startHits+1,"airborne draw slams once on landing");
        Actor(m,145);
        Check(m.Strikes==startHits+4,$"slam then sword sweep slash stab, {m.Strikes-startHits} contacts");
        Actor(m,109); Check(m.BladeTime>0,"sword retained before five seconds");
        Actor(m,4);Check(m.BladeTime<=0,"sword dissipates at five seconds");
        Check(EnemyKnight.DodgeRollSucceeds(false,.299f) && !EnemyKnight.DodgeRollSucceeds(false,.30f)
            && EnemyKnight.DodgeRollSucceeds(true,.199f) && !EnemyKnight.DodgeRollSucceeds(true,.20f),"lead and elemental dodge thresholds");
        Stage(m,9); m.Begin("Idle");yield return 0;
        int beforeSlip=m.Warps;
        // Sample the actual random skill against repeated threats, keeping paths clear.
        for(int j=0;j<30 && m.Warps==beforeSlip;j++)
            m.Evade(P.Chest,(m.Chest-P.Chest).Normalized(),83);
        Check(m.Warps==beforeSlip+1 && m.Action=="SlipStep" && Flat(m.Position-P.Position).Length()>8,"lead dodge displaces Grim Knight");
        Actor(m,18);Stage(m,9);m.Begin("Idle");yield return 0;
        beforeSlip=m.Warps;
        for(int j=0;j<64 && m.Warps==beforeSlip;j++)
            m.Evade(P.Chest,(m.Chest-P.Chest).Normalized(),83,true);
        Check(m.Warps==beforeSlip+1 && m.Action=="SlipStep","elemental dodge displaces Grim Knight");
        P.ResetEncounter();Park(m);
        Check(EnemyKnight.CanNightBlink(.19999f) && !EnemyKnight.CanNightBlink(.2f) && !EnemyKnight.CanNightBlink(.15f,true),"Varkhen blink threshold");
        foreach (bool magic in new[]{false,true})
        {
            Stage(v,7); v.Begin("Idle"); yield return 0;
            int initial=v.Warps;
            var axis=(v.Chest-P.Chest).Normalized();
            for(int attempt=0;attempt<48 && v.Warps==initial;attempt++)v.Evade(P.Chest,axis,83,magic);
            Check(v.Warps==initial+1 && v.Action=="UmbralBlink" && Abs(v.Position.X-P.Position.X)>1.5f &&
                Facing(v.Rotation.Y).Dot(Flat(P.Position-v.Position).Normalized())>.98f,$"Varkhen evades and faces player, elemental={magic}");
        }
        Park(v);
        foreach (var tick in ThunderChecks(v,m,b))yield return tick;
        foreach (var tick in RelicChecks(v))yield return tick;
        MotionChecks(v,m,crimson);
        foreach (var e in g.Enemies) e.Hurt(new(500, DamageType.Physical, e.Chest, Vector3.Left));
        Check(g.Enemies.All(e => !e.Alive), "entire roster defeated");
        foreach (var e in g.Enemies) Actor(e, 24);
        Check(g.Enemies.All(e => e.Rig.Model.Clip == "Death" && e.Rig.Root.Rotation.IsZeroApprox()), "joint-driven enemy deaths");
        P.Hp = 1; P.ArcaneDamage(2); P.Fall(.24f);
        Check(P.Rig.Model.Clip == "Death", "joint-driven player death");
        foreach(var tick in ExileChecks(g))yield return tick;
    }

    private void MotionChecks(EnemyKnight knight,EnemyKnight grim,EnemyKnight magus)
    {
        var rig=P.Rig;
        Vector3 Local(KnightRig r,string name)
        {
            var b=r.Model.Bones;
            return r.Root.ToLocal(b.ToGlobal(b.GetBoneGlobalPose(b.FindBone(name)).Origin));
        }
        P.ResetEncounter();P.Target=null;P.Hp=100;P.Stamina=100;
        PlayerFrames(60);
        foreach(string label in new[]{"Idle","Parry"})
        {
            if(label=="Parry") Guard();
            PlayerFrames(31);
            float maxGap=0;
            for(int frame=0;frame<36;frame++)
            {
                PlayerFrames(1);
                var seat=rig.Sword.ToGlobal(Y(-.099f));
                maxGap=Max(maxGap,seat.DistanceTo(rig.At("WeaponSocket_L")));
            }
            Check(rig.Model.Clip==label && maxGap<.025f &&
                rig.Sword.GlobalPosition.DistanceTo(rig.At("WeaponSocket_R"))<.001f,
                $"{label} two-hand sword grip, maximum support palm gap {maxGap*100:F2}cm");
        }
        Guard(false);PlayerFrames(3);KeyDown(Key.Space);
        float clearance=5;
        for(int i=0;i<37;i++){PlayerFrames(1);clearance=Min(clearance,Local(rig,"Head").Y);}
        Check(clearance>.095f,$"roll skull centre stays {clearance:F3}m above ground");
        foreach(var (r,move,apex) in new[]{(knight.Rig,"SkyReaver",.725f),(knight.Rig,"VaultBreaker",.48f),
            (grim.Rig,"ForgeGreatsword",.74f),(grim.Rig,"SpearVault",.46f),(magus.Rig,"CrimsonHover",.54f)})
        {
            r.Model.Play(move,0,1,true);
            for(int tick=0;tick<RoundToInt(apex*60);tick++)r.Model.Play(move,Dt);
            var l=Local(r,"Foot_L");var f=Local(r,"Foot_R");
            float split=Abs(Local(r,"Shin_L").Z-Local(r,"Shin_R").Z);
            Check(Max(l.Y,f.Y)>.18f && (split>.08f || Abs(l.Y-f.Y)>.08f),
                 $"{move} suspended knees, feet {l.Y:F2} / {f.Y:F2}m, knee depth separation {split:F2}m");
        }
        P.ResetEncounter();
    }

    private IEnumerable<int> RelicChecks(EnemyKnight v)
    {
        Check(EnemyKnight.ExtraSummon(5,.3199f) && !EnemyKnight.ExtraSummon(5,.32f) &&
              !EnemyKnight.ExtraSummon(11,0),"extra spatial summon range and probability");
        P.Target=null;KeyDown(Key.Key1); PlayerFrames(2);
        string[] heavy={"StoneLift","StoneWheel","StoneFall"};
        for(int n=1;n<=3;n++)
        {
            P.ResetEncounter();P.Stamina=100;P.Position=PlainsGenerator.Land(-6,26)+Y(.04f);
            for(int i=0;i<n;i++)
            {
                Click();PlayerFrames(1);
                for(int j=0;j<34 && P.Rig.Model.Clip!=PlayerController.Cuts[i];j++)PlayerFrames(1);
                PlayerFrames(16);
            }
            KeyDown(Key.R);PlayerFrames(17);
            Check(P.Rig.Model.Clip==heavy[n-1],$"{n} light input(s) plus R, expected {heavy[n-1]}, saw {P.Rig.Model.Clip}");
            PlayerFrames(62);yield return 0;
        }
        // Hold a training opponent in stagger so a reactive dodge cannot mask blade contact.
        var dummy=new EnemyKnight();dummy.Spawn(g,PlainsGenerator.Land(-6,24),Role.Varkhen);
        P.Target=dummy;
        for(int n=1;n<=3;n++)
        {
            Stage(dummy,2);dummy.Stagger(4);P.Stamina=100;P.Aura.Clear();
            yield return 0;
            for(int i=0;i<n;i++)
            {
                Click();PlayerFrames(1);
                for(int j=0;j<34 && P.Rig.Model.Clip!=PlayerController.Cuts[i];j++)PlayerFrames(1);
                PlayerFrames(16);
            }
            // Measure only the finisher after the lead-in hits have resolved.
            float startHp=dummy.Hp;
            KeyDown(Key.R);PlayerFrames(49);
            Check(startHp-dummy.Hp>=62.99f,$"{heavy[n-1]} connects through swept blade, {startHp-dummy.Hp:F1} HP");
            dummy.CollisionLayer=dummy.CollisionMask=0;g.Enemies.Remove(dummy);dummy.QueueFree();
            if(n<3){dummy=new EnemyKnight();dummy.Spawn(g,PlainsGenerator.Land(-6,24),Role.Varkhen);P.Target=dummy;}
        }
        P.Target=null;
        Stage(v,2);P.Stamina=100;Guard();PlayerFrames(1);P.Receive(v,12);Guard(false);
        Click();PlayerFrames(2);
        Check(P.Hp==100 && P.Rig.Model.Clip=="StepThrust","perfect deflect flows into the counter thrust");
        Stage(v,5);yield return 0;
        v.Begin("SkyReaver");int count=Fx.WavesCast;
        float low=10;
        var launches=new List<float>();
        for(int i=0;i<122;i++)
        {
            int before=Fx.WavesCast;Actor(v,1);
            if(Fx.WavesCast>before)
            {
                low=Min(low,v.Position.Y-P.Position.Y);
                launches.Add(Flat(v.Position-P.Position).Length());
            }
        }
        Check(Fx.WavesCast==count+4 && low>1.9f && P.Hp<100 && v.IsOnFloor(),
            $"four airborne waves, lowest launch {low:F2}m, player HP {P.Hp}, landed");
        launches.Add(Flat(v.Position-P.Position).Length());
        var pulses=launches.Skip(1).Zip(launches,(end,start)=>end-start).ToArray();
        Check(pulses.Length==4 && pulses.All(x=>x>.23f && x<.46f) && pulses.Last()>pulses.First()+.1f,
            "four distinct recoil distances in metres "+string.Join(" / ",pulses.Select(x=>x.ToString("F2"))));
        Stage(v,6);yield return 0;v.Begin("VaultBreaker");int quakes=Fx.Quakes;
        Actor(v,33);float apex=v.Position.Y-P.Position.Y;Actor(v,36);
        Check(apex>2 && Fx.Quakes==quakes+1 && P.Hp<100 && v.IsOnFloor(),"vault closes distance, cleaves and lands");
        Park(v);
        foreach(var e in g.Enemies.Where(e=>e.Alive).DistinctBy(e=>e.Kind))
        {
            Stage(e,3);yield return 0;
            var start=e.Position;
            bool rolled=e.StepAway(false);Actor(e,17);
            bool safe=e.Elusive;Actor(e,23);
            Check(rolled && safe && !e.Elusive && Flat(e.Position-start).Length()>1.95f &&
                e.Rig.Root.Rotation.IsZeroApprox(),e.Title+" completes evasive roll");
            Stage(e,3);yield return 0;start=e.Position;
            bool jumped=e.StepAway(true);Actor(e,17);
            float lift=e.Position.Y-start.Y;Actor(e,20);
            Check(jumped && lift>.48f && e.Position.DistanceTo(P.Position)>5 && e.IsOnFloor(),
                $"{e.Title} backstep height {lift:F2}m and grounded recovery");
            Park(e);
        }
    }

    private IEnumerable<int> ThunderChecks(EnemyKnight v,EnemyKnight m,EnemyKnight beast)
    {
        Check(IsEqualApprox(EnemyKnight.SlipChance(1),.40f) && IsEqualApprox(EnemyKnight.SlipChance(.9f),.41f)
            && IsEqualApprox(EnemyKnight.SlipChance(.56f),.44f) && IsEqualApprox(EnemyKnight.SlipChance(.1f),.5f)
            && IsEqualApprox(EnemyKnight.SlipChance(0),.5f),"health-scaled dodge thresholds");
        float RecoverAt(float hp)
        {
            Stage(v,2);P.Hp=hp;Guard();PlayerFrames(14);P.Receive(v,30);
            PlayerFrames(60);float poise=P.Posture;PlayerFrames(26);Guard(false);return P.Posture-poise;
        }
        float fast=RecoverAt(100),slow=RecoverAt(22);
        Check(fast>slow && slow>0,"guard recovery scales with HP");
        foreach(var e in g.Enemies.DistinctBy(e=>e.Kind))
        {
            Stage(e,2); e.Stagger(1.1f);Actor(e,60);e.Begin("Idle");yield return 0;
            var hp=e.Hp;
            bool slip=!e.PlayerHit(new(1,DamageType.Physical,e.Chest,P.Forward),1,.39f);
            Actor(e,6);
            Check(slip && hp==e.Hp && e.Action.StartsWith("Lean") && e.Rig.Model.Clip==e.Action,e.Title+" animated slip");
            e.PlayerHit(new(1,DamageType.Physical,e.Chest,P.Forward),1,0);
            Check(hp==e.Hp+1,e.Title+" slip cooldown");
            Park(e);
        }
        foreach(var e in new[]{v,m})
        {
            Stage(e,2); e.Begin("Idle");yield return 0;
            var hp=e.Hp;
            var prefix=e==v?"Cross":"Catch";
            for(int j=0;j<2;j++)
            {
                e.PlayerHit(new(20,DamageType.Physical,e.Chest,P.Forward),e==v?.5499f:.3499f,1);
                Actor(e,5);
                Check(e.Action==prefix+(j==0?"Left":"Right") && IsEqualApprox(e.Hp,hp-2*(j+1)),e.Title+" alternating deflection with 90 percent mitigation");
                Actor(e,18);
            }
            if(e==v)
            {
                e.PlayerHit(new(10,DamageType.Physical,e.Chest,P.Forward),.55f,1);
                Check(IsEqualApprox(e.Hp,hp-14),"55 percent threshold excludes 0.55");
            }
            Park(e);
        }
        Stage(m,6); yield return 0;
        m.Begin("RainingSpears"); Actor(m,257);
        P.ResetEncounter(); P.Hp=100;
        int defended=m.Strikes;
        for(int frame=0;frame<175 && !m.Marked;frame++)
        {
            if(m.Action=="GoldThrust" && m.Elapsed>=.1f && m.Elapsed<.12f)
            {
                Guard(false);Guard();
            }
            P.Tick(Dt);Actor(m,1);
        }
        Check(m.Marked && m.Strikes-defended is >=3 and <=5 && P.Hp==100 && P.Posture==100,
            $"deflecting golden flank strikes exposes knight, {m.Strikes-defended} deflected");
        Guard(false);Park(m);
        Stage(v,6);yield return 0;
        int waves=Fx.WavesCast; v.Begin("CrimsonWave");
        Actor(v,56);Guard();PlayerFrames(1);Actor(v,21);
        Check(Fx.WavesCast==waves+1 && v.Rig.Glowing && v.Rig.Halo.LightColor.R>.95f && v.Rig.Halo.LightColor.G<.2f &&
            P.Hp==100 && !P.Parry.Open && P.Posture==100,$"crimson aura, moving wave connects once and can be deflected hp={P.Hp} guard={P.Parry.Open} glow={v.Rig.Glowing} waves={Fx.WavesCast-waves} rage={v.Raging}");
        Guard(false);Stage(v,2.4f); v.Begin("ScarletSeven"); Guard();
        for(int i=0;i<120;i++) {P.Tick(Dt);Actor(v,1);}
        Check(P.Rig.Model.Clip=="BlockRecoil","ordinary held hit shows braced recoil");
        Check(v.Marked && P.Hp<100 && P.Posture>0 && P.Posture<50,"held guard wins majority while taking chip");
        Guard(false);Actor(v,110);
        Check(v.Marked,"execution remains open just before two seconds");
        Actor(v,3);Check(!v.Marked && v.Posture==100,"unclaimed weakness expires and resets posture");
        Park(v);
        var grunt=g.Enemies.Last(e=>e.Kind==Role.Soldier);
        Stage(grunt,2.86f);yield return 0;
        grunt.Strain(100);Check(grunt.Marked && grunt.Vulnerable,"posture zero marks mob");
        P.Rotation=Y(Pi);Click();PlayerFrames(2);
        Check(grunt.Marked && P.Rig.Model.Clip!="Riposte","cannot execute behind player");
        P.ResetEncounter(); P.Rotation=default;Click(); PlayerFrames(23);
        Check(!grunt.Alive && P.Rig.Model.Clip=="Riposte","facing deathblow kills standard mob");
        Park(grunt);
        Stage(beast,6);yield return 0;
        int hits=beast.Strikes;
        beast.Begin("DashStaff");Actor(beast,30);
        Check(beast.Strikes==hits+1 && P.Hp<100 && P.Position.DistanceTo(beast.Position)<2,"green dash closes and sweeps");
        Stage(beast,2);beast.Begin("StaffCombo");Guard();
        for(int i=0;i<61;i++) {P.Tick(Dt);Actor(beast,1);}
        Check(beast.Strikes==hits+4 && beast.Marked && P.Hp>90,"staff sweep, stab, hit can each be blocked");
        Guard(false);Actor(beast,126);
        Stage(beast,2.3f);yield return 0;
        beast.Begin("SkyTackle");Actor(beast,21);
        Check(beast.Position.DistanceTo(P.Position)>5 && beast.Position.Y>P.Position.Y+.2f,"Scourger opens distance with airborne backstep");
        KeyDown(Key.Space); PlayerFrames(6); Actor(beast,35);
        Check(P.Invincible && !P.Mounted,"roll evades flying tackle");
        for(int trial=0;trial<2;trial++)
        {
            Stage(beast,2.4f);beast.Begin("SkyTackle");yield return 0;
            for(int i=0;i<65 && !P.Mounted;i++)Actor(beast,1);
            Check(P.Mounted && beast.Action=="MountStrike","flying tackle initiates mount");
            if(!P.Mounted)continue;
            int baseline=beast.Strikes;float posture=beast.Posture;
            float slide=0;var responses=new Dictionary<char,Vector3>();
            if(trial==0)"WASDAWDSA".CopyTo(0,P.Prompts,0,9);
            for(int frame=0;frame<222;frame++)
            {
                if(frame==1)Check(Abs(P.Rig.Root.Rotation.X)>1.4f && beast.Rig.Root.GlobalPosition.DistanceTo(P.Position)<.5f && P.Camera.Position.Y<P.Chest.Y,
                    "supine player, chest mount and low camera");
                if(trial==0 && P.Mounted && !P.Responded)
                {
                    if(P.Answered==2)KeyDown(P.CurrentPrompt=='W'?Key.A:Key.W);
                    KeyDown((Key)P.CurrentPrompt);
                }
                P.Tick(Dt); Actor(beast,1);
                if(P.Mounted)
                {
                    slide=Max(slide,Abs(P.Rig.Root.Position.X));
                    if(P.StrikePhase>.29f && P.Matches[P.Answered])
                    {
                        var skeleton=P.Rig.Model.Bones;
                        responses[P.CurrentPrompt]=skeleton.GetBoneGlobalPose(skeleton.FindBone("Head")).Origin;
                    }
                }
                if(frame==220)Check(P.Mounted && P.Answered==8,"ninth strike still pending before 3.7 seconds");
            }
            Check(!P.Mounted && P.Answered==9 && P.Rig.Root.Rotation.IsZeroApprox() && beast.Strikes-baseline==9,
                "exactly nine attempts and release at tick 222");
            Check(trial==0 ? P.Correct==8 && P.Hp==95 && beast.Posture<posture && beast.Vulnerable : P.Correct==0 && P.Hp==55,
                $"mount score {P.Correct}, HP {P.Hp}, cannot overwrite wrong key");
            if(trial==0)
                Check(slide<.005f && responses.Count==4 && responses['A'].DistanceTo(responses['D'])>.28f &&
                    responses['W'].DistanceTo(responses['S'])>.18f,
                    $"four independent upper-body responses with {slide:F3}m root drift");
            PlayerFrames(8);Check(P.Invincible,"get-up roll");
            Check(P.Rig.Model.Clip==(trial==0?"KickFree":"DodgeRoll"),"distinct release after "+P.Correct+" dodges");
            Actor(beast,124);yield return 0;
        }
        Stage(beast,2.6f);beast.Begin("SkyTackle");yield return 0;
        Actor(beast,33);KeyDown(Key.Key2);PlayerFrames(1);P.Blink(Vector3.Right);
        Actor(beast,29);Check(!P.Mounted && P.Hp==100 && P.Gunner,"blink clears tackle path");
        Park(beast);P.ResetEncounter();
    }
}
