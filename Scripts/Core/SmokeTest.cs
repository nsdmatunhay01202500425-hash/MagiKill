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
                Check(game.Props.OfType<DestructibleTree>().Count() == 14 && game.Enemies.Count == 2, "world population");
                Check(!gun.Select(Ammo.Healing) && !gun.Select(Ammo.SanctuaryBarrier), "incompatible spells rejected");
                var rigs = new[] { P.Rig, knight.Rig, game.Enemies[1].Rig };
                for (int i = 0; i < rigs.Length; i++)
                {
                    var model = rigs[i].Model;
                    if (model == null && !OS.GetCmdlineUserArgs().Contains("--require-models"))
                    { GD.Print($"SKIP model {(Role)i} (procedural fallback)"); continue; }
                    Check(model != null && model.Textured && Abs(model.Floor) < .0001f &&
                        Abs(model.Top - CharacterModel.Height((Role)i)) < .001f && model.Parts.All(m => m.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off), $"{(Role)i} textures, scale, shadows and ground");
                }
                Check(!game.Enemies[1].Rig.Sword.Visible && !game.Enemies[1].Rig.Gun.Visible, "mage is unarmed");
                Check(P.Blinks.Charges == 3 && P.Blinks.Cost == 15, "three normal charges");
                game.Enemies[1].Position = PlainsGenerator.Land(-40, -20);
                Press(Key.Tab); break;
            case 6:
                Check(P.Target == knight, "lock on closest visible knight"); Press(Key.Tab); Press(Key.Space); break;
            case 7:
                Check(!P.Invincible && P.Stamina < 100, "roll startup and cost"); break;
            case 16:
                Check(P.Invincible, "roll invincibility"); P.Receive(knight); Check(P.Hp == 100, "roll evades strike"); break;
            case 38:
                Check(!P.Invincible, "roll recovery"); break;
            case 44:
                // Advance the knight independently through both strikes and an infusion.
                P.Position = PlainsGenerator.Land(0, 6);
                knight.Position = PlainsGenerator.Land(0, 4.2f);
                for (int i = 0; i < 230; i++) knight.Tick(1f / 60);
                Check(knight.Infused && knight.Damage > 24 && knight.Reach > 2.77f, "Varkhen channels faster, longer and stronger attacks");
                Check(knight.Strikes >= 2 && P.Hp == 52, "both deliberate melee hits register once");
                P.Hp = 100; break;
            case 64:
                knight.Position = P.Position + Vector3.Forward * 1.9f; Press(Key.F); break;
            case 70:
                P.Receive(knight); Check(P.Hp == 100 && knight.Vulnerable, "parry into stagger"); Click(); break;
            case 97:
                Check(!knight.Alive, "critical riposte");
                P.Position = PlainsGenerator.Land(-4, 6.7f) + Y(.06f); break;
            case 114: Press(Key.E); Press(Key.C); Click(); break;
            case 136:
                Check(P.Aura.Body > 0 && P.Aura.Blade && !tree.Alive && game.Remains.Count > 0, "reinforced Aura cut detaches trunk");
                Press(Key.Key2); break;
            case 137:
                Check(P.Gunner && !P.Aura.Blade, "class switch clears infusion");
                P.Position = PlainsGenerator.Land(4, 9) + Y(.06f); start = P.Position; break;
            case 138: Press(Key.Q); break;
            case 139:
                Check(P.Position.Z > 5.3f && P.Position.Z < start.Z - 1 && P.Mana < 100, "blink stops before barricade");
                start = P.Position; break;
            case 141:
                Check(P.Position.DistanceTo(start) < .2f, "blink has no repeated movement without a new press");
                P.Position = PlainsGenerator.Land(0, 7) + Y(.1f); Click(); break;
            case 145:
                Check(gun.Index == 1 && gun.Slots[0] == null, "shot consumes a chamber");
                Check(game.Fx.SpellCircles == 0, "lead fires without a seal");
                Press(Key.Key5); Press(Key.R); break;
            case 166:
                Press(Key.Key4); break;
            case 183:
                Check(gun.Slots[1] == Ammo.LightningCartridge && gun.Slots[2] == Ammo.FireballCartridge, "mixed reload"); Press(Key.R);
                var stone = game.Props.First(b => !b.Wooden);

                stone.Damage(new(12, DamageType.Physical, stone.Position, Vector3.Forward));
                Check(stone.StructuralHP == 78, "stone takes chip damage");
                game.Fx.Shoot(stone.Position + Y(.05f) + Vector3.Back * 2, Vector3.Forward, game.Spells[Ammo.LightningCartridge]);
                Check(stone.Alive && game.Fx.SpellCircles == 1 && game.Fx.SpellsLaunched == 0, "lightning waits for muzzle seal");
                break;
            case 189:
                var firstStone = game.Props.First(b => !b.Wooden);
                Check(!firstStone.Alive, "lightning fractures stone");
                Check(game.Fx.LastSealCenter.IsEqualApprox(game.Fx.LastShotCenter), "lightning crosses seal center");
                var aboveStone = game.Props.First(b => b.Supports.Contains(firstStone));
                Check(aboveStone.Supports.All(b => !b.Alive), "lost support"); break;
            case 191:
                Check(!game.Props.First(b => !b.Wooden && b.Supports.Count > 0).Alive, "unsupported masonry falls");
                fire = game.Props.First(b => b.Wooden && b is not DestructibleTree && b.Position.X > 2 && b.Position.Z > 4 && b.Size.Y > 1);
                neighbor = game.Props.First(b => b != fire && b.Wooden && b.Position.DistanceTo(fire.Position) < .9f);
                fire.Damage(new(54, DamageType.Fire, fire.Position, Vector3.Forward)); break;
            case 212:
                Check(fire.Burning && !neighbor.Burning, "localized ignition"); break;
            case 300:
                P.Position = PlainsGenerator.Land(-8, 18); P.Mana = 100;
                Check(P.Blinks.Charges == 3, "charge recovered after 2.5 seconds");
                break;
            case 302:
                start = P.Position; P.Blink(Vector3.Right);
                Check(Abs(Flat(P.Position - start).Length() - 10) < .1f, "open ground blink distance"); break;
            case 304:
                Check(P.Blinks.Charges == 2 && P.Mana < 86, "15 MP first charge");
                P.Blink(Vector3.Left); break;
            case 311:
                Check(P.Blinks.Charges == 1, "queued input crosses 0.12 second buffer");
                break;
            case 319:
                P.Blink(Vector3.Right);
                Check(P.Blinks.Charges == 0 && P.Blinks.Cost == 25, "three charges spent, overcast enabled");
                break;
            case 328:
                float mana = P.Mana; P.Blink(Vector3.Left);
                Check(IsEqualApprox(mana - P.Mana, 25) && P.Blinks.Cost == 35, "first overcast adds ten");
                break;
            case 338:
                start = P.Position; P.Blink(Vector3.Left);
                Check(P.ManaFlash > 0 && P.Position.IsEqualApprox(start), "insufficient mana fizzles without movement");
                P.Mana = 100; P.Blink(Vector3.Right);
                Check(P.Blinks.Cost == 45 && P.Mana == 65, "second overcast has no hard cap");
                break;
            case 431:
                Check(P.Blinks.Cost == 25 && P.Blinks.Overcasts == 0, "pause resets overcast surcharge");
                break;
            case 455:
                Check(P.Blinks.Charges == 1, "first pip recharges independently"); break;
            case 464:
                Check(P.Blinks.Charges == 2, "second pip recharges independently"); break;
            case 473:
                Check(P.Blinks.Charges == 3, "third pip recharges independently"); break;
            case 480:
                Check(neighbor.Burning, "flame spreads to adjacent timber");
                var other = game.Props.OfType<DestructibleTree>().Last();
                game.Fx.Shoot(other.Position + Vector3.Back * 4, Vector3.Forward, game.Spells[Ammo.FireballCartridge]); break;
            case 483:
                Check(game.Fx.SpellCircles == 2 && game.Fx.SpellsLaunched == 1, "fireball seal precedes projectile"); break;
            case 510:
                Check(game.Props.OfType<DestructibleTree>().Last().Burning, "projectile ignites target"); break;
            case 554:
                Check(!fire.Alive, "burning timber collapses");
                P.Position = PlainsGenerator.Land(0, 7); P.Hp = 100;
                game.Enemies[1].Position = PlainsGenerator.Land(0, -1); break;
            case 628:
                Check(game.Enemies[1].Mode == EnemyKnight.State.Casting, "two hand windup before casting");
                break;
            case 681:
                Check(game.Fx.MageShots > 0 && game.Fx.LastSealCenter.IsEqualApprox(game.Fx.LastShotCenter), "wandless bolt and centered fireball"); break;
            case 828:
                P.Hp = 100; break;
            case 896:
                P.Hp = 100; break;
            case 912:
                Check(game.Enemies[1].Strikes >= 3, "punch, palm and kick combo");
                P.Hp = 100; break;
            case 1030:
                Check(game.Enemies[1].Warps > 0, "Revenant flanks during combat");
                Check(game.Fx.LiveParticles > 0 && game.Fx.LiveParticles <= 1500, "batched particle budget");
                foreach (var e in game.Enemies) e.Hurt(new(200, DamageType.Physical, e.Chest, Vector3.Right)); break;
            case 1040:
                Check(game.Won, "victory after both sentries fall");
                game.Sound.Shutdown();
                drainUntil = Time.GetTicksMsec() + 200;
                break;
        }
    }
}
