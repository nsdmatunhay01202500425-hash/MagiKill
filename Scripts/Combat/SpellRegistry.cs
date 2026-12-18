public enum Ammo { StandardBullet, FireballCartridge, LightningCartridge, Healing, SanctuaryBarrier }
public readonly record struct Spell(string Name, bool RevolverCompatible, DamageType Type, float Power, float Mana, Color Color);
public sealed class SpellRegistry
{
    private readonly ConfigFile data = new();
    private readonly Dictionary<Ammo, Spell> spells;
    public float Weapon(string key) => data.GetValue("weapons", key).AsSingle();
    public float Cost(string key) => data.GetValue("spells", key + "_cost").AsSingle();
    public Spell this[Ammo id] => spells[id];
    public SpellRegistry()
    {
        if (data.Load("res://balance.cfg") != Error.Ok) throw new InvalidOperationException("Cannot read balance.cfg");
        spells = new()
        {
            [Ammo.StandardBullet] = new("Lead", true, DamageType.Physical, Weapon("bullet"), 0, new("dec28c")),
            [Ammo.FireballCartridge] = new("Fireball", true, DamageType.Fire, Weapon("fireball"), Cost("fire"), new("ff7435")),
            [Ammo.LightningCartridge] = new("Lightning", true, DamageType.Lightning, Weapon("lightning"), Cost("lightning"), new("85cfff")),
            [Ammo.Healing] = new("Healing", false, DamageType.Physical, 0, 0, Colors.White),
            [Ammo.SanctuaryBarrier] = new("Sanctuary", false, DamageType.Physical, 0, 0, Colors.White)
        };
    }
}
