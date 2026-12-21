public sealed partial class EncounterReel
{
    private readonly bool reverseReel=OS.GetCmdlineUserArgs().Contains("--returns");
    private static readonly (string title,string line,float length)[] ReturnShots=[
        ("The exile","Alt + move    /    sword carry into a moving guard",3.26f),
        ("Steel on steel","Hold to block    /    tap on impact to redirect",2.26f),
        ("Crimson return","Varkhen    /    planted pivot and overarm throw",1.21f),
        ("Golden return","Grim Knight    /    turn and palm strike",1.13f),
        ("Projectile reversal","Tap C before impact    /    two timed catches",3.23f)
    ];
    private int cueTick,startingCount;
    private void ResetReturns()
    {
        foreach(var enemy in actors){enemy.Hide();enemy.CollisionLayer=0;enemy.Position=V(-24,0,-22);}
        P.Show();P.Rehearse();P.EnablePractice();cueTick=0;startingCount=g.Fx.BossReturns+g.Fx.PlayerReturns;
        name.Text=cuts[index].title;detail.Text=cuts[index].line;counter.Text=$"{index+1:00}   /   05";
        var foe=actors[index];
        float gap=index==1?2.15f:index==4?6.5f:7.3f;
        P.Position=V(-gap*.5f,.01f,0);P.Rotation=Y(-Pi/2);P.Target=foe;
        foe.Position=V(gap*.5f,.01f,0);foe.Rotation=Y(Pi/2);
        g.Fx.ScriptedRoll=.05f;
        if(index==0)return;
        foe.Show();foe.CollisionLayer=4;
        foe.Begin(index==1?"ScarletSeven":"Idle");
    }
    private void ShowReturns(float dt)
    {
        bool At(float t)=>time>=t && time-dt<t;
        var foe=actors[index];
        void Guard(bool value)=>P.Read(new InputEventMouseButton{ButtonIndex=MouseButton.Right,Pressed=value});
        if(index==0 && time<1.73f)
        {
            float speed=1.82f*(1-SmoothStep(1.54f,1.73f,time));
            P.Position+=Vector3.Right*dt*speed;
            P.Rig.Hero(dt,speed,-1,0,false,false,0,0,false,false,0,0,Vector3.Right*speed);
        }
        else
        {
            if(index==0 && At(1.73f))Guard(true);
            if(index==1)
            {
                if(time==0)Guard(true);
                for(int j=2;j<7;j++)if(At(.125f+.27f*j)){Guard(false);Guard(true);}
            }
            if(index>=2 && time==0)P.Read(new InputEventKey{Keycode=Key.Key2,Pressed=true});
            if(index>=2 && At(.06f))
            {
                var muzzle=P.Rig.Muzzle;
                g.Fx.Shoot(muzzle,(foe.Chest-muzzle).Normalized(),g.Spells[Ammo.FireballCartridge]);
            }
            if(index==4)
            {
                if(g.Fx.CatchIncoming)
                {
                    if(++cueTick==2)
                    {
                        P.Read(new InputEventKey{Keycode=Key.C,Pressed=true});
                        P.Read(new InputEventKey{Keycode=Key.C,Pressed=false});
                    }
                }
                else cueTick=0;
                var n=g.Fx.BossReturns+g.Fx.PlayerReturns-startingCount;
                if(n>0)detail.Text=n switch {1=>"Grim Knight    /    1.5×",2=>"Timed C    /    2.25×",3=>"Grim Knight    /    2.5×",_=>"Final return    /    unstable impact"};
            }
            P.Tick(dt);
            if(index==1 || foe.Action=="Reversal")foe.Tick(dt);
        }
        g.Fx.Tick(dt);g.Toast="";
        var mid=(P.Position+foe.Position)*.5f;
        var point=index switch {0=>P.Position+V(.26f,1.05f,0),1=>mid+Y(1.24f),2 or 3=>foe.Chest+V(-.23f,-.01f,0),_=>mid+Y(1.16f)};
        var view=index switch{0=>V(1.88f,.51f,3.71f).Rotated(Vector3.Up,-time*.29f),1=>V(-1.6f,.92f,5.26f),
            2 or 3=>V(-2.03f,.56f,4.27f).Rotated(Vector3.Up,time*.27f),_=>V(.3f,1.34f,8.18f)};
        camera.Position=point+view;camera.LookAt(point);camera.Fov=38;
        time+=dt;
        if(time>=cuts[index].length)GD.Print($"Scene {index+1} | {g.Fx.BossReturns} boss, {g.Fx.PlayerReturns} player, {g.Fx.FinalBursts} final");
    }
}
