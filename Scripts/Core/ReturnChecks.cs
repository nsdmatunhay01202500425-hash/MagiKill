public sealed partial class SmokeTest
{
    private IEnumerable<int> ReturnChecks(GameRoot game)
    {
        yield return 0;
        foreach(var e in game.Enemies)Park(e);
        void TapC()
        {
            KeyDown(Key.C);
            P.Read(new InputEventKey{Keycode=Key.C,Pressed=false});
        }
        foreach(var kind in new[]{Role.Varkhen,Role.Revenant})
        {
            var e=game.Enemies.First(a=>a.Kind==kind);
            var outcomes=Enumerable.Range(0,1000).Select(n=>EnemyKnight.ChooseSpell(kind,(n+.5f)*.001f,true)).ToArray();
            Check(outcomes.Count(o=>o==EnemyKnight.AnswerShot.Catch)==400 && outcomes.Count(o=>o==EnemyKnight.AnswerShot.Blink)==(kind==Role.Varkhen?200:250),kind+" mutually exclusive catch and blink odds");
            Stage(e,7.25f);P.Rehearse();P.Target=e;e.Begin("Idle");yield return 0;
            if(kind==Role.Revenant){KeyDown(Key.Key2);PlayerFrames(1);}
            int b=Fx.BossReturns,h=Fx.PlayerReturns,completed=Fx.FinalBursts;
            Fx.ScriptedRoll=.12f;
            Fx.Shoot(P.Chest,(e.Chest-P.Chest).Normalized(),game.Spells[Ammo.FireballCartridge]);
            var speeds=new List<float>();int prior=b+h;int cue=0;bool good=true;
            for(int tick=0;tick<217;tick++)
            {
                if(Fx.CatchIncoming){if(++cue==3)TapC();}else cue=0;
                P.Tick(Dt);
                if(e.Action=="Reversal")e.Tick(Dt);
                Fx.Tick(Dt);
                if(Fx.BossReturns+Fx.PlayerReturns!=prior)
                {
                    prior=Fx.BossReturns+Fx.PlayerReturns;speeds.Add(Fx.LastReturnSpeed);
                    good&=IsEqualApprox(Fx.LastReturnPower,game.Spells[Ammo.FireballCartridge].Power);
                }
                if(tick%40==0)yield return 0;
            }
            Check(Fx.BossReturns-b==2 && Fx.PlayerReturns-h==2 && speeds.Count==4 &&
                  speeds.Zip(new[]{37.5f,56.25f,62.5f,62.5f}).All(x=>Abs(x.First-x.Second)<.001f) && good,
                  $"{kind} exchange speeds {string.Join(",",speeds)} at original power");
            Check(Fx.FinalBursts==completed+1 && P.Hp==100 && e.Hp<e.MaxHp && !P.Throwing,kind+" final burst, no fifth catch");
            P.Rehearse();Stage(e,3);e.Begin("Idle");yield return 0;
            Check(e.PlayerHit(new(1,DamageType.Physical,e.Chest,P.Forward),1,.5f),kind+" lean excludes 50 percent boundary");
            e.Begin("Idle");
            Check(!e.PlayerHit(new(1,DamageType.Physical,e.Chest,P.Forward),1,.4999f),kind+" lean admits 49.99 percent");
            Park(e);
        }
        P.Rehearse();P.Target=null;
        var dummy=game.Enemies[0];
        Stage(dummy,6);yield return 0;
        dummy.Begin("Idle");int old=Fx.BossReturns;
        foreach(var round in new[]{Ammo.StandardBullet,Ammo.LightningCartridge})
        {
            dummy.Begin("Idle");
            Fx.Shoot(P.Chest,(dummy.Chest-P.Chest).Normalized(),game.Spells[round]);
            for(int i=0;i<50;i++){P.Tick(Dt);if(dummy.Action=="Reversal")dummy.Tick(Dt);Fx.Tick(Dt);}
        }
        Check(Fx.BossReturns==old && dummy.Action!="Reversal","lead and lightning never caught");
        Park(dummy);Fx.ScriptedRoll=null;
        P.Rehearse();TapC();PlayerFrames(13);TapC();
        Check(!P.Armed && !P.Throwing,"missed catch cannot be immediately repeated");
        PlayerFrames(30);P.Mana=1;TapC();
        Check(P.Armed && !P.TryReturn(Vector3.Back),"no catch for less than five MP");
        P.CancelCatchKey();P.Mana=10;KeyDown(Key.C);PlayerFrames(1);
        float mp=P.Mana;
        Check(P.TryReturn(Vector3.Back) && IsEqualApprox(P.Mana,mp-5),"C consumes exactly five mana at catch");
        PlayerFrames(57);Check(P.Aura.Body==0 && !P.Armed,"one successful press never also buys body aura");
        P.Read(new InputEventKey{Keycode=Key.C,Pressed=false});
        P.Rehearse();
        TapC();PlayerFrames(10);
        Check(P.Armed,"tap opens at 0.167 seconds");
        PlayerFrames(1);Check(!P.Armed,"catch window closes by 0.183 seconds");
        PlayerFrames(30);
        KeyDown(Key.C);PlayerFrames(29);
        Check(P.Aura.Body==0 && !P.Armed,"holding C cannot repeatedly catch or trigger aura early");
        PlayerFrames(2);Check(P.Aura.Body>0,"held C activates body aura at half a second");
        P.Read(new InputEventKey{Keycode=Key.C,Pressed=false});
        P.Rehearse();P.EnablePractice();
        Check(P.Book.Mastered==ArtBook.All.Count(a=>a.Stolen) && ArtBook.All.All(a=>P.Book.Ready(a.Id)) && P.CanDual,"all arts and dual wielding ready");
        P.Hp=7;P.ArcaneDamage(150);
        Check(P.Hp==1 && P.Broken>0,"immortal on direct damage, poise still breaks");
        P.ResetEncounter();Stage(dummy,2);P.Hp=1;Guard();PlayerFrames(16);P.Receive(dummy,12);
        Check(P.Hp==1 && P.Posture<100,"guard chip respects one HP floor");
        Guard(false);P.ResetEncounter();var beast=game.Enemies.First(a=>a.Kind==Role.Scourger);
        Stage(beast,1.4f);P.Hp=1;P.Mount(beast);beast.Begin("MountStrike");PlayerFrames(228);
        Check(P.Hp==1 && P.Grappler==null,"survive nine mounted strikes");
        P.Rehearse();P.Hp=2;
        var soldier=game.Enemies.First(a=>a.Kind==Role.Soldier);
        P.ArcaneDamage(10);soldier.Begin("BiteHold");
        bool grabbed=P.ClaimBite() && P.Catch(soldier);
        P.ReleaseBite(false);Check(grabbed && P.Hp==1,"failed bite keeps the player alive");
        P.Rehearse();P.Target=null;Guard();
        float length=0;var prev=P.Rig.Tip;
        for(int i=0;i<330;i++){P.Tick(Dt);if(i>190)length+=prev.DistanceTo(P.Rig.Tip);prev=P.Rig.Tip;}
        Check(length>.3f && P.Parry.Held && !P.Parry.Open,$"guard continues moving through loop, {length:F2} m");
        Guard(false);P.Rehearse();P.Rig.MotionRig.FlatStage=true;
        var start=P.Position;float minHeight=10,peak=0;
        var elbow= P.Rig.Model.Bones.FindBone("Forearm_R");
        Vector3 LocalElbow()=>P.Rig.Model.Bones.GetBoneGlobalPose(elbow).Origin;
        for(int i=0;i<150;i++)
        {
            P.Position+=P.Forward*1.83f*Dt;
            var oldElbow=LocalElbow();
            P.Rig.Hero(Dt,1.83f,-1,0,false,false,0,0,false,false,0,0,P.Forward*1.83f);
            if(i>18)
            {
                peak=Max(peak,LocalElbow().DistanceTo(oldElbow));
                minHeight=Min(minHeight,P.Rig.Tip.Y-P.Position.Y);
            }
        }
        Check(P.Rig.Model.Clip=="Walk" && minHeight>.025f && peak<.06f,$"walk, lowest sword tip {minHeight:F2}m, peak elbow step {peak:F3}m");
        P.Position=start;P.Rig.MotionRig.FlatStage=false;
        // Regression check: standing in Gunner mode at low stamina/HP must never compound Chest/Cloak pitch into a 360 flip.
        P.Rehearse(); KeyDown(Key.Key2); PlayerFrames(30);
        P.Hp=20; P.Stamina=5;
        var sk = P.Rig.Model.Bones;
        int chestId = sk.FindBone("Chest"), cloakId = sk.FindBone("Cloak_Top"), hipsId = sk.FindBone("Hips");
        float maxChest = 0, maxCloak = 0, maxHips = 0;
        for (int i = 0; i < 180; i++)
        {
            P.Stamina = 5; P.Tick(Dt); Fx.Tick(Dt);
            maxChest = Max(maxChest, sk.GetBonePoseRotation(chestId).AngleTo(sk.GetBoneRest(chestId).Basis.GetRotationQuaternion()));
            maxCloak = Max(maxCloak, sk.GetBonePoseRotation(cloakId).AngleTo(sk.GetBoneRest(cloakId).Basis.GetRotationQuaternion()));
            maxHips = Max(maxHips, sk.GetBonePoseRotation(hipsId).AngleTo(sk.GetBoneRest(hipsId).Basis.GetRotationQuaternion()));
        }
        Check(P.Gunner && P.Rig.Model.Clip == "AimRevolver" && maxChest < .45f && maxCloak < .65f && maxHips < .25f,
            $"gunner idle chest/cloak/hips bounded ({maxChest:F2}, {maxCloak:F2}, {maxHips:F2} rad)");
    }
}
