using Raylib_cs;

namespace SpiderMan2600;

enum GameState { Playing, Dead, GameOver }

class Game
{
    public const int VW = 160;
    public const int VH = 192;

    GameState _state = GameState.Playing;
    Building _building = null!;
    Spider _spider = null!;
    Hud _hud = new();

    List<Criminal> _criminals = [];
    List<Bomb> _bombs = [];
    SuperBomb _superBomb = null!;
    List<Goblin> _goblins = [];

    int _score;
    int _lives = 3;
    int _level;
    float _deadTimer;
    int _defusedCount;   // triggers super bomb fuse
    int _levelPointsBase;

    static readonly Random Rng = new();

    public Game() => NewLevel();

    void NewLevel()
    {
        _building = new Building(_level);
        _spider = new Spider(_building);
        _spider.FluidDrainRate = 0.010f + _level * 0.002f;
        SpawnEnemies();
        _defusedCount = 0;
        _levelPointsBase = _score;
    }

    void SpawnEnemies()
    {
        _criminals.Clear();
        _bombs.Clear();
        _goblins.Clear();

        // Spawn criminals in window cells (non-ledge rows)
        int buildingRows = _building.Rows;
        int windowRows = buildingRows - 8;
        for (int r = 3; r < windowRows; r++)
        {
            if ((r - 2) % 3 == 0) continue; // skip ledge rows
            for (int c = Building.BldLeft + 1; c <= Building.BldRight; c += 3)
                if (_building.GetCell(r, c) == Cell.Window && Rng.NextSingle() < 0.08f)
                    _criminals.Add(new Criminal(_building, r, c));
        }

        // Spawn bombs on ledge cells in upper-middle of building
        for (int r = 6; r < 20; r += 4)
            for (int c = 2; c < Building.Cols - 2; c += 5)
                if (_building.IsSolid(r, c) && Rng.NextSingle() < 0.3f)
                    _bombs.Add(new Bomb(
                        c * Building.CellW + Building.CellW / 2f,
                        r * Building.CellH + Building.CellH / 2f,
                        blackDuration: Math.Max(6f, 14f - _level)));

        // Super bomb at tower center
        _superBomb = new SuperBomb(VW / 2f, Building.CellH * 3f);

        // Goblins: 1 + level/2, capped at 3
        int goblinCount = Math.Min(1 + _level / 2, 3);
        float goblinSpeed = 30f + _level * 8f;
        for (int i = 0; i < goblinCount; i++)
            _goblins.Add(new Goblin(_building,
                VW * (i + 1f) / (goblinCount + 1f),
                Building.CellH * 4f,
                goblinSpeed));
    }

    public void Update()
    {
        float dt = Raylib.GetFrameTime();

        switch (_state)
        {
            case GameState.Playing:  UpdatePlaying(dt); break;
            case GameState.Dead:     UpdateDead(dt);    break;
            case GameState.GameOver: UpdateGameOver();  break;
        }
    }

    void UpdatePlaying(float dt)
    {
        _spider.Update(dt, _building, ref _score, OnDie, OnLevelComplete);

        foreach (var c in _criminals) c.Update(dt);
        foreach (var b in _bombs)    b.Update(dt);
        foreach (var g in _goblins)  g.Update(dt);
        _superBomb.Update(dt);

        if (_superBomb.Exploded) { OnDie(); return; }

        // Web cut by criminal
        if (_spider.HasWeb)
            foreach (var c in _criminals)
                if (c.CheckWebCut(_spider.X, _spider.Y, GetWebAnchorX(), GetWebAnchorY()))
                    _spider.CutWeb();

        // Criminal capture
        foreach (var c in _criminals)
            if (c.CheckCapture(_spider.X, _spider.Y))
            {
                _score += 30;
                _spider.ReplenishFluid(0.12f);
                _defusedCount++;
                TryActivateSuperBomb();
            }

        // Bomb defusal
        foreach (var b in _bombs)
            if (b.CheckDefuse(_spider.X, _spider.Y))
            {
                _score += b.Points;
                _spider.ReplenishFluid(0.15f);
                _defusedCount++;
                TryActivateSuperBomb();
            }

        // Super bomb defusal
        if (_superBomb.CheckDefuse(_spider.X, _spider.Y))
        {
            // Double points earned this level
            int levelPoints = _score - _levelPointsBase;
            _score += levelPoints;
            OnLevelComplete();
        }

        // Goblin touch = fall
        foreach (var g in _goblins)
            if (g.Touches(_spider.X, _spider.Y))
                _spider.CutWeb();

        // Bonus life
        if (_score >= (_lives - 2) * 10000 + 10000 && _lives < 6)
            _lives++;
    }

    void TryActivateSuperBomb()
    {
        int threshold = 3 + _level;
        if (_defusedCount >= threshold) _superBomb.ActivateFuse();
    }

    // Approximation — real anchor is internal to Spider; expose via property if needed
    float GetWebAnchorX() => _spider.X;
    float GetWebAnchorY() => _spider.Y - 60f;

    void UpdateDead(float dt)
    {
        _deadTimer -= dt;
        if (_deadTimer > 0) return;
        if (_lives <= 0) _state = GameState.GameOver;
        else { NewLevel(); _state = GameState.Playing; }
    }

    void UpdateGameOver()
    {
        if (Raylib.IsKeyPressed(KeyboardKey.Space) ||
            Raylib.IsGamepadButtonPressed(0, GamepadButton.RightFaceDown))
            Reset();
    }

    public void Draw()
    {
        _building.Draw(_spider.CameraY);

        foreach (var c in _criminals) c.Draw(_spider.CameraY);
        foreach (var b in _bombs)    b.Draw(_spider.CameraY);
        _superBomb.Draw(_spider.CameraY);
        foreach (var g in _goblins)  g.Draw(_spider.CameraY);

        if (_state != GameState.GameOver)
            _spider.Draw(_spider.CameraY);

        _hud.Draw(_score, _lives, _spider.WebFluid);

        if (_state == GameState.Dead)
            Raylib.DrawText("X", VW / 2 - 4, VH / 2 - 4, 8, Color.Red);
        else if (_state == GameState.GameOver)
        {
            Raylib.DrawText("GAME OVER", 30, 88, 8, Color.Red);
            Raylib.DrawText("FIRE TO RESTART", 16, 100, 8, Color.White);
        }
    }

    void OnDie()
    {
        _lives--;
        _state = GameState.Dead;
        _deadTimer = 2f;
    }

    void OnLevelComplete()
    {
        _level++;
        _state = GameState.Playing;
        NewLevel();
    }

    void Reset()
    {
        _score = 0;
        _lives = 3;
        _level = 0;
        _state = GameState.Playing;
        NewLevel();
    }
}
