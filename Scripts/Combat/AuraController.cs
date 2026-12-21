public sealed class AuraController
{
    public float Energy { get; private set; } = 100;
    public bool Blade { get; private set; }
    public float Body { get; private set; }
    public bool Pay(float cost){if(Energy<cost)return false;Energy-=cost;return true;}
    public void Infuse() { if (Blade || Energy >= 10) Blade = !Blade; }
    public void Reinforce() { if (Body <= 0 && Energy >= 30) { Body = 7; Energy -= 30; } }
    internal void Refill()=>Energy=100;
    public void Clear() { Blade = false; Body = 0; }
    public void Tick(float dt)
    {
        Body = Max(0, Body - dt);
        Energy = Clamp(Energy + dt * (Blade ? -6 : Body > 0 ? 0 : 9), 0, 100);
        if (Energy == 0) Blade = false;
    }
}
