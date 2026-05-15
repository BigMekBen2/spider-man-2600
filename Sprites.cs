using Raylib_cs;

namespace SpiderMan2600;

static class Sprites
{
    // 8-wide bitmask sprites; each bit drawn 2px wide (Atari ~2:1 pixel aspect)
    // Sprite width on screen = 16px

    // Spider-Man: red upper (rows 0-4), blue lower (rows 5-9)
    public static readonly byte[] SpiderManUpper =
    [
        0b_00011000,  // head
        0b_00111100,  // head wide
        0b_00011000,  // neck
        0b_11111111,  // arms spread
        0b_00111100,  // torso
    ];
    public static readonly byte[] SpiderManLower =
    [
        0b_00011000,  // waist
        0b_01100110,  // hips
        0b_01100110,  // upper legs
        0b_00100100,  // lower legs
        0b_00100100,  // feet
    ];

    // Criminal — dark gray, same basic shape
    public static readonly byte[] Criminal =
    [
        0b_00011000,
        0b_00111100,
        0b_00011000,
        0b_01111110,
        0b_00011000,
        0b_00011000,
        0b_00100100,
        0b_00100100,
    ];

    // Goblin
    public static readonly byte[] Goblin =
    [
        0b_00111100,
        0b_01111110,
        0b_00111100,
        0b_11111111,
        0b_01111110,
        0b_00111100,
        0b_01100110,
        0b_01100110,
    ];

    // Small spider icon for lives HUD (6px wide pattern, drawn 1x)
    public static readonly byte[] SpiderIcon =
    [
        0b_01000010,
        0b_00111100,
        0b_01111110,
        0b_00111100,
        0b_01000010,
    ];

    public static readonly Color SpiderRed  = new(220,  20,  20, 255);
    public static readonly Color SpiderBlue = new(  0,  80, 200, 255);
    public static readonly Color CriminalColor = new(60, 60, 60, 255);

    // Draw with 2x horizontal stretch (Atari pixel aspect); ox/oy = top-left
    public static void Draw(byte[] sprite, int ox, int oy, Color color)
    {
        for (int row = 0; row < sprite.Length; row++)
        {
            byte b = sprite[row];
            for (int col = 0; col < 8; col++)
                if ((b & (0x80 >> col)) != 0)
                    Raylib.DrawRectangle(ox + col * 2, oy + row, 2, 1, color);
        }
    }

    // Draw without horizontal stretch (for icons)
    public static void DrawRaw(byte[] sprite, int ox, int oy, Color color)
    {
        for (int row = 0; row < sprite.Length; row++)
        {
            byte b = sprite[row];
            for (int col = 0; col < 8; col++)
                if ((b & (0x80 >> col)) != 0)
                    Raylib.DrawRectangle(ox + col, oy + row, 1, 1, color);
        }
    }

    public static void DrawSpiderMan(int ox, int oy)
    {
        Draw(SpiderManUpper, ox, oy, SpiderRed);
        Draw(SpiderManLower, ox, oy + SpiderManUpper.Length, SpiderBlue);
    }
}
