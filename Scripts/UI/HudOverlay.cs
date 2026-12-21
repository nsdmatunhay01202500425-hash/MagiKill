public partial class HudOverlay : Control
{
    public bool Study, GuardStudy, Cinematic;
    public GameRoot Game = null!;
    private PlayerController P => Game.Player;
    private readonly Color gold = new("d7b675"), ivory = new("f1e8d5"), ink = new("0b0f14ea");
    private readonly Font font = ThemeDB.FallbackFont;
    private Vector2 screen;
    private void Text(string s, float x, float y, int size, Color color, bool center = false)
    {
        var p = new Vector2(x, y);
        if (center) p.X -= font.GetStringSize(s, HorizontalAlignment.Left, -1, size).X / 2;
        DrawStringOutline(font, p, s, HorizontalAlignment.Left, -1, size, 4, new Color("090a0dbf"));
        DrawString(font, p, s, HorizontalAlignment.Left, -1, size, color);
    }
    private void Diamond(Vector2 p, float radius, Color c)
    {
        DrawPolyline([p + Vector2.Up * radius, p + Vector2.Right * radius, p + Vector2.Down * radius, p + Vector2.Left * radius, p + Vector2.Up * radius], c, 1.6f, true);
    }
    private void Bar(float x, float y, float width, float height, float portion, string hex)
    {
        DrawRect(new(x - 3, y - 3, width + 6, height + 6), ink);
        DrawRect(new(x - 2, y - 2, width + 4, height + 4), new Color("998361"), false, 1);
        DrawRect(new(x, y, width * portion, height), new Color(hex));
        DrawRect(new(x, y, width * portion, 2), new Color(1, 1, 1, .21f));
    }
    private void Rounds()
    {
        var center = new Vector2(screen.X - 103, screen.Y - 103);
        var cyl = P.Cylinder;
        DrawCircle(center, 72, ink);
        DrawCircle(center, 66, gold, false, 1.5f, true);
        DrawCircle(center, 59, new Color("675b46"), false, 1, true);
        Diamond(center + Vector2.Up * 67, 6, ivory);
        for (int i = 0; i < 6; i++)
        {
            var p = center + Vector2.Up.Rotated(cyl.Angle + i * Tau / 6) * 40;
            DrawCircle(p, 15, i == cyl.Index ? ivory : new Color("817052"), false, 2, true);
            if (cyl.Slots[i] is Ammo id)
            {
                var spell = Game.Spells[id];
                DrawCircle(p, 11, spell.Color, true, -1, true);
                DrawCircle(p, 6, ink, false, 1.6f, true);
            }
        }
        Text(cyl.Slots.Count(s => s != null).ToString(), center.X, center.Y + 7, 21, ivory, true);
        float x = center.X - 199;
        Text(cyl.Loading ? "LOADING" : "R   /   LOAD", x, center.Y - 23, 14, gold);
        var selected = Game.Spells[cyl.Selected];
        Text(selected.Name, x, center.Y + 6, 22, selected.Color);
        var pool = P.Blinks;
        var cyan = new Color("89e8ff");
        Text("Q   Blink", x, center.Y + 37, 16, ivory);
        for (int i = 0; i < 3; i++)
        {
            var at = new Vector2(x + 79 + 19 * i, center.Y + 31);
            float fill = pool.Fill(i);
            if (fill >= 1)
            {
                for (int j = 10; j >= 5; j -= 2) DrawCircle(at, j, new Color(cyan, .15f));
                DrawCircle(at, 3, Colors.White);
            }
            else if (fill > 0) DrawArc(at, 7, -Pi / 2, Tau * fill - Pi / 2, 22, cyan, 1.7f, true);
            Diamond(at, 6, fill >= 1 ? cyan : new Color("50697b"));
        }
        Text(pool.Overcasting ? $"Overcast  ·  {pool.Cost} MP" : $"{pool.Cost} MP", x, center.Y + 61, 14,
            P.Mana < pool.Cost ? new Color("ff8769") : pool.Overcasting ? new Color("d3a4ff") : cyan);
    }
    private void BitePanel(float mid, float h)
    {
        if (!Study && P.Broken > 0) Text($"POISE BROKEN    {P.Broken:F1}s", mid, h * .66f, 24, gold, true);
        if (P.Grappler != null)
        {
            float y = h * (P.Mounted?.835f:.76f);
            DrawRect(new(mid-192, y-66, 384, 138), ink);
            Text(P.Mounted?$"EVADE    {P.Answered+1} / 9":"BREAK FREE",mid,y-38,19,gold,true);
            DrawRect(new(mid-32,y-26,64,62),gold,false,2);
            Text(P.CurrentPrompt.ToString(),mid,y+20,41,P.Mounted && P.Responded ? new Color(P.Matches[P.Answered]?"81dba5":"ff6056"):ivory,true);
            Text(P.Mounted?$"{P.Correct} / 9":$"{P.Correct} / 8",mid-116,y+11,25,ivory,true);
            Text($"{P.TimeLeft:F1} s",mid+116,y+11,25,P.TimeLeft<2 ? new Color("ff7265"):ivory,true);
            for(int j=0;j<(P.Mounted?9:10);j++)
            {
                var tint=j<P.Answered ? P.Matches[j] ? new Color("81dba5") : new Color("f56363")
                    : j==P.Answered ? gold : new Color("504d56");
                DrawRect(new(mid-162+j*(P.Mounted?37:33),y+47,27,5),tint);
            }
            Bar(mid-162,y+60,324,3,P.Mounted ? 1-P.StrikePhase/PlayerController.Beat : P.TimeLeft/6,"df9e36");
        }
        else if (Game.Toast != "") Text(Game.Toast, mid, h * .78f, 24, gold, true);
    }
    public override void _Process(double delta) => QueueRedraw();
    public override void _Draw()
    {
        screen = GetViewportRect().Size;
        if(Game.Inspecting)return;
        if(Game.Arena is {Menu:true} menu){ArenaMenu(menu);return;}
        if(P.Book.Open){Journal();return;}
        float mid = screen.X / 2, h = screen.Y;
        foreach(var enemy in Game.Enemies)
        {
            if(Cinematic || GuardStudy || !enemy.Marked || !enemy.Visible || GetViewport().GetCamera3D().IsPositionBehind(enemy.Chest))continue;
            var p=GetViewport().GetCamera3D().UnprojectPosition(enemy.Chest);
            float radius=14+3*Sin(enemy.Exposure*17);
            for(int j=4;j>0;j--)DrawCircle(p,radius+j*4,new Color(1,0,.09f,.15f));
            DrawCircle(p,radius,new Color("eb0027"));
            DrawCircle(p,radius-2,new Color("ffbca6"),false,1.7f,true);
            DrawLine(p-Vector2.Right*41,p+Vector2.Right*41,new Color("ff3046"),2);
            Diamond(p,7,ivory); Text("LMB   DEATHBLOW",p.X,p.Y+48,16,ivory,true);
        }
        if(GuardStudy)
        {
            if(P.Target?.Kind==Role.Varkhen)
            {
                var label=P.GuardFeedback;
                var tint=label=="DEFLECT"?new Color("ffb042"):label=="BLOCK"?new Color("cce1ff"):ivory;
                Text(label,mid,h-87,22,tint,true);
                Bar(mid-171,h-67,342,9,P.Posture/100,"eeac3e");
                Text("PLAYER POSTURE",mid,h-32,14,gold,true);
            }
            return;
        }
        if(!Cinematic && P.Grappler==null)
        {
            var enemy=P.Target??Game.Enemies.Where(e=>e.Alive && e.Visible && e.Mode!=EnemyKnight.State.Patrol && P.Position.DistanceTo(e.Position)<18).MinBy(e=>e.Position.DistanceSquaredTo(P.Position));
            if(enemy!=null && enemy.Alive)
            {
                float y=Study?h-88:55;
                Text(enemy.PhaseTitle+(enemy.GodTime>0?$"    /    LIGHTNING GOD   {enemy.GodTime:F1}s":""),mid,y-13,17,enemy.PhaseTwo?new Color("ff3b4a"):enemy.GodTime>0?new Color("ffd740"):ivory,true);
                Bar(mid-188,y,376,7,enemy.Hp/enemy.MaxHp,"b83239");
                Bar(mid-158,y+17,316,9,enemy.Posture/100,"f2a539");
                Text("POSTURE",mid,y+47,13,gold,true);
            }
        }
        if (Study) { BitePanel(mid,h); return; }
        for (int i = 0; i < 9; i++) DrawRect(new Rect2(Vector2.One * i * 6, screen - Vector2.One * i * 12), new Color(.014f, .008f, .01f, .039f), false, 6);
        int left = Game.Enemies.Count(e => e.Alive);
        Text(P.Gunner ? "A R C A N E   G U N N E R" : "S W O R D S M A N", 51, 45, 16, ivory);
        Diamond(new(33, 39), 8, gold);
        Bar(32, 61, 291, 12, P.Hp / PlayerController.MaxHp, "ad3831");
        Bar(32, 84, 247, 8, P.Stamina / 100, "759665");
        Bar(32, 103, 207, 7, P.Mana / 100, "487fbe");
        if (P.ManaFlash > 0) DrawRect(new(30, 101, 211, 11), new Color(1, .73f, .6f, P.ManaFlash * 2));
        Bar(32, 121, 207, 7, P.Aura.Energy / 100, "df9e36");
        var fights=Game.Fights;
        if(Game.Arena==null)Text(fights==null?"THE  ASHEN  WATCH":$"ENCOUNTER    {fights.Number} / {fights.Count}", screen.X - 228, 46, 16, gold);
        if(fights is {Wait:>0} && P.Hp>0 && !Game.Paused && !P.Hints)
            Text($"NEXT    /    {fights.Next}      {CeilToInt(fights.Wait)}",mid,92,20,gold,true);
        if(Game.Arena==null)Text($"Enemies down     {Game.Enemies.Count - left} / {fights?.Total??Game.Enemies.Count}", screen.X - 227, 73, 18, ivory);
        if (P.Target == null && left > 0 && !P.Hints && !Game.Paused)
        {
            var nearest = Game.Enemies.Where(e => e.Alive && e.Visible).MinBy(e => P.Position.DistanceSquaredTo(e.Position));
            if (nearest != null)
            {
                var delta = nearest.Position - P.Position;
                if (delta.Length() > 12)
                {
                    var bearing = Flat(GetViewport().GetCamera3D().GlobalBasis.Inverse() * Flat(delta)).Normalized();
                    string direction = bearing.Z > .71f ? "behind" : bearing.X < -.45f ? "left" : bearing.X > .45f ? "right" : "ahead";
                    Text($"{nearest.Title}   /   {delta.Length():F0} m {direction}", screen.X - 296, 134, 15, ivory);
                }
            }
        }
        foreach (var e in Game.Enemies)
        {
            if (!e.Visible || !e.Alive || GetViewport().GetCamera3D().IsPositionBehind(e.Chest) || P.Position.DistanceTo(e.Position) > 16 && P.Target != e) continue;
            if (P.Target != e && e.Mode == EnemyKnight.State.Patrol) continue;
            var pos = GetViewport().GetCamera3D().UnprojectPosition(e.Position + Y(CharacterModel.Height(e.Kind) + .31f));
            Bar(pos.X - 51, pos.Y, 102, 6, e.Hp / e.MaxHp, "a33b2d");
            Text(e.Title + (e.Shielded ? "  •  WARD" : e.Infused ? "  •  AURA" : ""), pos.X, pos.Y - 28, 14, e.Kind switch { Role.Revenant => new Color("b0bdff"), Role.Demon or Role.Crimson => new Color("ff7184"), Role.Scourger => new Color("65ff99"), _ => gold }, true);
            Bar(pos.X-45,pos.Y+13,90,4,e.Posture/100,"f2a539");
            if (e.Mode == EnemyKnight.State.Windup) Diamond(pos + Vector2.Up * 16, 7, new("ff9e55"));
        }
        if (P.Target != null && !P.Target.Marked && !P.Mounted && !GetViewport().GetCamera3D().IsPositionBehind(P.Target.Chest))
        {
            var aim = GetViewport().GetCamera3D().UnprojectPosition(P.Target.Chest);
            DrawCircle(aim, 12, ivory, false, 1.65f, true); Diamond(aim, 4, gold);
        }
        else if (P.Gunner)
        {
            for (int i = 0; i < 4; i++)
            {
                var d = Vector2.Up.Rotated(i * Pi / 2);
                DrawLine(screen / 2 + d * (P.Aiming ? 3 : 7), screen / 2 + d * 15, ivory, 2);
            }
        }
        if (P.Gunner) Rounds();
        else
        {
            Text(P.Aura.Blade ? "E    BLADE   •   INFUSED" : "E    Infuse blade", 34, h - 78, 18, P.Aura.Blade ? gold : ivory);
            Text(P.Aura.Body > 0 ? $"C    REINFORCED   {P.Aura.Body:F1}s" : "Hold C    Reinforce", 34, h - 48, 18, P.Aura.Body > 0 ? gold : ivory);
        }
        if(Game.Road is {} road && P.Grappler==null && !Game.Paused && !P.Hints)
        {
            Text(road.Line,screen.X-230,110,15,gold);
            if(road.Memory!="")Text(road.Memory,mid,h*.71f,20,ivory,true);
        }
        if(Game.Arena is {} lab)ArenaHud(lab);
        if(P.Practice)Text(P.Mortal?"TRAINING    /    MORTAL": $"PRACTICE    /    1 HP MIN    •    {ArtBook.All.Count(a=>a.Stolen)} ARTS",34,173,13,gold);
        var badges = new List<string>();
        if (P.HalfSwording) badges.Add("HALF-SWORD");
        if (P.SpellCompressed) badges.Add("COMPRESSED");
        if (P.MomentumBonus > 1.2f) badges.Add($"MOMENTUM +{(P.MomentumBonus - 1) * 100:F0}%");
        if (P.LegInjury > .25f) badges.Add($"LEG {P.LegInjury * 100:F0}%");
        if (P.ArmInjury > .25f) badges.Add($"ARM {P.ArmInjury * 100:F0}%");
        if (badges.Count > 0) Text(string.Join("  ·  ", badges), 34, P.Practice ? 191 : 173, 13, gold);
        if (Game.WorldAtmosphere is { } wa)
        {
            Text($"{wa.CurrentRegion(P.Position)}  ·  Puzzles {wa.SolvedPuzzles}/{wa.TotalPuzzles}", 34, P.Practice ? 211 : 193, 12, gold);
            Text($"{wa.WeatherLabel}  ·  M Map  ·  F11 Sanctum", 34, P.Practice ? 228 : 210, 12, wa.Storming ? new Color("9edaff") : new Color("b8b5ab"));
        }
        if(P.CanRecover)Text("SPACE    Air recovery",mid,h*.56f,19,gold,true);
        if(P.ReturnCue!="" && !P.Hints && !Game.Paused && P.Grappler==null)
            Text(P.ReturnCue,mid,h*.62f,20,gold,true);
        Text("H    Controls", P.Gunner ? 34 : screen.X - 151, h - 43, 16, gold);
        Bar(32, 145, 234, 10, P.Broken>0 ? 0 : P.Posture/100, P.Posture<25?"ff5831":"eaaa46");
        Text(P.GuardFeedback,278,155,14,gold);
        Belt(mid,h);
        BitePanel(mid,h);
        if (P.Hints || Game.Paused)
        {
            float x = mid - 307, y = h / 2 - 216;
            DrawRect(new(x, y, 614, 432), ink);
            DrawRect(new(x + 6, y + 6, 602, 420), gold, false, 1);
            Text(Game.Paused ? "P A U S E D" : "F I E L D   G U I D E", mid, y + 47, 22, gold, true);
            string[] rows = ["WASD   Move    /    Alt   Walk    /    Mouse   Look      /      Tab or MMB    Lock",
                "Space    Roll or air recovery   /   K    Kick   /   Esc    Pause   /   F5    Restart",
                "1    S W O R D S M A N","LMB    Cuts or deathblow     /     RMB    Deflect or hold guard     /     R    Heavy or finisher",
                "E    Infuse     /     C    Timed return (both weapons)     /     Hold C    Reinforce",
                "2    A R C A N E   G U N N E R","LMB    Fire      /      RMB    Steady      /      Q    Blink",
                "3    Lead      /      4    Fireball      /      5    Lightning      /      Z X    Cycle",
                "R    Reload or stop      /      Change ammo mid-reload to mix",
                "J    Stolen Arts    /    F6    Arena    /    F8    Inspect    /    −  =    Sensitivity    /    H    Help"];
            for (int i = 0; i < rows.Length; i++) Text(rows[i], x + 34, y + 89 + 34 * i, 16, i is 2 or 5 ? gold : ivory);
        }
        if (Game.WorldAtmosphere is { MapOpen: true } map) DrawWorldMap(map, mid, h);
        if (P.Hp <= 0 || Game.Won && !P.Hints && !Game.Paused)
        {
            bool dead = P.Hp <= 0; float y = dead ? h * .45f : h * .17f;
            DrawRect(new(0, y - 39, screen.X, 94), new Color("0e0d0bbd"));
            Text(dead ? "Y O U   F E L L" : "W A T C H   C L E A R E D", mid, y + 1, 29, dead ? new("df6544") : gold, true);
            Text(dead ? "Enter    Try again" : "Keep exploring   /   Enter    Reset the field", mid, y + 34, 16, ivory, true);
        }
    }

    private void DrawWorldMap(AwakeningWorld map, float mid, float h)
    {
        float size = Min(Min(screen.X - 120, h - 90), 620);
        float x0 = mid - size * .5f, y0 = h * .5f - size * .5f;
        DrawRect(new(0, 0, screen.X, h), new Color("06080cc8"));
        DrawRect(new(x0, y0, size, size), new Color("131210f5"));
        DrawRect(new(x0 + 6, y0 + 6, size - 12, size - 12), new Color("8c744e"), false, 1.5f);
        Text("K I N G D O M   O F   Z I E G H A R T", mid, y0 + 34, 18, gold, true);
        Text($"M  Close    ·    F11  Sanctum Travel    ·    Puzzles  {map.SolvedPuzzles} / {map.TotalPuzzles}", mid, y0 + size - 16, 13, new Color("b5aea2"), true);

        Vector2 MapPt(float wx, float wz) => new(
            x0 + 36 + (wx + PlainsGenerator.WorldHalf) / (PlainsGenerator.WorldHalf * 2) * (size - 72),
            y0 + 52 + (wz + PlainsGenerator.WorldHalf) / (PlainsGenerator.WorldHalf * 2) * (size - 90));

        Color roadCol = new("5a5143");
        (Vector2 a, Vector2 b)[] roads = [
            (MapPt(0, 0), MapPt(0, -420)),
            (MapPt(0, 0), MapPt(-340, -190)), (MapPt(-340, -190), MapPt(-370, 35)),
            (MapPt(0, 0), MapPt(340, -180)),  (MapPt(340, -180), MapPt(365, 35)),
            (MapPt(0, 0), MapPt(0, 360)),
            (MapPt(0, 0), MapPt(-250, 290)),  (MapPt(0, 0), MapPt(265, 275)),
        ];
        foreach (var (a, b) in roads) DrawLine(a, b, roadCol, 2f, true);

        (string name, float wx, float wz, Color col)[] sites = [
            ("Citadel of Zieghart", 0, -420, new Color("e85042")),
            ("Oakhaven Village", -340, -190, ivory),
            ("Ricefields", -370, 35, new Color("7fb052")),
            ("Ashenhollow (Ruined)", 340, -180, new Color("c47d58")),
            ("Withered Paddies", 365, 35, new Color("757a55")),
            ("Cult Sanctuary", -8, -58, new Color("c9425a")),
            ("Ashen Plains", 0, 9, gold),
            ("Sun-Dial Puzzle", -250, 290, map.PuzzleSolved(0) ? gold : new Color("6ee7ff")),
            ("Archway Vault Puzzle", 265, 275, map.PuzzleSolved(1) ? gold : new Color("6ee7ff")),
            ("Fallen Pillars Puzzle", 0, 360, map.PuzzleSolved(2) ? gold : new Color("6ee7ff")),
        ];
        foreach (var (name, wx, wz, col) in sites)
        {
            var pt = MapPt(wx, wz);
            Diamond(pt, name.Contains("Citadel") ? 8 : 5, col);
            Text(name, pt.X, pt.Y - 11, 12, col, true);
        }

        var pp = MapPt(P.Position.X, P.Position.Z);
        var fwd = new Vector2(P.Forward.X, P.Forward.Z).Normalized();
        DrawCircle(pp, 5, new Color("ffffff"));
        DrawLine(pp, pp + fwd * 14, new Color("ffe184"), 2.2f, true);
    }
}
