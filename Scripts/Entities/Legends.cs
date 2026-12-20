public partial class EnemyKnight
{
    internal static readonly Dictionary<Role,string[]> Legends=new(){
        [Role.Varkhen]=["Cataclysm","WolfPursuit","BloodMoon","OathWrath","ExecutionGrip","Aftershock"],
        [Role.Revenant]=["ThunderCage","Judgement","LightningClone","Reversal","HeavenPiercer","HundredFists"],
        [Role.Scourger]=["PredatorVault","Impale","Cyclone","Recall","WildHunt","Frenzy","WingGust"],
        [Role.Demon]=["CorpseBurst","Tether","Possess","BoneArmor","Sacrifice","Grasp"]
    };
    internal float Blind,Muted,Fuse,Armor,Possessed;
    internal bool Raging;
    private float nextLegend,lift,daze,returnWeapon,flankClock;
    private Vector3 impulse,designated,grabStart;
    private Node3D? loan,plating;
    private int pick,sequence;
    private bool wrath,frenzy;
    internal bool IsLegend(string move)=>Legends.TryGetValue(Kind,out var set) && Array.IndexOf(set,move)>=0;
    internal void ShoveAway(Vector3 dir,float speed)=>impulse=Flat(dir).Normalized()*speed;
    internal void Launch(float seconds)=>lift=seconds;
    internal Node3D? BorrowedWeapon()=>Kind switch {
        Role.Scourger=>staff,Role.Revenant=>greatsword??(SpearTime>0?lastSpear:null)??(Rig.Spear.Visible?Rig.Spear:null),
        Role.Soldier when Rig.Model.Sockets.TryGetValue("Object_90",out var w)=>w,
        Role.Marksman=>Rig.Socket("Object_83"),
        _=>null};
    internal Transform3D WeaponToGrip(Node3D model)
    {
        if(Kind==Role.Revenant && model==lastSpear)return new Transform3D(Basis.Identity,Y(2.18f));
        if(Kind is not (Role.Marksman or Role.Soldier))return Transform3D.Identity;
        // These two meshes use absolute authoring coordinates far from their handles.
        var grip=Rig.RightFist;
        var tip=Kind==Role.Soldier?SoldierTip:Rig.At("BayonetTip");
        var frame=new Transform3D(new Basis(new Quaternion(Vector3.Up,(tip-grip).Normalized())),grip);
        return frame.AffineInverse()*model.GlobalTransform;
    }
    internal void Lend(Node3D model,float duration){loan=model;returnWeapon=duration;model.Hide();}
    private void LegendTimers(float dt)
    {
        Blind-=dt;Muted-=dt;Possessed-=dt;nextLegend-=dt;flankClock+=dt;
        if(loan!=null && (returnWeapon-=dt)<=0){if(GodotObject.IsInstanceValid(loan)&&!loan.IsQueuedForDeletion())loan.Show();loan=null;}
        if(Armor>0 && (Armor-=dt)<=0){plating?.QueueFree();plating=null;}
        if(Fuse>0 && (Fuse-=dt)<=0)
        {
            game.Fx.Burst(Chest,"ff5c1e",4);Hurt(new(74,DamageType.AuraSlash,Chest,-Front));Strain(32);
        }
        if(Possessed>0)game.Fx.SpearFire(Chest,Position);
        if((Raging || Possessed>0) && (daze-=dt)<0)
        {
            daze=.19f;game.Fx.Sparks(Chest,Kind==Role.Scourger?"19ff6e":"ff1435",3);
        }
        if(impulse.LengthSquared()>.03f)
        {
            var collision=MoveAndCollide(impulse*dt);
            if(collision!=null && Abs(collision.GetNormal().Y)<.6f)
            { if(impulse.Length()>4){Stagger(.6f);Strain(26);game.Fx.Mist(Chest);}impulse=default; }
            impulse*=Exp(-dt*4.7f);
        }
        lift=Max(0,lift-dt);
    }
    private bool Technique(float d,bool clear)
    {
        if(!clear || !Legends.TryGetValue(Kind,out var set) || Muted>0 || Hero.Grappler!=null)return false;
        if(Kind==Role.Varkhen && Hp<=MaxHp*.5f && !wrath){wrath=true;Begin("OathWrath");nextLegend=3;return true;}
        if(Kind==Role.Scourger && Hp<=MaxHp*.43f && !frenzy){frenzy=true;Begin("Frenzy");nextLegend=3;return true;}
        if(nextLegend>0 || d>(Kind==Role.Demon?27:Kind==Role.Revenant?14:10))return false;
        for(int k=0;k<set.Length;k++)
        {
            var name=set[pick++%set.Length];
            if(name is "OathWrath" or "Frenzy")continue;
            if(d>4.3f && name is "ExecutionGrip" or "Aftershock" or "HundredFists" or "HeavenPiercer" or "LightningClone" or "Cyclone")continue;
            if(name=="Sacrifice" && Hp>MaxHp*.7f)continue;
            if(name=="CorpseBurst" && !game.Enemies.Any(e=>e.Minion && !e.Alive))continue;
            if(name is "Possess" or "Sacrifice" && !game.Enemies.Any(e=>e.Minion && e.Alive))continue;
            nextLegend=Kind==Role.Demon?6.5f:7.2f;
            Begin(name);return true;
        }
        nextLegend=1.8f;return false;
    }
    internal bool Reflect(Vector3 from,Vector3 to)
    {
        if(Action!="Reversal" || !Alive || Muted>0 || Elapsed is <.08f or >.71f || sequence!=0 ||
            Geometry3D.GetClosestPointToSegment(Chest,from,to).DistanceTo(Chest)>1.26f)return false;
        sequence=1;game.Fx.Sparks(Rig.RightFist,"ffdf5b",27);game.Fx.Lightning(Chest,Rig.RightFist);
        game.Fx.HostileBolt(Rig.RightFist,Hero.Chest);return true;
    }
    private void Telegraph(string move)
    {
        sequence=0;designated=Hero.Position;grabStart=Position;
        recallPoint=Hero.Chest+Front*1.2f;
        var fx=game.Fx;
        var tone=VfxManager.Element(Kind);
        fx.Rune(Chest+Front*.35f,Front,1.24f,.36f,tone);
        if(move=="ThunderCage" || move=="Grasp" || move=="Judgement")
            fx.Rune(designated+Y(.093f),Vector3.Up,move=="ThunderCage"?7:3,.65f,tone);
        if(move=="Reversal")fx.Rune(Chest+Front*.6f,Front,2,.73f,"ffd740");
        if(move=="CorpseBurst")
        {
            var body=game.Enemies.Where(e=>e.Minion && !e.Alive).MinBy(e=>e.Position.DistanceSquaredTo(Hero.Position));
            if(body!=null)designated=body.Position;
            fx.NecroRise(Chest,designated);
        }
        game.Message(Title+"    /    "+System.Text.RegularExpressions.Regex.Replace(move,"([a-z])([A-Z])","$1 $2").ToUpperInvariant(),.86f);
    }
    private void StrikeAt(Vector3 center,float radius,float damage,string tint,bool thunder=false)
    {
        if(!Alive)return;
        if(thunder)game.Fx.Lightning(center+Y(7),center,.049f);
        game.Fx.Burst(center+Y(.07f),tint,radius*2);
        if(Flat(Hero.Position-center).Length()<radius && Abs(Hero.Position.Y-center.Y)<2.1f &&
            DamageSystem.Ray(this,center+Y(.27f),Hero.Chest,2).Body==null)Hero.Receive(this,damage,ranged:true);
        foreach(var block in game.Props)
            if(block.Alive && block.Closest(center).DistanceTo(center)<radius)
                block.Damage(new(89,thunder?DamageType.Lightning:DamageType.Physical,center,Front));
    }
    private Vector3 ExtraMove(string move,float before,float dt)
    {
        bool At(float t)=>before<t && Elapsed>=t;
        var fx=game.Fx;
        float distance=ToHero.Length();
        float Dash(float speed,float gap=1.15f)=>Min(speed,Max(0,(distance-gap)/dt));
        switch(move)
        {
            case "Cataclysm":
                if(At(.96f))
                {
                    fx.Quake(Position);StrikeAt(Position,2.6f,19,"ff1331");
                    for(int i=1;i<=4;i++)
                    {
                        var p=Position+Front*i*2.13f;
                        fx.Rune(p+Y(.17f),Vector3.Up,2.8f,.17f*i,"ff2339");
                        fx.After(i*.17f,()=>StrikeAt(p,1.84f,14,"ff1a2e"));
                    }
                }break;
            case "WolfPursuit":
                for(int i=0;i<3 && Action==move;i++)
                {
                    if(At(.084f+i*.76f))Rotation=Y(Heading(ToHero));
                    if(At(.542f+i*.76f)){fx.Quake(Position+Front);Hit(3.61f,13,Rig.Tip,true);}
                }
                if(Elapsed%.76f is >.09f and <.49f)return Front*Dash(11,1.58f);
                break;
            case "BloodMoon":
                if(At(.59f)){fx.Burst(Chest,"ff123b",10);for(int i=0;i<8;i++)fx.Crescent(this,Facing(Tau*i/8));}break;
            case "OathWrath":
            case "Frenzy":
                if(At(.61f)){Raging=true;aura=15;fx.Burst(Chest,VfxManager.Element(Kind),5);}break;
            case "ExecutionGrip":
                if(At(.46f) && distance<2.34f && Clear && !Hero.Sidestepping)
                {sequence=1;Hero.Seize(this,.42f);}
                if(At(.86f) && sequence==1)Hero.Hurl(Front,16,22);
                if(Elapsed<.44f)return Front*Dash(6);break;
            case "Aftershock":
                if(At(.62f))
                {
                    Hit(3.48f,18,Rig.Tip);var p=Hero.Position;
                    fx.Rune(p+Y(.1f),Vector3.Up,4,.44f,"ff2840");fx.After(.49f,()=>StrikeAt(p,2.45f,17,"ff2840"));
                }break;
            case "ThunderCage":
                if(At(.62f))fx.Cage(designated,this);break;
            case "Judgement":
                for(int i=0;i<4;i++)if(At(.19f+i*.34f))
                {
                    var p=Hero.Position;fx.Rune(p+Y(.08f),Vector3.Up,2.7f,.36f,"ffcd32");
                    fx.After(.43f,()=>StrikeAt(p,1.62f,14,"ffd240",true));
                }break;
            case "LightningClone":
                if(At(.34f))
                {
                    var p=Hero.Position;fx.Double(Rig);fx.GoldenStep(Rig,p);
                    fx.Rune(p+Y(.08f),Vector3.Up,3.8f,.53f,"ffcf26");
                    fx.After(.61f,()=>StrikeAt(p,2.1f,15,"ffec5d",true));
                }
                if(At(.59f))Hit(3.34f,12,Rig.LeftFist);break;
            case "Reversal":fx.Lightning(Rig.RightFist,Rig.LeftFist,.009f);break;
            case "HeavenPiercer":
                if(At(.38f) && distance<3.1f && !Hero.Sidestepping && Clear)
                {
                    float hp=Hero.Hp;Hit(3.1f,12,Rig.RightFist);
                    if(Hero.Hp<hp){sequence=1;Hero.LaunchUp();}
                }
                if(At(.69f) && sequence==1)
                {var p=Hero.Position-Front*1.31f+Y(1.7f);fx.BoltStep(Rig,Position,p);Position=p;Warps++;}
                if(At(1.06f)){fx.Lightning(Chest,Hero.Chest);Hit(3.4f,18,Rig.RightFist);}
                if(Elapsed<.37f)return Front*Dash(7);break;
            case "HundredFists":
                for(int i=0;i<15 && Action==move;i++)if(At(.21f+.11f*i))
                {var p=i%2==0?Rig.RightFist:Rig.LeftFist;fx.Barrage(p,Front,i%8);Hit(2.86f,3,p,light:true);}
                if(At(1.98f)){fx.Cone(Rig.RightFist,Front);Hit(4.42f,22,Rig.RightFist);}
                return Front*Dash(5.1f);
            case "PredatorVault":
                if(At(.18f))fx.Burst(Position+Front,"19ff6e",2.7f);
                if(Elapsed is >.15f and <.84f)return dashAxis*Min(13,(designated-grabStart).Length()+5);
                if(At(.86f)){Rotation=Y(Heading(ToHero));fx.Burst(Position,"19ff6e",5);Hit(3.88f,19,Chest,true);}break;
            case "Impale":
                if(Elapsed is >.22f and <.64f)return Front*Dash(24);
                if(At(.65f)){float hp=Hero.Hp;Hit(3.65f,15,Chest+Front*2);if(Hero.Hp<hp)Hero.Hurl(Front,18,0);}break;
            case "Cyclone":
                for(int i=0;i<3;i++)if(At(.36f+.42f*i)){Hit(3.67f,9,Chest,true);fx.Burst(Position,"19ff6e",4);}
                if(At(.9f))fx.Vortex(Position,Front,this);break;
            case "Recall":
                if(At(.43f)){recallPoint=Hero.Chest+Front;fx.Rune(recallPoint,Front,1.5f,.62f,"19ff6e");}
                if(At(.77f)||At(1.04f))
                {
                    if(Geometry3D.GetClosestPointToSegment(Hero.Chest,Chest,recallPoint).DistanceTo(Hero.Chest)<1.18f && Clear)
                        Hero.Receive(this,13,ranged:true);
                }break;
            case "WildHunt":
                Rotation=Y(Heading(ToHero));
                if(Elapsed<1.19f)return Front.Cross(Vector3.Up)*10.4f+Front*Clamp((distance-3.22f)*4,-6,8);
                if(Elapsed<1.5f)return Front*Dash(19);
                if(At(1.51f))Hit(3.9f,19,Chest+Front);break;
            case "WingGust":
                if(At(.53f)){fx.Burst(Chest,"38ff8c",7);fx.Disperse(Chest);if(distance<7 && Clear && !Hero.Sidestepping)Hero.Hurl(Front,13,6);}break;
            case "CorpseBurst":
                if(At(.8f))StrikeAt(designated,5.31f,24,"bd0625");break;
            case "Tether":
                if(distance<25 && Clear && Elapsed>.25f)
                {
                    fx.SparkStream(Chest,Hero.Chest,"ee103a");
                    if(At(.49f)||At(.94f)||At(1.39f))
                    {float hp=Hero.Hp;Hero.ArcaneDamage(6,Front);Hp=Min(MaxHp,Hp+hp-Hero.Hp);}
                }break;
            case "Possess":
            case "Sacrifice":
                if(At(.57f))
                {
                    var ally=game.Enemies.Where(e=>e.Minion&&e.Alive).MinBy(e=>e.Position.DistanceSquaredTo(Hero.Position));
                    if(ally==null)break;
                    fx.Line(ally.Chest,Chest,"ff103d",.061f,.48f);
                    if(move=="Sacrifice"){ally.Execute(Front);Hp=Min(MaxHp,Hp+53);}
                    else {ally.Possessed=11;ally.alerted=true;ally.Hp=ally.MaxHp;}
                }break;
            case "BoneArmor":
                if(At(.45f))
                {
                    Armor=7;plating?.QueueFree();plating=Pivot(Rig.Root,Y(1.33f));
                    var ivory=Mat("d8c8ae");
                    for(int i=-4;i<=4;i++) for(int s=-1;s<=1;s+=2)
                        Tube(plating,ivory,V(s*.43f,i*.081f,0),V(s*.042f,i*.096f-.12f,-.375f),.041f,.018f);
                }break;
            case "Grasp":
                if(At(.73f))
                {
                    fx.BoneHand(designated);
                    if(Flat(Hero.Position-designated).Length()<2.2f && Clear && !Hero.Sidestepping)Hero.Snare(1.45f);
                    StrikeAt(designated,2.2f,17,"aa0b24");
                }break;
        }
        return default;
    }
}
