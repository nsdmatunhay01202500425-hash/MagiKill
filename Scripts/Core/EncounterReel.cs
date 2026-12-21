// Staged encounter preview using combat ticks, hit events and the live escape HUD.
public sealed partial class EncounterReel
{
    private readonly GameRoot g;
    private PlayerController P => g.Player;
    private readonly Camera3D camera;
    private readonly Label name, detail, counter;
    private readonly EnemyKnight[] actors;
    private readonly bool sample = OS.GetCmdlineUserArgs().Contains("--sample");
    private (string title, string line, float length)[] cuts = [
        ("Undead Marksman","Foot placement   /   escape blink", 2.75f),
        ("Cursed Soldier","Running pursuit   /   sword arts   /   bite escape", 5.65f),
        ("Crimson Magus","Flight   /   ward   /   air dash   /   fire and wind", 6.45f),
        ("Grim Knight","Spear rain   /   golden retrieval   /   lightning thrusts", 11.06f),
        ("Grim Knight","Rift draw   /   impact   /   sweep, slash and thrust", 6.12f),
        ("Varkhen","Umbral blink   /   eclipse sweep", 3.68f)
    ];
    private readonly bool study=OS.GetCmdlineUserArgs().Contains("--duels");
    private readonly bool spears=OS.GetCmdlineUserArgs().Contains("--spears");
    private readonly bool runes=OS.GetCmdlineUserArgs().Any(a=>a is "--runes" or "--spears");
    private readonly bool thunder=OS.GetCmdlineUserArgs().Contains("--thunder");
    private readonly bool arts = OS.GetCmdlineUserArgs().Contains("--arts");
    private int index;
    private bool fired;
    private float time;
    public EncounterReel(GameRoot world)
    {
        g=world;
        MotionReel.Stage(g);
        if(exile || reverseReel)
            foreach(var light in g.GetChildren().OfType<Light3D>())light.LightEnergy*=light is OmniLight3D?.29f:.68f;
        var ground=Add(g,new StaticBody3D { CollisionLayer=1 });
        Collider(ground,new BoxShape3D { Size=V(70,.2f,70) },Y(-.1f));
        g.Sound=Add(g,new ProceduralAudio());
        g.Fx=new(g); g.Player=new(); P.Spawn(g); P.Rig.MotionRig.FlatStage=true;
        camera=P.Camera;
        EnemyKnight Make(Role kind)
        {
            var e=new EnemyKnight();
            e.Spawn(g,V(-23,0,-22+g.Enemies.Count*3),kind);
            e.Rig.MotionRig.FlatStage=true;
            return e;
        }
        if(reverseReel)
        {
            actors=[Make(Role.Soldier),Make(Role.Varkhen),Make(Role.Varkhen),Make(Role.Revenant),Make(Role.Revenant)];
            cuts=ReturnShots;
        }
        else if(exile)
        {
            actors=[Make(Role.Soldier),Make(Role.Soldier),Make(Role.Scourger),Make(Role.Scourger),Make(Role.Varkhen),Make(Role.Revenant),Make(Role.Varkhen),Make(Role.Scourger)];
            cuts=ExileShots;
        }
        else if(flow)
        {
            actors=[Make(Role.Soldier),Make(Role.Revenant),Make(Role.Revenant),Make(Role.Varkhen),Make(Role.Varkhen),Make(Role.Crimson),Make(Role.Scourger)];
            cuts=FlowShots;
        }
        else if(relics)
        {
            actors=[Make(Role.Soldier),Make(Role.Revenant),Make(Role.Revenant),Make(Role.Varkhen),Make(Role.Soldier),Make(Role.Crimson),Make(Role.Scourger)];
            cuts=RelicShots;
        }
        else if(study)
        {
            actors=[Make(Role.Varkhen),Make(Role.Revenant),Make(Role.Varkhen),Make(Role.Revenant),Make(Role.Soldier)];
            cuts=[("Blade exchange","Locked camera   /   seven timed redirects",2.26f),
                ("Grim Knight","Barrage   /   sustained guard",1.56f),
                ("Sword forms","Linked cuts   /   movement study",3.16f),
                ("Spear rain","Volley, right-hand draw and throw",4.48f),
                ("Cursed soldier","Approach and swift arts",2.5f)];
        }
        else if(runes)
        {
            var mage=Make(Role.Revenant);
            actors=spears ? [mage,mage] : [mage,mage,Make(Role.Varkhen),Make(Role.Varkhen)];
            cuts=[
                ("Gold Spear","Spear rain   /   three horizontal volleys",2.12f),
                ("Egyptian Spear","Right-hand catch   /   throw   /   lightning step",3.31f),
                ("Block","Hold right mouse   /   absorb the impact   /   half speed",1.38f),
                ("Deflect","Tap right mouse on each beat   /   turn the blade   /   half speed",2.41f)];
        }
        else if(thunder)
        {
            cuts=[
                ("Varkhen","Crimson crescent   /   seismic slam",3.38f),
                ("Varkhen","Seven sweeps   /   perfect deflects   /   deathblow",3.66f),
                ("Grim Knight","Rear runes   /   the golden tenth",3.99f),
                ("Grim Knight","Lightning God   /   teleport thrusts",6.08f),
                ("The Scourger","Emerald rush   /   sweep, thrust and crush",2.19f),
                ("The Scourger","Flying tackle   /   nine mounted strikes",5.62f)];
            var grim=Make(Role.Revenant);
            actors=[Make(Role.Varkhen),Make(Role.Varkhen),grim,grim,Make(Role.Scourger),Make(Role.Scourger)];
        }
        else actors=[Make(Role.Marksman),Make(Role.Soldier),Make(Role.Crimson),Make(Role.Revenant),Make(Role.Revenant),Make(Role.Varkhen)];
        if(spears) cuts=cuts[..2];
        var canvas=Add(g,new CanvasLayer{Layer=2});
        if(exile || reverseReel)
        {
            var banner=Add(canvas,new ColorRect{Position=new(0,0),Size=new(810,205)});
            banner.Material=new ShaderMaterial{Shader=new Shader{Code="""
                shader_type canvas_item;
                void fragment(){COLOR=vec4(.018,.032,.06,.9*(1.-smoothstep(.25,1.,UV.x))*(1.-smoothstep(.68,1.,UV.y)));}
                """}};
        }
        Label LabelAt(int size,float x,float y,string color)
        {
            var label=Add(canvas,new Label { Position=new(x,y),Modulate=new Color(color) });
            label.AddThemeFontSizeOverride("font_size",size); label.AddThemeConstantOverride("outline_size",4);
            label.AddThemeColorOverride("font_outline_color",new Color("101628a0"));
            return label;
        }
        if(spears) Add(canvas,new ColorRect { Color=new Color("080f1bf5"),Position=new Vector2(0,662),Size=new Vector2(2200,148) });
        if(!spears) LabelAt(17,49,32,"e3be85").Text="M A G I K I L L    /    E N C O U N T E R S";
        name=LabelAt(38,47,59,"ffffff"); detail=LabelAt(21,50,115,"dce8fc");counter=LabelAt(20,1280,36,"ebc98d");
        if(spears)
        {
            name.Position=new(48,680);detail.Position=new(51,735);
            counter.Text="";
        }
        Add(canvas,new HudOverlay { Game=g,Study=true,GuardStudy=runes,Cinematic=relics||exile||reverseReel });
        if (arts) index=3;
        if(relics && OS.GetCmdlineUserArgs().Contains("--pursuit"))index=4;
        if(relics && OS.GetCmdlineUserArgs().Contains("--pin"))index=6;
        if(relics && OS.GetCmdlineUserArgs().Contains("--spatial"))index=2;
        Reset();
    }
    private void Reset()
    {
        time=0;
        if(reverseReel){ResetReturns();return;}
        if(exile){ResetExile();return;}
        if(relics){ResetRelics();return;}
        if(study)
        {
            name.Text=cuts[index].title;detail.Text=cuts[index].line;counter.Text=$"{index+1:00}   /   05";
            foreach(var other in actors){other.TenthSpear?.Hide();other.Hide();other.CollisionLayer=0;other.Position=V(-24,0,-22);}
            P.ResetEncounter(); P.Hp=P.Stamina=100; P.Position=V(0,.01f,index==2?2.2f:index==3?6.5f:index==4?5:1); P.Rotation=default; P.Velocity=default;
            P.Read(new InputEventMouseButton{ButtonIndex=MouseButton.Right,Pressed=false});
            var foe=actors[index]; foe.Show(); foe.CollisionLayer=4;
            foe.Position=V(0,.01f,P.Position.Z-(index switch {0=>2.18f,1=>1.69f,2=>10,3=>6,_=>7.4f}));foe.Rotation=Y(Pi);
            P.Target=foe;camera.Position=P.Position+V(1.33f,2.1f,2.9f);
            P.Aura.Clear();
            if(index==2){foe.Hide();P.Target=null;}
            else if(index!=4)foe.Begin(index switch {0=>"ScarletSeven",1=>"MagicBarrage",_=>"RainingSpears"});
            return;
        }
        if(runes)
        {
            name.Text=cuts[index].title;detail.Text=cuts[index].line;counter.Text=$"{index+1:00}   /   {cuts.Length:00}";
            if(index==1)return;
            foreach(var other in actors)
            {
                other.Hide(); other.CollisionLayer=0; other.Position=V(-24,0,-22);
                other.TenthSpear?.Hide();
            }
            var foe=actors[index];foe.Show();foe.CollisionLayer=4;
            P.ResetEncounter();P.Hp=100;P.Target=foe;g.Toast="";
            P.Position=V(index==0?5:-1.17f,.01f,0); P.Rotation=Y(index==0?Pi/2:-Pi/2);
            P.Velocity=default;
            foe.Position=V(index==0?-1:1.16f,.01f,0); foe.Rotation=Y(index==0?-Pi/2:Pi/2);
            foe.Begin(index switch {0=>"RainingSpears",2=>"Attack2_DoubleSweep",_=>"ScarletSeven"});
            return;
        }
        if(thunder)
        {
            name.Text=cuts[index].title; detail.Text=cuts[index].line;counter.Text=$"{index+1:00}   /   06";
            if(index==3)return;
            foreach(var other in actors) { other.Hide();other.Position=V(-24,0,-22); }
            var e=actors[index];e.Show();
            float d=index switch {0=>6,1=>2.4f,2=>6,4=>7,_=>2.6f};
            P.ResetEncounter(); P.Hp=100; P.Stamina=100; P.Target=e; g.Toast="";
            P.Position=V(-d/2,.01f,0);P.Rotation=Y(-Pi/2);
            e.Position=V(d/2,.01f,0);e.Rotation=Y(Pi/2);
            e.Begin(index switch {0=>"CrimsonWave",1=>"ScarletSeven",2=>"RainingSpears",4=>"DashStaff",_=>"SkyTackle"});
            fired=false;return;
        }
        for(int j=0;j<actors.Length;j++)
        {
            actors[j].Hide(); actors[j].Position=V(-23,0,-22+j*3);
        }
        P.ResetEncounter(); P.Hp=100; P.Visible=index!=0; g.Toast="";
        P.Position=V(index switch {0=>-6.4f,1=>-1.16f,2=>-3,3=>-2.38f,5=>-1.49f,_=>-1.61f},.01f,0);
        P.Rotation=Y(-Pi/2);
        var actor=actors[index]; actor.Show();
        actor.Position=V(index switch {0=>-1.7f,1=>4.85f,2=>1.7f,3=>3.26f,5=>1.36f,_=>1.47f},.012f,0);
        actor.Rotation=Y(Pi/2);
        if(index==0)P.Position=V(-8.4f,.02f,0);
        if(index==2) Add(actor,new OmniLight3D { Position=V(.05f,1.83f,-1.52f),LightColor=new("ffcdad"),OmniRange=3.7f,LightEnergy=2.45f });
        if(index==3)actor.Begin("RainingSpears");
        if(index==4)actor.Begin("ForgeGreatsword");
        if(index==5)actor.Begin("Idle");
        name.Text=cuts[index].title;detail.Text=cuts[index].line;
        counter.Text=arts ? $"{(index==1?4:index-2):00}   /   04" : $"{index+1:00}   /   06";
    }
    private void RuneDemo(float dt)
    {
        var foe=actors[index];
        void Guard(bool down)=>P.Read(new InputEventMouseButton{ButtonIndex=MouseButton.Right,Pressed=down});
        if(index==2 && time==0)Guard(true);
        if(index==3)
            for(int i=0;i<7;i++)
                if(time>=.13f+.27f*i && time-dt<.13f+.27f*i) { Guard(false);Guard(true); }
        P.Tick(dt);foe.Tick(dt);g.Fx.Tick(dt);
        var point=V(1.22f,2.1f,0);
        var view=V(-6.6f,1.16f,-6.37f);
        if(index==1)
        {
            float pull=SmoothStep(1.49f,1.94f,time);
            point=V(1.32f,1.53f,-.32f).Lerp(V(-2,1.26f,0),pull);
            view=V(-2.11f+1.6f*time,.61f,-5.21f).Lerp(V(-.4f,1.78f,-8.86f),pull);
            if(time>1.82f)
            {
                detail.Text="Lightning God   /   spear retrieval and first thrusts";
                point=point.Lerp(V(-5,1.34f,0),SmoothStep(1.86f,2.32f,time));
            }
        }
        if(index<2) { point=point.Rotated(Vector3.Up,Pi); view=view.Rotated(Vector3.Up,Pi); }
        else
        {
            point=V(-.19f,1.17f,0);
            view=V(1.45f-.47f*time,.7f,4.87f);
        }
        if(spears)
        {
            if(index==0)
            {
                point=V(-1.82f,2.31f,0);
                view=V(4.1f-1.2f*time,1.41f,7.38f);
            }
            else
            {
                float follow=SmoothStep(1.56f,2.09f,time);
                point=V(-.91f,1.50f,.48f).Lerp(V(4.04f,1.24f,0),follow);
                view=V(.51f-.61f*time,.38f,3.82f).Lerp(V(.99f,1.48f,6.16f),follow);
                if(time>1.87f)detail.Text="Lightning God   /   teleport pickup";
            }
        }
        camera.Position=point+view;camera.Fov=39;camera.LookAt(point);
        time+=dt;
    }
    private void Thunder(float dt)
    {
        var e=actors[index];
        bool At(float t)=>time>=t && time-dt<t;
        void Button(MouseButton b,bool down)=>P.Read(new InputEventMouseButton{ButtonIndex=b,Pressed=down});
        void Guard()
        {
            Button(MouseButton.Right,false); Button(MouseButton.Right,true);
        }
        if(index==0)
        {
            if(At(.97f))Guard();
            if(At(1.47f))
            {
                P.Position=V(.19f,.01f,0);
                e.Begin("Attack3_OverheadSlam");
            }
        }
        if(index==1)
        {
            for(int i=0;i<7;i++) if(At(.127f+i*.27f))Guard();
            if(At(2.65f))Button(MouseButton.Left,true);
        }
        if(index==3 && e.Action=="GoldThrust" && e.Elapsed>=.094f && e.Elapsed<.12f && e.GodTime<2.9f)Guard();
        if(index==4)
        {
            if(At(.31f))Guard();
            if(At(.81f))e.Begin("StaffCombo");
        }
        if(P.Mounted && !P.Responded && P.StrikePhase>.19f)
        {
            var k=P.CurrentPrompt;
            if(P.Answered==3 || P.Answered==6)k=k=='W'?'S':'W';
            P.Read(new InputEventKey{Pressed=true,Keycode=(Key)k});
        }
        P.Tick(dt); e.Tick(dt); g.Fx.Tick(dt);
        if(!P.Mounted)
        {
            var point=(P.Chest+e.Chest)*.5f;
            var view=V(-2.4f,1.11f,6.5f);
            if(index==0)view=V(-3.64f,1.8f,10.6f-3*SmoothStep(1.48f,1.72f,time));
            if(index==2) {point=V(2,1.95f,0);view=V(-9,1.45f,6.1f);}
            if(index==3) {point=P.Chest+Y(.22f);view=V(-3.5f,2.78f,9.5f);}
            if(index==4)view=V(-2.44f,1.27f,10-3*SmoothStep(0,.7f,time));
            if(index==5)view=V(-3,1.09f,10.6f);
            camera.Position=point+view;camera.Fov=38;camera.LookAt(point);
        }
        time+=dt;
    }
    private void Step(float dt)
    {
        var actor=actors[index];
        if(index==0 && time>1.38f && actor.Escapes==0) P.Position=actor.Position+Vector3.Left*2.7f;
        if(P.Grappler!=null && 6-P.TimeLeft>.27f+.246f*P.Answered)
        {
            var letter=P.Prompts[P.Answered];
            if(P.Answered==2)letter=letter=='D'?'W':'D';
            P.Read(new InputEventKey { Keycode=(Key)letter,Pressed=true });
        }
        if(index==1 && P.Grappler==null && P.Correct==8)g.Toast="Broke free";
        if (index==5 && time>=.41f && !fired)
        {
            fired=true;
            var from=P.Chest;
            var ray=(actor.Chest-from).Normalized();
            actor.NightBlink(ray,.2f);
            g.Fx.Line(from,from+ray*6,"ffd88e",.017f,.14f);
        }
        if (index==5 && time>=.77f && time-dt<.77f) actor.Begin("Attack5_Eclipse");
        P.Hp=PlayerController.MaxHp;
        P.Tick(dt);actor.Tick(dt);g.Fx.Tick(dt);
        var point=index switch
        {
            0=>actor.Chest-Y(.16f),
            1=>P.Chest+V(.77f,.08f,0),
            2=>actor.Chest-Y(.24f),
            3=>V(1.02f,2.81f,0).Lerp(V(-1.24f,1.31f,0),SmoothStep(4.49f,5.83f,time)),
            5=>V(0,1.24f,0).Lerp((P.Chest+actor.Chest)*.5f,SmoothStep(.4f,.85f,time)),
            _=>V(0,3.99f-1.65f*SmoothStep(1,1.78f,time),0)
        };
        var view=index switch
        {
            0=>V(-2.4f,.36f,4.8f),1=>V(-.55f,.51f,6.1f),2=>V(-2.21f,.62f,6.38f),
            3=>V(-6.3f,1.85f,10.86f).Lerp(V(-1.91f,1.03f,7.32f),SmoothStep(4.2f,5.89f,time)),
            5=>V(-2.71f,1.28f,8.79f).Lerp(V(-6.1f,1.54f,6.69f),SmoothStep(.43f,1.22f,time)),
            _=>V(-1.75f,1.25f,15.3f-5.75f*SmoothStep(1,1.78f,time))
        };
        camera.Fov=index==3 ? 43:37;
        camera.Position=point+view; camera.LookAt(point);
        time+=dt;
    }
    private void Duel(float dt)
    {
        var foe=actors[index];
        void Button(MouseButton b,bool down=true)=>P.Read(new InputEventMouseButton{ButtonIndex=b,Pressed=down});
        if(index==0) for(int i=0;i<7;i++)
            if(time>=.13f+.27f*i && time-dt<.13f+.27f*i){Button(MouseButton.Right,false);Button(MouseButton.Right);}
        if((index==1 || index==4) && time==0)Button(MouseButton.Right);
        if(index==2 && time==0) P.Read(new InputEventKey{Keycode=Key.E,Pressed=true});
        if(index==2 && time<2.85f)Button(MouseButton.Left);
        P.Tick(dt);if(index!=2)foe.Tick(dt);g.Fx.Tick(dt);
        if(index==2)
        {
            var point=P.Chest-Y(.16f);
            camera.Position=point+V(3.8f,1.52f,3.07f).Rotated(Vector3.Up,-.06f*time);
            camera.LookAt(point);camera.Fov=39;
        }
        if(index==3)
        {
            var point=foe.Chest+Y(.9f-.61f*SmoothStep(1.7f,2.5f,time));
            camera.Position=point+V(-5.7f,.98f,6.27f).Lerp(V(-3.88f,.4f,3.61f),SmoothStep(1.7f,2.7f,time));
            camera.LookAt(point);camera.Fov=46;
        }
        time+=dt;
    }
    public void Tick(float dt)
    {
        for(int i=0;i<(sample?5:1);i++)
        {
            if(reverseReel)ShowReturns(dt*(index switch {0=>.95f,1=>.76f,2=>.62f,3=>.53f,_=>.75f}));else if(exile)Exile(dt*(index==0?.78f:index==1?.63f:index==6?.66f:.86f));else if(flow)Flow(dt*(index switch {0=>.83f,1=>.82f,2=>.77f,3=>.81f,4=>.72f,_=>1}));else if(relics)Relics(dt*(index==0 ? .81f:1));else if(spears)RuneDemo(dt*.65f);else if(study)Duel(dt*(index==3 || index==4 ? 1 : .67f));else if(runes)RuneDemo(dt*(index>=2?.5f:1));else if(thunder)Thunder(dt);else Step(dt);
            if(time<cuts[index].length)continue;
            index=arts && index==5 ? 1 : arts && index==1 ? cuts.Length : index+1;
            if(index==cuts.Length || (relics && index==5 && OS.GetCmdlineUserArgs().Any(a=>a is "--pursuit" or "--spatial")))
            {
                g.CloseReel();
                return;
            }
            Reset();
        }
    }
}
