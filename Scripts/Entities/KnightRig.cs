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
            Sword = RelicBlades.Stone(hand);
            Drum = Assets.Part(Gun, "Cylinder"); Hammer = Assets.Part(Gun, "Hammer");
            muzzle = Assets.Part(Gun, "MuzzlePoint");
            tip = Assets.Part(Sword, "BladeTip"); blade = Assets.Part(Sword, "BladeBase");
            edge=Pivot(Sword,default);edge.Name="BladeAuraMesh";
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 Edge(float t)=>Y(.14f+t*1.24f)+Vector3.Right*side*(.057f-.016f*t)*(1-SmoothStep(.87f,1,t));
                for(int i=0;i<6;i++)Tube(edge,gold,Edge(i/6f),Edge((i+1)/6f),.008f,.007f,5);
            }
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
    public void AimGun(float pitch, float recoil, float open, float angle, float shot)
    {
        var barrel = Root.GlobalBasis * Basis.FromEuler(V(pitch + recoil * .37f + .45f * open, .7f * open, -.85f * open));
        MotionRig.FitPistol(false, barrel);
        Gun.GlobalBasis = barrel;
        Drum.Rotation = V(0, 0, angle);
        Hammer.Rotation = V(-.68f * SmoothStep(.21f, .34f, shot), 0, 0);
        MotionRig.SupportGun(Model.Clip == "Reload" ? .97f : Model.Clip is "AimRevolver" or "ShootRecoil" ? .86f : .62f);
    }
    public void Hero(float dt, float speed, float phase, float length, bool guard, bool gun, float pitch, float recoil,
        bool rolling, bool reverse, float shot, float angle, Vector3 travel = default, string attack = "SwordSlash",
        bool loading = false, string? reaction = null, float rollRate = 1, bool restartShot = false)
    {
        Gun.Visible = gun; Sword.Visible = !gun;
        string? clip = reaction ?? (rolling ? "DodgeRoll" : guard ? "Parry" : phase >= 0 ? attack : gun && shot > 0 ? "ShootRecoil" : gun && loading ? "Reload" : null);
        if (clip == null) MotionRig.Travel(Root, travel, dt, gun);
        else
        {
            float rate = phase >= 0 && clip == attack ? Model.Length(clip) / length :
                clip == "KickFree" ? rollRate : clip == "DodgeRoll" ? .65f / .62f * rollRate : 1;
            Model.Play(clip, dt, rate, (phase == 0 && dt > 0) || (restartShot && clip == "ShootRecoil"));
            MotionRig.Finish(dt);
        }
        if (gun)
        {
            float open = clip == "Reload" ? Sin(Pi * Clamp((float)Model.Player.CurrentAnimationPosition / 1.48f, 0, 1)) : 0;
            AimGun(pitch, recoil, open, angle, shot);
        }
        else
        {
            // Fixed wrist-to-hilt bind. The arm animation owns the carry angle.
            Sword.Rotation=V(DegToRad(113),0,0);
        }
        MotionRig.Grip(dt,gun,guard || phase>=0 || Model.Clip=="Idle",shot>0);
    }
}
