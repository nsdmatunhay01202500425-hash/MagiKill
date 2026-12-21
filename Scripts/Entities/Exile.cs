public partial class PlayerController
{
    public readonly ArtBook Book=new();
    internal Technique? Casting;
    internal float Awakening, FlightTime, WardTime, Exhaustion, Boost, Compression;
    internal bool Dual;
    internal int Enchanted;
    private float elapsedArt,artLength,artPower,lastWound,changePose,swapWindow,bindTime,wallWait;
    private bool awakened,catchUsed;
    private EnemyKnight? quarry,embedded;
    private Vector3 path,fromArt,markPoint;
    private Node3D? summoned,wardShell,holster,stowed;
    private Art? follow;
    internal bool Protected=>WardTime>0;
    internal bool CastingArt=>Casting!=null;
    internal bool InFlight=>FlightTime>0;
    internal bool CanDual=>Book.Mastered>=1;
    private EnemyKnight? Focus(float range=29)
    {
        bool Clear(EnemyKnight e)=>e.Alive && e.Chest.DistanceTo(Chest)<range && DamageSystem.Ray(this,Chest,e.Chest,2).Body==null;
        if(Target!=null && Clear(Target))return Target;
        return game.Enemies.Where(e=>Clear(e) && Forward.Dot(Flat(e.Chest-Chest).Normalized())>-.1f).MinBy(e=>e.Position.DistanceSquaredTo(Position));
    }
    private Vector3 Aim=>quarry is {Alive:true}?quarry.Chest:markPoint;
    private bool Reject(string why){game.Message(why);game.Sound.Play(Cue.Fizzle,.37f);return false;}
    internal bool BeginArt(Art id)
    {
        var a=ArtBook.All[(int)id];
        if(Casting!=null || roll>0 || stun>0 || Broken>0 || Grappler!=null || Hp<=0)return false;
        if(id==Art.Flight && InFlight){FlightTime=.38f;return true;}
        if(!Book.Ready(id))return Reject("Study this art first    /    J");
        if(Book.Rest[(int)id]>0)return Reject("Recovering");
        if(id==Art.Detonate && embedded!=null)
        {
            DamageSystem.Blast(game,embedded.Chest,74);
            embedded=null;return true;
        }
        if(id==Art.Desperate && lastWound<=0)return Reject("Counter just after taking damage");
        if(id==Art.Reversal && counterTime<=0)return Reject("Deflect first");
        if(id==Art.Intercept && !game.Fx.Interception(Chest,false))return Reject("No incoming spell in range");
        if(a.Round && Cylinder.Next==null)return Reject("Reload the revolver");
        var next=Cylinder.Slots[(Cylinder.Index+1)%6];
        if(id==Art.Fusion && !((Cylinder.Next==Ammo.FireballCartridge && next==Ammo.LightningCartridge) ||
            (Cylinder.Next==Ammo.LightningCartridge && next==Ammo.FireballCartridge)))return Reject("Requires adjacent fire and lightning rounds");
        if(id==Art.Execution && Cylinder.Slots.Any(s=>s==null))return Reject("Fill all six chambers");
        quarry=Focus();
        if(id==Art.Scavenge)
        {
            quarry=game.Enemies.FirstOrDefault(e=>e.Marked && Position.DistanceTo(e.Position)<3.35f && DamageSystem.Ray(this,Chest,e.Chest,2).Body==null);
            if(quarry==null)return Reject("Expose a nearby target first");
        }
        if((id is Art.Rupture or Art.Detonate or Art.Silence) && quarry==null)return Reject("Face a target");
        int cost=Cost(a);
        if(attack>0 && !hit)return Reject("Finish the opening stroke");
        if(id<Art.Burst){if(!Spend(cost))return false;}
        else if(id<=Art.Drive){if(!Aura.Pay(cost))return Reject("Insufficient aura");}
        else if(Mana<cost)return Reject("Insufficient mana");else Mana-=cost;
        if(id==Art.Scavenge){quarry!.CommitExecution();FinishShot(quarry);}
        if(a.Round && !Dual)Switch(true);else if(!a.Round && Gunner && id!=Art.Enchant)Switch(false);
        Cylinder.Cancel();guardHeld=queued=right=left=false;ClearGuardMotion();Parry.Reset();
        attack=comboTime=changePose=0;Casting=a;catchUsed=false;elapsedArt=0;follow=null;
        float finesse=a.Stolen?Book.Practice[(int)id]/5f:1;
        artPower=(.72f+.28f*finesse)*(Awakening>0?1.45f:1);
        artLength=rig.Model.Length(a.Clip)*(1.24f-.24f*finesse)/(Awakening>0?1.33f:Boost>0?1.21f:1);
        if(id==Art.Compression)artLength=.45f;
        if(id==Art.Fan)artLength=.83f;
        if(id==Art.Chain)artLength=.63f;
        Book.Rest[(int)id]=a.Rest;bindTime=id==Art.Catch?.27f:0;
        if(quarry!=null)Rotation=Y(Heading(quarry.Position-Position));
        ShowMove(a.Round?Habit.Gun:Habit.Art);path=Forward;fromArt=Position;markPoint=quarry?.Chest??Chest+Forward*18;
        if(id==Art.Step)path=Facing(yaw);
        rig.Model.Play(a.Clip,0,1,true);
        game.Sound.Play(a.Round?Cue.Click:id<Art.Burst?Cue.Swing:Cue.Arc);
        if(id==Art.Spatial || id==Art.Primal)
        {
            game.Fx.Rift(rig.At("WeaponSocket_R"),Forward);
            if(id==Art.Primal)summoned=Primal.Make(rig.Root);
            else {summoned=Pivot(rig.Root,default);game.Fx.Weapons.Instance(summoned,false).Position=Y(2.18f);}
        }
        if(id==Art.Scavenge && quarry!=null)
        {
            var weapon=quarry.BorrowedWeapon();
            if(weapon!=null)
            {
                summoned=Pivot(rig.Root,default);
                var copy=Add(summoned,(Node3D)weapon.Duplicate(0));
                copy.Transform=quarry.WeaponToGrip(weapon);copy.Show();
                quarry.Lend(weapon,.82f);
            }
        }
        return true;
    }
    public int Cost(Technique a)=>RoundToInt(a.Cost*(a.Id<Art.Burst && game.Road?.Count==3?.8f:1)*(a.Stolen?1.3f-.06f*Book.Practice[(int)a.Id]:1)*(Awakening>0?.48f:1));
    private void EndArt()
    {
        Casting=null;bindTime=0;follow=null;summoned?.QueueFree();summoned=null;
    }
    internal bool CatchBlade(EnemyKnight e)
    {
        if(bindTime<=0 || catchUsed || e.Chest.DistanceTo(Chest)>4.35f)return false;
        catchUsed=true;game.Fx.Parry(e.ClashPosition(),Forward);game.Sound.Play(Cue.Parry);
        e.Strain(79);e.Stagger(1.25f);game.Freeze(.085f);Book.Learn(game,e);return true;
    }
    internal bool Repel(Vector3 direction)
    {
        if(!Protected || Flat(direction).Normalized().Dot(Forward)>-.24f)return false;
        game.Fx.Sparks(Chest+Forward*.71f,"93edff",17);game.Sound.Play(Cue.Block);return true;
    }
    private bool ArtStep(float dt)
    {
        if(Casting is not {} a)return false;
        float old=elapsedArt/artLength;
        elapsedArt=Min(artLength,elapsedArt+dt);float u=elapsedArt/artLength;
        bool At(float n)=>old<n && u>=n;
        float Push(float lo,float hi,float length)=>length*(SmoothStep(lo,hi,u)-SmoothStep(lo,hi,old))/dt;
        float lunge=a.Id switch{
            Art.Sweep=>Push(.13f,.49f,1.8f), Art.Shoulder=>Push(.08f,.46f,2.26f),
            Art.Rat=>Push(.17f,.62f,2.44f),Art.Step=>Push(.03f,.89f,4.8f),Art.Slam=>Push(.06f,.71f,5.7f),
            Art.HeavenSplitter=>Push(.06f,.58f,3.6f),Art.AuraStepAir=>Push(.18f,.85f,4.2f),
            Art.Primal or Art.Spatial=>Push(.12f,.54f,2.25f),Art.StormFist or Art.Swift=>Push(.06f,.64f,3.6f),
            Art.Kick or Art.Pommel or Art.Reverse or Art.Scavenge=>Push(.1f,.46f,1.1f),_=>0};
        if(lunge>0 && quarry!=null && a.Id is not (Art.Step or Art.AuraStepAir))lunge=Min(lunge,Max(0,(Flat(quarry.Position-Position).Length()-.99f)/dt));
        if(a.Id==Art.Rat && u is >.12f and <.45f)blinkSafe=.045f;
        if(snared>0)lunge=0;
        if(a.Id==Art.Step)game.Fx.Footfall(Position,path*7);
        float height=a.Id==Art.Slam?1.9f*Sin(Pi*Clamp((u-.07f)/.63f,0,1)):
            a.Id==Art.HeavenSplitter?1.65f*Sin(Pi*Clamp((u-.05f)/.58f,0,1)):0;
        Velocity=path*lunge+Y(height>0?Clamp((fromArt.Y+height-Position.Y)/dt,-22,18):ExileGravity(dt));
        MoveAndSlide();
        rig.Hero(dt,0,-1,0,false,a.Round && !Dual,pitch,recoil,false,false,shot,Cylinder.Angle,reaction:a.Clip);
        rig.Model.Player.Seek(u*rig.Model.Length(a.Clip),true);
        rig.Model.Sync();
        // Pivot around the socket inside the palm. The forearm supplies only
        // the final part of the turn, avoiding an extreme wrist twist.
        if(a.Id is Art.Reverse or Art.Desperate)
        {
            float turn=SmoothStep(.055f,.28f,u)*(1-SmoothStep(.7f,.95f,u));
            rig.Sword.Basis=Basis.FromEuler(V(DegToRad(113),0,0))*new Basis(Vector3.Back,Pi*turn);
        }
        rig.MotionRig.BraceFeet();
        Armory(dt);
        rig.MotionRig.Grip(dt,a.Round&&!Dual,false,a.Round,Dual,a.Id is Art.StormFist or Art.Arrows or Art.Ward);
        if (a.Id is Art.Arrows or Art.Ward or Art.SpellCompression or Art.CrimsonThunder) rig.MotionRig.CastFingers(elapsedArt);
        rig.Sword.Visible=!a.Round && summoned==null && a.Id is not (Art.StormFist or Art.Arrows or Art.Ward or Art.Flight);
        if(a.Round && Dual)rig.Sword.Show();
        if(summoned!=null)
        {
            var dir=path.Rotated(Vector3.Up,a.Id==Art.Primal?1.55f*Sin(Tau*u):.18f*Sin(Tau*u));
            summoned.GlobalTransform=new Transform3D(SpearModels.Horizontal(dir),rig.At("WeaponSocket_R"));
            if(!Dual)rig.MotionRig.WardHand(summoned.ToGlobal(Y(.32f+.09f*Sin(Tau*u))),.87f);
            game.Fx.SpearFire(summoned.ToGlobal(Y(1.98f)),summoned.GlobalPosition);
        }
        if(!a.Round && a.Id is not (Art.Kick or Art.Shoulder) && rig.Sword.Visible && u is >.22f and <.75f)game.Fx.Slash(previousTip,rig.Tip,rig.BladeBase,true,a.Color);
        previousTip=rig.Tip;
        if(a.Stolen && !Book.Master(a.Id))rig.MotionRig.Imitation(u,1-Book.Practice[(int)a.Id]/5f);
        if(a.Id==Art.Fan)
        {
            for(int j=0;j<6;j++)if(At(.08f+j*.145f) && Cylinder.Next is Ammo round)
            {
                game.Fx.Shoot(rig.Muzzle,(Aim-rig.Muzzle).Normalized(),Imbue(round));Cylinder.Spend();recoil=.22f;
            }
        }
        else if(a.Id==Art.Chain)
        {
            for(int j=0;j<3;j++)if(At(.09f+j*.32f))JumpSide(j%2==0?1:-1,2.72f,true);
        }
        else if(a.Id is Art.StormFist or Art.Swift or Art.Primal or Art.Spatial)
        {
            bool pole=a.Id is Art.Primal or Art.Spatial;
            if(At(.28f) || At(.7f) || !pole && At(.49f))
            {
                if(a.Id==Art.StormFist)game.Fx.Lightning(rig.At("WeaponSocket_R"),Chest+Forward*1.7f);
                Cut(pole?3.88f:2.75f,pole?33:21,a.Id==Art.Primal?.05f:.24f,10);
            }
        }
        else if(a.Id==Art.PredatorPursuit)
        {
            if(At(.16f))JumpSide(1,3.2f,true);
            if(At(.36f))JumpSide(-1,3.2f,true);
            if(At(.56f))Release(a);
        }
        else if(At(a.Id switch {Art.Slam=>.705f,Art.HeavenSplitter=>.61f,Art.Delay=>.676f,Art.Sweep=>.49f,_ when a.Round=>.18f,_=>.46f}))
            Release(a);
        if(Casting==null)return true;
        if(At(.8f) && a.Stolen)
        {
            if(Book.Links.TryGetValue(a.Id,out var linked))EchoArt(linked);
            if(Awakening>0)
            {
                var echo=ArtBook.All.FirstOrDefault(x=>x.Id!=a.Id && Book.Master(x.Id));
                if(echo!=null)EchoArt(echo.Id);
            }
            Book.Used(a.Id,game);
        }
        if(left && a.Id is Art.Kick or Art.Shoulder or Art.Sweep && u>.46f)follow=Art.Reverse;
        if(keys.Any(k=>ArtBook.Keys.Contains(k)) && u>.58f)
            foreach(var k in keys){int i=Array.IndexOf(ArtBook.Keys,k);if(i>=0)follow=Book.Slots[i];}
        if(u>=1)
        {
            var chain=follow;EndArt();if(chain.HasValue)BeginArt(chain.Value);
        }
        keys.Clear();left=right=lockPressed=false;return true;
    }
    private float ExileGravity(float dt)
    {
        if(airborne>0)return Clamp(((rig.MotionRig.FlatStage?0:PlainsGenerator.Ground(Position.X,Position.Z))+1.68f*Sin(Pi*airborne/.87f)-Position.Y)/dt,-10,12);
        if(FlightTime>0)
        {
            float floor=rig.MotionRig.FlatStage?0:PlainsGenerator.Ground(Position.X,Position.Z);
            return Clamp((floor+3.4f*SmoothStep(0,.41f,FlightTime)-Position.Y)/dt,-11,8.8f);
        }
        return IsOnFloor() && Velocity.Y<=0?-.5f:Velocity.Y-23*dt;
    }
    private void JumpSide(float side,float dist,bool approach)
    {
        var origin=Position;var dir=Forward.Cross(Vector3.Up)*side;
        if(approach && quarry!=null)dir+=(quarry.Position-Position).Normalized()*1.23f;
        Position=Warp.Destination(this,capsule,Position+Flat(dir).Normalized()*dist);
        game.Fx.Teleport(rig,origin,Position,false);blinkSafe=.19f;
        if(quarry!=null)Rotation=Y(Heading(quarry.Position-Position));
    }
    private IEnumerable<EnemyKnight> Arc(float radius,float cosine=-1)=>game.Enemies.Where(e=>e.Alive &&
        Chest.DistanceTo(e.Chest)<radius && Flat(e.Position-Position).Normalized().Dot(Forward)>=cosine &&
        DamageSystem.Ray(this,Chest,e.Chest,2).Body==null).ToArray();
    private void Cut(float radius,float power,float cosine,float strain,bool pierce=false,float force=0)
    {
        foreach(var e in Arc(radius,cosine))
        {
            var h=new Hit(power*artPower,DamageType.AuraSlash,e.Chest,Forward);
            if(pierce)e.Hurt(h);else if(!e.PlayerHit(h))continue;
            e.Strain(strain);
            if(force>0)e.ShoveAway(Forward,force);
            game.Fx.CutContact(e.Chest,Forward,true,power>40);
        }
    }
    private void EchoArt(Art art)
    {
        string color=ArtBook.All[(int)art].Color;
        game.Fx.Burst(Position+Y(.26f),color,3.28f);
        switch(art)
        {
            case Art.Flight:case Art.Ward:Shield(1.64f);break;
            case Art.Flash:case Art.Chain:JumpSide(-1,2.1f,true);break;
            case Art.Arrows:case Art.Crescent:case Art.Primal:case Art.Spatial:
                game.Fx.PlayerWave(Chest,path,color,22,art==Art.Arrows?.21f:1.45f);break;
            case Art.Enchant:Enchanted+=1;break;
            case Art.Slam:Cut(4,26,-1,17,true,4);break;
            default:game.Fx.Lightning(Chest,Aim);Cut(5,24,-1,13,true);break;
        }
    }
    private void Release(Technique a)
    {
        var fx=game.Fx;
        if(a.Round){RoundEffect(a.Id);return;}
        if(ReleaseAwakeningArt(a.Id))return;
        switch(a.Id)
        {
            case Art.Shoulder:Cut(2.16f,15,.36f,33,true,9);break;
            case Art.Sweep:Cut(2.93f,41,-.12f,24);break;
            case Art.Pommel:Cut(2.23f,12,.35f,53,true);break;
            case Art.Kick:Boot();break;
            case Art.Reverse:Cut(2.87f,43,-.31f,18);break;
            case Art.Rat:
                Cut(3.04f,38,.14f,18,true);
                foreach(var e in Arc(3,.15f)){swapWindow=.85f;juggle=true;e.Launch(.68f);}break;
            case Art.Delay:Cut(3.1f,52,.11f,35,true);break;
            case Art.Desperate:Cut(3.55f,64,-1,32,true);lastWound=0;break;
            case Art.Scavenge:
                if(quarry is {Alive:true} && quarry.Chest.DistanceTo(Chest)<3.6f)
                {fx.Execution(quarry.Chest,path);quarry.Execute(path);Shake(.13f);game.Freeze(.1f);}break;
            case Art.Burst:fx.Burst(Chest,"ffb532",9);Cut(5,33,-1,29,true,8);Shatter(4,80);break;
            case Art.Compression:Compression=8;if(!Aura.Blade)Aura.Infuse();fx.Counter(rig.Tip,path);break;
            case Art.Phantom:Cut(3,30,.1f,10);fx.DelayedCut(Chest,path);break;
            case Art.Rupture:if(quarry!=null && Chest.DistanceTo(quarry.Chest)<3.9f){Cut(3.9f,16,.28f,14);quarry.Fuse=1.2f;}break;
            case Art.Reversal:fx.PlayerWave(Chest,path,"ffe085",68,1.75f);break;
            case Art.Drive:Boost=6;fx.Burst(Position,"ffb63a",4);break;
            case Art.Crescent:fx.PlayerWave(Chest,path,a.Color,53*artPower,2.3f);break;
            case Art.Slam:fx.LandingWave(Position+path);Cut(4.8f,68,-1,37,true,5);Shatter(4.1f,117);break;
            case Art.Flash:JumpSide(1,3.5f,true);fx.Lightning(fromArt+Y(1),Chest);Cut(3.6f,33,-1,17,true);break;
            case Art.Arrows:
                for(int i=-1;i<=1;i++){var p=Chest+Y(.7f)+GlobalBasis.X*i*.62f;fx.PlayerWave(p,(Aim-p).Normalized(),"ff1636",19*artPower,.2f);}break;
            case Art.Flight:FlightTime=6;fx.Burst(Position,"fa3048",3);break;
            case Art.Ward:Shield(4);break;
            case Art.Enchant:Enchanted=3;fx.Sparks(Chest,"f9d552",14);break;
        }
    }
    private void Shatter(float radius,float amount)
    {
        foreach(var prop in game.Props)
            if(prop.Alive && prop.Closest(Position).DistanceTo(Position)<radius)
                prop.Damage(new(amount,DamageType.Physical,prop.Closest(Position),Forward));
    }
    private void Shield(float duration)
    {
        WardTime=duration;wardShell?.QueueFree();wardShell=game.Fx.HandSeal(rig.Root);
    }
    private void RoundEffect(Art a)
    {
        var fx=game.Fx;
        if(a==Art.Intercept){if(fx.Interception(Chest,true))Cylinder.Spend();return;}
        if(a==Art.BlinkShot)JumpSide(1,3.1f,false);
        var origin=rig.Muzzle;
        var dir=(Aim-origin).Normalized();
        if(DamageSystem.Ray(this,Chest,origin,3).Body!=null)origin=Chest;
        var (body,point)=DamageSystem.Ray(this,origin,origin+(Aim-origin).Normalized()*77);
        var enemy=body as EnemyKnight;
        var round=Cylinder.Next;
        Cylinder.Spend();game.Sound.Play(Cue.Shot);Shake(.042f);recoil=.23f;
        fx.Line(origin,point,"ffdfa2",.02f,.113f);fx.Sparks(point,"ffe4a5",10);
        switch(a)
        {
            case Art.BlinkShot:fx.Shoot(origin,(Aim-origin).Normalized(),Imbue(round!.Value));return;
            case Art.Ricochet:
                HashSet<EnemyKnight> hit=[];
                for(int i=0;i<3 && enemy!=null;i++)
                {
                    point=enemy.Chest;hit.Add(enemy);enemy.Hurt(new(32,DamageType.Physical,point,dir));
                    enemy=game.Enemies.Where(e=>e.Alive && !hit.Contains(e) && point.DistanceTo(e.Chest)<11 &&
                        DamageSystem.Ray(this,point,e.Chest,2).Body==null).MinBy(e=>point.DistanceSquaredTo(e.Chest));
                    if(enemy!=null && i<2)fx.Line(point,enemy.Chest,"fff8bc",.027f,.24f);
                }break;
            case Art.Fusion:
                Cylinder.Spend();fx.Lightning(point+Y(9),point,.05f);DamageSystem.Blast(game,point,83);
                if(enemy is {Alive:true})enemy.Hurt(new(34,DamageType.Lightning,point,dir));break;
            case Art.Detonate:embedded=enemy;if(enemy!=null)enemy.Hurt(new(11,DamageType.Physical,point,dir));break;
            case Art.Silence:if(enemy!=null){enemy.Muted=4;enemy.Stagger(.82f);enemy.Hurt(new(27,DamageType.Physical,point,dir));}break;
            case Art.Gravity:
                fx.Rune(point,Vector3.Up,5,.72f,"9541ff");
                foreach(var e in game.Enemies.Where(e=>e.Alive && point.DistanceTo(e.Chest)<7))
                {e.ShoveAway(Flat(point-e.Position).Normalized(),10);e.Strain(16);}break;
            case Art.Execution:
                for(int i=0;i<5;i++)Cylinder.Spend();
                fx.Line(origin,point,"ff7040",.14f,.28f);fx.Burst(point,"fff7ce",3.8f);
                DamageSystem.Apply(body,new(182,DamageType.Physical,point,dir));break;
        }
    }
}
