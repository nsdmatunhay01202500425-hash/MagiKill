public partial class HudOverlay
{
    private void ArenaMenu(PracticeArena lab)
    {
        float x=(screen.X-644)*.5f,y=(screen.Y-654)*.5f;
        DrawRect(new(0,0,screen.X,screen.Y),new Color("080b1192"));
        DrawRect(new(x,y,644,654),new Color("0e141bf6"));
        DrawRect(new(x+6,y+6,632,642),new Color("806343"),false,1);
        Diamond(new(x+44,y+45),10,gold);
        Text("M A G I K I L L     /     T R A I N I N G",x+70,y+51,16,gold);
        Text("Sparring ground",x+34,y+106,36,ivory);
        string[] labels=["Opponent","Attack","Starting distance","Aggression","Player","Game speed","Hitboxes & timing"];
        var values=lab.Values;
        for(int i=0;i<9;i++)
        {
            float top=y+137+i*48;
            bool active=i==lab.Row;
            if(active)DrawRect(new(x+24,top,596,45),new Color("553e25"));
            if(active)DrawRect(new(x+24,top,3,45),gold);
            if(i<7)
            {
                Text(labels[i],x+42,top+30,18,active?ivory:new Color("b7b8b6"));
                Text("‹",x+273,top+30,23,gold);Text("›",x+588,top+30,23,gold);
                Text(values[i],x+436,top+30,18,ivory,true);
            }
            else Text(values[i],x+322,top+30,18,i==7?gold:ivory,true);
        }
        DrawLine(new(x+36,y+579),new(x+608,y+579),new Color("544737"));
        Text("↑ ↓   Select      /      ← →   Change      /      Enter   Start      /      Esc   Resume",x+322,y+610,15,gold,true);
        Text("Choose Adaptive AI for a full duel. Passive waits for F7.",x+322,y+634,14,new Color("afbabd"),true);
    }
    private void ArenaHud(PracticeArena lab)
    {
        var e=lab.Rival;
        Text(lab.Status,screen.X-350,42,15,gold);
        Text("F6   Setup     F7   Replay     F2   AI     F4   Refill",screen.X-350,68,14,ivory);
        Text("F3   Hitboxes     F9   Camera     F10   Speed",screen.X-350,91,14,ivory);
        if(lab.Free)Text("WASD   Fly    /    Q E   Height    /    Shift   Fast",screen.X/2,115,16,gold,true);
        if(!e.Alive)Text("F7    Summon again",screen.X*.5f,screen.Y*.33f,21,gold,true);
        if(!lab.Inspect)return;
        var cam=GetViewport().GetCamera3D();
        Color cyan=new Color("73eada"),red=new Color("ff7662");
        void Line(Vector3 a,Vector3 b,Color c,float w=1.5f)
        {
            if(!cam.IsPositionBehind(a)&&!cam.IsPositionBehind(b))
                DrawLine(cam.UnprojectPosition(a),cam.UnprojectPosition(b),c,w,true);
        }
        void Ring(Vector3 p,float r,Color c,float angle=Pi,float yaw=0)
        {
            var v=p+Facing(yaw-angle)*r;
            for(int i=1;i<=32;i++)
            {
                var n=p+Facing(yaw-angle+2*angle*i/32)*r;Line(v,n,c);v=n;
            }
            if(angle<Pi){Line(p,v,c);Line(p,p+Facing(yaw-angle)*r,c);}
        }
        void Body(Vector3 p,float height,float radius,Color c)
        {
            var a=p+Y(radius);var b=p+Y(height-radius);
            Ring(a,radius,c);Ring(b,radius,c);
            for(int j=0;j<4;j++)
            {
                var dir=Facing(j*Pi/2)*radius;
                Line(a+dir,b+dir,c);
                for(int k=0;k<6;k++){
                    float f=k*Pi/12,h=(k+1)*Pi/12;
                    Line(b+dir*Cos(f)+Y(radius*Sin(f)),b+dir*Cos(h)+Y(radius*Sin(h)),c);
                    Line(a+dir*Cos(f)-Y(radius*Sin(f)),a+dir*Cos(h)-Y(radius*Sin(h)),c);
                }
            }
        }
        Body(P.Position,1.78f,.36f,cyan);
        if(P.Rig.Sword.Visible)Line(P.Rig.BladeBase,P.Rig.Tip,P.IncomingSlash?gold:cyan,3);
        if(e.Alive)
        {
            Body(e.Position,CharacterModel.Height(e.Kind),e.Kind==Role.Scourger?.63f:.36f,red);
            if(e.ContactLife>0)Ring(e.ContactAt,e.ContactRadius,red,e.Omni?Pi:Acos(.14f),e.ContactYaw);
        }
        DrawRect(new(24,205,340,169),ink);
        Text(PracticeArena.Pretty(e.Action==""?e.Rig.Model.Clip:e.Action),38,232,17,ivory);
        Text($"Clip   {e.Rig.Model.Player.CurrentAnimationPosition:F2} s      Gap   {P.Position.DistanceTo(e.Position):F1} m",38,257,15,red);
        Text($"Deflect    {P.Parry.Remaining*1000:0} / 190 ms         {P.GuardFeedback}",38,282,15,cyan);
        Text(e.Odds,38,307,15,gold);
        Text(e.OddsMore,38,332,14,ivory);
        Text(lab.Restricted?"Controlled drill":"Tactics    /    "+e.Readout,38,357,14,cyan);
    }
}
public partial class EnemyKnight
{
    internal Vector3 ContactAt;
    internal float ContactLife,ContactRadius,ContactYaw;
    internal bool Omni;
    internal string Odds=>Kind is Role.Varkhen or Role.Revenant
        ? $"Parry   {(Kind==Role.Varkhen?55:35)}%     /     Lean   {(leanWait>0?"rest":"50%")}"
        : $"Lean   {(leanWait>0?"rest":SlipChance(Hp/MaxHp).ToString("0%"))}     /     Evasive step   34–48%";
    internal string OddsMore=>Kind is Role.Varkhen or Role.Revenant
        ? $"Spell catch   {(catchRest>0?"rest":"40%")}     /     Blink   {(Kind==Role.Varkhen?20:25)}%"
        : Kind==Role.Scourger?$"Projectile blinks   {7-Chain} left":"Odds shown when eligible";
}
