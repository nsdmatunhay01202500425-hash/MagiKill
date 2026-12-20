public partial class PlayerController
{
    private float framing, shoulder = .64f, boom = 3.18f, cameraRoll;
    private readonly PhysicsShapeQueryParameters3D boomQuery = new()
    {
        Shape = new SphereShape3D { Radius = .17f }, CollisionMask = 3, Margin = .018f
    };

    private void View(float dt)
    {
        float Ease(float rate) => 1 - Exp(-dt * rate);
        float wide = 0, distance = 0, height = 0;
        if (Target is { } foe)
        {
            var delta = foe.Chest - Chest;
            if (!foe.Alive || delta.Length() > 32 || DamageSystem.Ray(this, Chest, foe.Chest, 2).Body != null)
                Target = null;
            else
            {
                distance = Flat(delta).Length();
                height = CharacterModel.Height(foe.Kind) - 1.78f;
                wide = foe.Action switch
                {
                    "Cataclysm" or "WolfPursuit" or "PredatorVault" or "BloodMoon" or "HeavenPiercer" or "SkyReaver" or "VaultBreaker" or "SpearVault" or "RainingSpears" or "ForgeGreatsword" or "SkyTackle" or "Plunge Attack" => 1,
                    "CrimsonWave" or "Attack3_OverheadSlam" or "Attack3_WhirlwindCleave" => .72f,
                    _ => foe.GodTime > 0 ? .67f : 0
                };
                if (distance > .08f)
                    yaw = LerpAngle(yaw, Heading(delta), Ease(15+12*wide));
                pitch = Lerp(pitch, Clamp(Atan2(delta.Y-.85f, distance+2.5f),-.44f,.42f), Ease(12));
            }
        }
        if(InFlight || Casting?.Id==Art.Slam || airborne>0)wide=1;
        framing = Lerp(framing,wide,Ease(wide>framing?9:4));
        var pivot = Chest + Y(.27f+.25f*framing);
        var orbit = Basis.FromEuler(V(pitch,yaw,0));
        float desired = Aiming ? 1.94f : Gunner ? 3.04f : Target==null ? 3.12f :
            2.69f + .55f*height + .57f*SmoothStep(3,12,distance) + 1.48f*framing;
        boom = Lerp(boom,desired,Ease(11));
        shoulder = Lerp(shoulder,Gunner ? Aiming ? .78f : 1.08f : Target==null ? .48f : 1.29f-.42f*SmoothStep(3,10,distance), Ease(12));
        var end = pivot + orbit.X*shoulder + orbit.Z*boom;
        var wanted = Camera.Position.Lerp(end,Ease(Target?.GodTime>0 ? 29 : 19));
        // Sweep the near plane as a volume. Retraction is immediate, extension is damped.
        boomQuery.Transform = new Transform3D(Basis.Identity,pivot);
        boomQuery.Motion = wanted-pivot;
        var safe = GetWorld3D().DirectSpaceState.CastMotion(boomQuery);
        Camera.Position = pivot + boomQuery.Motion * (safe.Length>0 ? safe[0] : 1);
        Camera.Fov = Lerp(Camera.Fov,(Aiming ? 43 : Gunner ? 61 : 56+8*framing)+punch,Ease(14));
        punch = MoveToward(punch,0,dt*79);
        if (Target is {} mark)
        {
            var focus = Chest.Lerp(mark.Chest,.58f) + Y(.47f*framing-.11f)+orbit.X*.18f;
            if (Gunner) focus=mark.Chest+Y(.12f);
            if (Flat(focus-Camera.Position).Length()>.01f)
                orbit=Basis.LookingAt(focus-Camera.Position,Vector3.Up);
        }
        Camera.Basis = orbit * new Basis(Vector3.Back,cameraRoll);
        cameraRoll *= Exp(-dt*14);
    }
}
