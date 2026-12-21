public partial class PlayerController
{
    // Isolate resources between scripted checks and film takes. Never used by the live session.
    internal void Rehearse()
    {
        if(game.ActiveSession)throw new InvalidOperationException();
        ReleaseCatch();EndArt();ResetEncounter();PutAway();Switch(false);Velocity=default;
        Mana=Hp=Stamina=100;Aura.Clear();Aura.Tick(20);Array.Clear(Book.Rest);
        lastWound=counterTime=.42f;FlightTime=Exhaustion=Boost=WardTime=snared=held=changePose=shot=0;
        knocked=default;Cylinder=new(game.Spells);embedded=null;keys.Clear();airborne=0;juggle=false;
    }
}
public sealed partial class SmokeTest
{
    private IEnumerable<int> ExileChecks(GameRoot game)
    {
        EnemyKnight Spawn(Role role)
        {
            var e=new EnemyKnight();e.Spawn(game,PlainsGenerator.Land(-6,24),role);return e;
        }
        void InputKey(Key key)=>game._Input(new InputEventKey{Keycode=key,Pressed=true});
        P.Rehearse();
        InputKey(Key.J);InputKey(Key.Right);InputKey(Key.F);
        Check(P.Book.Open && P.Book.Slots[0]==Art.Burst && game.GetTree().Paused,"journal binds on pause");
        InputKey(Key.Escape);Check(!P.Book.Open && !game.GetTree().Paused,"journal returns to field");
        var rig=new Inspector(game);
        foreach(var k in new[]{Key.H,Key.Right,Key.Space,Key.Comma,Key.R,Key.Period,Key.Down,Key.Down,Key.Down,Key.Down,Key.Down,Key.Down,Key.Down})
        {rig.InputEvent(new InputEventKey{Keycode=k,Pressed=true});rig.Tick(Dt);}
        rig.Close();Check(P.Camera.Current,"inspector clip, hand focus, time step and eight actors restore field");
        yield return 0;
        foreach(var (role,actions) in EnemyKnight.Legends)
        {
            var e=Spawn(role);var ally=role==Role.Demon?Spawn(Role.Soldier):null;
            if(ally!=null)Park(ally);
            foreach(string action in actions)
            {
                Stage(e,2.45f);P.Rehearse();P.Target=e;e.Velocity=default;
                yield return 0;
                e.Begin(action);
                float duration=e.Rig.Model.Length(action);
                bool played=false;
                for(int f=0;f<CeilToInt(60*duration)+2 && e.Action==action;f++)
                {
                    P.Hp=100;P.Tick(Dt);Actor(e,1);
                    played|=e.Rig.Model.Clip==action;
                }
                Check(played && e.Position.IsFinite() && e.Action!=action,role+" completes "+action);
                if(action is "Frenzy" or "OathWrath")Check(e.Raging,"rage activated");
                if(action=="BoneArmor")Check(e.Armor>0,"bone armor active");
                if(action=="Possess")Check(ally!.Possessed>0,"soldier possessed");
                if(action=="Sacrifice")Check(!ally!.Alive,"sacrifice consumes one soldier");
                if(action=="Recall")Check(e.SpearArt?.Visible==true,"Primal Spear returned to Scourger");
                yield return 0;
            }
            e.Hurt(new(2000,DamageType.Physical,e.Chest,Vector3.Right));Park(e);
        }
        PlayerFrames(190);
        foreach(var set in ArtBook.All.Where(a=>a.Stolen).GroupBy(a=>a.Teacher!.Value))
        {
            var teacher=Spawn(set.Key);P.Rehearse();Stage(teacher,4);P.Target=teacher;yield return 0;
            foreach(var a in set)
            {
                int i=(int)a.Id;P.Book.Seen[i]=0;P.Book.Understood[i]=false;
                P.Book.Tick(3);var move=a.Sources.Split(' ')[0];
                P.Book.Observe(teacher,move,game);P.Book.Learn(game,teacher);
                bool locked=!P.Book.Ready(a.Id);P.Book.Observe(teacher,move,game);
                Check(locked && P.Book.Ready(a.Id),"two observations and read unlock "+a.Title);
            }
            teacher.Hurt(new(2000,DamageType.Physical,teacher.Chest,Vector3.Right));Park(teacher);
        }
        var target=Spawn(Role.Varkhen);
        foreach(var a in ArtBook.All)
        {
            if(target.Hp<165){target.Hurt(new(2000,DamageType.Physical,target.Chest,Vector3.Right));Park(target);target=Spawn(Role.Varkhen);}
            Stage(target,2);P.Rehearse();P.Target=target;target.Stagger(3);yield return 0;
            if(a.Id==Art.Fusion)P.Cylinder.Spend();
            if(a.Id==Art.Scavenge)target.Strain(100);
            if(a.Id==Art.Intercept)Fx.HostileBolt(P.Chest+Vector3.Right*8,P.Chest);
            bool cast=P.BeginArt(a.Id);string why=game.Toast;
            bool sampled=false;
            for(int j=0;j<185 && P.CastingArt;j++){PlayerFrames(1);sampled|=P.Rig.Model.Clip==a.Clip;}
            Check(cast && sampled && !P.CastingArt && P.Book.Rest[(int)a.Id]<a.Rest && P.Position.IsFinite(),
                a.Title+" cast and recovery"+(cast?"":" "+why));
            if(a.Stolen)Check(P.Book.Practice[(int)a.Id]==1,"earned practice on "+a.Id);
            if(a.Id==Art.Ward)Check(P.Repel(-P.Forward) && !P.Repel(P.Forward),"ward faces incoming attacks only");
            if(a.Id is Art.Fan or Art.Execution)Check(P.Cylinder.Slots.All(v=>v==null),"six rounds spent");
            if(a.Id==Art.Flight)Check(P.InFlight,"flight active");
            if(a.Id==Art.Drive)Check(P.Boost>0,"overdrive active");
            if(a.Id==Art.Shoulder)Check(target.Posture<100,"shoulder impact strains posture");
            yield return 0;
        }
        P.Rehearse();
        foreach(var art in new[]{Art.Crescent,Art.Flash,Art.Primal})for(int j=0;j<4;j++)P.Book.Used(art,game);
        var b=P.Book;b.Page=3;b.Row=0;b.Edit(Key.Enter);
        Check(b.Links.ContainsKey(Art.Crescent) && b.Mastered==3,"three mastered arts and first fusion");
        KeyDown(Key.T);PlayerFrames(1);KeyDown(Key.X);PlayerFrames(2);
        Check(P.Dual && P.Cylinder.Index==1 && P.Rig.Gun.Visible,"left-hand shot with sword equipped");
        P.Hp=28;KeyDown(Key.U);PlayerFrames(3);Check(P.Awakening>7.8f,"awakening at low life");
        PlayerFrames(485);KeyDown(Key.U);PlayerFrames(1);Check(P.Awakening==0,"awakening expires and locks until restart");
    }
}
