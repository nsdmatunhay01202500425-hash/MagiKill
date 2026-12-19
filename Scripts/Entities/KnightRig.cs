// All attack origins and attachments are evaluated in the current animated pose.
public sealed class KnightRig
{
    public readonly Node3D Root;
    public readonly CharacterModel Model;
    public readonly OmniLight3D Halo;
    public readonly Role Kind;
    public readonly BodyMotion MotionRig;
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
        Model = new(Root, role); MotionRig = new(Model, role);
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
            gold=Glow("ff1a2e",4); Halo.LightColor=new("ff1a2e"); Halo.OmniRange=4.4f;
            var rim=new ShaderMaterial {Shader=new Shader {Code="""
                shader_type spatial;
                render_mode blend_add, unshaded, depth_draw_never;
                void fragment(){
                    float edge=pow(1.-abs(dot(NORMAL,VIEW)),3.);
                    ALBEDO=vec3(2.6,.012,.034);
                    ALPHA=edge*.82;
                }
                """}};
            foreach(var part in Model.Parts) if(part.Skin!=null) part.MaterialOverlay=rim;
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
        Halo.LightEnergy = Kind==Role.Varkhen ? 5.7f*pulse : (body ? 2.3f : weapon ? .8f : 0) * pulse;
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
        bool rolling, bool reverse, float shot, float angle, Vector3 travel = default, string attack = "SwordSlash",
        bool loading = false, string? reaction = null, float rollRate = 1)
    {
        Gun.Visible = gun; Sword.Visible = !gun;
        string? clip = reaction ?? (rolling ? "DodgeRoll" : guard ? "Parry" : phase >= 0 ? attack : gun && shot > 0 ? "ShootRecoil" : gun && loading ? "Reload" : null);
        if (clip == null) MotionRig.Travel(Root, travel, dt, gun);
        else
        {
            float rate = phase >= 0 && clip == attack ? Model.Length(clip) / length :
                clip == "DodgeRoll" ? .65f / .62f * rollRate : 1;
            Model.Play(clip, dt, rate, phase == 0 && dt > 0);
            MotionRig.Finish(dt);
        }
        if (gun)
        {
            float open = clip == "Reload" ? Sin(Pi * Clamp((float)Model.Player.CurrentAnimationPosition / 1.48f, 0, 1)) : 0;
            Gun.GlobalBasis = Root.GlobalBasis * Basis.FromEuler(V(pitch + recoil * .37f + .45f * open, .7f * open, -.85f * open));
            Drum.Rotation = V(0, 0, angle);
            Hammer.Rotation = V(-.68f * SmoothStep(.21f, .34f, shot), 0, 0);
        }
        else
        {
            float t = Clamp(phase, 0, 1);
            float yaw = (reverse ? -1 : 1) * Lerp(-1.55f, 1.55f, SmoothStep(.27f, .665f, t));
            Vector3 rest = V(-2.08f, -.25f, -.24f);
            var rot = guard ? V(-.75f, 0, 1.09f) : rest;
            if (rolling) rot = V(-1.61f, .08f, -.24f);
            if (phase >= 0)
            {
                var slash = attack switch
                {
                    "Riposte" => V(-1.55f, .05f, 0),
                    "HeavyCleave" => V(-.14f - 2.2f * SmoothStep(.28f, .57f, t), yaw * .22f, -.15f),
                    "ComboFinish" => V(-.39f - 2.04f * SmoothStep(.25f, .63f, t), yaw * .67f, .06f),
                    "Backhand" => V(-1.92f + .86f * SmoothStep(.24f, .65f, t), yaw, -.09f),
                    _ => V(-1.11f - .84f * SmoothStep(.24f, .65f, t), yaw, 0)
                };
                rot = rest.Lerp(slash, SmoothStep(0, .2f, t) * (1 - SmoothStep(.72f, 1, t)));
            }
            if (clip == "Death") rot = V(-1.57f, -1.1f, 0);
            if (clip is "Parry" or "DeflectLeft" or "DeflectRight" or "BlockGlance" or "BlockRecoil")
                Sword.GlobalBasis=Socket("WeaponSocket_R").GlobalBasis.Orthonormalized();
            else Sword.GlobalBasis = Root.GlobalBasis * Basis.FromEuler(rot);
        }
    }
}
