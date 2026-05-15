using Raylib_cs;

namespace SpiderMan2600;

class Hud
{
    public const int BarH = 16;
    static readonly Color BarColor = new(60, 168, 0, 255);   // Atari green
    static readonly Color TextColor = new(0, 0, 0, 255);

    public void Draw(int score, int lives, float webFluid)
    {
        // Top green bar — score centered
        Raylib.DrawRectangle(0, 0, Game.VW, BarH, BarColor);
        string s = score.ToString();
        int tw = s.Length * 6;
        Raylib.DrawText(s, Game.VW / 2 - tw / 2, 4, 8, TextColor);

        // Bottom green bar — spider icons + fluid bar
        Raylib.DrawRectangle(0, Game.VH - BarH, Game.VW, BarH, BarColor);

        // Spider life icons (black) — small 8×8 spider bitmask
        for (int i = 0; i < lives; i++)
            Sprites.DrawRaw(Sprites.SpiderIcon, 4 + i * 10, Game.VH - BarH + 5, new Color(0, 0, 0, 255));

        // Web fluid bar (right side)
        int barMaxW = 40;
        int barW = (int)(webFluid * barMaxW);
        int bx = Game.VW - barMaxW - 4;
        int by = Game.VH - BarH + 6;
        Raylib.DrawRectangle(bx, by, barMaxW, 4, new Color(40, 100, 0, 255));
        Raylib.DrawRectangle(bx, by, barW, 4, Color.Red);
    }
}
