public partial class EnemyKnight : CharacterBody3D
{
    public enum State { Patrol, Chase, Windup, Strike, Recover, Staggered, Dead }
    public State Mode { get; private set; }
    public float Hp { get; private set; } = 145;
    public bool Alive => Hp > 0;
    public bool Vulnerable => Mode == State.Staggered;
    public Vector3 Chest => Position + Y(1.2f);
    private GameRoot game = null!;
    private KnightRig rig = null!;
    private Vector3 home;
    private float timer, clock;
    private bool aggro;
    public void Spawn(GameRoot g, Vector3 at)
    {
        game = g; home = at; Position = at + Y(.12f); Rotation = Y(Pi);
        CollisionLayer = 4; CollisionMask = 1 | 2 | 16 | 4; FloorSnapLength = .4f;
        Add(g, this); Collider(this, new CapsuleShape3D { Height = 2, Radius = .36f }, Y(1));
        rig = new(this, g.Art, false); g.Enemies.Add(this);
    }
    private void Enter(State m, float time = 0) { Mode = m; timer = time; }
    public void Stagger(float seconds) { if (Alive) Enter(State.Staggered, seconds); }
    public void Hurt(Hit h)
    {
        if (!Alive) return;
        aggro = true; Hp = Max(0, Hp - h.Damage);
        game.Fx.Sparks(Chest, h.Type == DamageType.Lightning ? "9edaff" : "ffae54", 9);
        game.Sound.Play(Cue.Impact);
        if (!Alive)
        {
            Enter(State.Dead); CollisionLayer = CollisionMask = 0;
            game.Fx.Mist(Chest, true);
            var t = CreateTween();
            t.TweenProperty(rig.Root, "rotation:x", 1.48f, .53f);
            t.TweenProperty(rig.Root, "position:y", -1.25f, 2.1f);
            t.TweenCallback(Callable.From(Hide)); return;
        }
        if (h.Type == DamageType.Lightning) Stagger(1.75f);
        else if (h.Damage >= 58 && !Vulnerable) Enter(State.Recover, .61f);
        else if (Mode == State.Patrol) Enter(State.Chase);
    }
    public void Tick(float dt)
    {
        if (!Alive) return;
        clock += dt; timer -= dt;
        var player = game.Player;
        var to = Flat(player.Position - Position); float d = to.Length();
        var dir = to.Normalized(); var motion = Vector3.Zero;
        bool clear = DamageSystem.Ray(this, Chest, player.Chest, 2).Body == null;
        if (d < 10 && clear) aggro = true;
        if (d > 28) aggro = false;
        switch (Mode)
        {
            case State.Patrol:
            case State.Chase:
                Enter(aggro ? State.Chase : State.Patrol);
                if (aggro && d < 2.25f && clear)
                {
                    Rotation = Y(Heading(dir)); Enter(State.Windup, .87f);
                    game.Sound.Play(Cue.Click, .5f);
                }
                else
                {
                    motion = aggro ? dir * 2.36f : Flat(home + V(Sin(clock * .45f) * 1.8f, 0, Cos(clock * .45f)) - Position).LimitLength(.79f);
                    if (aggro && !clear)
                        motion = (dir.Rotated(Vector3.Up, 1.3f) * 2.2f);
                    if (motion.Length() > .07f) Rotation = Y(LerpAngle(Rotation.Y, Heading(motion), dt * 6));
                }
                break;
            case State.Windup:
                if (timer > .29f) Rotation = Y(LerpAngle(Rotation.Y, Heading(dir), dt * 5));
                if (timer <= 0) { Enter(State.Strike, .33f); game.Sound.Play(Cue.Swing); }
                break;
            case State.Strike:
                if (timer > .18f) motion = Facing(Rotation.Y) * 2.26f;
                if (timer <= .16f && timer + dt > .16f && d < 2.77f && Facing(Rotation.Y).Dot(dir) > .24f && clear)
                    player.Receive(this);
                if (timer <= 0) Enter(State.Recover, 1.16f);
                break;
            default: if (timer <= 0) Enter(State.Chase); break;
        }
        Velocity = motion + Y(IsOnFloor() ? -.4f : Velocity.Y - 22 * dt); MoveAndSlide();
        bool wind = Mode == State.Windup;
        rig.Edge.Visible = wind && timer < .33f;
        rig.Halo.LightEnergy = wind ? 1.1f + Sin(clock * 16) * .43f : 0;
        rig.Pose(dt, motion.Length(), wind ? .13f : Mode == State.Strike ? 1 - timer / .33f : -1, false, false, false, 0, 0, Vulnerable ? -.76f : wind ? .19f : 0);
    }
}
