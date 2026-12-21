public partial class PlayerController
{
    public const float MaxHp = 100;
    private readonly Queue<(double time, float damage)> wounds = [];
    private double clock;
    public float PoiseDamage { get; private set; }
    public float Broken { get; private set; }
    public EnemyKnight? Grappler { get; private set; }
    public readonly char[] Prompts = new char[10];
    public readonly bool[] Matches = new bool[10];
    public char CurrentPrompt => Grappler != null && Answered < Prompts.Length ? Prompts[Answered] : ' ';
    public int Answered { get; private set; }
    public int Correct { get; private set; }
    public float TimeLeft { get; private set; }
    private bool biteClaimed;
    public bool CanBeBitten => Broken > 0 && Grappler == null && Hp > 0 && !biteClaimed;
    private void RegisterDamage(float damage)
    {
        if (Broken > 0 || damage <= 0 || Hp <= 0) return;
        wounds.Enqueue((clock, damage)); PoiseDamage += damage;
        if (PoiseDamage < MaxHp * .10f) return;
        wounds.Clear(); PoiseDamage = 0; BreakPosture(1);
    }
    private void BreakPosture(float duration)
    {
        Broken=duration; biteClaimed=false; attack=0; queued=false;
        pendingWarp = null; roll = blinkPose = shot = 0;
        ClearGuardMotion(); Parry.Reset(); travel = default;
        rig.Model.Play("PoiseBreak", 0, 1, true);
    }
    internal void ResetEncounter()
    {
        kickWindow=airWindow=evadeCounter=0;recovered=false;
        ReleaseBite(true); PutAway(); AwakeningReset(); ClearGuardMotion(); nextLeft=true; kickFree=false;guardSlide=recoilWeight=counterTime=comboTime=0; chainHeat=0; heavyBuffer=false; Parry.Reset(); guardHeld=right=left=queued=false;
        attack=roll=blinkSafe=quiet=0; Posture=100; Broken = PoiseDamage = stun = 0; wounds.Clear();
    }
    public bool ClaimBite()
    {
        if (!CanBeBitten) return false;
        biteClaimed = true; return true;
    }
    public bool Catch(EnemyKnight soldier)
    {
        if (Broken <= 0 || !biteClaimed || Grappler != null || !soldier.Alive || Hp <= 0) return false;
        Grappler = soldier; TimeLeft = 6; Correct = Answered = 0;
        Broken = stun = 0; Rotation = Y(Heading(soldier.Position - Position));
        for (int i = 0; i < Prompts.Length; i++) Prompts[i] = "WASD"[game.Rng.RandiRange(0,3)];
        return true;
    }
    private void Answer(Key key)
    {
        if (key is not (Key.W or Key.A or Key.S or Key.D)) return;
        if(Mounted)
        {
            if(Responded)return;
            Responded=true; Matches[Answered]=(char)key==CurrentPrompt;
            if(Matches[Answered]) response=key;
            return;
        }
        Matches[Answered] = (char)key == Prompts[Answered];
        if (Matches[Answered++]) Correct++;
        if (Correct == 8 || Answered == Prompts.Length) ReleaseBite(Correct >= 8);
    }
    internal void ReleaseBite(bool escaped)
    {
        if(Mounted) { FreeMount(false);return; }
        var soldier = Grappler;
        if (soldier == null) return;
        Grappler = null; TimeLeft = 0;
        if (soldier.Alive && soldier.Action == "BiteHold") soldier.Stagger(escaped ? 1.5f : .55f);
        if (!escaped) ArcaneDamage(MaxHp * .05f, Position - soldier.Position);
        game.Message(escaped ? "Broke free" : "Bitten   −5% HP", 1);
    }
    private bool TickPoise(float dt)
    {
        clock += dt;
        if(Mounted) { MountedTick(dt); return true; }
        while (wounds.TryPeek(out var hit) && clock - hit.time > 2.000001)
            PoiseDamage = Max(0, PoiseDamage - wounds.Dequeue().damage);
        if (Grappler != null)
        {
            if (!Grappler.Alive || Grappler.Action != "BiteHold") ReleaseBite(true);
            else if ((TimeLeft -= dt) <= .0001f) ReleaseBite(false);
        }
        if (Broken <= 0 && Grappler == null) return false;
        keys.Clear(); left = right = lockPressed = false;
        Aiming = false; View(dt);
        Velocity = Y(IsOnFloor() && Velocity.Y<=0 ? -.45f : Velocity.Y - 23 * dt); MoveAndSlide();
        rig.Sword.Hide(); rig.Gun.Hide();
        rig.Model.Play(Grappler != null ? "BraceBite" : "PoiseBreak", dt);
        rig.MotionRig.Finish(dt);
        Broken = Max(0, Broken - dt);
        if (Broken < .0001f) Broken = 0;
        return true;
    }
}
