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
    private float health=MaxHp;
    public float Hp {get=>health;set=>health=Max(Practice&&!Mortal?1:0,value);}
    public bool Practice {get;private set;}
    public float Stamina = 100, Mana = 100, ManaFlash;
    internal void EnablePractice()
    {
        Practice=true;
        Book.Training();
        Hp=health;
    }
    public BlinkPool Blinks = null!;
    private float punch;
    private Vector3? pendingWarp;
    public Vector3 Forward => Facing(Rotation.Y);
    public Vector3 Chest => Position + Y(1.22f);
    public bool Invincible => roll is >= .16f and <= .54f;
    private readonly HashSet<Key> keys = [];
    private bool left, right, lockPressed, heavy, queued;
    private float yaw, pitch = -.17f, roll, attack, attackLength, comboTime, shot, recoil, regenWait, stun, blinkSafe;
    private bool freshShot;
    private int combo;
    private bool heavyBuffer;
    private float counterTime;
    internal string CurrentCut=>strikeClip;
    private string strikeClip = "SwordSlash", reaction = "HitFront";
    private float blinkPose;
    private Vector3 travel;
    public void Fall(float dt) => rig.Hero(dt, 0, -1, 0, false, Gunner, 0, 0, false, false, 0, Cylinder.Angle, reaction: "Death");
    private Vector3 rollDir, previousTip;
    private bool hit,connected;
    private float recoilWeight,recoilSide,guardSlide;
    private EnemyKnight? victim;
    private readonly CapsuleShape3D capsule = new() { Radius = .36f, Height = 1.78f };
    public void Spawn(GameRoot g)
    {
        game = g;
        Book.Load(g.ActiveSession);
        if(g.ActiveSession)
        {
            var record=new ConfigFile();
            if(record.Load("user://return-practice.cfg")==Error.Ok)Returns=Max(0,record.GetValue("counter","count",0).AsInt32());
        }
        if(g.ActiveSession && !OS.GetCmdlineUserArgs().Contains("--normal"))EnablePractice();
        Blinks = new(g.Spells.Cost("blink")); Cylinder = new(g.Spells); Position = PlainsGenerator.Land(0, 9) + Y(.1f);
        CollisionLayer = 16; CollisionMask = 7; FloorSnapLength = .46f;
        Add(g, this); Collider(this, capsule, Y(.89f));
        rig = new(this, Role.Assassin);
        Camera = Add(g, new Camera3D { Current = true, Near = .055f, Far = 160, Fov = 61 });
        Camera.Position = Position + V(.67f, 2.36f, 4.2f);
    }
    public void Read(InputEvent e)
    {
        if(e is InputEventKey{Keycode:Key.C,Echo:false} catchKey)
        {
            ReadCatch(catchKey.Pressed);return;
        }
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
        if (Hp<=0 || Grappler!=null)return;
        if(Sidestepping){PerfectStep();Book.Learn(game,enemy);return;}
        if(ranged && Repel(Position-enemy.Position))return;
        if(melee && !ranged && (CatchBlade(enemy)||Clash(enemy,true)))return;
        if (melee && Defend(enemy,damage,ranged)) return;
        ArcaneDamage(damage, Position - enemy.Position, light, false, enemy.Incoming);
    }
    public void ArcaneDamage(float damage, Vector3 direction = default, bool light = false, bool spell = true, AttackLine? line = null)
    {
        if(Invincible){PerfectStep();return;}
        if (blinkSafe > 0 || Hp <= 0 || Grappler != null) return;
        if(spell && Repel(direction))return;
        ReleaseCatch();EndArt();lastWound=1.2f;
        ClearGuardMotion(); Parry.Reset(); quiet=1; reaction = Motion.Reaction(this, direction.IsZeroApprox() ? -Forward : direction);
        if (Broken <= 0) rig.Model.Play(reaction, 0, 1, true);
        rig.MotionRig.Wound(direction,damage);rig.MotionRig.Weather(damage/84f,.05f);
        Hp = Max(0, Hp - damage); RegisterDamage(damage); stun = Broken > 0 ? 0 : light ? .044f : .26f; attack = 0; queued = false;
        ApplyLimbInjury(damage, line);
        Cylinder.Cancel(); if (!light) game.Freeze(.066f); game.Sound.Play(Cue.Impact, light ? .38f : 1);
        game.Fx.Sparks(Chest, "b6361b", 11);
        game.Fx.BloodSplatter(Chest, direction.IsZeroApprox() ? -Forward : direction, light ? 6 : 13);
        if (Hp == 0)
        {
            game.ClearVeil();stowed?.Hide();holster?.Hide();wardShell?.Hide();PutAway();ClearPhantomArsenal();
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
        exchange=.23f;changePose=.36f;
        if(gun && attack>0 && hit)swapWindow=.71f;
        ClearGuardMotion(); Gunner = gun; guardHeld = false; pendingWarp = null; Aura.Clear(); Cylinder.Cancel(); Parry.Reset(); attack = 0; queued = false; combo = 0; shot = 0;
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
        ShowMove(Habit.Blink);Mana -= cost; Blinks.Spend(); blinkSafe = .14f; punch = 11;
        roll = stun = 0; blinkPose = .21f; rig.Model.Play("BlinkStep", 0, 1, true);
        game.Sound.Play(Cue.Blink);
    }
    internal static readonly string[] Cuts = ["SwordSlash","Backhand","ComboFinish","RisingCut","StepThrust","WheelCut","ReturnCut","CrownCut"];
    private static readonly float[] Beats = [.35f,.396f,.442f,.39f,.36f,.45f,.34f,.48f];
    private readonly HashSet<EnemyKnight> struck = [];
    private Vector3 lastBase;
    private void StartSwing(bool strong)
    {
        victim = strong ? null : game.Enemies.Where(e => e.Marked && Position.DistanceTo(e.Position)<3.35f &&
            Forward.Dot(Flat(e.Position-Position).Normalized())>.35f && DamageSystem.Ray(this,Chest,e.Chest,2).Body==null)
            .OrderBy(e=>e==Target ? 0 : Position.DistanceSquaredTo(e.Position)).FirstOrDefault();
        bool dive=airborne>.04f && victim==null;
        if (victim==null && !Spend(strong ? 27 : 11)) return;
        victim?.CommitExecution();
        bool linked=comboTime>0 && !heavy && strikeClip is not ("Riposte" or "CrownCut");
        string finisher=linked ? combo switch {
            0 or 3=>"StoneLift",1 or 5=>"StoneWheel",_=>"StoneFall"
        } : "HeavyCleave";
        if(dive){airborne=0;Velocity=Y(-5);strong=true;finisher="StoneFall";}
        heavy = strong; hit = connected = false; queued = heavyBuffer = false;
        combo = strong || !linked ? 0 : (combo + 1) % Cuts.Length;
        strikeClip = victim != null ? "Riposte" : strong ? finisher : counterTime>0 ? "StepThrust" : !linked ? DirectionalCut(Cuts[combo]) : Cuts[combo];
        attackLength = (victim != null ? .65f : strong ? rig.Model.Length(finisher) : counterTime>0 ? .32f : Beats[combo]) / (Aura.Body > 0 ? 1.35f : 1);
        if(counterTime>0 && !strong && victim==null) game.Fx.Counter(rig.BladeBase,Forward);
        if(victim!=null)FinishShot(victim);
        if(Boost>0 || Awakening>0)attackLength/=1.24f;
        counterTime=evadeCounter=0;
        ShowMove(Habit.Slash);
        struck.Clear(); attack = attackLength; comboTime = attackLength + .52f;
        Rotation = Y(victim != null ? Heading(victim.Position - Position) : Target != null ? Heading(Target.Position - Position) : yaw);
        game.Sound.Play(Cue.Swing, strong ? 1.4f : .93f);
    }
    public bool IncomingSlash => attack > 0 && !hit && victim == null && attack - .54f * attackLength <= .19f;
    private void Slash(bool first)
    {
        if (victim != null)
        {
            if (victim.Alive && Position.DistanceTo(victim.Position)<3.4f && DamageSystem.Ray(this,Chest,victim.Chest,2).Body==null)
            {
                game.Fx.Execution(victim.Chest,Forward);
                rig.MotionRig.Weather(.23f,.04f);victim.Execute(Forward); Shake(.116f); game.Freeze(.125f);
                game.Sound.Play(Cue.Impact,1.55f); punch=10;
            }
            victim=null; return;
        }
        float reach = (heavy ? 2.73f : 2.41f) + (Aura.Blade ? .88f : 0) - (HalfSwording ? .35f : 0);
        float power = game.Spells.Weapon(heavy ? "heavy" : "light") * (Aura.Blade ? 1.58f : 1) * (1 + Min(combo,2) * .12f) * MomentumBonus * PowerInjuryMult;
        if(Compression>0){power*=1.36f;reach+=.44f;}
        if(Boost>0 || Awakening>0)power*=1.25f;
        if(strikeClip=="StoneFall")power*=1.18f;
        var type = Aura.Blade ? DamageType.AuraSlash : DamageType.Physical;
        var center = Position + Y(heavy ? .81f : 1.09f);
        bool Connect(Vector3 p, Node3D body)
        {
            var d = p - center;
            if (d.Length() > reach || (strikeClip!="StoneWheel" && Flat(d).Normalized().Dot(Forward)<.22f)) return false;
            var obstacle = DamageSystem.Ray(this, center, p, 2).Body;
            return obstacle == null || obstacle == body;
        }
        bool contact = false;
        foreach (var e in game.Enemies)
        {
            if (!e.Alive || struck.Contains(e) || !Connect(e.Chest, e)) continue;
            // Sweep between consecutive poses, including the aura extension. Use a vertical hurt capsule.
            var nearest = rig.Tip;
            float gap = float.MaxValue;
            for (int k=0;k<=5;k++)
            {
                var baseAt = lastBase.Lerp(rig.BladeBase,k*.2f);
                var tipAt = previousTip.Lerp(rig.Tip,k*.2f);
                var axis = (tipAt-baseAt).Normalized();
                if (HalfSwording) tipAt = baseAt.Lerp(tipAt, .72f);
                tipAt += axis * ((Aura.Blade ? .88f : .05f)+(Compression>0?.44f:0));
                var pair = Geometry3D.GetClosestPointsBetweenSegments(baseAt,tipAt,
                    e.Position+Y(.36f),e.Chest+Y(.39f));
                float d=pair[0].DistanceTo(pair[1]);
                if(d<gap) { gap=d; nearest=pair[0]; }
            }
            if (gap > (e.Kind==Role.Scourger ? .86f : .58f)) continue;
            if(Clash(e,false))return;
            struck.Add(e);
            if (e.Deflect()) { attack = 0; queued = false; stun = .42f; return; }
            // Non-binding Weapon Collision Sparks when two armed mid-swing strikes overlap (after real Clash/Deflect checks)
            if (e.Mode == EnemyKnight.State.Strike && e.Action != "Parry" && e.InSteelBeat(true))
            {
                var clashPt = e.ClashPosition();
                game.Fx.BladeClashSparks(clashPt, Forward, e.Kind);
                guardSlide = Max(guardSlide, 3.2f);
                e.ShoveAway(Forward, 3.6f);
                e.Strain(14);
                contact = true;
                continue;
            }
            float hitPower = HalfSwording ? power * 1.15f : power;
            if (!e.PlayerHit(new(hitPower, type, nearest, Forward), pierceArmor: HalfSwording)) continue;
            if (HalfSwording) e.Strain(18);
            if (MomentumBonus > 1.25f) game.Fx.Sparks(nearest, "ffd740", 11);
            e.InflictLimbInjury(hitPower, nearest);
            game.Fx.BloodSplatter(nearest, Forward, heavy ? 12 : 7);
            if(strikeClip=="StoneLift" && e.Alive && e.Action is not ("CrossLeft" or "CrossRight" or "CatchLeft" or "CatchRight"))
                e.Strain(12);
            swapWindow=.76f;
            juggle=strikeClip is "StoneLift" or "RisingCut";
            if(juggle)e.Launch(.68f);
            game.Fx.CutContact(nearest,Forward,Aura.Blade,heavy);
            if(heavy && e.Alive && e.Action is not ("CrossLeft" or "CrossRight" or "CatchLeft" or "CatchRight"))e.ShoveAway(Forward,7.8f);
            contact = true;
        }
        if(first) foreach (var b in game.Props)
        {
            if (!b.Alive) continue;
            var p = b.Closest(center);
            if (Abs(p.Y - center.Y) > .51f || !Connect(p, b)) continue;
            b.Damage(new(heavy && !b.Wooden ? power * 1.55f : power, type, p, Forward)); contact = true;
        }
        if (contact) {connected=true;game.Freeze(heavy ? .094f : .055f);}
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
        // Aim the physical barrel before tracing without wiping the running stride.
        Rotation = Y(yaw);
        if (!rig.Gun.Visible) rig.Hero(0, 0, -1, 0, false, true, pitch, 0, false, false, 0, Cylinder.Angle);
        else rig.AimGun(pitch, recoil, 0, Cylinder.Angle, shot);
        var muzzle = rig.Muzzle;
        var block = DamageSystem.Ray(this, Chest, muzzle, 3);
        if (block.Body != null) { p = block.Point; muzzle = Chest; }
        var dir = (p - muzzle).Normalized();
        if (!Aiming && Target == null && block.Body == null) dir = (dir + V(game.Rng.RandfRange(-.017f, .017f), game.Rng.RandfRange(-.017f, .017f), 0)).Normalized();
        ShowMove(Habit.Gun);PursueHybrid();
        spell=Imbue(id);
        bool compressed = false;
        if (SpellCompressed && spell.Type != DamageType.Physical)
        {
            SpellCompressed = false;
            compressed = true;
            spell = spell with { Power = spell.Power * 1.55f };
            game.Fx.Sparks(muzzle, "89e8ff", 16);
        }
        game.Fx.Shoot(muzzle, dir, spell, block.Body == null ? rig : null, compressed);
        Cylinder.Spend(); Mana -= spell.Mana; shot = .35f; freshShot = true; recoil = spell.Type == DamageType.Physical ? .32f : 0;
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
        counterTime-=dt; blinkPose -= dt; regenWait -= dt; shot -= dt; stun -= dt; comboTime -= dt; blinkSafe -= dt; Blinks.Tick(dt); ManaFlash = Max(0, ManaFlash - dt);
        if (shot <= .27f && shot + dt > .27f && recoil <= 0) recoil = .24f;
        recoil = MoveToward(recoil, 0, dt * 1.96f);
        if (regenWait <= 0) Stamina = Min(100, Stamina + dt * 24);
        Mana = Min(100, Mana + dt * 5.2f); Aura.Tick(dt); GuardTick(dt);
        if (Cylinder.Tick(dt)) game.Sound.Play(Cue.Click);
        game.Road?.Tick(dt,keys.Contains(Key.I));
        CombatClock(dt);Forces(dt);CatchClock(dt);BeatTick(dt);
        if (TickPoise(dt)) return;
        if(ThrowStep(dt))return;
        if(CastingArt){View(dt);ArtStep(dt);ShieldPose();return;}
        if(keys.Contains(Key.Key1)||keys.Contains(Key.Key2))PutAway();
        if (keys.Contains(Key.Key1)) Switch(false);
        if (keys.Contains(Key.Key2)) Switch(true);
        if (lockPressed || keys.Contains(Key.Tab)) Lock();
        Aiming = game.Arena?.Free!=true && Gunner && Input.IsMouseButtonPressed(MouseButton.Right);
        View(dt);
        if(!StreetInput())OutcastInput(dt);
        if(CastingArt){ArtStep(dt);ShieldPose();return;}
        float Axis(Key a, Key b) => game.Arena?.Free==true?0: (Input.IsKeyPressed(a) ? 1 : 0) - (Input.IsKeyPressed(b) ? 1 : 0);
        var move = V(Axis(Key.D, Key.A), 0, Axis(Key.S, Key.W)).Rotated(Vector3.Up, yaw).Normalized();
        var dir = move.IsZeroApprox() ? Facing(yaw) : move;
        if (Gunner && keys.Contains(Key.Q)) Blink(dir);
        else if (Gunner && Blinks.Delay <= 0 && pendingWarp is Vector3 next) Blink(next);
        if (left && !Gunner && game.Enemies.Any(e=>e.Marked && e.Position.DistanceTo(Position)<3.35f))
        { Parry.Reset(); guardHeld=right=false; }
        if(left && evadeCounter>0 && roll>0 && !Gunner)queued=true;
        TryMidairAuraStep();
        bool rollPressed=keys.Contains(Key.Space) || keys.Contains(Key.Shift);
        if (rollPressed && Stamina>=23) Parry.Reset();
        else GuardInput();
        if (roll <= 0 && stun <= 0 && attack <= 0 && !Parry.Active)
        {
            if (rollPressed && Spend(23))
            {
                rig.MotionRig.Weather(0,.14f);ShowMove(Habit.Roll);kickFree=false; roll = .62f; rollDir = dir; Rotation = Y(Heading(dir)); Cylinder.Cancel();
                game.Fx.Mist(Position); game.Sound.Play(Cue.Roll);
            }
            else if (Gunner) GunInput(dir);
            else
            {
                if (keys.Contains(Key.E)) Aura.Infuse();
                if (left || keys.Contains(Key.R) || queued)
                {
                    bool finish=keys.Contains(Key.R) || queued && heavyBuffer;
                    queued=heavyBuffer=false; StartSwing(finish);
                }
            }
        }
        else if ((left || keys.Contains(Key.R)) && attack>0 && attack<.28f && !heavy && victim==null)
        { heavyBuffer=keys.Contains(Key.R); queued=true; }
        var intent = move * (Input.IsKeyPressed(Key.Alt)?1.83f:Aiming ? 2.45f : Aura.Body > 0 ? 6.4f : 4.75f);
        intent*= (Exhaustion>0?.65f:Boost>0?1.42f:Awakening>0?1.3f:1) * SpeedInjuryMult;
        AwakeningTick(dt, move);
        TickPhantomArsenal(dt);
        travel = travel.MoveToward(intent, dt * (intent.IsZeroApprox() ? 36 : 31));
        var motion = travel;
        float rollRate = 1;
        if (stun > 0 || Parry.Active) motion *= .18f;
        if (roll > 0)
        {
            float old = roll; rollRate = roll < .16f && Aura.Body > 0 ? 2 : 1;
            roll = Max(0, roll - dt * rollRate);
            motion = rollDir * Motion.Speed(kickFree?"KickFree":"DodgeRoll", .62f - old, .62f - roll, dt);

        }
        else if (attack > 0) motion = Forward * Motion.Speed(strikeClip, 1 - attack / attackLength, 1 - Max(0, attack - dt) / attackLength, dt);
        else if ((Gunner && (Aiming || shot > 0 || !move.IsZeroApprox())) || Target != null || !move.IsZeroApprox() || Parry.Active)
            Rotation = Y(LerpAngle(Rotation.Y, (Gunner && (Aiming || shot > 0 || !move.IsZeroApprox())) || Target != null || Parry.Active ? yaw : Heading(dir), 1 - Exp(-dt * 21)));
        if(attack>0 && victim==null && Target is { Alive:true } foe)
        {
            var delta=Flat(foe.Position-Position);
            if(!hit && delta.Length()>.55f)
                Rotation=Y(LerpAngle(Rotation.Y,Heading(delta),1-Exp(-dt*16)));
            motion=Forward*Min(motion.Length(),Max(0,(delta.Length()-1.04f)/dt));
        }
        if (victim!=null && attack>0)
            motion=Forward*Min(motion.Length()*4,Max(0,(Position.DistanceTo(victim.Position)-.94f)/dt));
        if(guardSlide>.001f && roll<=0 && attack<=0)
        {
            motion-=Forward*guardSlide; guardSlide*=Exp(-dt*21);
        }
        else guardSlide=0;
        if(snared>0)motion=default;
        Velocity = motion + Y(ExileGravity(dt)); MoveAndSlide();
        float phase = attack > 0 ? 1 - attack / attackLength : -1;
        var velocity = Flat(GetRealVelocity());
        if(attack>0 || roll>0 || stun>0 || Gunner) ClearGuardMotion();
        if(roll<=0)kickFree=false;
        string? extra=null;
        if(roll<=0 && attack<=0 && !Parry.Active && guardClip==null && stun<=0 && shot<=0 && !Cylinder.Loading)
        {
            if(InFlight || airborne>0)extra="CrimsonHover";
            else if(changePose>0 && velocity.Length()<.15f)extra=Gunner?"CrossDraw":"DrawSteel";
            else if(!Gunner && velocity.Length()<.14f && (Target!=null || Hp<35 || Dual))extra="StreetGuard";
        }
        rig.Hero(dt, velocity.Length(), phase, attackLength, Parry.Active, Gunner, pitch, recoil, roll > 0, combo == 1, shot, Cylinder.Angle,
            velocity, strikeClip, Cylinder.Loading, kickFree ? "KickFree" : stun > 0 ? reaction : blinkPose > 0 && Gunner && shot <= 0 && !Cylinder.Loading && roll <= 0 ? "BlinkStep" : guardClip??extra, rollRate, freshShot);
        freshShot = false;
        if (rig.MotionRig.Landing is Vector3 step && velocity.LengthSquared()>3) game.Fx.Footfall(step,velocity);
        if(roll<=0 && !Gunner && !InFlight && airborne<=0)
        {
            rig.MotionRig.Flow(dt,velocity);
            rig.MotionRig.BraceFeet();
            var read=Target??(Parry.Active?Focus(5):null);
            rig.MotionRig.ReadGuard(read is {Mode:EnemyKnight.State.Windup or EnemyKnight.State.Strike}?read.GuardLine:null,dt);
        }
        rig.MotionRig.GuardBreath(dt,Posture,clock,velocity);
        if(kickFree){rig.Gun.Hide();rig.Sword.Hide();}
        else if(!Gunner)rig.MotionRig.SwordPose(phase,connected,heavy,recoilWeight,recoilSide,roll>0,Dual);
        AwakeningPose(dt, velocity);
        if(rig.Model.Clip is "Idle" or "Run" or "Walk" or "StreetGuard" or "GuardStep" or "AimRevolver" or "StrafeLeft" or "StrafeRight" or "Retreat")
        {
            rig.MotionRig.Tension(Hp,dt);
            if(Target!=null)rig.MotionRig.Watch(Target.Chest,dt,.68f);
        }
        Armory(dt);WallContact();
        recoilWeight*=Exp(-dt*18);
        BladeResponse(dt);
        rig.Infuse(Aura.Body > 0, Aura.Blade, dt);
        if (Aura.Body > 0 || Aura.Blade) game.Fx.Aura(rig, Chest, dt);
        if (attack > 0)
        {
            if (phase is > .16f and < .79f)
            {
                game.Fx.StoneTrail(previousTip,rig.Tip,rig.BladeBase,Aura.Blade,heavy,phase);
                if(!hit && phase>=.32f)
                {
                    game.Fx.Footfall(Position+Forward*.29f,Forward*3);
                    cameraRoll=(combo%2==0?1:-1)*(heavy?.019f:.009f);
                }
            }
            if (strikeClip=="Riposte" ? phase>=.46f && !hit : strikeClip=="StoneWheel" ? phase is >=.17f and <=.69f : phase is >=.32f and <=.67f)
            {
                Slash(!hit); hit=true;
            }
            previousTip=rig.Tip;lastBase=rig.BladeBase;
            attack = Max(0, attack - dt);
        }
        keys.Clear(); left = right = lockPressed = false;
    }
}
