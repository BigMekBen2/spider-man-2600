using Raylib_cs;

namespace SpiderMan2600;

enum GameState { Playing, Dead, GameOver }

class Game
{
    public const int VW = 160;
    public const int VH = 192;

    GameState _state = GameState.Playing;
    Building _building;
    Spider _spider;
    Hud _hud;
    int _score;
    int _lives = 3;
    int _level;
    float _deadTimer;

    public Game()
    {
        _building = new Building(_level);
        _spider = new Spider(_building);
        _hud = new Hud();
    }

    public void Update()
    {
        float dt = Raylib.GetFrameTime();

        switch (_state)
        {
            case GameState.Playing:
                _building.Update(dt);
                _spider.Update(dt, _building, ref _score, ref _lives, OnDie, OnLevelComplete);
                if (_score >= 10000 && _lives < 6) { _lives++; _score -= 10000; } // bonus life threshold resets
                break;

            case GameState.Dead:
                _deadTimer -= dt;
                if (_deadTimer <= 0)
                {
                    if (_lives <= 0) _state = GameState.GameOver;
                    else
                    {
                        _building = new Building(_level);
                        _spider = new Spider(_building);
                        _state = GameState.Playing;
                    }
                }
                break;

            case GameState.GameOver:
                if (Raylib.IsKeyPressed(KeyboardKey.Space) ||
                    Raylib.IsGamepadButtonPressed(0, GamepadButton.RightFaceDown))
                    Reset();
                break;
        }
    }

    public void Draw()
    {
        _building.Draw(_spider.CameraY);

        if (_state != GameState.GameOver)
            _spider.Draw(_spider.CameraY);

        _hud.Draw(_score, _lives, _spider.WebFluid);

        if (_state == GameState.Dead)
        {
            Raylib.DrawText("X", VW / 2 - 4, VH / 2 - 4, 8, Color.Red);
        }
        else if (_state == GameState.GameOver)
        {
            Raylib.DrawText("GAME OVER", 30, 88, 8, Color.Red);
            Raylib.DrawText("FIRE TO RESTART", 18, 100, 8, Color.White);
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
        _building = new Building(_level);
        _spider = new Spider(_building);
    }

    void Reset()
    {
        _score = 0;
        _lives = 3;
        _level = 0;
        _building = new Building(_level);
        _spider = new Spider(_building);
        _state = GameState.Playing;
    }
}
