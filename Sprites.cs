using Raylib_cs;

namespace SpiderMan2600;

static class Sprites
{
    // 8-wide bitmask sprites (MSB = leftmost pixel)
    // Each byte = one row top-to-bottom

    public static readonly byte[] SpiderMan =
    [
        0b_00111100,  // head
        0b_01111110,  // head
        0b_00111100,  // neck/shoulders
        0b_11111111,  // arms spread
        0b_00111100,  // torso
        0b_00111100,  // torso
        0b_01100110,  // hips
        0b_01100110,  // upper legs
        0b_01000010,  // lower legs
        0b_01000010,  // feet
    ];

    public static readonly byte[] Criminal =
    [
        0b_00111100,  // head
        0b_00111100,  // head
        0b_00011000,  // neck
        0b_00111100,  // shoulders
        0b_00011000,  // torso
        0b_00011000,  // torso
        0b_00100100,  // hips
        0b_00100100,  // legs
        0b_00100100,  // lower legs
    ];

    public static readonly byte[] Goblin =
    [
        0b_01111110,  // hat brim
        0b_00111100,  // head
        0b_00111100,  // head
        0b_01111110,  // shoulders/cape
        0b_11111111,  // arms wide
        0b_01111110,  // torso
        0b_01111110,  // torso
        0b_00100100,  // legs
        0b_00100100,  // lower legs
    ];

    // Draw an 8-wide sprite; ox/oy = top-left corner in screen coords
    public static void Draw(byte[] sprite, int ox, int oy, Color color)
    {
        for (int row = 0; row < sprite.Length; row++)
        {
            byte b = sprite[row];
            for (int col = 0; col < 8; col++)
            {
                if ((b & (0x80 >> col)) != 0)
                    Raylib.DrawRectangle(ox + col, oy + row, 1, 1, color);
            }
        }
    }
}
