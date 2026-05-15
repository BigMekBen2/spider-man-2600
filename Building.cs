using Raylib_cs;

namespace SpiderMan2600;

enum Cell { Empty, Wall, Window, Ledge, Tower }

class Building
{
    public const int CellW = 8;
    public const int CellH = 8;
    public const int Cols = 20;        // 160 / 8

    // Building occupies cols 2..17 (16 cells = 128px), sky on cols 0-1 and 18-19
    public const int BldLeft  = 2;
    public const int BldRight = 17;

    // Atari-palette: building (yellow) cycles per level; sky (blue) stays
    public static readonly Color SkyColor = new(84, 92, 214, 255);
    static readonly Color[] WallColors =
    [
        new Color(212, 196, 0,   255),  // yellow (level 0)
        new Color(180,  60, 60,  255),  // red
        new Color( 60, 160, 60,  255),  // green
        new Color(100,  60, 160, 255),  // purple
        new Color(212, 130,  0,  255),  // orange
    ];

    public Color WallColor { get; private set; }
    public Color WindowColor => SkyColor;

    public int Rows { get; private set; }
    public Cell[,] Grid { get; private set; }

    static readonly Cell[][,] Layouts = BuildLayouts();

    public Building(int level)
    {
        WallColor = WallColors[level % WallColors.Length];
        int idx = level % Layouts.Length;
        Grid = (Cell[,])Layouts[idx].Clone();
        Rows = Grid.GetLength(0);
    }

    public void Update(float dt) { }

    // Bottom ledge row — safe ground
    public int GroundRow => Rows - 1;

    // Tower = top 2 rows
    public const int TowerRows = 2;

    public void Draw(float cameraY)
    {
        // Fill entire screen with sky
        Raylib.ClearBackground(SkyColor);

        int startRow = (int)(cameraY / CellH);
        int endRow   = startRow + Game.VH / CellH + 2;

        for (int r = startRow; r < Math.Min(endRow, Rows); r++)
        {
            for (int c = 0; c < Cols; c++)
            {
                int px = c * CellW;
                int py = (int)(r * CellH - cameraY);
                DrawCell(Grid[r, c], px, py);
            }
        }

        DrawTowerLattice(cameraY);
    }

    void DrawCell(Cell cell, int x, int y)
    {
        switch (cell)
        {
            case Cell.Wall:
                Raylib.DrawRectangle(x, y, CellW, CellH, WallColor);
                break;
            case Cell.Ledge:
                Raylib.DrawRectangle(x, y, CellW, CellH, WallColor);
                break;
            case Cell.Window:
                Raylib.DrawRectangle(x, y, CellW, CellH, SkyColor);
                break;
            case Cell.Tower:
                Raylib.DrawRectangle(x, y, CellW, CellH, WallColor);
                break;
            // Empty = sky already drawn by ClearBackground
        }
    }

    void DrawTowerLattice(float cameraY)
    {
        // X-braces across building width in the tower rows
        for (int r = 0; r < TowerRows; r++)
        {
            int y0 = (int)(r * CellH - cameraY);
            int y1 = y0 + CellH;
            int x0 = BldLeft  * CellW;
            int x1 = (BldRight + 1) * CellW;
            Raylib.DrawLine(x0, y0, x1, y1, WallColor);
            Raylib.DrawLine(x0, y1, x1, y0, WallColor);
        }
    }

    public bool IsSolid(int row, int col)
    {
        if (row < 0 || row >= Rows || col < 0 || col >= Cols) return false;
        var c = Grid[row, col];
        return c == Cell.Wall || c == Cell.Tower || c == Cell.Ledge;
    }

    public Cell GetCell(int row, int col)
    {
        if (row < 0 || row >= Rows || col < 0 || col >= Cols) return Cell.Empty;
        return Grid[row, col];
    }

    static Cell[][,] BuildLayouts()
    {
        var layouts = new Cell[5][,];
        for (int i = 0; i < 5; i++)
            layouts[i] = MakeLayout(i);
        return layouts;
    }

    static Cell[,] MakeLayout(int variant)
    {
        // 22 rows: 2 tower + 20 main (6 floor sections × 3 rows + 2 extra)
        // Each floor: 1 ledge row + 2 open rows
        // Building cols: BldLeft..BldRight (16 cells wide)
        // Post cols (relative to BldLeft): 0, 3, 6, 9, 12, 15  → absolute: 2,5,8,11,14,17
        // Window cols: 1-2, 4-5, 7-8, 10-11, 13-14 → absolute: 3-4, 6-7, 9-10, 12-13, 15-16
        const int rows = 22;
        var g = new Cell[rows, Cols];

        // Default to Empty (sky)
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < Cols; c++)
                g[r, c] = Cell.Empty;

        // Tower (rows 0-1): solid building-width bar
        for (int r = 0; r < TowerRows; r++)
            for (int c = BldLeft; c <= BldRight; c++)
                g[r, c] = Cell.Tower;

        // Main section (rows 2..21)
        // Ledge rows: 2, 5, 8, 11, 14, 17, 20
        for (int r = 2; r < rows; r++)
        {
            bool isLedge = (r - 2) % 3 == 0;

            for (int c = BldLeft; c <= BldRight; c++)
            {
                int rel = c - BldLeft;  // 0..15
                bool isPost = rel % 3 == 0; // posts at rel 0,3,6,9,12,15

                if (isLedge)
                    g[r, c] = Cell.Ledge;
                else if (isPost)
                    g[r, c] = Cell.Wall;
                else
                    g[r, c] = Cell.Window;
            }
        }

        return g;
    }
}
