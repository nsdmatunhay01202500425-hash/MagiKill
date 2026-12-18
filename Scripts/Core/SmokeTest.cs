// Run inside the actual physics world with --fixed-fps 60 -- --smoke-test.
public sealed class SmokeTest(GameRoot game)
{
    private PlayerController P => game.Player;
    private int frame, checks;
    private ulong drainUntil;
    private DestructibleStructure fire = null!, neighbor = null!;
    private Vector3 start;
    private void Check(bool result, string label)
    {
        if (!result) throw new InvalidOperationException($"frame {frame}: {label}");
        GD.Print($"PASS {++checks}: {label}");
    }
    private void Press(Key code) => P.Read(new InputEventKey { Keycode = code, Pressed = true });
    private void Click() => P.Read(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true });
    public void Step()
    {
        try { Run(); }
        catch (Exception e) { GD.PushError(e.ToString()); game.GetTree().Quit(1); }
    }
    private void Run()
    {
        // Fixed FPS advances simulation faster than the audio driver. Give the
        // mixer real frames to retire the stopped playback before quitting.
        if (drainUntil != 0)
        {
            if (Time.GetTicksMsec() >= drainUntil)
            {
                GD.Print($"SMOKE PASS: {checks} checks");
                game.GetTree().Quit();
            }
            return;
        }
        var knight = game.Enemies[0];
        var tree = game.Props.OfType<DestructibleTree>().First();
        var gun = P.Cylinder;
        switch (++frame)
        {
            case 4:
                Check(game.Props.OfType<DestructibleTree>().Count() == 14 && game.Enemies.Count == 3, "world population");
                Check(!gun.Select(Ammo.Healing) && !gun.Select(Ammo.SanctuaryBarrier), "incompatible spells rejected");
                Press(Key.Tab); break;
            case 6:
                Check(P.Target == knight, "lock on closest visible knight"); Press(Key.Tab); Press(Key.Space); break;
            case 7:
                Check(!P.Invincible && P.Stamina < 100, "roll startup and cost"); break;
            case 16:
                Check(P.Invincible, "roll invincibility"); P.Receive(knight); Check(P.Hp == 100, "roll evades strike"); break;
            case 38:
                Check(!P.Invincible, "roll recovery"); break;
            case 50:
                knight.Position = P.Position + Vector3.Forward * 1.9f; Press(Key.F); break;
            case 56:
                P.Receive(knight); Check(P.Hp == 100 && knight.Vulnerable, "parry into stagger"); Click(); break;
            case 85:
                Check(!knight.Alive, "critical riposte");
                P.Position = PlainsGenerator.Land(-4, 6.7f) + Y(.06f); break;
            case 106: Press(Key.E); Press(Key.C); Click(); break;
            case 132:
                Check(P.Aura.Body > 0 && P.Aura.Blade && !tree.Alive && game.Remains.Count > 0, "reinforced Aura cut detaches trunk");
                Press(Key.Key2); break;
            case 135:
                Check(P.Gunner && !P.Aura.Blade, "class switch clears infusion");
                P.Position = PlainsGenerator.Land(4, 9) + Y(.06f); start = P.Position; break;
            case 138: Press(Key.Q); break;
            case 139:
                Check(P.Position.Z > 5.3f && P.Position.Z < start.Z - 1 && P.Mana < 100, "blink stops before barricade");
                start = P.Position; Press(Key.Q); break;
            case 141:
                Check(P.Position.DistanceTo(start) < .2f, "blink cooldown");
                P.Position = PlainsGenerator.Land(0, 7) + Y(.1f); Click(); break;
            case 145:
                Check(gun.Index == 1 && gun.Slots[0] == null, "shot consumes a chamber");
                Press(Key.Key5); Press(Key.R); break;
            case 166:
                Press(Key.Key4); break;
            case 183:
                Check(gun.Slots[1] == Ammo.LightningCartridge && gun.Slots[2] == Ammo.FireballCartridge, "mixed reload"); Press(Key.R);
                var stone = game.Props.First(b => !b.Wooden);
                var above = game.Props.First(b => b.Supports.Contains(stone));
                stone.Damage(new(12, DamageType.Physical, stone.Position, Vector3.Forward));
                Check(stone.StructuralHP == 78, "stone takes chip damage");
                game.Fx.Shoot(stone.Position + Y(.05f) + Vector3.Back * 2, Vector3.Forward, game.Spells[Ammo.LightningCartridge]);
                Check(!stone.Alive, "lightning fractures stone");
                Check(above.Supports.All(b => !b.Alive), "lost support"); break;
            case 189:
                Check(!game.Props.First(b => !b.Wooden && b.Supports.Count > 0).Alive, "unsupported masonry falls");
                fire = game.Props.First(b => b.Wooden && b is not DestructibleTree && b.Position.X > 2 && b.Position.Z > 4 && b.Size.Y > 1);
                neighbor = game.Props.First(b => b != fire && b.Wooden && b.Position.DistanceTo(fire.Position) < .9f);
                fire.Damage(new(54, DamageType.Fire, fire.Position, Vector3.Forward)); break;
            case 212:
                Check(fire.Burning && !neighbor.Burning, "localized ignition"); break;
            case 245:
                start = P.Position; P.Blink(Vector3.Right);
                Check(Abs(Flat(P.Position - start).Length() - 10) < .1f, "open ground blink distance"); break;
            case 290:
                Check(neighbor.Burning, "flame spreads to adjacent timber");
                var other = game.Props.OfType<DestructibleTree>().Last();
                game.Fx.Shoot(other.Position + Vector3.Back * 4, Vector3.Forward, game.Spells[Ammo.FireballCartridge]); break;
            case 320:
                Check(game.Props.OfType<DestructibleTree>().Last().Burning, "projectile ignites target"); break;
            case 554:
                Check(!fire.Alive, "burning timber collapses");
                P.Position = PlainsGenerator.Land(0, 6) + Y(.06f);
                game.Enemies[1].Position = PlainsGenerator.Land(0, 4.1f) + Y(.06f);
                break;
            case 569:
                Check(game.Enemies[1].Mode == EnemyKnight.State.Windup, "knight telegraphs before striking");
                break;
            case 626:
                Check(P.Hp == 76, "unblocked melee strike deals damage once");
                foreach (var e in game.Enemies) e.Hurt(new(200, DamageType.Physical, e.Chest, Vector3.Right)); break;
            case 635:
                Check(game.Won, "victory after last knight falls");
                game.Sound.Shutdown();
                drainUntil = Time.GetTicksMsec() + 200;
                break;
        }
    }
}
