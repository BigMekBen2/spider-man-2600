using Raylib_cs;

namespace SpiderMan2600;

static class Sprites
{
    // 8-wide bitmask sprites (MSB = leftmost pixel), top to bottom
    // Derived from original Atari 2600 screenshots

    public static readonly byte[] SpiderMan =
    [
        0b_00011000,  // head
        0b_00111100,  // head wide
        0b_00011000,  // neck
        0b_11111111,  // arms fully extended
        0b_00111100,  // torso
        0b_00011000,  // waist
        0b_00111100,  // hips
        0b_01100110,  // upper legs
        0b_01100110,  // lower legs
        0b_00100100,  // feet
    ];

    // Criminal looks nearly identical to Spider-Man (hardware limitation of 2600)
    public static readonly byte[] Criminal =
    [
        0b_00011000,  // head
        0b_00111100,  // head
        0b_00011000,  // neck
        0b_01111110,  // arms slightly tucked
        0b_00111100,  // torso
        0b_00011000,  // waist
        0b_00100100,  // legs split
        0b_00100100,  // lower legs
        0b_00100100,  // feet
    ];

    public static readonly byte[] Goblin =
    [
        0b_00111100,  // hat
        0b_01111110,  // hat brim / head
        0b_00111100,  // face
        0b_11111111,  // arms / cape spread
        0b_01111110,  // torso
        0b_00111100,  // waist
        0b_01100110,  // legs
        0b_01100110,  // lower legs
        0b_00100100,  // feet
    ];

    // Draw sprite with 2x horizontal stretch to match Atari 2600 pixel aspect ratio
    // ox/oy = top-left corner; sprite is 8 bits wide → 16px on screen
    public static void Draw(byte[] sprite, int ox, int oy, Color color)
    {
        for (int row = 0; row < sprite.Length; row++)
        {
            byte b = sprite[row];
            for (int col = 0; col < 8; col++)
            {
                if ((b & (0x80 >> col)) != 0)
                    Raylib.DrawRectangle(ox + col * 2, oy + row, 2, 1, color);
            }
        }
    }
}
