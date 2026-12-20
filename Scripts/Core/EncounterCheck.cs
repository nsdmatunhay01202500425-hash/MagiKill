// --wave-test uses the normal game loop and simulates only lethal hits.
public sealed class EncounterCheck(GameRoot game)
{
    private static readonly Role[] order=[Role.Varkhen,Role.Revenant,Role.Crimson,Role.Scourger,Role.Demon];
    private int frame,completed,idle,drain;
    private static void Require(bool ok,string label)
    {
        if(!ok)throw new InvalidOperationException(label);
    }
    internal void Step()
    {
        try
        {
            if(drain>0)
            {
                if(++drain>35)game.GetTree().Quit();
                return;
            }
            var fights=game.Fights!;
            Require(++frame<800 && game.Player.Hp>0,"stalled or player died");
            var live=game.Enemies.Where(e=>e.Alive).ToArray();
            foreach(var other in game.GetChildren().OfType<EnemyKnight>().Except(game.Enemies))
                Require(!other.Visible && other.CollisionLayer==0 && other.CollisionMask==0 && other.Hp==other.MaxHp && other.Action=="","inactive enemy leaked into play");
            if(game.Won)
            {
                Require(completed==5 && live.Length==0 && game.Enemies.Count==10,"early victory");
                GD.Print("WAVES PASS | four duels, one army, ten defeated, victory");
                game.Sound.Shutdown();drain=1;return;
            }
            if(live.Length==0)
            {
                Require(fights.Wait>0 && game.Player.Target==null,"missing transition");
                idle++;return;
            }
            Require(completed<order.Length && fights.Number==completed+1 && live[0].Kind==order[completed],"wrong encounter");
            Require(live.All(e=>e.Visible && e.CollisionLayer==4 && e.CollisionMask==23),"spawn visibility or collision");
            if(completed>0)Require(idle>=119 && idle<=122,"unexpected transition duration");
            if(completed<4)Require(live.Length==1,"overlapping solo fights");
            else
            {
                Require(live.Length==6 && live.Count(e=>e.Kind==Role.Soldier)==4 && live.Count(e=>e.Kind==Role.Marksman)==1,"wrong army");
                foreach(var e in live)
                    Require(live.All(o=>o==e || Flat(o.Position-e.Position).Length()>2),"stacked reinforcements");
                live[0].Hurt(new(3000,DamageType.Physical,live[0].Chest,Vector3.Right));
                fights.Tick(3);
                Require(!game.Won && fights.Wait==0,"surviving undead must keep combat active");
            }
            GD.Print($"WAVE {fights.Number}: {live[0].Title}, {live.Length} active, {idle} transition frames");
            foreach(var e in live)e.Hurt(new(3000,DamageType.Physical,e.Chest,Vector3.Right));
            game.Player.Target=live[0];
            completed++;idle=0;
            if(completed==2)
            {
                game.Player.Position=PlainsGenerator.Land(55,55)+Y(.05f);
                game.Player.Velocity=default;
            }
        }
        catch(Exception ex){GD.PushError(ex.ToString());game.GetTree().Quit(1);}
    }
}
