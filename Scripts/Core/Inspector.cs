// A private display rig keeps scrubbing independent of the live combat state.
public sealed class Inspector
{
    private readonly GameRoot g;
    private readonly Node3D root;
    private readonly Camera3D camera;
    private readonly Label title,readout;
    private KnightRig rig=null!;
    private Node3D? prop;
    private string[] clips=[];
    private int role,index;
    private bool paused,drag;
    private float time,speed=1,yaw=.61f,pitch=.07f,zoom=4.6f;
    private int focus;
    public Inspector(GameRoot game)
    {
        g=game;
        root=Pivot(g,Y(160));camera=Add(root,new Camera3D{Current=true,Near=.018f,Far=19,Fov=39});
        Add(root,new OmniLight3D{Position=V(1,3,-2),LightEnergy=3,OmniRange=9,LightColor=new Color("ffe6c9")});
        Add(root,new OmniLight3D{Position=V(-3,2,2),LightEnergy=2,OmniRange=8,LightColor=new Color("9ac6ff")});
        var backdrop=Oval(root,Mat("17212e"),default,Vector3.One*14);
        ((StandardMaterial3D)backdrop.MaterialOverride).CullMode=BaseMaterial3D.CullModeEnum.Front;
        Box(root,Mat("363a3e"),Y(-.04f),V(14,.08f,14));
        var layer=Add(root,new CanvasLayer{Layer=14});
        Label LabelAt(float y,int size)
        {
            var n=Add(layer,new Label{Position=new(42,y)});
            n.AddThemeFontSizeOverride("font_size",size);n.AddThemeConstantOverride("outline_size",4);return n;
        }
        title=LabelAt(30,25);readout=LabelAt(72,16);
        LabelAt(741,16).Text="← →   Clip      ↑ ↓   Actor      Drag   Orbit      Wheel   Zoom      H   Hands      Space   Pause      , .   Frame      R   Speed      Esc   Back";
        Load();
    }
    private void Load()
    {
        rig?.Root.QueueFree();
        rig=new KnightRig(root,(Role)role);
        clips=rig.Model.Player.GetAnimationList().Select(s=>s.ToString()).OrderBy(n=>n=="StreetGuard"?0:n=="Idle"?1:2).ThenBy(s=>s).ToArray();
        index=0;focus=0;zoom=4.6f;Select();
    }
    private void Select()
    {
        time=0;string move=clips[index];prop?.QueueFree();prop=null;
        rig.Model.Play(move,0,1,true);
        if(role==0)
        {
            rig.Sword.Rotation=V(DegToRad(113),0,0);
            rig.Gun.Visible=move is "AimRevolver" or "Reload" or "ShootRecoil" or "CrossDraw";
            rig.Sword.Visible=!rig.Gun.Visible && move is not ("PinnedGuard" or "KickFree" or "Boot" or "PalmRush");
        }
        if(rig.Kind==Role.Scourger)
        {
            if(rig.Model.Sockets.TryGetValue("Object_142",out var axe))axe.Hide();
            prop=Primal.Make(rig.Root);
        }
        if(rig.Kind==Role.Revenant && move.Contains("Spear"))prop=g.Fx.Weapons.Instance(rig.Root,move=="SpearPickup");
        if(move is "ForgeGreatsword" or "SwordTrinity")prop=RelicBlades.Demon(rig.Root);
    }
    public void Close(){root.QueueFree();g.Player.Camera.Current=true;}
    public void InputEvent(InputEvent input)
    {
        if(input is InputEventMouseButton b)
        {
            if(b.ButtonIndex==MouseButton.Left)drag=b.Pressed;
            if(b.Pressed && b.ButtonIndex==MouseButton.WheelUp)zoom=Max(.16f,zoom*.87f);
            if(b.Pressed && b.ButtonIndex==MouseButton.WheelDown)zoom=Min(10,zoom*1.15f);
        }
        if(input is InputEventMouseMotion m && drag){yaw+=m.Relative.X*.009f;pitch=Clamp(pitch+m.Relative.Y*.009f,-1.45f,1.45f);}
        if(input is not InputEventKey{Pressed:true} key)return;
        switch(key.Keycode)
        {
            case Key.Up:case Key.Down:role=(role+(key.Keycode==Key.Up?7:1))%8;Load();break;
            case Key.Left:case Key.Right:index=(index+(key.Keycode==Key.Left?clips.Length-1:1))%clips.Length;Select();break;
            case Key.Space:paused=!paused;break;
            case Key.R:speed=speed==1?.5f:speed==.5f?.25f:speed==.25f?.1f:1;break;
            case Key.H:focus=(focus+1)%3;zoom=focus==0?4.6f:.49f;break;
            case Key.Comma:case Key.Period:paused=true;time=PosMod(time+(key.Keycode==Key.Comma?-1:1)/60f,rig.Model.Length(clips[index]));break;
        }
    }
    public void Tick(float dt)
    {
        string move=clips[index];float duration=rig.Model.Length(move);
        if(!paused)time=PosMod(time+dt*speed,duration);
        var m=rig.Model;m.Player.Advance(.001);m.Player.Seek(time,true);m.Sync();
        Vector3 Hand(bool right)
        {
            var socket=rig.Kind switch {Role.Revenant=>"FistAnchor_",Role.Scourger=>"ClawAnchor_",_=>"WeaponSocket_"};
            if(m.Sockets.TryGetValue(socket+(right?"R":"L"),out var n))return n.GlobalPosition;
            return m.Sockets.TryGetValue("BladeBase",out n)?n.GlobalPosition:rig.Root.GlobalPosition+Y(1);
        }
        if(role==0)rig.MotionRig.Grip(0,rig.Gun.Visible,move is "Idle" or "Parry",move=="ShootRecoil");
        if(prop!=null)
        {
            if(rig.Kind==Role.Scourger)prop.GlobalTransform=new(SpearModels.Horizontal(V(.4f,.18f,-1).Normalized()),Hand(true));
            else
            {
                var h=m.Bones.GlobalTransform*m.Bones.GetBoneGlobalPose(m.Bones.FindBone("Hand_R"));
                prop.GlobalTransform=new(h.Basis.Orthonormalized(),h.Origin+(move.Contains("Spear")?h.Basis.Y*2.18f:default));
            }
        }
        var p=focus==0?rig.Root.GlobalPosition+Y(CharacterModel.Height(rig.Kind)*.55f):Hand(focus==1);
        camera.GlobalPosition=p+V(Sin(yaw)*Cos(pitch),Sin(pitch),-Cos(yaw)*Cos(pitch))*zoom;
        camera.LookAt(p);
        title.Text=$"{rig.Kind}     /     {move}      {index+1} of {clips.Length}";
        readout.Text=$"{time:F3}  /  {duration:F3} s      {(paused?"PAUSED":speed+"×")}      {m.Bones.GetBoneCount()} bones      Raw clip";
    }
}
