using Raylib_cs;

namespace SpiderMan2600;

class Hud
{
    public void Draw(int score, int lives, float webFluid)
    {
        // Score top-left
        Raylib.DrawText(score.ToString("D6"), 2, 2, 8, Color.White);

        // Lives top-right (spider icons)
        for (int i = 0; i < lives; i++)
            Raylib.DrawRectangle(Game.VW - 6 - i * 7, 2, 4, 6, new Color(220, 20, 20, 255));

        // Web fluid bar bottom-right (48px wide max)
        int barW = (int)(webFluid * 48);
        Raylib.DrawRectangle(Game.VW - 50, Game.VH - 5, 48, 3, new Color(60, 20, 20, 255));
        Raylib.DrawRectangle(Game.VW - 50, Game.VH - 5, barW, 3, Color.Red);
    }
}
