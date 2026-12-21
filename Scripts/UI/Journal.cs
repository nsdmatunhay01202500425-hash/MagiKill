public partial class HudOverlay
{
    private void Belt(float mid,float h)
    {
        if(P.Grappler!=null || P.Hp<=0 || Game.Paused || P.Hints)return;
        var b=P.Book;float w=Min(138,(screen.X-560)/4);
        for(int i=0;i<4;i++)
        {
            var a=ArtBook.All[(int)b.Slots[i]];var rest=b.Rest[(int)a.Id];
            var tint=rest>0?new Color("998470"):new Color(a.Color);
            float x=mid+(i-2)*w;
            DrawRect(new(x+2,h-72,w-4,43),new Color("0c1015de"));
            DrawRect(new(x+2,h-31,(w-4)*(1-rest/a.Rest),2),tint);
            Text(rest>0?$"{ArtBook.Keys[i]}    {rest:F1}s":ArtBook.Keys[i].ToString(),x+w/2,h-56,13,tint,true);
            string title=a.Title;int size=13;
            while(size>9 && font.GetStringSize(title,HorizontalAlignment.Left,-1,size).X>w-6)size--;
            Text(title,x+w/2,h-38,size,ivory,true);
        }
        string status=P.Awakening>0?$"UNTOUCHABLE   {P.Awakening:F1}":P.CastingArt?P.Casting!.Title:
            P.Exhaustion>0?"EXHAUSTED":P.Boost>0?"OVERDRIVE":P.Protected?"WARD":P.InFlight?"FLIGHT":
            P.Dual?"DUAL    X   Shoot   /   Z   Reload":P.Enchanted>0?$"ENCHANTED   ×{P.Enchanted}":"J    Stolen Arts     /     F6    Arena     /     F8    Inspect";
        Text(status,mid,h-84,15,gold,true);
    }
    private void Journal()
    {
        var b=P.Book;float mid=screen.X/2,top=screen.Y/2-338;
        float x=mid-529,y=top;
        var muted=new Color("abb0b4");var selected=new Color("272729");
        DrawRect(new(0,0,screen.X,screen.Y),new Color("060912df"));
        DrawRect(new(x,y,1058,676),new Color("10151bf9"));DrawRect(new(x+5,y+5,1048,666),new Color("907453"),false,1);
        Text("THE  BANISHED     /     FIELD NOTES",x+37,y+42,14,gold);
        Text("Stolen Arts",x+34,y+89,36,ivory);
        Text($"{b.Mastered}  /  {ArtBook.All.Count(a=>a.Stolen)}     MASTERED",x+818,y+47,15,gold);
        Text("J    Return to the field",x+818,y+80,15,muted);
        string[] sections=["Street","Aura","Chamber","Stolen"];
        for(int n=0;n<4;n++)
        {
            float at=x+36+n*121;
            Text(sections[n],at,y+132,19,b.Page==n?gold:muted);
            if(n==b.Page)DrawRect(new(at,y+144,88,2),gold);
        }
        int visible = Min(12, b.Size);
        int offset = Clamp(b.Row - visible / 2, 0, Max(0, b.Size - visible));
        for(int k=0;k<visible;k++)
        {
            int i = offset + k;
            var a=ArtBook.All[b.Start+i];
            float v=y+179+k*33;
            if(i==b.Row){DrawRect(new(x+26,v-23,470,31),selected);DrawRect(new(x+26,v-23,3,31),gold);}
            Text((i+1).ToString("00"),x+41,v,12,gold);
            Text(a.Title,x+79,v,16,b.Ready(a.Id)?ivory:muted);
            int slot=Array.IndexOf(b.Slots,a.Id);
            Text(slot<0?b.Ready(a.Id)?"":"Learn":ArtBook.Keys[slot].ToString(),x+422,v,14,new Color(a.Color));
        }
        if (offset > 0) Text("▲", x + 480, y + 165, 12, gold);
        if (offset + visible < b.Size) Text("▼", x + 480, y + 566, 12, gold);
        float dx=x+539;
        DrawLine(new(dx-22,y+120),new(dx-22,y+563),new Color("514536"));
        var art=b.Pick;var tint=new Color(art.Color);
        Text(art.Group+"    /    "+b.Status(art.Id),dx,y+139,15,tint);
        Text(art.Title,dx,y+182,26,ivory);
        string resource=art.Id<Art.Burst?"STA":art.Id<=Art.Drive?"AURA":"MP";
        Text($"{P.Cost(art)} {resource}    •    {art.Rest:0.##} s cooldown",dx,y+214,16,gold);
        void Wrap(string s,float p,int size,Color color)
        {
            string line="";
            foreach(var word in s.Split(' '))
            {
                if(font.GetStringSize(line+word,HorizontalAlignment.Left,-1,size).X>459)
                {Text(line,dx,p,size,color);p+=size+7;line="";}
                line+=word+" ";
            }
            Text(line,dx,p,size,color);
        }
        Wrap(art.Detail,y+254,17,ivory);
        if(art.Stolen)
        {
            string who=art.Teacher switch{Role.Demon=>"King’s Demon",Role.Revenant=>"Grim Knight",Role.Crimson=>"Crimson Magus",Role.Marksman=>"Undead Marksman",Role.Soldier=>"Cursed Soldier",_=>art.Teacher.ToString()!};
            Text("Observe   /   "+who,dx,y+347,17,gold);
            Wrap(art.Sources.Replace(" ","   /   "),y+375,14,muted);
            Wrap("See the technique twice. Deflect it or roll or blink while locked on during the opening. Use the copy five times to master it.",y+424,15,muted);
            Wrap("Enter pairs two mastered arts. Press again to cycle or remove the pairing.",y+516,15,tint);
        }
        else
        {
            Wrap("The Heretic Corps slew the Gunsmith who raised me and put Zieghart to the sword. Hidden under a friend’s veil, I held back my tears and fled with his Masterpiece—unaware my blood belonged to an older, erased crown of Aura and Mana.",y+342,15,muted);
            Wrap("Find the three waystones (I) to reduce street costs by 20%.",y+439,15,tint);
            Wrap("Master one stolen art for dual wielding (T). Master three and reach 30 HP or less to awaken (U) once per life.",y+485,16,gold);
        }
        DrawLine(new(x+33,y+579),new(x+1024,y+579),new Color("514536"));
        Text("←  →    Category       ↑  ↓    Technique       F   G   V   B    Assign to slot",x+37,y+612,16,ivory);
        for(int i=0;i<4;i++)Text(ArtBook.Keys[i]+"    "+ArtBook.All[(int)b.Slots[i]].Title,x+37+i*249,y+647,14,gold);
    }
}
