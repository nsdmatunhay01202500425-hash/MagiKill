// Optional CLI visual test. Capture representative frames without mouse input.
public sealed class EffectCheck(GameRoot game)
{
    private int frame;
    public void Step()
    {
        const float dt = 1f / 60;
        var p = game.Player; var fx = game.Fx; var v = game.Enemies[0]; var m = game.Enemies[1];

        void Press(Key k) => p.Read(new InputEventKey { Keycode = k, Pressed = true });
        void Click() => p.Read(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true });
        void Advance(int count) { for (int i = 0; i < count; i++) { p.Tick(dt); fx.Tick(dt); } }
        switch (++frame)
        {
            case 1:
                v.Position = PlainsGenerator.Land(-.4f, 2);
                m.Position = PlainsGenerator.Land(2, 3);
                Press(Key.Key2); Press(Key.Tab); p.Cylinder.Slots[0] = Ammo.LightningCartridge;
                Advance(19); Click(); Advance(5);
                break;
            case 2:
                Advance(24); Click(); Advance(9);
                fx.Flame(v.Chest, 1.2f);
                break;
            case 3:
                Advance(24); p.Blink(Vector3.Left); for (int j = 0; j < 5; j++) fx.Tick(dt);
                p.Camera.Position = p.Position + V(5f, 2.6f, 7.1f);
                p.Camera.LookAt(p.Chest + V(5f, 0, 0));
                break;
            case 4:
                p.Position = PlainsGenerator.Land(0, 9); v.Position = PlainsGenerator.Land(0, 6.45f);
                m.Position = PlainsGenerator.Land(1.73f, 5.7f);
                p.Target = null; Press(Key.Key1); Press(Key.C); Press(Key.E);
                Advance(31); Click(); Advance(16);
                m.Rig.Model.Play("HandSignCast", .46f);
                fx.Fists(m.Rig); var seal = fx.Sign(m.Chest + Vector3.Back * .8f, Vector3.Back); seal.Tick(.68f);
                fx.Parry(v.Chest + Vector3.Back * .6f, Vector3.Forward); fx.Tick(dt);
                break;
            case 5:
                v.Position = PlainsGenerator.Land(0, 9); v.Rotation = Y(Pi);
                m.Position = PlainsGenerator.Land(2, 9); m.Rotation = Y(Pi);
                p.Position = PlainsGenerator.Land(-2, 9); p.Rotation = Y(1.5f * Pi);
                p.Rig.Hero(.1f, 0, -1, 0, false, true, 0, 0, false, false, 0, 0);
                v.Rig.Model.Play("Attack1_HeavySlash", .55f);
                m.Rig.Model.Play("HandSignCast", .46f);
                p.Camera.Position = V(0, 1.48f, 13.5f); p.Camera.LookAt(V(0, 1.15f, 9));
                break;
            case 6:
                foreach (var e in game.Enemies) e.Hide();
                p.Hide();
                var rifle = game.Enemies[4]; rifle.Show();
                rifle.Position = PlainsGenerator.Land(0, 9); rifle.Rotation = Y(.5f * Pi);
                rifle.Begin("AimFire"); rifle.Rotation = Y(.5f * Pi);
                rifle.Rig.Model.Play("AimFire", .31f);
                var muzzle = rifle.Rig.At("MuzzleAnchor");
                fx.Flash(muzzle, "ffbc7f", 2, .14f);
                p.Camera.Position = V(0, 1.56f, 11.7f); p.Camera.LookAt(V(-.15f, 1.23f, 9));
                break;
            case 7:
                var queen = game.Enemies[2]; var beast = game.Enemies[3]; game.Enemies[4].Hide();
                queen.Show(); beast.Show(); queen.Position = PlainsGenerator.Land(-1.34f, 9); beast.Position = PlainsGenerator.Land(1.34f, 9);
                queen.Begin("CastBloodArrows"); beast.Begin("GreenAuraSurge");
                p.Position = PlainsGenerator.Land(0, 19);
                for (int i = 0; i < 51; i++) { if (i < 40) queen.Tick(dt); beast.Tick(dt); fx.Tick(dt); }
                p.Camera.Position = V(0, 1.43f, 12.99f); p.Camera.LookAt(V(0, 1.44f, 9)); break;
            case 8:
                game.Enemies[2].Hide(); game.Enemies[3].Hide();
                m.Show(); m.Position = PlainsGenerator.Land(0, 9); m.Begin("SummonSpearFromSpace");
                for (int i = 0; i < 56; i++) { m.Tick(dt); fx.Tick(dt); }
                p.Camera.Position = V(2, 1.52f, 11.85f); p.Camera.LookAt(V(0, 1.5f, 9)); break;
            default:
                game.Sound.Shutdown(); game.GetTree().Quit(); break;
        }
    }
}
