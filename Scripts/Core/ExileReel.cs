public sealed partial class EncounterReel
{
    private readonly bool exile=OS.GetCmdlineUserArgs().Contains("--exile");
    private static readonly (string title,string line,float length)[] ExileShots=[
        ("Stone Sword","The exile    /    hand placement and guard",2.21f),
        ("Street fighting","False retreat    /    dirty kick",1.73f),
        ("Primal Spear","The Scourger    /    throw and recall",1.75f),
        ("The Scourger","Sweep    /    thrust    /    crush",1.34f),
        ("Cataclysm","Varkhen    /    advancing ruptures",2.13f),
        ("Hundred Fists","Grim Knight    /    lightning barrage",2.35f),
        ("Stolen Arts","The exile    /    lightning martial arts",1.15f),
        ("Untouchable","Primal Spear Arts    /    crimson sweep",2.42f)
    ];
    private void ResetExile()
    {
        foreach(var other in actors){other.Hide();other.CollisionLayer=0;other.Position=V(-26,0,-24);}
        name.Text=cuts[index].title;detail.Text=cuts[index].line;counter.Text=$"{index+1:00}   /   {cuts.Length:00}";
        var foe=actors[index];
        P.Rehearse();float gap=index switch{0=>8,1=>2.27f,2=>5.4f,3=>2.38f,4=>5.5f,5=>2.4f,6=>3.3f,_=>3.56f};
        P.Position=V(-gap*.5f,.01f,0);P.Rotation=Y(-Pi/2);P.Target=foe;
        foe.Position=V(gap*.5f,.01f,0);foe.Rotation=Y(Pi/2);
        if(index==0)return;
        foe.Show();foe.CollisionLayer=4;
        if(index is 1 or 6 or 7)foe.Stagger(4);
        else foe.Begin(index switch{2=>"Recall",3=>"StaffCombo",4=>"Cataclysm",_=>"HundredFists"});
        if(index>=6)
        {
            foreach(var a in new[]{Art.Primal,Art.Crescent,Art.StormFist})
            {int id=(int)a;P.Book.Seen[id]=2;P.Book.Understood[id]=true;P.Book.Practice[id]=5;}
            if(index==7)P.Book.Links[Art.Primal]=Art.Crescent;
        }
    }
    private void Exile(float dt)
    {
        bool At(float t)=>time>=t && time-dt<t;
        var foe=actors[index];
        P.Hp=index==7?28:100;P.Stamina=100;
        void Guard(bool pressed)=>P.Read(new InputEventMouseButton{ButtonIndex=MouseButton.Right,Pressed=pressed});
        if(index==0){if(At(1.42f))Guard(true);if(At(1.86f))Guard(false);}
        if(index==1){if(At(.07f))P.BeginArt(Art.Retreat);if(At(1.06f))P.BeginArt(Art.Kick);}
        if(index is >=2 and <=5 && time==0)Guard(true);
        if(index==6 && At(.08f))P.BeginArt(Art.StormFist);
        if(index==7)
        {
            if(time==0)P.Read(new InputEventKey{Keycode=Key.U,Pressed=true});
            if(At(.48f))P.BeginArt(Art.Primal);
            if(At(1.63f))P.BeginArt(Art.Crescent);
        }
        P.Tick(dt);if(index!=0)foe.Tick(dt);g.Fx.Tick(dt);g.Toast="";
        var mid=Flat((P.Position+foe.Position)*.5f);
        var aim=mid+Y(index==3?1.42f:1.17f);
        var view=index switch{
            1=>V(.42f,1.12f,4.86f+1.92f*Sin(time*Pi/1.73f)),
            2=>V(-1.08f,1.67f,7.74f),
            3=>V(-1.77f,.32f,5.86f),
            4=>V(-3.52f,3.49f,8.35f),
            5=>V(-.87f,1.16f,4.73f).Rotated(Vector3.Up,time*.35f),
            6=>V(1.08f,.58f,5.48f-1.15f*time),
            _=>V(1.35f,1.13f,6.54f).Rotated(Vector3.Up,-time*.23f)};
        if(index==0)
        {
            float t=SmoothStep(.79f,1.61f,time);
            aim=P.Rig.At("WeaponSocket_R").Lerp(P.Chest+Vector3.Right*.32f,t);
            view=V(.22f,.16f,.66f).Lerp(V(2.65f,.73f,3.1f),t).Rotated(Vector3.Up,-.23f*time);
        }
        camera.Position=aim+view;camera.LookAt(aim);camera.Fov=39;
        time+=dt;
    }
}
