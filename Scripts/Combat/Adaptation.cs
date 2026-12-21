// MagiKill: Awakening — New Stolen Martial Arts & Crimson Thunder Evolution
// Handles execution of Thunderclap, Blood Moon, Predator's Pursuit, Heaven Splitter,
// Phantom Arsenal, Spell Compression, Aura Step (Air), and Crimson Thunder fusion.
public partial class PlayerController
{
    private readonly List<Node3D> phantomWeapons = [];
    private float phantomArsenalTime, phantomFireWait;

    internal void ClearPhantomArsenal()
    {
        phantomArsenalTime = 0;
        foreach (var w in phantomWeapons) if (GodotObject.IsInstanceValid(w)) w.QueueFree();
        phantomWeapons.Clear();
    }

    internal void TickPhantomArsenal(float dt)
    {
        if (phantomArsenalTime <= 0) return;
        phantomArsenalTime -= dt;
        float t = (float)clock * 2.6f;
        for (int i = 0; i < phantomWeapons.Count; i++)
        {
            var w = phantomWeapons[i];
            if (!GodotObject.IsInstanceValid(w)) continue;
            float ang = t + i * Tau / Max(1, phantomWeapons.Count);
            w.GlobalPosition = Chest + V(Cos(ang) * 1.45f, .45f + .16f * Sin((float)clock * 4 + i), Sin(ang) * 1.45f);
            var look = Target is { Alive: true } foe ? foe.Chest : Chest + Forward * 8;
            w.GlobalBasis = new Basis(new Quaternion(Vector3.Up, (look - w.GlobalPosition).Normalized()));
        }
        if ((phantomFireWait -= dt) <= 0 && Target is { Alive: true } f && Position.DistanceTo(f.Position) < 16)
        {
            phantomFireWait = 1.05f;
            var origin = phantomWeapons.Count > 0 ? phantomWeapons[0].GlobalPosition : Chest;
            game.Fx.Lightning(origin, f.Chest, .035f);
            f.Hurt(new(14, DamageType.Lightning, f.Chest, (f.Chest - origin).Normalized()));
            game.Fx.Sparks(f.Chest, "ffd740", 9);
        }
        if (phantomArsenalTime <= 0)
        {
            foreach (var w in phantomWeapons) if (GodotObject.IsInstanceValid(w)) w.QueueFree();
            phantomWeapons.Clear();
        }
    }

    internal void SpawnPhantomArsenal(float duration = 9.0f)
    {
        foreach (var w in phantomWeapons) if (GodotObject.IsInstanceValid(w)) w.QueueFree();
        phantomWeapons.Clear();
        phantomArsenalTime = duration;
        phantomFireWait = .4f;
        string[] colors = ["ffce27", "ff1432", "19ff6e", "6ee7ff"];
        for (int i = 0; i < 4; i++)
        {
            var holder = Pivot(game, Chest);
            var mat = Glow(colors[i], 3.6f);
            var core = Glow("fff6dd", 4.8f);
            Tube(holder, mat, Y(-.45f), Y(1.02f), .026f, .002f, 4);
            Tube(holder, core, Y(-.12f), Y(.92f), .009f, .002f, 4);
            Tube(holder, mat, V(-.18f, -.10f, 0), V(.18f, -.10f, 0), .020f, .010f, 4);
            Tube(holder, mat, Y(-.52f), Y(-.40f), .028f, .014f, 6);
            phantomWeapons.Add(holder);
        }
        game.Fx.Burst(Chest, "ffd740", 4.5f);
        game.Sound.Play(Cue.Arc, 1.25f);
        game.Message("PHANTOM ARSENAL", 1.2f);
    }

    internal bool ReleaseAwakeningArt(Art id)
    {
        var fx = game.Fx;
        switch (id)
        {
            case Art.Thunderclap:
                var leapGoal = Warp.Destination(this, capsule, Position + Forward * 4.8f);
                fx.BoltStep(rig, Position, leapGoal);
                Position = leapGoal;
                blinkSafe = .19f;
                fx.Lightning(Chest - Forward * 1.4f, Chest + Forward * 1.8f, .058f);
                fx.Burst(Chest + Forward * .9f, "ffce27", 5.2f);
                Cut(3.1f, 34 * artPower, .1f, 44, true, 12);
                game.Sound.Play(Cue.Parry, 1.25f);
                Shake(.085f);
                return true;

            case Art.BloodMoon:
                fx.Burst(Chest, "ff1a2e", 7.2f);
                for (int i = -2; i <= 2; i++)
                    fx.PlayerWave(Chest, Forward.Rotated(Vector3.Up, i * .26f), "ff1a2e", 26 * artPower, 1.65f);
                game.Sound.Play(Cue.Arc, 1.35f);
                Shake(.07f);
                return true;

            case Art.PredatorPursuit:
                fx.Quake(Position + Forward * 1.1f);
                fx.ScorchMark(Position + Forward * 1.1f, "19ff6e", 1.7f);
                Cut(3.8f, 44 * artPower, -.15f, 36, true, 6);
                game.Sound.Play(Cue.Impact, 1.2f);
                Shake(.095f);
                return true;

            case Art.HeavenSplitter:
                fx.Lightning(Chest + Y(9), Position + Forward * 2.2f, .072f);
                fx.ScorchMark(Position + Forward * 2.2f, "ffce27", 2.4f);
                fx.Quake(Position + Forward * 2.2f);
                fx.PlayerWave(Chest, Forward, "ffce27", 38 * artPower, 1.9f);
                Cut(4.4f, 52 * artPower, .05f, 42, true, 8);
                game.Sound.Play(Cue.Thunder, 1.15f);
                Shake(.12f);
                return true;

            case Art.PhantomArsenal:
                SpawnPhantomArsenal(9.0f);
                return true;

            case Art.SpellCompression:
                SpellCompressed = true;
                fx.Burst(Chest, "89e8ff", 3.2f);
                game.Sound.Play(Cue.Arc, 1.1f);
                game.Message("SPELL COMPRESSED  •  Next Shot +55%", 1.1f);
                return true;

            case Art.AuraStepAir:
                AirStepReady = true;
                Velocity = new Vector3(Forward.X * 6, 10.6f, Forward.Z * 6);
                fx.AuraFoothold(Position - Y(.05f));
                game.Sound.Play(Cue.Blink, 1.0f);
                return true;

            case Art.CrimsonThunder:
                // Evolved Fusion: Crimson Aura Crescent + Golden Lightning Strike!
                fx.Burst(Chest, "ff2a40", 8.0f);
                fx.Lightning(Chest + Y(10), Position + Forward * 3.5f, .085f);
                fx.ScorchMark(Position + Forward * 3.5f, "ffd740", 2.9f);
                for (int i = -1; i <= 1; i++)
                {
                    var d = Forward.Rotated(Vector3.Up, i * .22f);
                    fx.PlayerWave(Chest, d, "ff1a2e", 42 * artPower, 2.1f);
                    fx.Lightning(Chest, Chest + d * 11f, .048f);
                }
                Cut(4.8f, 64 * artPower, -.2f, 54, true, 10);
                game.Sound.Play(Cue.Thunder, 1.35f);
                Shake(.145f);
                game.Message("EVOLUTION  /  CRIMSON THUNDER", 1.8f);
                return true;

            default:
                return false;
        }
    }
}
