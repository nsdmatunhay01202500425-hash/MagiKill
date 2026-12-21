// Optional landmarks in the field. The arena never constructs or saves them.
internal sealed class Waystones
{
    private static readonly (int x,int z,string title,string note)[] places=[
        (-13,9,"The Concealed Hearth","Under a friend’s veil I hid in plain sight, biting back tears as the Heretic Corps left."),
        (16,-11,"The Gunsmith’s Vow","He held neither Aura nor Mana—yet forged the Masterpiece so ordinary men could answer the Blessed."),
        (-25,-24,"The Erased Crown","An Aura King and a Magic Queen once defied heaven’s law. Their forgotten blood now wakes in mine.")
    ];
    private const string SavePath="user://exile-stones.cfg";
    private readonly GameRoot game;
    private readonly List<Node3D> pillars=[];
    private readonly List<StandardMaterial3D> cores=[];
    private readonly bool[] visited=new bool[3];
    private int nearest;
    private float closing;
    internal int Count=>visited.Count(v=>v);
    internal string Line="";
    internal string Memory="";
    internal Waystones(GameRoot g)
    {
        game=g;
        var save=new ConfigFile();
        if(!g.Player.Practice && save.Load(SavePath)==Error.Ok)
            for(int i=0;i<places.Length;i++)visited[i]=save.GetValue("road","stone"+i,false).AsBool();
        foreach(var (x,z,_,_) in places)
        {
            var baseNode=Pivot(game,PlainsGenerator.Land(x,z));
            int index=pillars.Count;pillars.Add(baseNode);
            var rock=Mat("423f39");var brass=Mat("b48043",.7f,.36f);
            var core=Glow(visited[index]?"79baba":"ffb54c",2.1f);cores.Add(core);
            for(int n=0;n<3;n++)Tube(baseNode,rock,Y(.146f*n-.05f),Y(.146f*n+.105f),.75f-n*.14f,.69f-n*.14f,8);
            for(int i=-1;i<=1;i+=2)
            {
                var side=Vector3.Right*i;
                Tube(baseNode,rock,Y(.36f)+side*.26f,Y(2.36f)+side*.33f,.23f,.067f,5);
                Tube(baseNode,brass,Y(.42f),Y(1.22f)+side*.42f,.029f,.029f,6);
                Tube(baseNode,brass,Y(2.02f),Y(1.22f)+side*.42f,.029f,.029f,6);
            }
            Tube(baseNode,core,Y(.9f),Y(1.26f),.01f,.148f,5);
            Tube(baseNode,core,Y(1.26f),Y(1.63f),.148f,.01f,5);
            Tube(baseNode,core,Y(2.46f),Y(4.1f),.018f,.002f,5);
        }
    }
    internal void Tick(float dt,bool interact)
    {
        closing-=dt;Line="";
        if(closing<=0)Memory="";
        var hero=game.Player;
        if(hero.Hp<=0 || hero.Grappler!=null)return;
        float Range(int i)=>Flat(pillars[i].Position-hero.Position).Length();
        nearest=Enumerable.Range(0,places.Length).MinBy(Range);
        if(Range(nearest)>2.55f)
        {
            if(Count==3)return;
            int next=Enumerable.Range(0,3).Where(i=>!visited[i]).MinBy(Range);
            var to=pillars[next].Position-hero.Position;
            var local=hero.Camera.Basis.Inverse()*Flat(to);
            string arrow=new[]{"↑","↗","→","↘","↓","↙","←","↖"}[PosMod(RoundToInt(Atan2(local.X,-local.Z)*4/Pi),8)];
            Line=$"{arrow}   {places[next].title}    {Range(next):0} m     •     {Count}/3";
            return;
        }
        Line="I    Remember    /    "+places[nearest].title;
        if(!interact || hero.Broken>0)return;
        Memory=places[nearest].note;closing=3.3f;
        if(visited[nearest])return;
        visited[nearest]=true;
        cores[nearest].AlbedoColor=cores[nearest].Emission=new Color("79baba");
        game.Fx.Rune(pillars[nearest].Position+Y(.14f),Vector3.Up,3,.76f,"ffba54");
        game.Sound.Play(Cue.Expose);hero.Mana=hero.Stamina=100;
        if(Count==3)game.Message("THE EXILE’S ROAD    /    Street arts cost 20% less",3);
        if(hero.Practice)return;
        var cfg=new ConfigFile();
        for(int i=0;i<places.Length;i++)cfg.SetValue("road","stone"+i,visited[i]);
        if(cfg.Save(SavePath)!=Error.Ok)GD.PushWarning("Unable to save waystone progress.");
    }
}
