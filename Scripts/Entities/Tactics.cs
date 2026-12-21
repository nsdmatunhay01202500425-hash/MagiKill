internal enum Habit { Slash, Guard, Gun, Roll, Blink, Art }
public partial class PlayerController
{
    private void ShowMove(Habit what)
    {
        foreach(var foe in game.Enemies)foe.Observe(what);
    }
    internal Vector3 Forecast(float delay)
    {
        var path=Flat(GetRealVelocity())*delay;
        return Chest+path.LimitLength(1.6f);
    }
}
public partial class EnemyKnight
{
    private readonly Queue<(Habit type,float time)> history=[];
    private float think,strafe,strafeSide=1,closing;
    internal string Readout="Watching";
    internal void Observe(Habit what)
    {
        if(!Alive || ToHero.Length()>24 || Front.Dot(ToHero.Normalized())<-.1f || !Clear)return;
        if(history.Count==5)history.Dequeue();
        history.Enqueue((what,pursuit));
    }
    private bool Repeats(Habit habit)=>history.Count(h=>h.type==habit && pursuit-h.time<=5.5f)>=3;
    internal Vector3 LeadAim(float delay)=>Hero.Forecast(delay);
    private Vector3? Adapt(float d,Vector3 dir,bool clear)
    {
        if(!clear || Hero.Grappler!=null || ArmedSequence || Muted>0 || summonDue)return null;
        var side=dir.Cross(Vector3.Up)*strafeSide;
        if(strafe>0 && d>2.6f)
        {
            float pace=Kind switch{Role.Scourger=>Infused?10.2f:6.6f,Role.Marksman=>3.55f,_=>4.3f};
            return side*pace+dir*Clamp((d-(Kind==Role.Scourger?3.4f:14))*.8f,-2.2f,3.5f);
        }
        if(recovery>0 || think>0)return null;
        bool shoot=Repeats(Habit.Gun),attack=Repeats(Habit.Slash),guard=Repeats(Habit.Guard),escape=Repeats(Habit.Roll)||Repeats(Habit.Blink);
        bool away=Flat(Hero.GetRealVelocity()).Dot(dir)>1.3f;
        string move="";
        switch(Kind)
        {
            case Role.Varkhen:
                if(d is >3.25f and <9 && (away||shoot||escape))move=d>5?"VaultBreaker":"Attack4_ThrustLunge";
                else if(guard && d<3.1f)move="ExecutionGrip";
                else if(attack && d<3.5f)move="ScarletSeven";
                break;
            case Role.Revenant:
                if((shoot||escape) && d<10)move="TeleportPunch";
                else if(guard && d<4)move="EnhancedMagicPunch";
                else if(attack && d<3.2f)move="FlyingKnee";
                else if(Repeats(Habit.Art) && d<15)move="Judgement";
                break;
            case Role.Scourger:
                if(d is >3 and <10)
                {
                    if(Hero.Forward.Dot(-dir)<.2f || shoot)move="DashStaff";
                    else if(game.Rng.Randf()<.52f)
                    {
                        strafeSide=Hero.Forward.Cross(Vector3.Up).Dot(dir)>0?1:-1;
                        strafe=.58f;think=2.2f;Readout="Circling";return dir.Cross(Vector3.Up)*strafeSide*6;
                    }
                }
                break;
            case Role.Demon:
                if(Hp<MaxHp*.6f && game.Enemies.Any(e=>e.Minion && e.Alive))move="Sacrifice";
                else if((shoot||guard)&&d<24)move="Grasp";
                break;
            case Role.Marksman:
                if(d>7 && (shoot || Shots>0 && Shots%2==0))
                {
                    strafe=.94f;strafeSide*=-1;think=4;Readout="Relocating";return -side*3.55f;
                }
                break;
            case Role.Crimson:
                if(shoot && !Shielded)move="CrimsonWard";
                else if((attack || away) && d<16)move="WindSlice";
                break;
            case Role.Soldier:
                if(d<5 && (away||shoot||Hp<MaxHp*.4f))move=d<2.5f?"SwiftArts":"Attack2_LungingCleave";
                break;
        }
        if(move=="")return null;
        think=Kind==Role.Demon?9:4.2f;
        Readout=shoot?"Closing on gunfire":guard?"Pressuring guard":escape||away?"Pursuing":"Countering";
        Begin(move);return Vector3.Zero;
    }
    private void Think(float dt)
    {
        think-=dt;strafe-=dt;
        if(think<=0)Readout="Watching";
        bool rush=Kind==Role.Varkhen && ToHero.Length()>3 && Flat(Hero.GetRealVelocity()).Dot(ToHero.Normalized())>1;
        closing=MoveToward(closing,rush?1:0,dt*3);
    }
}
