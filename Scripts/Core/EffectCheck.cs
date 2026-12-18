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
                m.Rig.Pose(dt, 0, -1, false, false, false, 0, 0, 0, 0, 1);
                fx.Fists(m.Rig); var seal = fx.Sign(m.Chest + Vector3.Back * .8f, Vector3.Back); seal.Tick(.68f);
                fx.Parry(v.Chest + Vector3.Back * .6f, Vector3.Forward); fx.Tick(dt);
                break;
            case 5:
                v.Position = PlainsGenerator.Land(0, 9); v.Rotation = Y(Pi);
                m.Position = PlainsGenerator.Land(2, 9); m.Rotation = Y(Pi);
                p.Position = PlainsGenerator.Land(-2, 9); p.Rotation = Y(1.5f * Pi);
                p.Rig.Pose(dt, 0, -1, false, false, true, 0, 0);
                v.Rig.Pose(dt, 0, .52f, false, false, false, 0, 0);
                m.Rig.Pose(dt, 0, -1, false, false, false, 0, 0, 0, 0, 1);
                p.Camera.Position = V(0, 1.48f, 13.5f); p.Camera.LookAt(V(0, 1.15f, 9));
                break;
            default:
                game.Sound.Shutdown(); game.GetTree().Quit(); break;
        }
    }
}
