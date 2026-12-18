public partial class HudOverlay : Control
{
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
    public override void _Process(double delta) => QueueRedraw();
    public override void _Draw()
    {
        screen = GetViewportRect().Size;
        float mid = screen.X / 2, h = screen.Y;
        for (int i = 0; i < 9; i++) DrawRect(new Rect2(Vector2.One * i * 6, screen - Vector2.One * i * 12), new Color(.014f, .008f, .01f, .039f), false, 6);
        int left = Game.Enemies.Count(e => e.Alive);
        Text(P.Gunner ? "A R C A N E   G U N N E R" : "S W O R D S M A N", 51, 45, 16, ivory);
        Diamond(new(33, 39), 8, gold);
        Bar(32, 61, 291, 12, P.Hp / 100, "ad3831");
        Bar(32, 84, 247, 8, P.Stamina / 100, "759665");
        Bar(32, 103, 207, 7, P.Mana / 100, "487fbe");
        if (P.ManaFlash > 0) DrawRect(new(30, 101, 211, 11), new Color(1, .73f, .6f, P.ManaFlash * 2));
        Bar(32, 121, 207, 7, P.Aura.Energy / 100, "df9e36");
        Text("THE  ASHEN  WATCH", screen.X - 228, 46, 16, gold);
        Text($"Enemies down     {Game.Enemies.Count - left} / {Game.Enemies.Count}", screen.X - 227, 73, 18, ivory);
        if (P.Target == null && left > 0 && !P.Hints && !Game.Paused)
        {
            var nearest = Game.Enemies.Where(e => e.Alive && e.Visible).MinBy(e => P.Position.DistanceSquaredTo(e.Position));
            if (nearest != null)
            {
                var delta = nearest.Position - P.Position;
                if (delta.Length() > 12)
                {
                    var bearing = Flat(P.Camera.GlobalBasis.Inverse() * Flat(delta)).Normalized();
                    string direction = bearing.Z > .71f ? "behind" : bearing.X < -.45f ? "left" : bearing.X > .45f ? "right" : "ahead";
                    Text($"{nearest.Title}   /   {delta.Length():F0} m {direction}", screen.X - 296, 103, 15, ivory);
                }
            }
        }
        foreach (var e in Game.Enemies)
        {
            if (!e.Visible || !e.Alive || P.Camera.IsPositionBehind(e.Chest) || P.Position.DistanceTo(e.Position) > 16 && P.Target != e) continue;
            if (P.Target != e && e.Mode == EnemyKnight.State.Patrol) continue;
            var pos = P.Camera.UnprojectPosition(e.Position + Y(CharacterModel.Height(e.Kind) + .31f));
            Bar(pos.X - 51, pos.Y, 102, 6, e.Hp / e.MaxHp, "a33b2d");
            Text(e.Title + (e.Infused ? "  •  AURA" : ""), pos.X, pos.Y - 28, 14, e.Kind switch { Role.Revenant => new Color("b0bdff"), Role.Demon => new Color("ff7184"), Role.Scourger => new Color("65ff99"), _ => gold }, true);
            if (e.Vulnerable) Text("RIPOSTE", pos.X, pos.Y - 9, 14, gold, true);
            if (e.Mode == EnemyKnight.State.Windup) Diamond(pos + Vector2.Up * 16, 7, new("ff9e55"));
        }
        if (P.Target != null)
        {
            var aim = P.Camera.UnprojectPosition(P.Target.Chest);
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
            Text(P.Aura.Body > 0 ? $"C    REINFORCED   {P.Aura.Body:F1}s" : "C    Reinforce", 34, h - 48, 18, P.Aura.Body > 0 ? gold : ivory);
        }
        Text("H    Controls", P.Gunner ? 34 : screen.X - 151, h - 43, 16, gold);
        if (Game.Toast != "") Text(Game.Toast, mid, h * .78f, 24, gold, true);
        if (P.Hints || Game.Paused)
        {
            float x = mid - 307, y = h / 2 - 216;
            DrawRect(new(x, y, 614, 432), ink);
            DrawRect(new(x + 6, y + 6, 602, 420), gold, false, 1);
            Text(Game.Paused ? "P A U S E D" : "F I E L D   G U I D E", mid, y + 47, 22, gold, true);
            string[] rows = ["WASD    Move      /      Mouse    Look      /      Tab or MMB    Lock",
                "Space or Shift    Roll      /      Esc    Pause      /      F5    Restart",
                "1    S W O R D S M A N","LMB    Combo or riposte      /      RMB    Heavy      /      F    Parry",
                "E    Toggle blade infusion      /      C    Reinforce body",
                "2    A R C A N E   G U N N E R","LMB    Fire      /      RMB    Steady      /      Q    Blink",
                "3    Lead      /      4    Fireball      /      5    Lightning      /      Z X    Cycle",
                "R    Reload or stop      /      Change ammo mid-reload to mix",
                "−  =    Mouse sensitivity      /      H    Toggle controls"];
            for (int i = 0; i < rows.Length; i++) Text(rows[i], x + 34, y + 89 + 34 * i, 16, i is 2 or 5 ? gold : ivory);
        }
        if (P.Hp <= 0 || Game.Won && !P.Hints && !Game.Paused)
        {
            bool dead = P.Hp <= 0; float y = dead ? h * .45f : h * .17f;
            DrawRect(new(0, y - 39, screen.X, 94), new Color("0e0d0bbd"));
            Text(dead ? "Y O U   F E L L" : "W A T C H   C L E A R E D", mid, y + 1, 29, dead ? new("df6544") : gold, true);
            Text(dead ? "Enter    Try again" : "Keep exploring   /   Enter    Reset the field", mid, y + 34, 16, ivory, true);
        }
    }
}
