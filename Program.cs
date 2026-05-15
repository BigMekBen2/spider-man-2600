using Raylib_cs;
using SpiderMan2600;

const int VW = 160;
const int VH = 192;

Raylib.InitWindow(640, 768, "Spider-Man 2600");
Raylib.SetTargetFPS(60);

var rt = Raylib.LoadRenderTexture(VW, VH);
var game = new Game();

while (!Raylib.WindowShouldClose())
{
    game.Update();

    Raylib.BeginTextureMode(rt);
    Raylib.ClearBackground(Building.SkyColor);
    game.Draw();
    Raylib.EndTextureMode();

    int ww = Raylib.GetScreenWidth();
    int wh = Raylib.GetScreenHeight();
    float scale = Math.Min(ww / (float)VW, wh / (float)VH);
    int dw = (int)(VW * scale);
    int dh = (int)(VH * scale);
    int ox = (ww - dw) / 2;
    int oy = (wh - dh) / 2;

    Raylib.BeginDrawing();
    Raylib.ClearBackground(Color.Black);
    Raylib.DrawTexturePro(
        rt.Texture,
        new Rectangle(0, 0, VW, -VH),
        new Rectangle(ox, oy, dw, dh),
        new System.Numerics.Vector2(0, 0),
        0f,
        Color.White);
    Raylib.EndDrawing();
}

Raylib.UnloadRenderTexture(rt);
Raylib.CloseWindow();
