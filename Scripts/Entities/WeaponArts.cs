public partial class EnemyKnight
{
    internal Node3D? SlamBlade=>greatsword;
    private Node3D[]? fan;
    private Node3D? lastSpear;
    private Vector3 previousEdge;
    private Transform3D buriedPose;
    private bool hasEdge, landed, thrustNext;
    private float darkAura, fetchClock;
    public float SpearTime { get; private set; }
    internal Node3D? TenthSpear => lastSpear;
    internal int GroundSlams { get; private set; }
    private readonly ArcaneSeal?[] gates=new ArcaneSeal?[10];
    public float GodTime {get; private set;}
    private float arcWait;
    private int angleIndex;
    internal const float GoldenReady=2.48f, GoldenCatch=GoldenReady+1f, GoldenThrow=3.99f;
    private const float ShaftGrip=1.69f;
    internal int DrawnSpears => fan?.Count(n=>n!=null && n.GlobalBasis.Y.Normalized().Dot(Front)>.999f) ?? 0;
    internal Node3D? GoldenDraw=>fan?[9];
    internal Node3D? DrawnAt(int index)=>fan?[index];
    internal Vector3 GoldGrip=>GoldenDraw is { } shaft ? shaft.ToGlobal(Y(-ShaftGrip)) : default;
    internal Transform3D Palm=>Rig.Model.Bones.GlobalTransform*Rig.Model.Bones.GetBoneGlobalPose(Rig.Model.Bones.FindBone("Hand_R"));
    internal bool RearGates(int first)=>Enumerable.Range(first,3).All(i=>gates[i] is { } gate &&
        (gate.Center-Position).Dot(Front)<-1 && gate.Normal.Dot(Front)>.999f);
    private void Rain(float before)
    {
        if(fan==null)return;
        var across=Front.Cross(Vector3.Up);
        for(int i=0;i<10;i++)
        {
            bool gold=i==9;
            float release=gold?GoldenThrow:.73f+.64f*(i/3);
            float age=Elapsed-(gold?GoldenReady-.46f:release-.69f+(i%3)*.046f);
            if(age<0 || before>=release)continue;
            if(gates[i]==null)
            {
                // The back of the shaft stays on the seal as its point clears the ring.
                int lane=i%3-1;
                float height=3.55f+.18f*(i/3)-.63f*Abs(lane);
                var p=gold ? Position-Front*1.48f+across*.73f+Y(1.23f)
                    : Position-Front*2.52f+across*lane*2.04f+Y(height);
                gates[i]=game.Fx.SkyGate(p,Front,gold);
            }
            if(age<.17f)continue;
            var origin=gates[i]!.Center;
            var spear=fan[i]??=game.Fx.RainSpear(origin,gold);
            float length=Max(.01f,SmoothStep(.17f,.46f,age));
            spear.Basis=SpearModels.Horizontal(Front);
            spear.Scale=V(1,length,1);
            spear.Position=origin+Front*(SpearModels.Length*length);
            if(!gold || Elapsed<GoldenCatch)continue;
            // Grip a point along the shaft, then carry that same point through the cast.
            var hand=Palm;
            float close=SmoothStep(GoldenCatch,GoldenCatch+.048f,Elapsed);
            var aim=(Hero.Position-Front*.78f-hand.Origin).Normalized();
            var wind=Front.Rotated(across,.22f).Rotated(Vector3.Up,.13f);
            var axis=Front.Slerp(wind,SmoothStep(GoldenCatch,3.74f,Elapsed))
                .Slerp(aim,SmoothStep(3.76f,GoldenThrow,Elapsed)).Normalized();
            var grip=GoldGrip.Lerp(hand.Origin,close);
            spear.Basis=SpearModels.Horizontal(axis);
            spear.Position=grip+axis*ShaftGrip;
            if(before<GoldenCatch) { game.Fx.Sparks(hand.Origin,"ffd740",14);game.Sound.Play(Cue.Click); }
            if(Elapsed>3.78f)game.Fx.Lightning(hand.Origin,spear.Position);
        }
        for(int wave=0;wave<4;wave++)
        {
            float release=wave==3?GoldenThrow:.73f+.64f*wave;
            if(before>=release || Elapsed<release)continue;
            game.Fx.RainVolley(this,fan,Hero.Position,Front,wave);
            if(wave==3)
            {
                GodTime=6; angleIndex=0; arcWait=0;
                Rig.Halo.LightColor=new("ffd740"); Rig.Halo.OmniRange=4.6f;
                game.Fx.GoldenStep(Rig,Position);
            }
        }
    }
    private void ThunderStep()
    {
        float[] angles=[1.45f,-1.32f,2.38f,-.68f,-2.32f,.91f];
        for(int j=0;j<angles.Length;j++)
        {
            var goal=Hero.Position+Hero.Forward.Rotated(Vector3.Up,angles[angleIndex++%angles.Length])*2.26f;
            var end=Warp.Destination(this,capsule,goal);
            if(end.DistanceTo(goal)>.44f || end.DistanceTo(Position)<.87f)continue;
            game.Fx.GoldenStep(Rig,end); Position=end;Warps++; hasEdge=false;
            Begin("GoldThrust");return;
        }
        game.Fx.GoldenStep(Rig,Position); Begin("GoldThrust");
    }
    internal static bool CanNightBlink(float roll,bool lightning=false) => roll < (lightning?.15f:.20f);
    private void ReleaseFan()
    {
        if (fan == null) return;
        foreach (var n in fan) n?.QueueFree();
        foreach(var gate in gates)gate?.Cancel();
        Array.Clear(gates);
        fan=null;
    }
    private void DismissSpear()
    {
        lastSpear?.QueueFree(); lastSpear=null;
        SpearTime=0; hasEdge=false;
    }
    internal void PlantSpear(Node3D shaft)
    {
        DismissSpear(); lastSpear=shaft; fetchClock=0;
        game.Fx.Rune(shaft.Position+Y(.18f),Vector3.Up,1.66f,.45f,"ffd740");
        if (GodTime<=0 || Marked) return;
        var away=Flat(Position-Hero.Position).Normalized();
        foreach(float angle in new[]{0f,1.24f,-1.24f,Pi})
        {
            var goal=shaft.Position+away.Rotated(Vector3.Up,angle)*.83f;
            var ground=DamageSystem.Ray(this,goal+Y(4),goal-Y(4),DamageSystem.Soil);
            if(ground.Body==null)continue;
            var end=ground.Point+Y(.045f);
            var query=new PhysicsShapeQueryParameters3D {
                Shape=capsule, CollisionMask=22, Exclude=[GetRid()],
                Transform=new(Basis.Identity,end+Y(capsule.Height*.5f))
            };
            if(GetWorld3D().DirectSpaceState.IntersectShape(query,1).Count>0)continue;
            game.Fx.GoldenStep(Rig,end); Position=end; Warps++;
            Begin("SpearPickup"); Rotation=Y(Heading(shaft.Position-Position));break;
        }
    }
    internal bool NightBlink(Vector3 direction,float roll)
    {
        if (!CanNightBlink(roll)) return false;
        var side=Flat(direction).Normalized().Cross(Vector3.Up);
        float sign=Warps%2==0?1:-1;
        foreach (var axis in new[]{side*sign,-side*sign})
        {
            var target=Warp.Destination(this,capsule,Position+axis*3.15f+Front*.32f);
            if (Abs((target-Position).Dot(side))<1.58f) continue;
            game.Fx.NightBlink(Rig,Position,target);
            Position=target; Velocity=default; alerted=true; Warps++; darkAura=.74f;
            Begin("UmbralBlink"); lastTip=Rig.Tip;
            return true;
        }
        return false;
    }
    private Vector3 FetchSpear()
    {
        var delta=Flat(lastSpear!.Position-Position);
        if (delta.Length()<1.14f && DamageSystem.Ray(this,Chest,lastSpear.Position+Y(.85f),2).Body==null)
        {
            Begin("SpearPickup"); Rotation=Y(Heading(delta)); return default;
        }
        var approach=delta.Normalized();
        // Probe with the whole capsule so other knights and the player can be
        // rounded without the knight continually running into their shoulders.
        var query=new PhysicsShapeQueryParameters3D
        {
            Shape=capsule, CollisionMask=DamageSystem.Scenery|DamageSystem.Knight|DamageSystem.Hero,
            Transform=new(Basis.Identity,Position+Y(capsule.Height*.5f)), Exclude=[GetRid()]
        };
        var physics=GetWorld3D().DirectSpaceState;
        float best=-1;
        foreach(float angle in new[]{0f,.65f,1.14f,1.65f,-.65f,-1.14f,-1.65f})
        {
            var axis=delta.Normalized().Rotated(Vector3.Up,angle);
            query.Motion=axis*Min(1.45f,delta.Length()-.83f);
            var score=physics.CastMotion(query)[0]-.18f*Abs(angle);
            if(score>best) { approach=axis; best=score; }
            if(score>.999f)break;
        }
        Rotation=Y(Heading(approach));
        return approach*Min(6.65f,delta.Length()*5);
    }
    private Vector3 ArmedPlan(float distance,Vector3 dir,bool clear)
    {
        if (recovery>0) return default;
        if(GodTime>.4f && SpearTime>0) { ThunderStep(); return default; }
        if(SpatialMode && clear)
        {
            if(distance>8.5f)return dir*6.35f;
            string art=distance>4.1f ? "SpearRush" : (lanceBeat++%5) switch {
                0=>"SpearOrbit",1=>"SpearVault",2=>"SpearFlurry",3=>"SpearRush",_=>"SpearTrinity"
            };
            if(SpearTime>=Rig.Model.Length(art)/1.38f)Begin(art);
            else return dir.Cross(Vector3.Up)*1.65f;
            return default;
        }
        if (!clear || distance>3.64f) return (clear?dir:dir.Rotated(Vector3.Up,1.1f))*5.6f;
        if (BladeTime>=1.55f) Begin("SwordTrinity");
        else if (SpearTime>=1.55f)
        {
            Begin(thrustNext?"SpearFlurry":"SpearTrinity"); thrustNext=!thrustNext;
        }
        else if (BladeTime>.68f) Begin("AstralCleave");
        return default;
    }
    private void PlaceWeapon()
    {
        bool blade=greatsword!=null;
        if (!blade && (lastSpear==null || SpearTime<=0)) { hasEdge=false; return; }
        var sk=Rig.Model.Bones;
        var grip=sk.GlobalTransform*sk.GetBoneGlobalPose(sk.FindBone("Hand_R"));
        var basis=grip.Basis.Orthonormalized();
        bool keyed=Action is "SpearRush" or "SpearOrbit" or "SpearVault" or "SwordTrinity" or "ForgeGreatsword" or "SpearTrinity" or "SpearFlurry" or "SpearPickup" or "GoldThrust" or "CatchLeft" or "CatchRight";
        if(!keyed)
        {
            float tilt=Action=="AstralCleave" ? Lerp(.46f,-2.03f,SmoothStep(.32f,.64f,Elapsed)) : blade ? -.55f:-.92f;
            basis=GlobalBasis*Basis.FromEuler(V(tilt,0,-.23f));
        }
        // Pull the point out by the grip, then turn the shaft around the wrist.
        // The planted point and palm coincide on the first pickup frame.
        float reach=blade?2.92f:2.18f;
        if (!blade && Action=="SpearPickup")
        {
            var level=GlobalBasis*Basis.FromEuler(V(-Pi/2,0,0));
            float extract=SmoothStep(.28f,.42f,Elapsed);
            float roll=SmoothStep(.42f,.61f,Elapsed);
            var from=buriedPose.Basis.GetRotationQuaternion().Normalized();
            var horizontal=level.GetRotationQuaternion().Normalized();
            var held=basis.GetRotationQuaternion().Normalized();
            basis=new Basis(from.Slerp(horizontal,extract).Normalized().Slerp(held,roll).Normalized());
            var startGrip=buriedPose.Origin-buriedPose.Basis.Y*.96f;
            grip.Origin=startGrip.Lerp(grip.Origin,extract);
            reach=Lerp(.96f,2.18f,roll);
        }
        if(!blade && Action is "SpearOrbit" or "SpearTrinity" or "SpearRush" or "SpearFlurry")
            Rig.MotionRig.WardHand(grip.Origin+basis.Y*(.33f+.12f*Sin(Elapsed*9)),.78f);
        var edge=grip.Origin+basis.Y*reach;
        if(blade)
        {
            greatsword!.GlobalTransform=new Transform3D(basis,grip.Origin);
            if(Action=="ForgeGreatsword" && Elapsed<.92f)
            {
                // The hilt emerges first. The blade clears the gate as the arm pulls back.
                float pull=SmoothStep(.395f,.91f,Elapsed);
                greatsword.Scale=V(.68f+.32f*pull,.048f+.952f*pull,.68f+.32f*pull);
                var mouth=grip.Origin+basis.Y*(.19f+2.77f*pull);
                portal?.Face(mouth,basis.Y);
                game.Fx.Sparks(mouth,"ffae19",2);
            }
        }
        else lastSpear!.GlobalTransform=new Transform3D(basis,edge);
        if(hasEdge && (keyed || Action=="AstralCleave") && (Action!="ForgeGreatsword" || Elapsed>1.16f))
            game.Fx.Slash(previousEdge,edge,grip.Origin,true,blade?"ffae19":GodTime>0?"ffd740":"ffe997");
        previousEdge=edge; hasEdge=true;
    }
    private void LandSword()
    {
        if (Action!="ForgeGreatsword" || landed || Elapsed<1.39f || !IsOnFloor())return;
        landed=true; GroundSlams++;
        Vector3 center=Position+Front*1.48f;
        var ground=DamageSystem.Ray(this,center+Y(1.7f),center-Y(3),1);
        if(ground.Body!=null) center=ground.Point;
        game.Fx.LandingWave(center);
        Strikes++; Mode=State.Strike;
        if(Flat(Hero.Position-center).Length()<4.8f && Clear) Hero.Receive(this,24,false);
        foreach(var prop in game.Props)
            if(prop.Alive && prop.Closest(center).DistanceTo(center)<3.8f)
                prop.Damage(new(112,DamageType.Physical,center,(prop.Position-center).Normalized()));
    }
    private void ArmamentEvents(string move,float before)
    {
        bool At(float at)=>before<at && Elapsed>=at;
        switch(move)
        {
            case "RainingSpears": Rain(before); break;
            case "SpearPickup":
                if(At(.28f) && lastSpear!=null && Flat(lastSpear.Position-Position).Length()<1.45f)
                {
                    buriedPose=lastSpear.GlobalTransform;
                    SpearTime=GodTime>0?GodTime:5; thrustNext=false; hasEdge=false;
                    game.Fx.Sparks(Rig.RightFist,"ffd740",26);
                }
                break;
            case "ForgeGreatsword":
                if(At(.395f))
                {
                    greatsword=RelicBlades.Demon(game);
                    portal=game.Fx.Rune(Rig.RightFist,Vector3.Up,2.1f,.57f,"ffae19");
                    hasEdge=false;
                }
                if(At(.91f)) { BladeTime=5; game.Fx.Sparks(Rig.RightFist,"ffae19",28); }
                break;
            case "SwordTrinity":
            case "SpearTrinity":
                bool sword=move=="SwordTrinity";
                if((sword?BladeTime:SpearTime)<=0)break;
                if(At(.46f)||At(.95f)||At(1.48f))
                {
                    bool thrust=Elapsed>=1.48f;
                    Hit(thrust?4.4f:3.95f,thrust?18:sword?13:10,Rig.RightFist+Front*1.65f);
                }
                break;
            case "SpearFlurry":
                for(int i=0;i<7 && Action==move && SpearTime>0;i++)
                    if(At(i<6?.22f+.185f*i:1.43f))
                    {
                        var point=Rig.RightFist+Front*2.06f;
                        game.Fx.Line(Rig.RightFist,point,"ffe997",.043f,.093f);
                        Hit(i==6?4.45f:3.75f,i==6?13:4,point,light:i<6);
                    }
                break;
            case "Attack5_Eclipse":
                if(At(.55f)||At(1.07f)||At(1.86f))
                {
                    bool final=Elapsed>=1.86f;
                    Hit(final?3.92f:3.48f,final?22:13,Rig.Tip,final);
                    game.Fx.Sparks(Rig.Tip,final?"ffbf4d":"a965ff",final?30:15);
                    if(final)game.Fx.Burst(Position+Y(.16f),"bd65ff",5.9f);
                }
                break;
        }
    }
}
