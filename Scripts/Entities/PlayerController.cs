public partial class PlayerController : CharacterBody3D
{
    private GameRoot game = null!;
    public KnightRig Rig => rig;
    private KnightRig rig = null!;
    public Camera3D Camera = null!;
    public EnemyKnight? Target;
    public RevolverCylinder Cylinder = null!;
    public readonly ParrySystem Parry = new();
    public readonly AuraController Aura = new();
    public bool Gunner, Hints, Aiming;
    public float Hp = MaxHp, Stamina = 100, Mana = 100, ManaFlash;
    public BlinkPool Blinks = null!;
    private float punch;
    private Vector3? pendingWarp;
    public Vector3 Forward => Facing(Rotation.Y);
    public Vector3 Chest => Position + Y(1.22f);
    public bool Invincible => roll is >= .16f and <= .54f;
    private readonly HashSet<Key> keys = [];
    private bool left, right, lockPressed, heavy, queued;
    private float yaw, pitch = -.17f, roll, attack, attackLength, comboTime, shot, recoil, regenWait, stun, blinkSafe;
    private int combo;
    private string strikeClip = "SwordSlash", reaction = "HitFront";
    private float blinkPose;
    private Vector3 travel;
    public void Fall(float dt) => rig.Hero(dt, 0, -1, 0, false, Gunner, 0, 0, false, false, 0, Cylinder.Angle, reaction: "Death");
    private Vector3 rollDir, previousTip;
    private bool hit;
    private EnemyKnight? victim;
    private readonly CapsuleShape3D capsule = new() { Radius = .36f, Height = 1.78f };
    public void Spawn(GameRoot g)
    {
        game = g; Blinks = new(g.Spells.Cost("blink")); Cylinder = new(g.Spells); Position = PlainsGenerator.Land(0, 9) + Y(.1f);
        CollisionLayer = 16; CollisionMask = 7; FloorSnapLength = .46f;
        Add(g, this); Collider(this, capsule, Y(.89f));
        rig = new(this, Role.Assassin);
        Camera = Add(g, new Camera3D { Current = true, Near = .055f, Far = 160, Fov = 61 });
        Camera.Position = Position + V(.67f, 2.36f, 4.2f);
    }
    public void Read(InputEvent e)
    {
        if (Grappler != null)
        {
            if (e is InputEventKey { Pressed: true, Echo: false } letter) Answer(letter.Keycode);
            return;
        }
        if (e is InputEventMouseMotion m && Target == null)
        {
            float gain = game.MouseSpeed * (Aiming ? .56f : 1);
            yaw -= m.Relative.X * gain; pitch = Clamp(pitch - m.Relative.Y * gain, -1.15f, .62f);
        }
        if (e is InputEventKey { Pressed: true, Echo: false } k) keys.Add(k.Keycode);
        if (e is InputEventMouseButton { ButtonIndex:MouseButton.Right } guard)
        {
            guardHeld = guard.Pressed;
            if (!guardHeld) Parry.Release();
        }
        if (e is InputEventMouseButton { Pressed: true } b)
        {
            left |= b.ButtonIndex == MouseButton.Left;
            right |= b.ButtonIndex == MouseButton.Right;
            lockPressed |= b.ButtonIndex == MouseButton.Middle;
        }
    }
    public void Receive(EnemyKnight enemy, float damage = 24, bool melee = true, bool light = false, bool ranged = false)
    {
        if (Invincible || blinkSafe > 0 || Hp <= 0 || Grappler != null) return;
        if (melee && Defend(enemy,damage,ranged)) return;
        ArcaneDamage(damage, Position - enemy.Position, light);
    }
    public void ArcaneDamage(float damage, Vector3 direction = default, bool light = false)
    {
        if (Invincible || blinkSafe > 0 || Hp <= 0 || Grappler != null) return;
        ClearGuardMotion(); Parry.Reset(); quiet=1; reaction = Motion.Reaction(this, direction.IsZeroApprox() ? -Forward : direction);
        if (Broken <= 0) rig.Model.Play(reaction, 0, 1, true);
        Hp = Max(0, Hp - damage); RegisterDamage(damage); stun = Broken > 0 ? 0 : light ? .044f : .26f; attack = 0; queued = false;
        Cylinder.Cancel(); if (!light) game.Freeze(.066f); game.Sound.Play(Cue.Impact, light ? .38f : 1);
        game.Fx.Sparks(Chest, "b6361b", 11);
        if (Hp == 0)
        {
            rig.Model.Play("Death", 0, 1, true);
            game.Toast = "";
        }
    }
    private bool Spend(float cost)
    {
        if (Stamina < cost) { game.Message("Stamina depleted", .58f); return false; }
        Stamina -= cost; regenWait = .92f; return true;
    }
    private void Switch(bool gun)
    {
        if (Gunner == gun) return;
        ClearGuardMotion(); Gunner = gun; pendingWarp = null; Aura.Clear(); Cylinder.Cancel(); Parry.Reset(); attack = 0; queued = false; combo = 0; shot = 0;
        game.Sound.Play(Cue.Click);
    }
    private void Lock()
    {
        if (Target != null) { Target = null; return; }
        Target = game.Enemies.Where(e => e.Alive && Position.DistanceTo(e.Position) < 29 &&
            Facing(yaw).Dot(Flat(e.Position - Position).Normalized()) > .12f && DamageSystem.Ray(this, Chest, e.Chest, 2).Body == null)
            .OrderBy(e => Position.DistanceTo(e.Position) - Facing(yaw).Dot(Flat(e.Position - Position).Normalized()) * 8).FirstOrDefault();
        if (Target == null) game.Message("No enemy in sight");
    }
    private void View(float dt)
    {
        if (Target != null)
        {
            var delta = Target.Chest - Chest;
            if (!Target.Alive || delta.Length() > 32 || DamageSystem.Ray(this, Chest, Target.Chest, 2).Body != null) Target = null;
            else
            {
                yaw = LerpAngle(yaw, Heading(delta), 1 - Exp(-dt * 18));
                pitch = Lerp(pitch, Atan2(delta.Y - .55f, Flat(delta).Length() + 4), 1 - Exp(-dt * 14));
            }
        }
        var pivot = Chest + Y(.32f);
        Camera.Rotation = V(pitch, yaw, 0);
        float offset = Gunner ? (Aiming ? .78f : 1.08f) : Target != null ? .84f : .78f;
        var end = pivot + Camera.Basis.X * offset + Camera.Basis.Z * (Aiming ? 1.94f : Gunner ? 3.04f : 3.88f);
        var wanted = Camera.Position.Lerp(end, 1 - Exp(-dt * 20));
        var obstacle = DamageSystem.Ray(this, pivot, wanted, 3);
        Camera.Position = obstacle.Body == null ? wanted : obstacle.Point + (pivot - wanted).Normalized() * .21f;
        Camera.Fov = Lerp(Camera.Fov, (Aiming ? 43 : 61) + punch, 1 - Exp(-dt * 19)); punch = MoveToward(punch, 0, dt * 79);
        if (Target != null) Camera.LookAt(Target.Chest + Y(.12f));
    }

    public void Blink(Vector3 dir)
    {
        if (!Gunner) return;
        if (Blinks.Delay > 0) { pendingWarp = dir; return; }
        pendingWarp = null;
        float cost = Blinks.Cost;
        if (Mana < cost)
        {
            ManaFlash = .32f; game.Sound.Play(Cue.Fizzle, .57f); return;
        }
        var origin = Position;
        var point = Warp.Destination(this, capsule, origin + Flat(dir).Normalized() * 10);
        if (origin.DistanceTo(point) < .35f) { game.Message("Path blocked", .48f); return; }
        game.Fx.Teleport(rig, origin, point, Blinks.Overcasting);
        Camera.Position += point - origin; Position = point; Velocity = Vector3.Zero;
        Mana -= cost; Blinks.Spend(); blinkSafe = .14f; punch = 11;
        roll = stun = 0; blinkPose = .21f; rig.Model.Play("BlinkStep", 0, 1, true);
        game.Sound.Play(Cue.Blink);
    }
    private void StartSwing(bool strong)
    {
        victim = strong ? null : game.Enemies.Where(e => e.Marked && Position.DistanceTo(e.Position)<3.35f &&
            Forward.Dot(Flat(e.Position-Position).Normalized())>.35f && DamageSystem.Ray(this,Chest,e.Chest,2).Body==null)
            .OrderBy(e=>e==Target ? 0 : Position.DistanceSquaredTo(e.Position)).FirstOrDefault();
        if (victim==null && !Spend(strong ? 27 : 11)) return;
        victim?.CommitExecution();
        heavy = strong; hit = false; queued = false;
        combo = strong || comboTime <= 0 ? 0 : (combo + 1) % 3;
        strikeClip = victim != null ? "Riposte" : strong ? "HeavyCleave" : combo switch { 1 => "Backhand", 2 => "ComboFinish", _ => "SwordSlash" };
        attackLength = (victim != null ? .65f : strong ? .98f : .35f + combo * .046f) / (Aura.Body > 0 ? 1.35f : 1);
        attack = attackLength; comboTime = attackLength + .52f;
        Rotation = Y(victim != null ? Heading(victim.Position - Position) : Target != null ? Heading(Target.Position - Position) : yaw);
        game.Sound.Play(Cue.Swing, strong ? 1.4f : .93f);
    }
    public bool IncomingSlash => attack > 0 && !hit && victim == null && attack - .54f * attackLength <= .19f;
    private void Slash()
    {
        if (victim != null)
        {
            if (victim.Alive && Position.DistanceTo(victim.Position)<3.4f && DamageSystem.Ray(this,Chest,victim.Chest,2).Body==null)
            {
                game.Fx.Execution(victim.Chest,Forward);
                victim.Execute(Forward); Shake(.116f); game.Freeze(.125f);
                game.Sound.Play(Cue.Impact,1.55f); punch=10;
            }
            victim=null; return;
        }
        float reach = (heavy ? 2.73f : 2.41f) + (Aura.Blade ? .88f : 0);
        float power = game.Spells.Weapon(heavy ? "heavy" : "light") * (Aura.Blade ? 1.58f : 1) * (1 + combo * .12f);
        var type = Aura.Blade ? DamageType.AuraSlash : DamageType.Physical;
        var center = Position + Y(heavy ? .81f : 1.09f);
        bool Connect(Vector3 p, Node3D body)
        {
            var d = p - center;
            if (d.Length() > reach || Flat(d).Normalized().Dot(Forward) < .22f) return false;
            var obstacle = DamageSystem.Ray(this, center, p, 2).Body;
            return obstacle == null || obstacle == body;
        }
        bool contact = false;
        foreach (var e in game.Enemies)
        {
            if (!e.Alive || !Connect(e.Chest, e)) continue;
            if (e.Deflect()) { attack = 0; queued = false; stun = .42f; return; }
            if (!e.PlayerHit(new(power, type, e.Chest, Forward))) continue;
            contact = true;
        }
        foreach (var b in game.Props)
        {
            if (!b.Alive) continue;
            var p = b.Closest(center);
            if (Abs(p.Y - center.Y) > .51f || !Connect(p, b)) continue;
            b.Damage(new(heavy && !b.Wooden ? power * 1.55f : power, type, p, Forward)); contact = true;
        }
        if (contact) game.Freeze(heavy ? .094f : .055f);
    }
    private void Shoot()
    {
        if (shot > 0) return;
        if (Cylinder.Next is not Ammo id) { game.Sound.Play(Cue.Click); game.Message("Empty chamber    /    R  Reload"); return; }
        var spell = game.Spells[id];
        if (Mana < spell.Mana) { game.Message("Waiting for mana"); return; }
        var camera = Camera.GlobalPosition;
        var p = Target?.Chest ?? DamageSystem.Ray(this, camera, camera - Camera.Basis.Z * 85).Point;
        if ((p - Chest).Dot(-Camera.Basis.Z) < .1f) p = Chest - Camera.Basis.Z * 2;
        // Aim the physical barrel before tracing, including on the class-switch frame.
        Rotation = Y(yaw);
        rig.Hero(0, 0, -1, 0, false, true, pitch, 0, false, false, 0, Cylinder.Angle);
        var muzzle = rig.Muzzle;
        var block = DamageSystem.Ray(this, Chest, muzzle, 3);
        if (block.Body != null) { p = block.Point; muzzle = Chest; }
        var dir = (p - muzzle).Normalized();
        if (!Aiming && Target == null && block.Body == null) dir = (dir + V(game.Rng.RandfRange(-.017f, .017f), game.Rng.RandfRange(-.017f, .017f), 0)).Normalized();
        game.Fx.Shoot(muzzle, dir, spell, block.Body == null ? rig : null);
        Cylinder.Spend(); Mana -= spell.Mana; shot = .35f; recoil = spell.Type == DamageType.Physical ? .32f : 0;
    }
    private void GunInput(Vector3 dir)
    {

        if (keys.Contains(Key.Key3)) Cylinder.Select(Ammo.StandardBullet);
        if (keys.Contains(Key.Key4)) Cylinder.Select(Ammo.FireballCartridge);
        if (keys.Contains(Key.Key5)) Cylinder.Select(Ammo.LightningCartridge);
        if (keys.Contains(Key.Z) || keys.Contains(Key.X)) Cylinder.Select((Ammo)(((int)Cylinder.Selected + (keys.Contains(Key.X) ? 1 : 2)) % 3));
        if (keys.Contains(Key.R))
        {
            if (Cylinder.Loading) Cylinder.Cancel(); else Cylinder.Reload();
        }
        if (left) Shoot();
    }
    public void Tick(float dt)
    {
        blinkPose -= dt; regenWait -= dt; shot -= dt; stun -= dt; comboTime -= dt; blinkSafe -= dt; Blinks.Tick(dt); ManaFlash = Max(0, ManaFlash - dt);
        if (shot <= .27f && shot + dt > .27f && recoil <= 0) recoil = .24f;
        recoil = MoveToward(recoil, 0, dt * 1.96f);
        if (regenWait <= 0) Stamina = Min(100, Stamina + dt * 24);
        Mana = Min(100, Mana + dt * 5.2f); Aura.Tick(dt); GuardTick(dt);
        if (Cylinder.Tick(dt)) game.Sound.Play(Cue.Click);
        if (TickPoise(dt)) return;
        if (keys.Contains(Key.Key1)) Switch(false);
        if (keys.Contains(Key.Key2)) Switch(true);
        if (lockPressed || keys.Contains(Key.Tab)) Lock();
        Aiming = Gunner && Input.IsMouseButtonPressed(MouseButton.Right);
        View(dt);
        float Axis(Key a, Key b) => (Input.IsKeyPressed(a) ? 1 : 0) - (Input.IsKeyPressed(b) ? 1 : 0);
        var move = V(Axis(Key.D, Key.A), 0, Axis(Key.S, Key.W)).Rotated(Vector3.Up, yaw).Normalized();
        var dir = move.IsZeroApprox() ? Facing(yaw) : move;
        if (Gunner && keys.Contains(Key.Q)) Blink(dir);
        else if (Gunner && Blinks.Delay <= 0 && pendingWarp is Vector3 next) Blink(next);
        if (left && !Gunner && game.Enemies.Any(e=>e.Marked && e.Position.DistanceTo(Position)<3.35f))
        { Parry.Reset(); guardHeld=right=false; }
        bool rollPressed=keys.Contains(Key.Space) || keys.Contains(Key.Shift);
        if (rollPressed && Stamina>=23) Parry.Reset();
        else GuardInput();
        if (roll <= 0 && stun <= 0 && attack <= 0 && !Parry.Active)
        {
            if (rollPressed && Spend(23))
            {
                roll = .62f; rollDir = dir; Rotation = Y(Heading(dir)); Cylinder.Cancel();
                game.Fx.Mist(Position); game.Sound.Play(Cue.Roll);
            }
            else if (Gunner) GunInput(dir);
            else
            {
                if (keys.Contains(Key.E)) Aura.Infuse();
                if (keys.Contains(Key.C)) Aura.Reinforce();
                if (left || keys.Contains(Key.R) || queued) { queued = false; StartSwing(keys.Contains(Key.R)); }
            }
        }
        else if (left && attack > 0 && attack < .28f && !heavy) queued = true;
        var intent = move * (Aiming ? 2.45f : Aura.Body > 0 ? 6.4f : 4.75f);
        travel = travel.MoveToward(intent, dt * (intent.IsZeroApprox() ? 36 : 31));
        var motion = travel;
        float rollRate = 1;
        if (stun > 0 || Parry.Active) motion *= .18f;
        if (roll > 0)
        {
            float old = roll; rollRate = roll < .16f && Aura.Body > 0 ? 2 : 1;
            roll = Max(0, roll - dt * rollRate);
            motion = rollDir * Motion.Speed("DodgeRoll", .62f - old, .62f - roll, dt);

        }
        else if (attack > 0) motion = Forward * Motion.Speed(strikeClip, 1 - attack / attackLength, 1 - Max(0, attack - dt) / attackLength, dt);
        else if (Gunner || Target != null || !move.IsZeroApprox() || Parry.Active)
            Rotation = Y(LerpAngle(Rotation.Y, Gunner || Target != null || Parry.Active ? yaw : Heading(dir), 1 - Exp(-dt * 21)));
        if (victim!=null && attack>0)
            motion=Forward*Min(motion.Length()*4,Max(0,(Position.DistanceTo(victim.Position)-.94f)/dt));
        Velocity = motion + Y(IsOnFloor() ? -.5f : Velocity.Y - dt * 23); MoveAndSlide();
        float phase = attack > 0 ? 1 - attack / attackLength : -1;
        var velocity = Flat(GetRealVelocity());
        if(attack>0 || roll>0 || stun>0 || Gunner) ClearGuardMotion();
        rig.Hero(dt, velocity.Length(), phase, attackLength, Parry.Active, Gunner, pitch, recoil, roll > 0, combo == 1, shot, Cylinder.Angle,
            velocity, strikeClip, Cylinder.Loading, stun > 0 ? reaction : blinkPose > 0 && Gunner && shot <= 0 && !Cylinder.Loading && roll <= 0 ? "BlinkStep" : guardClip, rollRate);
        BladeResponse(dt);
        rig.Infuse(Aura.Body > 0, Aura.Blade, dt);
        if (Aura.Body > 0 || Aura.Blade) game.Fx.Aura(rig, Chest, dt);
        if (attack > 0)
        {
            if (phase is > .22f and < .77f)
            {
                game.Fx.Slash(previousTip, rig.Tip, rig.BladeBase, Aura.Blade);
            }
            previousTip = rig.Tip;
            if (phase >= .46f && !hit) { Slash(); hit = true; }
            attack = Max(0, attack - dt);
        }
        keys.Clear(); left = right = lockPressed = false;
    }
}
