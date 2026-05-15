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
                // Open space — draw sky/window color
                Raylib.DrawRectangle(x, y, CellW, CellH, WindowColor);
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

    // Row of the bottom ground ledge (safe starting zone)
    public int GroundRow => Rows - 1;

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
        // Building is an open grid: empty space (sky) + thin ledge bars + column posts
        // 56 rows tall (448px virtual); top 8 = tower, rest = main building
        const int rows = 56;
        var g = new Cell[rows, Cols];

        // Default everything to Empty (open air / window)
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < Cols; c++)
                g[r, c] = Cell.Empty;

        // --- Main building (rows 8..rows-1) ---
        // Horizontal ledge bars every 5 rows; 1 row thick
        int ledgeSpacing = 5;
        for (int r = 8; r < rows; r++)
        {
            if ((r - 8) % ledgeSpacing == 0)
                for (int c = 0; c < Cols; c++)
                    g[r, c] = Cell.Ledge;
        }

        // Vertical column posts: 2 cols wide, every 5 cols; span all rows between ledges
        int[] postCols = variant switch
        {
            0 => [0, 1, 5, 6, 10, 11, 15, 16, 19],
            1 => [0, 1, 4, 5, 9, 10, 14, 15, 18, 19],
            2 => [0, 1, 6, 7, 12, 13, 18, 19],
            3 => [0, 1, 5, 6, 11, 12, 17, 18, 19],
            _ => [0, 1, 4, 5, 8, 9, 14, 15, 19],
        };
        for (int r = 8; r < rows; r++)
            foreach (int c in postCols)
                if (c < Cols) g[r, c] = Cell.Wall;

        // Mark window cells (empty cells between posts — for criminal spawning)
        for (int r = 9; r < rows; r++)
        {
            if (g[r, 0] == Cell.Ledge) continue;
            for (int c = 0; c < Cols; c++)
                if (g[r, c] == Cell.Empty) g[r, c] = Cell.Window;
        }

        // --- Tower (rows 0..7): sparse vertical girders + empty ---
        for (int r = 0; r < 8; r++)
            for (int c = 0; c < Cols; c++)
                g[r, c] = (c % 5 == 0 || c % 5 == 1) ? Cell.Tower : Cell.Empty;

        return g;
    }
}
