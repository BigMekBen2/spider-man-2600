using Raylib_cs;
using System.Numerics;

namespace SpiderMan2600;

class Criminal
{
    public float X { get; private set; }
    public float Y { get; private set; }
    public bool Captured { get; private set; }

    float _moveTimer;
    float _moveInterval = 2.5f;
    Building _building;
    int _row, _col;

    static readonly Random Rng = new();

    public Criminal(Building building, int row, int col)
    {
        _building = building;
        _row = row;
        _col = col;
        X = col * Building.CellW + Building.CellW / 2f;
        Y = row * Building.CellH + Building.CellH / 2f;
        _moveTimer = (float)Rng.NextDouble() * _moveInterval;
    }

    public void Update(float dt)
    {
        if (Captured) return;
        _moveTimer -= dt;
        if (_moveTimer <= 0)
        {
            _moveTimer = _moveInterval + (float)Rng.NextDouble();
            TryMove();
        }
    }

    void TryMove()
    {
        // Move to an adjacent window cell
        int[] dcs = [-3, -6, 3, 6];
        Rng.Shuffle(dcs);
        foreach (int dc in dcs)
        {
            int nc = _col + dc;
            if (nc >= 0 && nc < Building.Cols && _building.GetCell(_row, nc) == Cell.Window)
            {
                _col = nc;
                X = nc * Building.CellW + Building.CellW / 2f;
                return;
            }
        }
    }

    public bool CheckWebCut(float wx1, float wy1, float wx2, float wy2)
    {
        if (Captured) return false;
        // AABB vs line segment (simple: check if criminal rect crosses web line)
        return SegmentIntersectsRect(wx1, wy1, wx2, wy2, X - 3, Y - 3, 6, 6);
    }

    public bool CheckCapture(float sx, float sy)
    {
        if (Captured) return false;
        bool hit = Math.Abs(sx - X) < 5 && Math.Abs(sy - Y) < 5;
        if (hit) Captured = true;
        return hit;
    }

    public void Draw(float cameraY)
    {
        if (Captured) return;
        float sy = Y - cameraY;
        if (sy < -8 || sy > Game.VH + 8) return;
        Raylib.DrawRectangle((int)X - 2, (int)sy - 3, 4, 6, new Color(255, 200, 100, 255));
        // Hat
        Raylib.DrawRectangle((int)X - 2, (int)sy - 5, 4, 2, new Color(80, 40, 0, 255));
    }

    static bool SegmentIntersectsRect(float x1, float y1, float x2, float y2,
                                       float rx, float ry, float rw, float rh)
    {
        // Quick AABB of segment vs rect
        float minX = Math.Min(x1, x2), maxX = Math.Max(x1, x2);
        float minY = Math.Min(y1, y2), maxY = Math.Max(y1, y2);
        return maxX >= rx && minX <= rx + rw && maxY >= ry && minY <= ry + rh;
    }
}

enum BombState { Black, Red, Defused, Exploded }

class Bomb
{
    public float X { get; private set; }
    public float Y { get; private set; }
    public BombState State { get; private set; } = BombState.Black;

    float _timer;
    float _blackDuration;
    float _redDuration = 5f;

    public Bomb(float x, float y, float blackDuration = 12f)
    {
        X = x;
        Y = y;
        _blackDuration = blackDuration;
        _timer = blackDuration;
    }

    public void Update(float dt)
    {
        if (State == BombState.Defused || State == BombState.Exploded) return;
        _timer -= dt;
        if (State == BombState.Black && _timer <= 0)
        {
            State = BombState.Red;
            _timer = _redDuration;
        }
        else if (State == BombState.Red && _timer <= 0)
        {
            State = BombState.Exploded;
        }
    }

    public bool CheckDefuse(float sx, float sy)
    {
        if (State == BombState.Defused || State == BombState.Exploded) return false;
        bool hit = Math.Abs(sx - X) < 6 && Math.Abs(sy - Y) < 6;
        if (hit) State = BombState.Defused;
        return hit;
    }

