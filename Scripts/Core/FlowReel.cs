public sealed partial class EncounterReel
{
    private static readonly (string title,string line,float length)[] FlowShots=[
        ("Stone Sword","Grip    /    carry    /    linked cuts",4.48f),
        ("Grim Knight","Demon Sword    /    aerial draw",2.14f),
        ("Grim Knight","Spear vault    /    descending strike",1.49f),
        ("Varkhen","Four releases    /    airborne recoil",2.71f),
        ("Varkhen","Shoulder roll    /    returning cut",1.76f),
        ("Crimson Magus","Takeoff    /    ward    /    air dash",2.74f),
        ("The Scourger","Pinned    /    four defensive responses",5.31f)
    ];
    private void ResetFlow(EnemyKnight foe)
    {
        float gap=index switch {0=>17,1=>3.58f,2=>4.53f,3=>4.1f,4=>2.32f,5=>6.2f,_=>2.35f};
        P.Position=V(index==0?-3:-gap*.5f,.01f,0);
        foe.Position=V(gap*.5f,.01f,0);
        if(index==0)return;
        foe.Show();foe.CollisionLayer=4;
        if(index==1)foe.Begin("ForgeGreatsword");
        if(index==2)
        {
            foe.Begin("SpearThrustCombo");
            // Prime the normal spatial handoff for an isolated close-up.
            for(int i=0;i<100 && !foe.SpatialMode;i++)foe.Tick(1f/60);
            foe.Position=V(2.26f,.01f,0);foe.Begin("SpearVault");
            P.ResetEncounter();
        }
        if(index==3)foe.Begin("SkyReaver");
        if(index==6){P.Rotation=Y(Pi/2);foe.Position=P.Position-Vector3.Right*gap;foe.Begin("SkyTackle");}
    }
    private void Flow(float dt)
    {
        bool At(float t)=>time>=t && time-dt<t;
        var foe=actors[index];P.Hp=P.Stamina=100;
        void Tap(Key k)=>P.Read(new InputEventKey{Keycode=k,Pressed=true});
        void Button(MouseButton b,bool down=true)=>P.Read(new InputEventMouseButton{ButtonIndex=b,Pressed=down});
        if(index==0)
        {
            if(At(1.86f))Button(MouseButton.Right);
            if(At(2.21f))Button(MouseButton.Right,false);
            if(At(2.36f)||At(2.62f)||At(2.99f))Button(MouseButton.Left);
            if(At(3.42f))Tap(Key.R);
        }
        if(index is 1 or 2 or 3 or 4 && time==0) Button(MouseButton.Right);
        if(index==4 && At(.12f))foe.StepAway(false,true);
        if(index==5 && (At(.57f)||At(.77f)))g.Fx.Shoot(P.Chest,(foe.Chest-P.Chest).Normalized(),g.Spells[Ammo.StandardBullet]);
        if(P.Mounted && !P.Responded)
        {
            P.Prompts[P.Answered]="AWDSDAWAS"[P.Answered];
            if(P.StrikePhase>.095f)Tap((Key)P.CurrentPrompt);
        }
        if(index==0 && time is >=.73f and <1.73f)
        {
            float speed=4.38f*SmoothStep(.73f,.85f,time)*(1-SmoothStep(1.52f,1.73f,time));
            P.Position+=Vector3.Right*(dt*speed);
            P.Rig.Hero(dt,speed,-1,0,false,false,0,0,false,false,0,0,Vector3.Right*speed);
        }
        else P.Tick(dt);
        if(index!=0 && (index!=4 || time>=.12f))foe.Tick(dt);
        g.Fx.Tick(dt);
        if(!P.Mounted)
        {
            var mid=Flat((P.Position+foe.Position)*.5f);
            float air=Max(0,foe.Position.Y);
            var point=index switch {
                0=>P.Position+V(.46f-.54f*SmoothStep(.66f,.88f,time)+.54f*SmoothStep(1.46f,1.78f,time),1.14f+.22f*SmoothStep(2.2f,2.7f,time),0),
                1=>mid+V(.42f,1.55f+.91f*air,0),
                2=>mid+Y(1.41f+.92f*air),
                3=>mid+Y(1.28f+.63f*air),
                4=>mid+Y(1.19f),
                5=>foe.Chest+Y(.12f),
                _=>mid+Y(1.1f)
            };
            var view=index switch {
                0=>V(2.4f,.61f,3.31f+1.18f*SmoothStep(.5f,1.19f,time)).Rotated(Vector3.Up,-.167f*time),
                1=>V(-1.74f,.86f,7.54f+1.66f*air),
                2=>V(-1.59f,.81f,7.32f+1.72f*air),
                3=>V(-1.51f,1.07f,8.24f),
                4=>V(2.64f,1.4f,5.68f),
                5=>V(-.97f,-.31f,4.85f),
                _=>V(-2.5f,.36f,7+2.8f*SmoothStep(4.36f,4.97f,time))
            };
            camera.Position=point+view;camera.LookAt(point);camera.Fov=39;
        }
        time+=dt;
    }
}
