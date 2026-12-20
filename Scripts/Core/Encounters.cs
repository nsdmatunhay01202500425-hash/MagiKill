// Load once during startup. Only released opponents participate in targeting,
// damage, physics, AI and resurrection. Dead actors finish their animations.
public sealed class Encounters
{
    private readonly GameRoot game;
    private readonly EnemyKnight[][] groups;
    private float wait;
    private int current;
    internal int Number=>current+1;
    internal int Count=>groups.Length;
    internal int Total=>groups.Sum(g=>g.Length);
    internal float Wait=>wait;
    internal string Next=>current+1<Count?groups[current+1][0].Title:"";

    internal Encounters(GameRoot game)
    {
        this.game=game;
        var roster=game.Enemies;
        EnemyKnight One(Role kind)=>roster.Single(e=>e.Kind==kind);
        groups=[
            [One(Role.Varkhen)], [One(Role.Revenant)], [One(Role.Crimson)], [One(Role.Scourger)],
            [One(Role.Demon),..roster.Where(e=>e.Minion)]
        ];
        foreach(var e in groups.Skip(1).SelectMany(group=>group))
        {
            e.Hide();
            e.CollisionLayer=e.CollisionMask=0;
            roster.Remove(e);
        }
    }

    internal void Tick(float dt)
    {
        if(game.Won || game.Player.Hp<=0 || game.Enemies.Any(e=>e.Alive))return;
        if(current==Count-1)
        {
            game.Won=true;
            game.Message("THE WATCH HAS FALLEN",4);
            return;
        }
        if(wait==0)
        {
            wait=2;
            game.Player.Target=null;
            return;
        }
        wait-=dt;
        if(wait>0)return;
        wait=0;
        var group=groups[++current];
        var player=game.Player;
        var ahead=Flat(-player.Camera.GlobalBasis.Z).Normalized();
        if(ahead.IsZeroApprox())ahead=player.Forward;
        var positions=new List<Vector3>();
        for(int i=0;i<group.Length;i++)
        {
            var enemy=group[i];
            float range=enemy.Kind switch {Role.Demon=>19,Role.Marksman=>16,Role.Crimson=>12,_=>10};
            float offset=i switch {1=>.29f,2=>-.55f,3=>-.21f,4=>.12f,5=>.48f,_=>0};
            var at=FindSpace(enemy,player,ahead.Rotated(Vector3.Up,offset),range,positions);
            positions.Add(at);
            enemy.EnterFight(at);
            game.Enemies.Add(enemy);
            game.Fx.Rune(at+Y(.04f),Vector3.Up,2.3f,.72f,VfxManager.Element(enemy.Kind));
        }
        game.Message(group[0].Title,1.35f);
    }

    private Vector3 FindSpace(EnemyKnight e,PlayerController player,Vector3 ahead,float range,List<Vector3> taken)
    {
        // Search outward from the camera heading, including when backed into a corner.
        float height=e.Kind==Role.Crimson?7:CharacterModel.Height(e.Kind);
        var query=new PhysicsShapeQueryParameters3D{
            Shape=new CapsuleShape3D{Radius=.78f,Height=height},
            CollisionMask=DamageSystem.Scenery|DamageSystem.Knight|DamageSystem.Debris|DamageSystem.Hero
        };
        var space=game.GetWorld3D().DirectSpaceState;
        Vector3? fallback=null;
        foreach(float distance in new[]{range,range*.76f,range+3,7f,14f})
        for(int k=0;k<32;k++)
        {
            int side=(k+1)/2*(k%2==0?1:-1);
            var point=player.Position+ahead.Rotated(Vector3.Up,side*Tau/32)*distance;
            if(Abs(point.X)>57 || Abs(point.Z)>57)continue;
            var ground=PlainsGenerator.Land(point.X,point.Z)+Y(.06f);
            if(taken.Any(p=>Flat(ground-p).LengthSquared()<6.25f))continue;
            query.Transform=new(Basis.Identity,ground+Y(height*.5f));
            if(space.IntersectShape(query,1).Count!=0)continue;
            fallback??=ground;
            if(DamageSystem.Ray(game,player.Chest,ground+Y(1.2f),DamageSystem.Scenery).Body==null)return ground;
        }
        return fallback??e.Position;
    }
}

public partial class EnemyKnight
{
    internal void EnterFight(Vector3 position)
    {
        Position=position;Rotation=Y(Heading(ToHero));
        Velocity=default;CollisionLayer=DamageSystem.Knight;CollisionMask=23;
        alerted=true;Show();
        if(Kind==Role.Scourger)StaffPose();
    }
}
