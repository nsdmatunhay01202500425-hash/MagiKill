public sealed class ParrySystem
{
    public float Remaining { get; private set; }
    public bool Open => Remaining >= .36f && Remaining <= .56f;
    public void Raise() => Remaining = .64f;
    public void Reset() => Remaining = 0;
    public void Tick(float dt) => Remaining = Max(0, Remaining - dt);
    public bool Deflect(GameRoot game, EnemyKnight enemy)
    {
        if (!Open) return false;
        Reset(); enemy.Stagger(2.15f);
        game.Freeze(.07f);
        game.Fx.Parry(game.Player.Chest + game.Player.Forward * .64f, game.Player.Forward);
        game.Sound.Play(Cue.Parry);
        game.Message("PARRY    /    LMB  •  Riposte", 1.5f);
        return true;
    }
}
