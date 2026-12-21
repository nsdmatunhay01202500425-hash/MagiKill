public enum Role { Assassin, Varkhen, Revenant, Demon, Marksman, Soldier, Scourger, Crimson }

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
        "kings_demon_necromancer","undead_marksman","cursed_soldier","scourger_beast","player_assassin"];
    private static readonly float[] heights = [1.78f, 2.15f, 2, 2.4f, 1.85f, 1.85f, 2.4f, 1.78f];
    public static float Height(Role role) => heights[(int)role];
    public readonly Node3D Body;
    public readonly Skeleton3D Bones;
    public readonly MeshInstance3D[] Parts;
    public readonly AnimationPlayer Player;
    public readonly Dictionary<string, Node3D> Sockets = [];
    private readonly BoneAttachment3D[] attachments;
    private readonly Node3D? scourgerArmature;
    private readonly Quaternion homeOrientation;
    private readonly Dictionary<string, int[]> droppedRotations = [];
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
        if (role == Role.Crimson)
        {
            Player.GetAnimationLibrary("").AddAnimation("Stagger", Player.GetAnimation("PoiseBreak"));
            foreach (var mesh in Parts)
                for (int k = 0; k < mesh.Mesh.GetSurfaceCount(); k++)
                    if (mesh.GetActiveMaterial(k) is StandardMaterial3D source)
                    {
                        var crimson = (StandardMaterial3D)source.Duplicate();
                        crimson.AlbedoColor = new Color("e01634");
                        crimson.EmissionEnabled = true; crimson.Emission = new Color("520513");
                        crimson.EmissionEnergyMultiplier = .56f;
                        mesh.SetSurfaceOverrideMaterial(k, crimson);
                    }
            var crown = Add(Bones, new BoneAttachment3D { BoneName = "Head" });
            var gilt = Mat("b98155", .8f, .29f);
            for (int j=-3; j<=3; j++)
            {
                float x = .049f*j;
                Tube(crown,gilt,V(x,.041f,.028f),V(x*1.42f,.185f+.023f*Abs(j),-.043f),.026f,.001f);
            }
            Oval(crown,Glow("fc304d",2),V(0,.09f,.141f),V(.026f,.048f,.022f));
        }
        if (role == Role.Demon) DemonSkin.Correct(Parts.Single());
        foreach (var n in Body.FindChildren("*", "Node3D", true, false).OfType<Node3D>())
            Sockets[n.Name.ToString()] = n;
        string[] guardedBones = ["Hips", "Chest", "Cloak_Top", "Cloak_Mid", "Cloak_Bot"];
        var guardedIds = guardedBones.Select(b => (Name: b, Id: Bones.FindBone(b))).Where(x => x.Id >= 0).ToArray();
        foreach (var name in Player.GetAnimationList())
        {
            var anim = Player.GetAnimation(name);
            anim.LoopMode = name is "StreetGuard" or "PinnedGuard" or "BraceBite" or "BiteHold" or "CrimsonHover" or "Idle" or "Run" or "Walk" or "AimRevolver" or "ForwardLeft" or "ForwardRight" or "BackLeft" or "BackRight" or "StrafeLeft" or "StrafeRight" or "Retreat" or "HoverTurn" or "GuardStep" or "Bound" ? Animation.LoopModeEnum.Linear : Animation.LoopModeEnum.None;
            if (guardedIds.Length > 0)
            {
                var tracked = new HashSet<string>();
                for (int t = 0; t < anim.GetTrackCount(); t++)
                {
                    if (anim.TrackGetType(t) != Animation.TrackType.Rotation3D) continue;
                    string path = anim.TrackGetPath(t).ToString();
                    int sep = path.IndexOf(':');
                    if (sep >= 0) tracked.Add(path[(sep + 1)..]);
                }
                var missing = guardedIds.Where(g => !tracked.Contains(g.Name)).Select(g => g.Id).ToArray();
                if (missing.Length > 0) droppedRotations[name] = missing;
            }
        }
        // Object_83's vertices are offset from the rifle node's origin. Use the
        // actual barrel and bayonet endpoints in that node's local coordinates.
        if (role == Role.Marksman)
        {
            Sockets["MuzzleAnchor"].Position = V(-32.64f, 28.32f, 10.42f);
            Sockets["BayonetTip"].Position = V(-36.674f, 28.32f, 12.347f);
        }
        if (role == Role.Scourger)
        {
            scourgerArmature = Assets.Part(Body, "Scourger Armature_173");
            homeOrientation = scourgerArmature.Quaternion;
        }
        Play("Idle", 0);
        GD.Print($"MODEL {role} | {Bones.GetBoneCount()} bones | {Player.GetAnimationList().Length} clips");
    }
    public void Play(string name, float dt, float speed = 1, bool restart = false, float startPhase = 0)
    {
        if (Clip != name || restart)
        {
            if (restart && Clip == name) Player.Stop();
            double blend = Clip.Length == 0 || name=="KickFree" ? 0 :
                name=="Run" && Clip=="Idle" || name=="Brake" && Clip=="Run" ? .149 :
                name.StartsWith("Deflect") || name.StartsWith("Block") ? .022 :
                name=="Parry" ? .041 : name.StartsWith("Hit") || name == "ShootRecoil" ? .035 :
                name is "StreetGuard" or "PinnedGuard" or "BraceBite" or "BiteHold" or "CrimsonHover" or "Idle" or "Run" or "Walk" or "Brake" ? .129 : .065;
            Player.Play(name, blend);
            if (startPhase > 0) Player.Seek(startPhase * Length(name));
            Clip = name;
        }
        if(name=="Parry" && Bones.FindBone("Index1_R")>=0 && Player.CurrentAnimationPosition+dt*speed>=Length(name))
            Player.Seek(.18+Player.CurrentAnimationPosition-Length(name),true);
        // Reset core bones whose constant rest tracks Godot dropped on GLTF import
        // so prior clips or procedural overlays can never stick or accumulate.
        if (droppedRotations.TryGetValue(name, out var resetIds))
            foreach (int id in resetIds)
                Bones.SetBonePoseRotation(id, Bones.GetBoneRest(id).Basis.GetRotationQuaternion());
        Player.Advance(dt * speed);
        // Rear Attack keys a half-turn on the armature parent. Godot drops
        // constant tracks in the other clips, so an interrupted turn can stick.
        if (scourgerArmature != null)
        {
            if (name != "Rear Attack") scourgerArmature.Quaternion = homeOrientation;
            else
            {
                float recover = SmoothStep(1.67f, Length(name) - .05f, (float)Player.CurrentAnimationPosition);
                scourgerArmature.Quaternion = scourgerArmature.Quaternion.Slerp(homeOrientation, recover);
            }
        }
        Sync();
    }
    public void Sync()
    {
        // Physics events run before the renderer updates attachment nodes.
        foreach (var anchor in attachments)
            anchor.Transform = Bones.GetBoneGlobalPose(anchor.BoneIdx);
    }
}
