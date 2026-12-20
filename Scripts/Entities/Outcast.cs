public partial class PlayerController
{
    private bool juggle;
    private float airborne,exchange,drift;
    internal bool Sidestepping=>Invincible || blinkSafe>0;
    private void ShieldPose()
    {
        if(wardShell==null)return;
        if(!Protected){wardShell.QueueFree();wardShell=null;return;}
        var hand=Chest+Forward*.54f-GlobalBasis.X*.13f;
        if(!Gunner && attack<=0 && !Dual)rig.MotionRig.AimOffhand(hand);
        wardShell.GlobalPosition=hand+Forward*.19f;wardShell.GlobalBasis=GlobalBasis;
    }
    private Spell Imbue(Ammo round)
    {
        if(round!=Ammo.StandardBullet || Enchanted<=0)return game.Spells[round];
        Enchanted--;return game.Spells[Ammo.LightningCartridge] with {Mana=0};
    }
    private void Offhand()
    {
        var left=rig.Socket("WeaponSocket_L");
        if(rig.Gun.GetParent()!=left)rig.Gun.Reparent(left,false);
        rig.MotionRig.AimOffhand(Chest-GlobalBasis.X*.24f+Forward*(shot>0?.57f:.43f));
        var basis=GlobalBasis*Basis.FromEuler(V(pitch+recoil*.34f,0,.11f));
        rig.MotionRig.FitPistol(true,basis);
        rig.Gun.Position=default;rig.Gun.GlobalBasis=basis;rig.Gun.Show();
        rig.Drum.Rotation=V(0,0,Cylinder.Angle);
        rig.Hammer.Rotation=V(-.68f*SmoothStep(.19f,.28f,shot),0,0);
        rig.MotionRig.Grip(1f/60,false,false,shot>0,true);
    }
    private void PutAway()
    {
        Dual=false;
        if(rig.Gun.GetParent()!=rig.Socket("WeaponSocket_R"))rig.Gun.Reparent(rig.Socket("WeaponSocket_R"),false);
        rig.Gun.Position=default;
    }
    private void Armory(float dt)
    {
        // Carry the inactive weapon on the belt or diagonally across the back.
        if(stowed==null)
        {
            stowed=Add(rig.Root,(Node3D)rig.Sword.Duplicate(0));stowed.Name="BackScabbard";
            Assets.Part(stowed,"BladeAuraMesh").Hide();
            holster=Add(rig.Root,(Node3D)rig.Gun.Duplicate(0));holster.Name="BeltPistol";
        }
        stowed.Visible=Gunner && !Dual && Grappler==null;
        holster!.Visible=!Gunner && !Dual && Grappler==null;
        var bones=rig.Model.Bones;
        Transform3D Joint(string name)=>bones.GlobalTransform*bones.GetBoneGlobalPose(bones.FindBone(name));
        stowed.GlobalTransform=Joint("Chest")*new Transform3D(Basis.FromEuler(V(-Pi,0,-.49f)),V(-.24f,.24f,-.21f));
        holster.GlobalTransform=Joint("Hips")*new Transform3D(Basis.FromEuler(V(-Pi/2,0,.24f)),V(.216f,-.04f,0));
        if(Dual)Offhand();
        if(exchange>0)
        {
            float u=1-exchange/.23f;
            if(stowed.Visible)stowed.GlobalPosition=rig.At("WeaponSocket_R").Lerp(stowed.GlobalPosition,SmoothStep(0,1,u));
            if(holster.Visible)holster.GlobalPosition=rig.At("WeaponSocket_R").Lerp(holster.GlobalPosition,SmoothStep(0,1,u));
        }
        ShieldPose();
    }
    internal void CombatClock(float dt)
    {
        Book.Tick(dt);bindTime-=dt;wallWait-=dt;lastWound-=dt;
        exchange-=dt;changePose-=dt;swapWindow-=dt;airborne=Max(0,airborne-dt);
        FlightTime=Max(0,FlightTime-dt);WardTime=Max(0,WardTime-dt);Compression-=dt;
        if(Boost>0 && (Boost-=dt)<=0){Exhaustion=4;Stamina=0;game.Message("Exhausted");}
        if(Exhaustion>0){Exhaustion-=dt;Stamina=Min(35,Stamina);}
        if(embedded!=null && embedded.Alive && (drift-=dt)<=0){game.Fx.Sparks(embedded.Chest,"ffa04a",2);drift=.46f;}
        if(Awakening>0)
        {
            Awakening=Max(0,Awakening-dt);game.Fx.VoidPulse(Chest,false);
            if(Awakening<=0)game.ClearVeil();
        }
        if(Sidestepping && Target!=null)Book.Learn(game,null);
        if(WardTime<=0)ShieldPose();
        if(Grappler!=null || Broken>0 || Hp<=0)
        {
            EndArt();stowed?.Hide();holster?.Hide();wardShell?.Hide();
        }
        else wardShell?.Show();
    }
    internal void OutcastInput(float dt)
    {
        if(Grappler!=null || Broken>0 || roll>0 || stun>0)return;
        if(keys.Contains(Key.U))
        {
            if(Book.Mastered<3 || Hp>30 || awakened)Reject("Untouchable   /   3 mastered arts, 30 HP or less, once per life");
            else
            {
                awakened=true;Awakening=8;Mana=Stamina=100;
                game.ShowVeil();game.Fx.VoidPulse(Chest,true);
                foreach(var e in Arc(13))e.Muted=Max(e.Muted,3.5f);
                game.Message("U N T O U C H A B L E",1.45f);
            }
        }
        if(keys.Contains(Key.T))
        {
            if(!CanDual)Reject("Master one stolen art to wield both weapons");
            else if(Dual)PutAway();
            else{Switch(false);Dual=true;game.Message("Dual discipline   /   X to fire");}
        }
        if(Dual)
        {
            if(keys.Contains(Key.X) && shot<=0 && Cylinder.Next!=null)
            {
                Offhand();var ammo=game.Spells[Cylinder.Next.Value];
                if(Mana>=ammo.Mana)
                {
                    var target=Focus()?.Chest??Chest+Forward*25;
                    var start=DamageSystem.Ray(this,Chest,rig.Muzzle,3).Body==null?rig.Muzzle:Chest;
                    game.Fx.Shoot(start,(target-start).Normalized(),Imbue(Cylinder.Next.Value));
                    Cylinder.Spend();Mana-=ammo.Mana;shot=.29f;recoil=.26f;PursueHybrid();
                }
            }
            if(keys.Contains(Key.Z))Cylinder.Reload();
        }
        foreach(var k in keys)
        {
            int slot=Array.IndexOf(ArtBook.Keys,k);
            if(slot>=0){BeginArt(Book.Slots[slot]);break;}
        }
    }
    private void PursueHybrid()
    {
        if(swapWindow<=0)return;
        game.Fx.Counter(rig.Muzzle,Forward);swapWindow=0;
        if(juggle){airborne=.87f;game.Fx.Burst(Position,"eebd66",2.34f);juggle=false;}
    }
    private void WallContact()
    {
        if(wallWait>0 || Gunner || CastingArt || attack<=0)return;
        var r=DamageSystem.Ray(this,rig.BladeBase,rig.Tip,2);
        if(r.Body==null)return;
        game.Fx.Sparks(r.Point,"ffe2bf",15);game.Sound.Play(Cue.Block,.72f);
        wallWait=.24f;recoilWeight=.89f;recoilSide=1;
        guardSlide=1.36f;Shake(.024f);
    }
}
public sealed partial class BodyMotion
{
    public void Imitation(float u,float amount)
    {
        Offset("Chest",V(.092f,.17f,-.13f)*Sin(u*Pi*3)*amount);
        Offset("Forearm_R",V(.17f,.12f,0)*Sin(u*Pi*6)*amount);
        model.Sync();
    }
}
