public enum Role { Assassin, Varkhen, Revenant, Demon, Marksman, Soldier, Scourger }

public static class Assets
{
    public static Node3D Load(string name)
    {
        using var doc = new GltfDocument();
        using var state = new GltfState();
        var path = ProjectSettings.GlobalizePath($"res://assets/models/{name}.glb").Replace('\\', '/');
        if (doc.AppendFromFile(path, state) != Error.Ok || doc.GenerateScene(state) is not Node3D scene)
            throw new InvalidOperationException($"Cannot load {path}. Extract the full roster bundle into assets.");
        return scene;
    }
    public static ImageTexture Texture(string name)
    {
        using var img = Image.LoadFromFile(ProjectSettings.GlobalizePath($"res://assets/textures/{name}.png"));
        if (img == null || img.IsEmpty()) throw new InvalidOperationException(name);
        img.GenerateMipmaps(); return ImageTexture.CreateFromImage(img);
    }
    public static Node3D Part(Node root, string name) =>
        root.FindChild(name, true, false) as Node3D ?? throw new InvalidOperationException($"Missing {name} under {root.Name}");
}

public sealed class CharacterModel
{
    private static readonly string[] files = ["player_assassin","varkhen_aura_knight","grim_knight_mage",
        "kings_demon_necromancer","undead_marksman","cursed_soldier","scourger_beast"];
    private static readonly float[] heights = [1.78f, 2.15f, 2, 2.4f, 1.85f, 1.85f, 2.4f];
    public static float Height(Role role) => heights[(int)role];
    public readonly Node3D Body;
    public readonly Skeleton3D Bones;
    public readonly MeshInstance3D[] Parts;
    public readonly AnimationPlayer Player;
    public readonly Dictionary<string, Node3D> Sockets = [];
    private readonly BoneAttachment3D[] attachments;
    public string Clip { get; private set; } = "";
    public float Length(string clip) => (float)Player.GetAnimation(clip).Length;
    public CharacterModel(Node3D parent, Role role)
    {
        Body = Add(parent, Assets.Load(files[(int)role] + "_rigged"));
        Body.RotateY(Pi);
        Player = Body.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().Single();
        Player.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
        Bones = Body.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().Single();
        attachments = Bones.GetChildren().OfType<BoneAttachment3D>().ToArray();
        Parts = Body.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().ToArray();
        foreach (var mesh in Parts) mesh.ExtraCullMargin = 3;
        if (role == Role.Demon) DemonSkin.Correct(Parts.Single());
        foreach (var n in Body.FindChildren("*", "Node3D", true, false).OfType<Node3D>())
            Sockets[n.Name.ToString()] = n;
        foreach (var name in Player.GetAnimationList())
            Player.GetAnimation(name).LoopMode = name is "Idle" or "Run" or "Walk" or "AimRevolver" or "ForwardLeft" or "ForwardRight" or "BackLeft" or "BackRight" or "StrafeLeft" or "StrafeRight" or "Retreat" or "HoverTurn" or "GuardStep" or "Bound" ? Animation.LoopModeEnum.Linear : Animation.LoopModeEnum.None;
        // Object_83's vertices are offset from the rifle node's origin. Use the
        // actual barrel and bayonet endpoints in that node's local coordinates.
        if (role == Role.Marksman)
        {
            Sockets["MuzzleAnchor"].Position = V(-32.64f, 28.32f, 10.42f);
            Sockets["BayonetTip"].Position = V(-36.674f, 28.32f, 12.347f);
        }
        Play("Idle", 0);
        GD.Print($"MODEL {role} | {Bones.GetBoneCount()} bones | {Player.GetAnimationList().Length} clips");
    }
    public void Play(string name, float dt, float speed = 1, bool restart = false, float startPhase = 0)
    {
        if (Clip != name || restart)
        {
            if (restart && Clip == name) Player.Stop();
            double blend = Clip.Length == 0 ? 0 : name.StartsWith("Hit") || name == "ShootRecoil" ? .035 :
                name is "Idle" or "Run" or "Walk" or "Brake" ? .129 : .065;
            Player.Play(name, blend);
            if (startPhase > 0) Player.Seek(startPhase * Length(name));
            Clip = name;
        }
        Player.Advance(dt * speed);
        Sync();
    }
    public void Sync()
    {
        // Physics events run before the renderer updates attachment nodes.
        foreach (var anchor in attachments)
            anchor.Transform = Bones.GetBoneGlobalPose(anchor.BoneIdx);
    }
}
