public enum Art
{
    Shoulder, Sweep, Pommel, Kick, Reverse, Rat, Delay, Catch, Desperate, Scavenge,
    Burst, Compression, Phantom, Step, Rupture, Reversal, Drive,
    Ricochet, Intercept, Fusion, Detonate, BlinkShot, Fan, Gravity, Silence, Execution,
    Crescent, Slam, StormFist, Spatial, Flash, Chain, Primal, Arrows, Flight, Ward, Enchant, Swift,
    Thunderclap, BloodMoon, PredatorPursuit, HeavenSplitter, PhantomArsenal, SpellCompression, AuraStepAir, CrimsonThunder
}
public sealed record Technique(Art Id,string Title,string Clip,string Detail,int Cost,float Rest,Role? Teacher=null,string Sources="")
{
    public bool Round=>Id is >=Art.Ricochet and <=Art.Execution;
    public bool Stolen=>Teacher!=null;
    public string Group=>Stolen?"STOLEN":Round?"CHAMBER":Id>=Art.Burst?"AURA":"STREET";
    public string Color=>Teacher.HasValue?VfxManager.Element(Teacher.Value):Round?"8fdcea":Id>=Art.Burst?"efbc66":"deb18d";
}
public sealed class ArtBook
{
    public static readonly Technique[] All=[
        new(Art.Shoulder,"Shoulder Check","ShoulderDrive","Drive the lead shoulder into a rival and knock them back.",12,2),
        new(Art.Sweep,"Low Sweep","LowSweep","Step inside and cut a low arc across the legs.",16,2.8f),
        new(Art.Pommel,"Pommel Strike","Pommel","A short blow that cracks posture at close range.",12,1.5f),
        new(Art.Kick,"Guard Break","Boot","Drive an enemy back. Hitting a wall adds a stagger.",14,2.1f),
        new(Art.Reverse,"Reverse Fang","ReverseFang","Reverse the blade and rake across a wide arc.",14,1.7f),
        new(Art.Rat,"Falling Rat","LowRat","Duck under a swing, then cut upward and launch the victim.",19,3),
        new(Art.Delay,"Broken Rhythm","BrokenTempo","Hold the windup, then cut through a parry.",15,2),
        new(Art.Catch,"Blade Catch","CatchSteel","Trap a melee strike in the first quarter second to break posture.",12,3.6f),
        new(Art.Desperate,"Desperate Counter","Desperate","Spin through nearby foes within 1.2 seconds of taking damage.",12,3),
        new(Art.Scavenge,"Scavenger’s Execution","Scavenge","Execute a marked enemy. Steal their weapon if it can be taken.",8,3),
        new(Art.Burst,"Aura Burst","StoneWheel","Push enemies away in a ring and damage nearby scenery.",24,5),
        new(Art.Compression,"Aura Compression","Parry","Focus your edge for eight seconds for greater reach and cutting power.",18,12),
        new(Art.Phantom,"Phantom Slash","Backhand","Leave a delayed second cut across the same line.",19,4),
        new(Art.Step,"Aura Step","BlinkStep","Dash along the ground, stopping at obstacles.",10,1),
        new(Art.Rupture,"Rupture","StepThrust","Plant a charge inside a struck enemy that bursts after 1.2 seconds.",25,5),
        new(Art.Reversal,"Aura Reversal","DeflectRip","Within 0.48 seconds of a perfect deflect, send the impact back.",8,2),
        new(Art.Drive,"Overdrive","StoneLift","Surge for six seconds, then suffer four seconds of exhaustion.",25,15),
        new(Art.Ricochet,"Ricochet Shot","ShootRecoil","One round bounces between up to three visible enemies.",7,3),
        new(Art.Intercept,"Spell Interception","AimRevolver","Shoot an incoming orb, blood arrow or magical wave out of the air.",4,1),
        new(Art.Fusion,"Chamber Fusion","ShootRecoil","Combine consecutive fire and lightning rounds in either order.",18,4),
        new(Art.Detonate,"Delayed Detonation","ShootRecoil","Embed a round. Press the same skill again to trigger its blast.",9,.65f),
        new(Art.BlinkShot,"Blink Shot","ShootRecoil","Slip sideways before firing at your target.",16,2.5f),
        new(Art.Fan,"Fan the Hammer","ShootRecoil","Rapidly unload consecutive rounds with their actual elements.",19,5),
        new(Art.Gravity,"Gravity Round","ShootRecoil","Pull enemies toward the impact point.",17,5),
        new(Art.Silence,"Silencing Round","ShootRecoil","Interrupt spellcasting and suppress magic for four seconds.",14,5),
        new(Art.Execution,"Execution Round","ShootRecoil","Spend a full cylinder on one devastating shot.",30,9),
        new(Art.Crescent,"Crimson Aura Sweep","WheelCut","Launch a red crescent through enemies in a line.",20,4,Role.Varkhen,"CrimsonWave SkyReaver BloodMoon"),
        new(Art.Slam,"Leaping Greatsword Slam","Pounce","Leap forward and shatter the ground on landing.",26,6,Role.Varkhen,"VaultBreaker Attack3_OverheadSlam WolfPursuit"),
        new(Art.StormFist,"Lightning Martial Arts","PalmRush","Dash into a lightning-charged three-hit rush.",17,3,Role.Revenant,"MagicBarrage MartialCombo HundredFists"),
        new(Art.Spatial,"Spatial Summoning","SpearForm","Pull a Gold Spear from a rift and thrust twice.",19,4,Role.Revenant,"SummonSpearFromSpace SpearThrustCombo SpearRush"),
        new(Art.Flash,"Lightning Step","BlinkStep","Flash to the flank and discharge lightning.",15,2,Role.Revenant,"GoldThrust TeleportPunch HeavenPiercer"),
        new(Art.Chain,"Consecutive Blink","BlinkStep","Chain three evasive steps toward the target.",21,4,Role.Scourger,"RapidBlinkDodge DashStaff WildHunt"),
        new(Art.Primal,"Primal Spear Arts","SpearForm","Summon the Primal Spear for a sweep and piercing stab.",18,3,Role.Scourger,"StaffCombo Impale Recall"),
        new(Art.Arrows,"Blood Arrows","CrimsonFire","Conjure and release a volley of three crimson arrows.",21,4,Role.Demon,"CastBloodArrows Tether"),
        new(Art.Flight,"Flight","CrimsonHover","Rise for six seconds and fire from above. Cast again to land.",29,10,Role.Crimson,"AirDash CrimsonHover WindSlice"),
        new(Art.Ward,"Directional Ward","CrimsonWard","Hold a frontal ward for four seconds to repel projectiles.",18,7,Role.Crimson,"CrimsonWard CrimsonFire"),
        new(Art.Enchant,"Enchanted Ammunition","Reload","Enchant the next three standard lead rounds with lightning.",15,6,Role.Marksman,"AimFire ShootRecoil"),
        new(Art.Swift,"Swift Sword Arts","SwordSlash","Close distance with three fast slashes.",14,2.4f,Role.Soldier,"SwiftArts Attack1_SlashCombo"),
        new(Art.Thunderclap,"Thunderclap","ShoulderDrive","Instantaneous lightning-assisted shoulder strike.",16,3.2f,Role.Revenant,"TeleportPunch SupermanPunch"),
        new(Art.BloodMoon,"Blood Moon","WheelCut","Release five expanding crimson crescents outward.",24,5.5f,Role.Varkhen,"BloodMoon CrimsonWave"),
        new(Art.PredatorPursuit,"Predator’s Pursuit","Pounce","Rapid directional blinks followed by a descending strike.",22,4.8f,Role.Scourger,"PredatorVault DashStaff"),
        new(Art.HeavenSplitter,"Heaven Splitter","StoneFall","Airborne lightning-infused overhead sword cleave.",26,5.2f,Role.Revenant,"HeavenPiercer Judgement"),
        new(Art.PhantomArsenal,"Phantom Arsenal","SpearForm","Conjure floating stolen weapons orbiting and striking with you.",28,11,Role.Revenant,"SummonSpearFromSpace ForgeGreatsword"),
        new(Art.SpellCompression,"Spell Compression","AimRevolver","Condense your next revolver spell: smaller, faster, +55% stronger.",14,4.5f,Role.Demon,"CastRedOrb CastBloodArrows"),
        new(Art.AuraStepAir,"Aura Step (Air)","BlinkStep","Create a glowing foothold in midair to vault or pursue.",10,1.4f,Role.Scourger,"RapidBlinkDodge"),
        new(Art.CrimsonThunder,"Crimson Thunder","WheelCut","Evolved fusion of Crimson Aura & Golden Lightning.",30,6.5f,Role.Varkhen,"BloodMoon OathWrath")
    ];
    public static readonly Key[] Keys=[Key.F,Key.G,Key.V,Key.B];
    public readonly Art[] Slots=[Art.Kick,Art.Rat,Art.Burst,Art.Fan];
    public readonly int[] Seen=new int[All.Length],Practice=new int[All.Length];
    public readonly bool[] Understood=new bool[All.Length];
    public readonly float[] Rest=new float[All.Length];
    public readonly Dictionary<Art,Art> Links=[];
    private readonly Dictionary<Art,(EnemyKnight owner,float left)> memory=[];
    private const string FileName="user://banished-arts-v1.cfg";
    private bool persist;
    public int Page,Row;
    public bool Open;
    public int Start=>new[]{0,10,17,26}[Page];
    public int Size=>new[]{10,7,9,20}[Page];
    public Technique Pick=>All[Start+Row];
    public int Mastered=>All.Count(a=>a.Stolen && Master(a.Id));
    public bool CrimsonThunderUnlocked=>Master(Art.Crescent) && (Master(Art.StormFist) || Master(Art.Flash));
    public bool Master(Art a)=>Practice[(int)a]>=5;
    public bool Ready(Art a)=>!All[(int)a].Stolen || (a==Art.CrimsonThunder && CrimsonThunderUnlocked) || (Seen[(int)a]>=2 && Understood[(int)a]);
    public string Status(Art a)
    {
        int i=(int)a;
        if(!All[i].Stolen)return "READY";
        if(a==Art.CrimsonThunder && CrimsonThunderUnlocked)return Links.ContainsKey(a)?"EVOLVED + "+All[(int)Links[a]].Title:"EVOLUTION  •  READY";
        if(Seen[i]<2)return $"OBSERVATION  {Seen[i]}/2";
        if(!Understood[i])return "COMPREHENSION  •  Defend/Evade";
        if(Links.TryGetValue(a,out var b))return "EVOLVED + "+All[(int)b].Title;
        if(Practice[i]<3)return $"IMITATION  {Practice[i]}/5";
        if(Practice[i]<5)return $"REFINEMENT  {Practice[i]}/5";
        return "MASTERED";
    }
    internal void UnlockCrimsonThunder()
    {
        Practice[(int)Art.Crescent]=Max(Practice[(int)Art.Crescent],5);
        Practice[(int)Art.StormFist]=Max(Practice[(int)Art.StormFist],5);
        Seen[(int)Art.CrimsonThunder]=2;
        Understood[(int)Art.CrimsonThunder]=true;
        Practice[(int)Art.CrimsonThunder]=5;
        Save();
    }
    internal void Training()
    {
        // Detach from the real save before giving the session its temporary unlocks.
        persist=false;
        foreach(var a in All.Where(a=>a.Stolen))
        {
            int i=(int)a.Id;
            Seen[i]=2;Understood[i]=true;Practice[i]=5;
        }
    }
    public void Load(bool save)
    {
        persist=save;
        if(!persist)return;
        var file=new ConfigFile();if(file.Load(FileName)!=Error.Ok)return;
        int Read(string section,string key,int fallback=0)=>file.GetValue(section,key,fallback).AsInt32();
        foreach(var a in All)
        {
            int i=(int)a.Id; string k=a.Id.ToString();
            Seen[i]=Clamp(Read(k,"watch"),0,2);Practice[i]=Clamp(Read(k,"practice"),0,5);
            Understood[i]=Read(k,"evade")==1;
        }
        foreach(var a in All)
        {
            int link=Read(a.Id.ToString(),"link",-1);
            if(link>=26 && link<All.Length && Master(a.Id) && Master((Art)link))Links[a.Id]=(Art)link;
        }
        for(int i=0;i<4;i++)
        {
            int id=Read("belt",i.ToString(),(int)Slots[i]);
            if(id>=0 && id<All.Length && Ready((Art)id))Slots[i]=(Art)id;
        }
    }
    private void Save()
    {
        if(!persist)return;
        var f=new ConfigFile();
        foreach(var a in All.Where(a=>a.Stolen))
        {
            int i=(int)a.Id;var k=a.Id.ToString();
            f.SetValue(k,"watch",Seen[i]);f.SetValue(k,"evade",Understood[i]?1:0);
            f.SetValue(k,"practice",Practice[i]);if(Links.TryGetValue(a.Id,out var b))f.SetValue(k,"link",(int)b);
        }
        for(int i=0;i<4;i++)f.SetValue("belt",i.ToString(),(int)Slots[i]);
        if(f.Save(FileName)!=Error.Ok)GD.PushWarning("Could not persist Stolen Arts progress.");
    }
    public void Observe(EnemyKnight source,string move,GameRoot g)
    {
        var p=g.Player;var d=source.Chest-p.Chest;
        if(p.Hp<=0 || d.Length()>28 || (p.Target!=source && (-p.Camera.GlobalBasis.Z).Dot(d.Normalized())<.24f)
            || DamageSystem.Ray(p,p.Chest,source.Chest,2).Body!=null)return;
        foreach(var a in All)
        {
            if(a.Teacher!=source.Kind || Ready(a.Id) || !a.Sources.Split(' ').Contains(move))continue;
            int i=(int)a.Id;
            memory[a.Id]=(source,2.4f);
            if(Seen[i]>=2)continue;
            Seen[i]++;Save();
            g.Message(a.Title+"    /    "+(Ready(a.Id)?"LEARNED   •   J":Status(a.Id)),1.4f);
        }
    }
    public void Learn(GameRoot game,EnemyKnight? source)
    {
        foreach(var (a,m) in memory.ToArray())
        {
            if(!m.owner.Alive || (source!=null && source!=m.owner) || (source==null && m.owner!=game.Player.Target))continue;
            int i=(int)a;
            if(Understood[i])continue;
            Understood[i]=true;Save();game.Message(All[i].Title+"    /    "+(Ready(a)?"LEARNED   •   J":"READ"),1.2f);
        }
    }
    public void Tick(float dt)
    {
        for(int i=0;i<Rest.Length;i++)Rest[i]=Max(0,Rest[i]-dt);
        foreach(var (a,m) in memory.ToArray())
            if(m.left<=dt)memory.Remove(a);else memory[a]=(m.owner,m.left-dt);
    }
    public void Used(Art a,GameRoot game)
    {
        if(!All[(int)a].Stolen||Master(a))return;
        Practice[(int)a]++;Save();
        if(Master(a))game.Message("MASTERED    /    "+All[(int)a].Title,1.6f);
    }
    public void Edit(Key k)
    {
        if(k is Key.Left or Key.Right){Page=(Page+(k==Key.Right?1:3))%4;Row=0;}
        if(k is Key.Up or Key.Down)Row=(Row+(k==Key.Down?1:Size-1))%Size;
        int slot=Array.IndexOf(Keys,k);
        if(slot>=0 && Ready(Pick.Id)){Slots[slot]=Pick.Id;Save();}
        if(k==Key.Enter && Master(Pick.Id))
        {
            var choices=All.Where(b=>b.Id!=Pick.Id && Master(b.Id)).Select(b=>b.Id).ToList();
            if(choices.Count==0)return;
            int next=Links.TryGetValue(Pick.Id,out var old)?choices.IndexOf(old)+1:0;
            if(next==choices.Count)Links.Remove(Pick.Id);else Links[Pick.Id]=choices[next];
            Save();
        }
    }
}
