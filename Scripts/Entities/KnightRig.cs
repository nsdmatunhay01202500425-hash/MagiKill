// All attack origins and attachments are evaluated in the current animated pose.
public sealed class KnightRig
{
    public readonly Node3D Root;
    public readonly CharacterModel Model;
    public readonly OmniLight3D Halo;
    public readonly Role Kind;
    public readonly Node3D Gun = null!, Sword = null!, Drum = null!, Hammer = null!, Spear = null!;
    private readonly Node3D muzzle = null!, edge = null!, tip = null!, blade = null!;
    private readonly StandardMaterial3D gold = Glow("ffaf39", 3);
    private float clock;
    public Node3D Socket(string name) => Model.Sockets[name];
    public Vector3 At(string name) => Socket(name).GlobalPosition;
    public Vector3 RightFist => At(Kind == Role.Revenant ? "FistAnchor_R" : Kind == Role.Varkhen ? "BladeBase" : "WeaponSocket_R");
    public Vector3 LeftFist => At("FistAnchor_L");
    public Vector3 Tip => tip.GlobalPosition;
    public Vector3 BladeBase => blade.GlobalPosition;
    public Vector3 Muzzle => muzzle.GlobalPosition;
    public bool Glowing => edge.Visible;
    public KnightRig(Node3D actor, Role role)
    {
        Kind = role; Root = Pivot(actor, default);
        Model = new(Root, role);
        Halo = Add(Root, new OmniLight3D { LightColor = new("ffad38"), OmniRange = 2.6f, LightEnergy = 0, Position = Y(1.38f) });
        if (role == Role.Assassin)
        {
            var hand = Socket("WeaponSocket_R");
            Gun = Add(hand, Assets.Load("arcane_revolver"));
            Sword = Add(hand, Assets.Load("medieval_longsword"));
            Drum = Assets.Part(Gun, "Cylinder"); Hammer = Assets.Part(Gun, "Hammer");
            muzzle = Assets.Part(Gun, "MuzzlePoint");
            tip = Assets.Part(Sword, "BladeTip"); blade = Assets.Part(Sword, "BladeBase");
            edge = Assets.Part(Sword, "BladeAuraMesh");
            ((MeshInstance3D)edge).MaterialOverride = gold;
            edge.Visible = Gun.Visible = false;
            Hero(0, 0, -1, 0, false, false, 0, 0, false, false, 0, 0);
        }
        if (role == Role.Varkhen)
        {
            blade = Socket("BladeBase"); tip = Socket("BladeTip");
            edge = Tube(Root, gold, default, Y(1), .056f, .014f, 6);
            edge.Visible = false;
        }
        if (role == Role.Revenant)
        {
            Spear = Pivot(Socket("SpearSocket_R"), default);
            Tube(Spear, Glow("5322bc", 2), Y(-.93f), Y(1.7f), .022f);
            Tube(Spear, Glow("8aefff", 5), Y(1.7f), Y(2.13f), .094f, .002f, 4);
            for (int k = 0; k < 5; k++) Tube(Spear, Glow("92faff", 4), Y(1.4f + k * .05f), Y(1.42f + k * .05f), .043f);
            Spear.Visible = false;
        }
    }
    public void Infuse(bool body, bool weapon, float dt)
    {
        clock += dt;
        float pulse = .77f + .22f * Sin(clock * 8);
        Halo.GlobalPosition = At("AuraAnchor");
        Halo.LightEnergy = (body ? 2.3f : weapon ? .8f : 0) * pulse;
        edge.Visible = weapon;
        gold.EmissionEnergyMultiplier = 4.1f * pulse;
        if (Kind == Role.Varkhen && weapon)
        {
            var a = Root.ToLocal(BladeBase); var b = Root.ToLocal(Tip);
            edge.Position = (a + b) * .5f; edge.Quaternion = new Quaternion(Vector3.Up, (b - a).Normalized());
            edge.Scale = V(1, a.DistanceTo(b), 1);
        }
    }
    public void Hero(float dt, float speed, float phase, float length, bool guard, bool gun, float pitch, float recoil,
        bool rolling, bool reverse, float shot, float angle)
    {
        Gun.Visible = gun; Sword.Visible = !gun;
        var clip = rolling ? "DodgeRoll" : guard ? "Parry" : phase >= 0 ? "SwordSlash" :
            gun && shot > 0 ? "ShootRecoil" : gun && speed < .25f ? "AimRevolver" : speed > .25f ? "Run" : "Idle";
        float rate = clip switch
        {
            "SwordSlash" => .65f / length,
            "DodgeRoll" => .65f / .62f,
            "Run" => Clamp(speed / 4.6f, .62f, 1.5f),
            _ => 1
        };
        Model.Play(clip, dt, rate, phase == 0 && dt > 0);
        // Keep the barrel aligned to the crosshair despite the wrist's bind rotation.
        if (gun)
        {
            Gun.GlobalBasis = Root.GlobalBasis * Basis.FromEuler(V(pitch + recoil * .37f, 0, 0));
            Drum.Rotation = V(0, 0, angle);
            Hammer.Rotation = V(-.68f * SmoothStep(.21f, .34f, shot), 0, 0);
        }
        else if (!rolling)
        {
            float yaw = (reverse ? -1 : 1) * Lerp(-1.53f, 1.53f, SmoothStep(.18f, .76f, phase));
            var rot = guard ? V(-.75f, 0, 1.09f) : phase >= 0 ? V(-1.57f + .61f * Cos(phase * Pi), yaw, 0) : V(-2.08f, -.25f, -.24f);
            Sword.GlobalBasis = Root.GlobalBasis * Basis.FromEuler(rot);
        }
    }
}
