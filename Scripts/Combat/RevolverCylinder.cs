public sealed class RevolverCylinder(SpellRegistry spells)
{
    public readonly Ammo?[] Slots = [Ammo.StandardBullet, Ammo.FireballCartridge, Ammo.LightningCartridge, Ammo.StandardBullet, Ammo.FireballCartridge, Ammo.LightningCartridge];
    public int Index { get; private set; }
    public Ammo Selected { get; private set; }
    public Ammo? Next => Slots[Index];
    public float Angle { get; private set; }
    private float target;
    public bool Select(Ammo id)
    {
        if (!spells[id].RevolverCompatible) return false;
        Selected = id; return true;
    }
    public bool Loading { get; private set; }
    private float delay;
    private int filled;
    public void Reload() { Loading = true; delay = .28f; filled = 0; }
    public void Cancel() => Loading = false;
    public bool Tick(float dt)
    {
        Angle = MoveToward(Angle, target, dt * 10);
        if (!Loading || (delay -= dt) > 0) return false;
        Slots[(Index + filled) % 6] = Selected;
        delay = .24f;
        if (++filled == 6) Cancel();
        return true;
    }
    public void Spend()
    {
        Slots[Index] = null; Index = (Index + 1) % 6; target -= Tau / 6; Cancel();
    }
}
