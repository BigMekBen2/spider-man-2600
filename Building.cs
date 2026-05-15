using Raylib_cs;
using System.Numerics;

namespace SpiderMan2600;

enum Cell { Empty, Wall, Window, Ledge, Tower, TowerWindow }

class Building
{
    public const int CellW = 8;
    public const int CellH = 8;
    public const int Cols = 20;   // 160 / 8

    public int Rows { get; private set; }
    public Cell[,] Grid { get; private set; }
    public Color WallColor { get; private set; }
    public Color WindowColor { get; private set; }

    // Atari-palette colors per level
    static readonly Color[] WallColors =
    [
        new Color(132, 107, 84, 255),   // tan
        new Color(68, 68, 200, 255),    // blue
        new Color(84, 132, 84, 255),    // green
        new Color(180, 60, 60, 255),    // red
        new Color(100, 60, 160, 255),   // purple
    ];
    static readonly Color[] WindowColors =
    [
        new Color(40, 40, 40, 255),
        new Color(20, 20, 80, 255),
        new Color(20, 60, 20, 255),
        new Color(80, 20, 20, 255),
        new Color(40, 20, 60, 255),
    ];

    // 5 building layouts defined as column-pattern data
    // Each layout: list of (startRow, endRow, col, cellType) overrides on a wall base
    static readonly Cell[][,] Layouts = BuildLayouts();

    public Building(int level)
    {
        int palette = level % WallColors.Length;
        WallColor = WallColors[palette];
        WindowColor = WindowColors[palette];

        int layoutIdx = level % Layouts.Length;
        Grid = (Cell[,])Layouts[layoutIdx].Clone();
        Rows = Grid.GetLength(0);
    }

    public void Update(float dt) { }

    public int TowerRows => 8;

    public void Draw(float cameraY)
    {
        int startRow = (int)(cameraY / CellH);
        int endRow = startRow + (Game.VH / CellH) + 2;

        for (int r = startRow; r < Math.Min(endRow, Rows); r++)
        {
            for (int c = 0; c < Cols; c++)
            {
                int px = c * CellW;
                int py = (int)(r * CellH - cameraY);
                DrawCell(Grid[r, c], px, py);
            }
        }

        // Draw tower X-lattice overlay for rows 0..TowerRows-1
        DrawTowerLattice(cameraY);
    }

    void DrawTowerLattice(float cameraY)
    {
        // Horizontal bars every 2 rows in tower section
        Color girder = WallColor;
        for (int r = 0; r < TowerRows; r += 2)
        {
            int py = (int)(r * CellH - cameraY);
            Raylib.DrawRectangle(0, py, Game.VW, 2, girder);
        }
        // Diagonal X-braces spanning pairs of rows
        for (int r = 0; r < TowerRows - 1; r += 2)
        {
            int y0 = (int)(r * CellH - cameraY);
            int y1 = (int)((r + 2) * CellH - cameraY);
            // Draw X across full width in sections
            int sections = 4;
            int secW = Game.VW / sections;
            for (int s = 0; s < sections; s++)
            {
                int x0 = s * secW;
                int x1 = x0 + secW;
                Raylib.DrawLine(x0, y0, x1, y1, girder);
                Raylib.DrawLine(x0, y1, x1, y0, girder);
            }
        }
    }

    void DrawCell(Cell cell, int x, int y)
    {
        switch (cell)
        {
            case Cell.Wall:
                Raylib.DrawRectangle(x, y, CellW, CellH, WallColor);
                break;
            case Cell.Window:
                Raylib.DrawRectangle(x, y, CellW, CellH, WallColor);
                Raylib.DrawRectangle(x + 1, y + 1, CellW - 2, CellH - 2, WindowColor);
                break;
            case Cell.Ledge:
                Raylib.DrawRectangle(x, y, CellW, 2, WallColor);
                break;
            case Cell.Tower:
                // Vertical girder column (solid, drawn on top of lattice)
                Raylib.DrawRectangle(x, y, 2, CellH, WallColor);
                break;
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
        // Building: 48 rows tall (384px), top 8 rows = tower, rest = main building
        const int rows = 48;
        var g = new Cell[rows, Cols];

        // Fill wall
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < Cols; c++)
                g[r, c] = Cell.Wall;

        // Windows: every 3 rows, alternating columns based on variant
        int winOffset = variant % 3;
        for (int r = 2; r < rows - 10; r += 3)
            for (int c = 1 + winOffset; c < Cols - 1; c += 3)
                g[r, c] = Cell.Window;

        // Ledges between window rows
        for (int r = 1; r < rows - 10; r += 3)
            for (int c = 0; c < Cols; c++)
                g[r, c] = Cell.Ledge;

        // Tower section (top 8 rows): girders
        for (int r = 0; r < 8; r++)
            for (int c = 0; c < Cols; c++)
                g[r, c] = (c % 4 == 0) ? Cell.Tower : Cell.Empty;

        return g;
    }
}
