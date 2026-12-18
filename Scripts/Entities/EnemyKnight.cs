public partial class EnemyKnight : CharacterBody3D
{
    public enum State { Patrol, Chase, Windup, Strike, Recover, Staggered, Casting, Fading, Dead }
    public State Mode { get; private set; }
    public float Hp { get; private set; } = 145;
    public bool Alive => Hp > 0;
    public bool Vulnerable => Mode == State.Staggered;
    public bool Mage { get; private set; }
    public bool Infused => !Mage && aura > 0 && Alive;
    public float Reach => Mage ? (combo == 2 ? 2.53f : 2.13f) : Infused ? 3.47f : 2.77f;
    public float Damage => Mage ? (combo == 2 ? 16 : 9) : Infused ? 34 : 24;
    public Vector3 Chest => Position + Y(1.2f);
    public KnightRig Rig { get; private set; } = null!;
    public int Warps { get; private set; }
    public int Strikes { get; private set; }
    private GameRoot game = null!;
    private readonly CapsuleShape3D capsule = new() { Radius = .36f };
    private Vector3 home, lastTip;
    private float timer, clock, aura, auraWait = 3.7f, warpWait = 5, castWait = .86f, duration;
    private bool aggro, landed;
    private int combo;
    private ArcaneSeal? sign;
    private Vector3 Front => Facing(Rotation.Y);
    public void Spawn(GameRoot g, Vector3 at, bool mage)
    {
        Mage = mage; game = g; home = at; Position = at + Y(.12f); Rotation = Y(Pi);
        CollisionLayer = 4; CollisionMask = 1 | 2 | 16 | 4; FloorSnapLength = .4f;
        var role = mage ? Role.Revenant : Role.Varkhen;
        capsule.Height = CharacterModel.Height(role);
        Add(g, this); Collider(this, capsule, Y(capsule.Height * .5f));
        Rig = new(this, g.Art, role); g.Enemies.Add(this); lastTip = Rig.Tip;
    }
    private void Enter(State m, float time = 0)
    {
        if (Mode == State.Casting && sign != null) { sign.Cancel(); sign = null; }
        Mode = m; duration = timer = time;
    }
    public void Stagger(float seconds) { if (Alive) Enter(State.Staggered, seconds); }
    public void Hurt(Hit h)
    {
        if (!Alive) return;
        aggro = true; Hp = Max(0, Hp - h.Damage);
        game.Fx.Sparks(Chest, h.Type == DamageType.Lightning ? "9edaff" : "ffae54", 9); game.Sound.Play(Cue.Impact);
        if (!Alive)
        {
            Enter(State.Dead); CollisionLayer = CollisionMask = 0; Rig.Halo.LightEnergy = 0;
            game.Fx.Mist(Chest, true);
            var t = CreateTween(); t.TweenProperty(Rig.Root, "rotation:x", 1.48f, .53f);
            t.TweenProperty(Rig.Root, "position:y", -1.25f, 2.1f); t.TweenCallback(Callable.From(Hide)); return;
        }
        if (h.Type == DamageType.Lightning) Stagger(1.75f);
        else if (h.Damage >= 58 && !Vulnerable) Enter(State.Recover, .61f);
        else if (Mode == State.Patrol) Enter(State.Chase);
    }
    private void Windup(int index)
    {
        combo = index;
        Enter(State.Windup, Mage ? (index == 0 ? .37f : .21f) : (index == 0 ? .87f : .55f));
        game.Sound.Play(Cue.Click, .5f);
    }
    private void Flank(PlayerController player)
    {
        var side = player.Forward.Cross(Vector3.Up);
        foreach (var offset in new[] { -player.Forward, side, -side })
        {
            var target = player.Position + offset * 1.79f;
            var landing = Warp.Destination(this, capsule, target);
            if (Flat(landing - target).Length() > .32f || Position.DistanceTo(landing) < 1.2f) continue;
            game.Fx.Teleport(Rig, Position, landing, false); game.Sound.Play(Cue.Blink);
            Position = landing; Rotation = Y(Heading(player.Position - Position)); Warps++;
            Windup(0); return;
        }
        Enter(State.Chase);
    }
    private void Impact(float distance, Vector3 dir, bool clear)
    {
        Strikes++;
        if (Mage) game.Fx.MartialImpact(combo == 2 ? Rig.Kick : combo == 1 ? Rig.LeftFist : Rig.RightFist, Front);
        if (distance < Reach && Front.Dot(dir) > .24f && clear) game.Player.Receive(this, Damage);
        if (!Infused || Vulnerable) return;
        foreach (var b in game.Props)
        {
            if (!b.Alive || !b.Wooden) continue;
            var p = b.Closest(Chest); var v = p - Chest;
            if (v.Length() < Reach && Abs(v.Y) < .37f && Front.Dot(v.Normalized()) > .6f)
            {
                var blocker = DamageSystem.Ray(this, Chest, p, 2).Body;
                if (blocker == null || blocker == b) b.Damage(new(54, DamageType.AuraSlash, p, Front));
            }
        }
    }
    public void Tick(float dt)
    {
        if (!Alive) return;
        clock += dt; timer -= dt;
        var player = game.Player;
        var to = Flat(player.Position - Position); float d = to.Length();
        var dir = to.Normalized(); var motion = Vector3.Zero;
        bool clear = DamageSystem.Ray(this, Chest, player.Chest, 3).Body == null;
        if (d < (Mage ? 14 : 10) && clear) aggro = true;
        if (d > 28) aggro = false;
        aura = Max(0, aura - dt);
        if (aggro)
        {
            castWait -= dt; warpWait -= dt;
            if (!Mage && (auraWait -= dt) <= 0 && !Vulnerable)
            {
                aura = 5.3f; auraWait = 10; game.Fx.Sparks(Chest, "ffa42f", 26); game.Sound.Play(Cue.Parry, .48f);
            }
        }
        switch (Mode)
        {
            case State.Patrol:
            case State.Chase:
                Enter(aggro ? State.Chase : State.Patrol);
                if (aggro && clear && Mage && warpWait <= 0 && d < 10.2f)
                {
                    warpWait = 6.8f; Enter(State.Fading, .41f); game.Fx.Mist(Chest, true);
                }
                else if (aggro && clear && d < (Mage ? 1.83f : Infused ? 3 : 2.25f))
                {
                    Rotation = Y(Heading(dir)); Windup(0);
                }
                else if (aggro && Mage && clear && d >= 3.1f && castWait <= 0)
                {
                    castWait = 4.2f; Rotation = Y(Heading(dir)); Enter(State.Casting, 1.06f);
                    sign = game.Fx.Sign(Chest + Front * .91f, Front);
                }
                else
                {
                    motion = aggro ? dir * (Mage ? 3.43f : Infused ? 3.22f : 2.36f) :
                        Flat(home + V(Sin(clock * .45f) * 1.8f, 0, Cos(clock * .45f)) - Position).LimitLength(.79f);
                    if (aggro && !clear) motion = dir.Rotated(Vector3.Up, 1.3f) * 2.2f;
                    if (motion.Length() > .07f) Rotation = Y(LerpAngle(Rotation.Y, Heading(motion), dt * 6));
                }
                break;
            case State.Casting:
                if (timer > .23f) Rotation = Y(LerpAngle(Rotation.Y, Heading(dir), dt * 8));
                if (timer <= 0 && sign != null)
                {
                    var center = sign.Center;
                    if (clear) game.Fx.Cast(center, (Front + Y((player.Chest.Y - center.Y) / Max(1, d))).Normalized());
                    sign = null; Enter(State.Recover, .57f);
                }
                break;
            case State.Fading: if (timer <= 0) Flank(player); break;
            case State.Windup:
                if (timer > (Mage ? .14f : .29f)) Rotation = Y(LerpAngle(Rotation.Y, Heading(dir), dt * 5));
                if (timer <= 0) { Enter(State.Strike, Mage ? .236f : .42f); landed = false; game.Sound.Play(Cue.Swing); }
                break;
            case State.Strike:
                if (timer > duration * .49f) motion = Front * (Mage ? 2.9f : 2.26f);
                if (!landed && timer <= duration * .52f) { landed = true; Impact(d, dir, clear); }
                if (Mode == State.Strike && timer <= 0)
                {
                    if (combo < (Mage ? 2 : 1) && d < Reach + .55f && clear) Windup(combo + 1);
                    else Enter(State.Recover, Mage ? .76f : 1.18f);
                }
                break;
            default: if (timer <= 0) Enter(State.Chase); break;
        }
        Velocity = motion + Y(IsOnFloor() ? -.4f : Velocity.Y - 22 * dt); MoveAndSlide();
        bool wind = Mode == State.Windup, strike = Mode == State.Strike;
        Rig.Edge.Visible = !Mage && (Infused || wind && timer < .33f);
        Rig.Halo.LightColor = new Color(Mage ? "9e61ff" : "ffad38");
        Rig.Halo.LightEnergy = Infused ? 1.86f : wind ? .94f + Sin(clock * 16) * .33f : Mode == State.Casting ? 1.75f : 0;
        Rig.Reinforce(Infused);
        float phase = strike ? 1 - timer / duration : wind && !Mage ? .12f : -1;
        Rig.Pose(dt, motion.Length(), phase, combo == 1, false, false, 0, 0, Vulnerable ? -.68f : wind ? .17f : 0,
            Mage ? combo : -1, Mode == State.Casting ? SmoothStep(0, .34f, duration - timer) : 0);
        if (Infused) game.Fx.Aura(Rig, Chest, dt);
        if (strike && !Mage) game.Fx.Slash(lastTip, Rig.Tip, Rig.RightFist, Infused);
        lastTip = Rig.Tip;
        if (Mage && aggro && !Vulnerable) game.Fx.Fists(Rig);
        sign?.Face((Rig.RightFist + Rig.LeftFist) / 2 + Front * .28f, Front);
    }
}
