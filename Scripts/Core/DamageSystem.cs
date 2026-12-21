global using Godot;
global using System;
global using System.Collections.Generic;
global using System.Linq;
global using static Godot.Mathf;
global using static Kit;

public enum DamageType { Physical, AuraSlash, Fire, Lightning }
public enum MaterialType { Stone, Wood }
public readonly record struct Hit(float Damage, DamageType Type, Vector3 Point, Vector3 Direction);
public interface IDestructible
{
    float StructuralHP { get; }
    MaterialType MaterialType { get; }
    float Flammability { get; }
    void Damage(Hit hit);
}
public static class DamageSystem
{
    public const uint Soil = 1, Scenery = 2, Knight = 4, Debris = 8, Hero = 16;
    public static (Node3D? Body, Vector3 Point) Ray(Node3D source, Vector3 from, Vector3 to, uint mask = 7)
    {
        var result = source.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(from, to, mask));
        return result.Count == 0 ? (null, to) : (result["collider"].As<Node3D>(), result["position"].AsVector3());
    }
    public static void Apply(Node3D? body, Hit h)
    {
        if (body is IDestructible prop) prop.Damage(h);
        if (body is EnemyKnight e) e.PlayerHit(h,projectile:true);
    }
    public static void Blast(GameRoot g, Vector3 p, float power,float radius=4,bool final=false,Node3D? direct=null)
    {
        foreach (var b in g.Props)
        {
            float d = b.Closest(p).DistanceTo(p);
            if (b.Alive && d < 3.6f) b.Damage(new(power * (b.Wooden ? 1 : 1.48f) * (1 - d / 4.5f), DamageType.Fire, p, (b.Position - p + Vector3.Up * .35f).Normalized()));
        }
        foreach (var e in g.Enemies)
        {
            var delta = e.Chest - p;
            if (delta.Length()>=radius)continue;
            var hit=new Hit(e==direct?power:power*(1-delta.Length()/(radius+1)),DamageType.Fire,p,delta.Normalized());
            if(final)e.Hurt(hit);else e.PlayerHit(hit,projectile:true);
        }
        g.Fx.Scar(p,final?2.17f:1.29f);g.Fx.Explosion(p);
    }
}
