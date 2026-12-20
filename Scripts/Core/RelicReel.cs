public sealed partial class EncounterReel
{
    private readonly bool flow=OS.GetCmdlineUserArgs().Contains("--flow");
    private readonly bool relics=OS.GetCmdlineUserArgs().Any(a=>a is "--relics" or "--flow");
    private static readonly (string title,string line,float length)[] RelicShots=[
        ("Stone Sword","Linked cuts    /    R to finish",3.78f),
        ("Demon Sword","Grim Knight    /    aerial draw and slam",2.82f),
        ("Spatial spear","Grim Knight    /    rush, orbit and vault",4.9f),
        ("Crimson sky","Varkhen    /    leaping cleave and four aerial sweeps",3.58f),
        ("Cursed Soldier","Running pursuit    /    swift sword arts",2.22f),
        ("Crimson Magus","Hand ward    /    frontal interception",1.84f),
        ("The Scourger","Pinned    /    evade each staff strike",5.29f)
    ];
    private void ResetRelics()
    {
        foreach(var e in actors)
        {
            e.SlamBlade?.Hide();e.TenthSpear?.Hide();e.Hide();
            e.CollisionLayer=0;e.Position=V(-23,0,-22);
        }
        name.Text=cuts[index].title;detail.Text=cuts[index].line;counter.Text=$"{index+1:00}   /   07";
        var foe=actors[index];
        P.ResetEncounter();P.Hp=P.Stamina=P.Mana=100;P.Aura.Clear();
        P.Read(new InputEventMouseButton{ButtonIndex=MouseButton.Right,Pressed=false});
        float gap=index switch {0=>6.72f,1=>3.66f,2=>7.63f,3=>5.8f,4=>7.98f,5=>10,_=>2.35f};
        P.Position=V(-gap*.5f,.012f,0);P.Velocity=default;P.Rotation=Y(-Pi/2);
        foe.Position=V(gap*.5f,.012f,0);foe.Rotation=Y(Pi/2);
        P.Target=foe;
        if(flow) { ResetFlow(foe); return; }
        if(index==0)return;
        foe.Show();foe.CollisionLayer=4;
        if(index==1)foe.Begin("ForgeGreatsword");
        if(index==2)foe.Begin("SummonSpearFromSpace");
        if(index==3)foe.Begin("VaultBreaker");
        if(index==6) {P.Rotation=Y(Pi/2);foe.Position=P.Position-Vector3.Right*gap;foe.Begin("SkyTackle");}
    }
    private void Relics(float dt)
    {
        bool At(float t)=>time>=t && time-dt<t;
        var foe=actors[index];P.Hp=P.Stamina=100;
        void KeyPress(Key k)=>P.Read(new InputEventKey{Keycode=k,Pressed=true});
        if(index==0)
        {
            if(At(1.54f))KeyPress(Key.E);
            if(At(.14f)||At(.39f)||At(1.73f)||At(1.96f)||At(2.33f))
                P.Read(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true});
            if(At(.76f)||At(2.71f))KeyPress(Key.R);
        }
        if(index is 1 or 3 or 4 && time==0)
            P.Read(new InputEventMouseButton{ButtonIndex=MouseButton.Right,Pressed=true});
        if(index==5 && At(.87f))foe.Begin("CrimsonHover");
        if(index==3 && At(1.39f))foe.Begin("SkyReaver");
        if(index==5 && (At(.48f)||At(.91f)||At(1.47f)))
            g.Fx.Shoot(P.Chest,(foe.Chest-P.Chest).Normalized(),g.Spells[Ammo.StandardBullet]);
        if(P.Mounted && !P.Responded && P.StrikePhase>.12f)KeyPress((Key)P.CurrentPrompt);
        P.Tick(dt); if(index!=0)foe.Tick(dt);g.Fx.Tick(dt);
        if(!P.Mounted)
        {
            var mid=Flat((P.Position+foe.Position)*.5f);
            var point=index switch {
                0=>P.Position+V(.4f,1.13f,0),
                1=>mid+Y(1.48f+2.44f*SmoothStep(.08f,.6f,time)*(1-SmoothStep(1.12f,1.56f,time))),
                2=>mid+Y(1.39f+Max(0,foe.Position.Y)*.93f),
                3=>mid+Y(1.59f+Max(0,foe.Position.Y)*.56f),
                4=>foe.Position.Lerp(P.Position,.24f)+Y(1.12f),
                5=>foe.Chest+Y(.18f),
                _=>mid+Y(1.08f)
            };
            var view=index switch {
                0=>V(2.27f,.82f,4.73f).Rotated(Vector3.Up,-time*.13f),
                1=>V(-2.32f,.76f,7.26f+3.96f*SmoothStep(.06f,.68f,time)*(1-SmoothStep(1.18f,1.86f,time))),
                2=>V(-1.1f,1.44f,7.34f+2.35f*(1-SmoothStep(1.62f,2.64f,time))).Rotated(Vector3.Up,-.78f*SmoothStep(2.8f,3.83f,time)),
                3=>V(-2,1.24f,8.65f),
                4=>V(-1.3f,.52f,5.41f),
                5=>V(-3.34f,-.82f,2.86f),
                _=>V(-2.5f,.36f,7+2.8f*SmoothStep(4.36f,4.97f,time))
            };
            camera.Position=point+view;camera.LookAt(point);camera.Fov=39;
        }
        time+=dt;
    }
}