    public int Points => State == BombState.Red ? 80 : 50;

    public void Draw(float cameraY)
    {
        if (State == BombState.Defused || State == BombState.Exploded) return;
        float sy = Y - cameraY;
        if (sy < -8 || sy > Game.VH + 8) return;
        Color c = State == BombState.Red ? Color.Red : new Color(40, 40, 40, 255);
        Raylib.DrawRectangle((int)X - 3, (int)sy - 3, 6, 6, c);
        Raylib.DrawLine((int)X, (int)sy - 3, (int)X, (int)sy - 6, Color.Yellow);
    }
}

class SuperBomb
{
    public float X { get; private set; }
    public float Y { get; private set; }
    public bool FuseActive { get; private set; }
    public bool Defused { get; private set; }
    public bool Exploded { get; private set; }

    float _fuseTimer = 20f;
    float _flashTimer;

    public SuperBomb(float x, float y)
    {
        X = x;
        Y = y;
    }

    public void ActivateFuse() { if (!FuseActive && !Defused) FuseActive = true; }

    public void Update(float dt)
    {
        if (!FuseActive || Defused || Exploded) return;
        _fuseTimer -= dt;
        _flashTimer += dt;
        if (_fuseTimer <= 0) Exploded = true;
    }

    public bool CheckDefuse(float sx, float sy)
    {
        if (!FuseActive || Defused || Exploded) return false;
        bool hit = Math.Abs(sx - X) < 8 && Math.Abs(sy - Y) < 8;
        if (hit) Defused = true;
        return hit;
    }

    public void Draw(float cameraY)
    {
        if (Defused || Exploded) return;
        float sy = Y - cameraY;
        if (sy < -12 || sy > Game.VH + 12) return;
        Color c = FuseActive
            ? ((int)(_flashTimer * 6) % 2 == 0 ? Color.Red : Color.Orange)
            : new Color(60, 0, 120, 255);
        Raylib.DrawRectangle((int)X - 5, (int)sy - 5, 10, 10, c);
        Raylib.DrawLine((int)X, (int)sy - 5, (int)X, (int)sy - 9, Color.Yellow);
        Raylib.DrawText("S", (int)X - 2, (int)sy - 4, 8, Color.White);
    }
}

class Goblin
{
    public float X { get; private set; }
    public float Y { get; private set; }

    float _speed;
    float _vx, _vy;
    Building _building;
    static readonly Random Rng = new();

    public Goblin(Building building, float x, float y, float speed = 30f)
    {
        _building = building;
        X = x;
        Y = y;
        _speed = speed;
        _vx = (Rng.NextSingle() > 0.5f ? 1 : -1) * speed;
        _vy = 0;
    }

    public void Update(float dt)
    {
        X += _vx * dt;
        Y += _vy * dt;

        // Bounce off building edges in tower area
        if (X < 4 || X > Game.VW - 4) _vx = -_vx;
        // Stay in tower rows
        float towerTop = Building.CellH * 2f;
        float towerBottom = Building.CellH * 10f;
        if (Y < towerTop) { Y = towerTop; _vy = Math.Abs(_vy); }
        if (Y > towerBottom) { Y = towerBottom; _vy = -Math.Abs(_vy); }
    }

    public bool Touches(float sx, float sy) =>
        Math.Abs(sx - X) < 6 && Math.Abs(sy - Y) < 8;

    public void Draw(float cameraY)
    {
        float sy = Y - cameraY;
        if (sy < -10 || sy > Game.VH + 10) return;
        // Green goblin - purple body, green face
        Raylib.DrawRectangle((int)X - 3, (int)sy - 5, 6, 10, new Color(120, 0, 160, 255));
        Raylib.DrawRectangle((int)X - 2, (int)sy - 5, 4, 4, new Color(0, 180, 0, 255));
    }
}
