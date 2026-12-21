public sealed partial class SmokeTest
{
    private IEnumerable<int> ArenaChecks(GameRoot game)
    {
        foreach(var e in game.Enemies)Park(e);
        var v=game.Enemies[0];
        var s=game.Enemies.First(e=>e.Kind==Role.Soldier);
        P.Rehearse();Stage(v,1.96f);P.Target=v;
        yield return 0;
        v.Begin("Attack1_HeavySlash");Actor(v,23);
        float hp=v.Hp;
        Click();
        for(int i=0;i<12 && P.Clashes==0;i++){P.Tick(Dt);Actor(v,1);}
        Check(P.Clashes==1 && v.Vulnerable && P.Hp==100 && v.Hp==hp && v.Posture<100,"synchronous weapon clash spares both fighters and staggers");
        KeyDown(Key.K);PlayerFrames(1);
        Check(P.Casting?.Id==Art.Kick,"kick during clash recoil");
        PlayerFrames(40);Park(v);P.Rehearse();
        Stage(s,1.84f);P.Target=s;s.Begin("Parry");yield return 0;
        KeyDown(Key.K);PlayerFrames(21);
        Check(s.Vulnerable && s.Posture<30,"kick breaks a guarding soldier");
        Click();PlayerFrames(19);
        Check(P.Casting?.Id==Art.Reverse,"kick chains into a reverse grip cut");
        PlayerFrames(8);
        Check(P.Rig.Sword.GlobalPosition.DistanceTo(P.Rig.At("WeaponSocket_R"))<.002f,"reverse grip stays seated on right palm");
        P.Rehearse();Park(s);Stage(v,2.1f);P.Target=v;yield return 0;
        KeyDown(Key.Space);PlayerFrames(7);P.Receive(v,30);
        Check(P.PerfectSteps==1 && P.Hp==100,"early invulnerable roll earns perfect step");
        Click();PlayerFrames(33);Check(P.Rig.Model.Clip=="StepThrust","dodge buffers a counter thrust");
        P.Rehearse();Stage(v,5);yield return 0;
        P.ArcaneDamage(12);P.LaunchUp();PlayerFrames(8);
        Check(P.Broken>0 && P.Velocity.Y>0,"launch carries the stagger into the air");
        KeyDown(Key.Space);PlayerFrames(1);
        Check(P.Broken==0 && P.Rig.Model.Clip=="KickFree" && P.Stamina<100,"air recovery exits stun with stamina cost");
        PlayerFrames(51);Check(P.IsOnFloor(),"aerial recovery lands");
        P.Rehearse();P.EnablePractice();
        var wall=new DestructibleStructure();
        Stage(v,1.93f);v.Stagger(2);
        wall.Build(game,v.Chest+P.Forward*.82f,V(2,2,.32f),false,0);
        yield return 0;
        float before=wall.StructuralHP;
        v.ShoveAway(P.Forward,12);Actor(v,8);
        Check(wall.StructuralHP<before,$"shove damages a real wall section on impact, HP {wall.StructuralHP} at {wall.Position} vs {v.Position}");
        game.Props.Remove(wall);wall.CollisionLayer=0;wall.QueueFree();Park(v);yield return 0;
        var stones=new Waystones(game);float initial=P.Cost(ArtBook.All[0]);
        foreach(var d in new[]{(-13,9),(16,-11),(-25,-24)})
        {
            P.Position=PlainsGenerator.Land(d.Item1,d.Item2);
            stones.Tick(Dt,true);stones.Tick(Dt,true);
        }
        game.Road=stones;
        Check(stones.Count==3 && P.Cost(ArtBook.All[0])<initial,"three unique waystones reduce street costs");
        game.Road=null;Stage(v,2);
        for(int i=0;i<34;i++)Fx.Scar(P.Position,.73f);
        Check(Fx.ScarCount==32,"oldest terrain mark retired at limit");
        yield return 0;
        foreach(var r in new[]{Role.Varkhen,Role.Revenant,Role.Scourger,Role.Crimson,Role.Soldier,Role.Marksman,Role.Demon})
        {
            var actor=new EnemyKnight();actor.Spawn(game,PlainsGenerator.Land(-6,20),r);Stage(actor,r==Role.Marksman?12:4);
            yield return 0;
            for(int k=0;k<3;k++)actor.Observe(Habit.Gun);
            Actor(actor,1);
            Check(actor.Readout!="Watching",r+" reacts to repeated gunfire");
            Park(actor);
        }
    }
}
// Drive the live setup screen and its scene transitions, including passive
// single-attack drills. Only enabled with --arena --arena-test.
internal sealed class ArenaTour(GameRoot game)
{
    private static int index;
    private int frame;
    private readonly Role[] order=[Role.Varkhen,Role.Revenant,Role.Scourger,Role.Crimson,Role.Demon,Role.Soldier,Role.Marksman];
    private void KeyPress(Key key)=>game._Input(new InputEventKey{Keycode=key,Pressed=true});
    private static void Require(bool ok,string label){if(!ok)throw new InvalidOperationException(label);}
    public bool Step()
    {
        try
        {
            var a=game.Arena!;
            if(++frame==1)
            {
                Require(game.Enemies.Count==1 && a.Rival.Kind==order[index],"single opponent");
                if(index==0)
                {
                    Require(a.Menu && game.GetTree().Paused,"setup on launch");
                    KeyPress(Key.Enter);KeyPress(Key.F2);
                    KeyPress(Key.F9);Require(a.Free && !game.Player.Camera.Current,"free camera");
                    KeyPress(Key.F9);Require(game.Player.Camera.Current,"follow camera");
                    KeyPress(Key.F10);Require(Engine.TimeScale==.5,"slow motion");
                    for(int i=0;i<3;i++)KeyPress(Key.F10);
                    game.Player.Blinks.Spend();game.Player.Book.Rest[0]=3;game.Player.Mana=0;
                    KeyPress(Key.F4);Require(game.Player.Mana==100 && game.Player.Blinks.Charges==3 && game.Player.Book.Rest[0]==0,"cooldown reset");
                    KeyPress(Key.F3);Require(!a.Inspect,"toggle overlay");KeyPress(Key.F3);
                    KeyPress(Key.F6);
                    for(int k=0;k<4;k++)KeyPress(Key.Down);
                    KeyPress(Key.Left);KeyPress(Key.Escape);
                    Require(game.Player.Mortal && game.Player.Practice,"mortality independent of journal");
                    KeyPress(Key.F6);KeyPress(Key.Right);KeyPress(Key.Escape);
                }
                Require(!a.Menu && a.Idle,"passive mode");
                GD.Print("ARENA READY ",a.Rival.Title);
            }
            if(frame==12)
            {
                Require(a.Rival.Action=="","passive actor stayed idle");
                KeyPress(Key.F7);
            }
            if(frame==15)Require(a.Rival.Action==a.Move,"manual replay "+a.Move);
            if(frame==22)
            {
                GD.Print("ARENA PASS | ",a.Rival.Title," / ",a.Move);
                if(++index>=order.Length)
                {
                    game.Sound.Shutdown();game.GetTree().Quit();return true;
                }
                KeyPress(Key.F6);a.Row=0;KeyPress(Key.Right);KeyPress(Key.Enter);
                return true;
            }
        }
        catch(Exception ex){GD.PushError(ex.ToString());game.GetTree().Quit(1);return true;}
        return false;
    }
}
