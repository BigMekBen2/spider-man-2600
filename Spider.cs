using Raylib_cs;
using System.Numerics;

namespace SpiderMan2600;

enum SpiderState { Idle, ShootingWeb, Hanging, Climbing, Falling, Dead }

class Spider
{
    public float X { get; private set; }
    public float Y { get; private set; }   // world Y
    public float CameraY { get; private set; }
    public float WebFluid { get; private set; } = 1f;  // 0..1

    const float Gravity = 120f;
    const float ClimbSpeed = 40f;
    const float SwingSpeed = 30f;
    const float FluidDrainRate = 0.012f;

    SpiderState _state = SpiderState.Hanging;
    float _vy;

    // Web
    float _webAnchorX, _webAnchorY;
    float _webLength;
    Vector2 _webDir;
    bool _webLocked;

    Building _building;
    Action? _onDie;
    Action? _onLevelComplete;

    // position along web (0 = spider end, 1 = anchor)
    float _climbT;

    public Spider(Building building)
    {
        _building = building;
        // Start near bottom center
        X = Game.VW / 2f;
        Y = building.Rows * Building.CellH - 20f;
        CameraY = Y - Game.VH + 40;
        _state = SpiderState.Falling;
        _vy = 0;
    }

    public void Update(float dt, Building building, ref int score, ref int lives, Action onDie, Action onLevelComplete)
    {
        _building = building;
        _onDie = onDie;
        _onLevelComplete = onLevelComplete;

        WebFluid -= FluidDrainRate * dt;
        if (WebFluid <= 0)
        {
            WebFluid = 0;
            if (_state != SpiderState.Falling && _state != SpiderState.Dead)
                StartFall();
        }

        switch (_state)
        {
            case SpiderState.Falling:
                UpdateFalling(dt);
                break;
            case SpiderState.Hanging:
            case SpiderState.Climbing:
                UpdateHanging(dt);
                break;
            case SpiderState.Idle:
                UpdateIdle(dt);
                break;
        }

        // Scroll camera toward spider
        float targetCamY = Y - Game.VH * 0.6f;
        targetCamY = Math.Clamp(targetCamY, 0, _building.Rows * Building.CellH - Game.VH);
        CameraY += (targetCamY - CameraY) * Math.Min(dt * 5f, 1f);
    }

    void UpdateIdle(float dt)
    {
        // Fire to shoot web
        if (Raylib.IsKeyDown(KeyboardKey.Space) || Raylib.IsGamepadButtonDown(0, GamepadButton.RightFaceDown))
        {
            float dx = GetAimX();
            float dy = GetAimY();
            if (dy == 0) dy = -1; // default up

            _webDir = Vector2.Normalize(new Vector2(dx, dy));
            _webLocked = false;
            _webLength = 0;
            _state = SpiderState.ShootingWeb;
        }
    }

    void UpdateHanging(float dt)
    {
        bool fireHeld = Raylib.IsKeyDown(KeyboardKey.Space) || Raylib.IsGamepadButtonDown(0, GamepadButton.RightFaceDown);
        bool firePressed = Raylib.IsKeyPressed(KeyboardKey.Space) || Raylib.IsGamepadButtonPressed(0, GamepadButton.RightFaceDown);

        if (!_webLocked && !fireHeld)
        {
            // Release = lock web length
            _webLocked = true;
        }

        float ax = GetAimX();
        float ay = GetAimY();
        bool upHeld = Raylib.IsKeyDown(KeyboardKey.Up) || GetJoyY() < -0.3f;

        if (upHeld && _webLocked)
        {
            // Climb toward anchor
            float spiderX = _webAnchorX - _webDir.X * _webLength * (1 - _climbT);
            float spiderY = _webAnchorY - _webDir.Y * _webLength * (1 - _climbT);
            _climbT += ClimbSpeed * dt / (_webLength + 0.001f);
            _climbT = Math.Min(_climbT, 1f);

            X = _webAnchorX + _webDir.X * _webLength * (_climbT - 1);
            Y = _webAnchorY + _webDir.Y * _webLength * (_climbT - 1);

            // Stop at anchor
            if (_climbT >= 1f)
            {
                X = _webAnchorX;
                Y = _webAnchorY;
                _state = SpiderState.Idle;
            }
        }

        // Tap fire mid-climb to stop
        if (firePressed && _state == SpiderState.Climbing)
            _state = SpiderState.Hanging;

        // Check if at top of building
        if (Y <= Building.CellH * 4)
            _onLevelComplete?.Invoke();
    }

    void UpdateFalling(float dt)
    {
        _vy += Gravity * dt;
        Y += _vy * dt;

        float bottom = _building.Rows * Building.CellH;
        if (Y >= bottom)
        {
            _onDie?.Invoke();
        }

        // Can shoot web while falling
        bool fireHeld = Raylib.IsKeyDown(KeyboardKey.Space) || Raylib.IsGamepadButtonDown(0, GamepadButton.RightFaceDown);
        if (fireHeld && WebFluid > 0)
        {
            float dx = GetAimX();
            float dy = GetAimY();
            if (dy == 0 && dx == 0) dy = -1;
            _webDir = Vector2.Normalize(new Vector2(dx, dy == 0 ? -1 : dy));
            TryAnchorWeb();
        }
    }

    void StartFall()
    {
        _state = SpiderState.Falling;
        _vy = 0;
        _webLocked = false;
    }

    void TryAnchorWeb()
    {
        // Cast ray from spider in webDir, check for solid cells
        float rx = X, ry = Y;
        float maxLen = 80f;
        float step = 2f;
        for (float t = step; t <= maxLen; t += step)
        {
            rx = X + _webDir.X * t;
            ry = Y + _webDir.Y * t;
            int col = (int)(rx / Building.CellW);
            int row = (int)(ry / Building.CellH);
            var cell = _building.GetCell(row, col);
            if (cell == Cell.Wall || cell == Cell.Tower || cell == Cell.Ledge)
            {
                _webAnchorX = rx;
                _webAnchorY = ry;
                _webLength = t;
                _climbT = 0f;
                _webLocked = false;
                _state = SpiderState.Hanging;
                _vy = 0;
                return;
            }
            // Hit window or sky = fall (already falling)
        }
        // No anchor found — stay falling
    }

    public void Draw(float cameraY)
    {
        float sy = Y - cameraY;

        // Draw web line
        if (_state == SpiderState.Hanging || _state == SpiderState.Climbing || _state == SpiderState.ShootingWeb)
        {
            float ay = _webAnchorY - cameraY;
            Raylib.DrawLine((int)X, (int)sy, (int)_webAnchorX, (int)ay, Color.White);
        }

        // Spider body (4x8 px)
        Color bodyColor = _state == SpiderState.Falling ? Color.Red : new Color(220, 20, 20, 255);
        Raylib.DrawRectangle((int)X - 2, (int)sy - 4, 4, 8, bodyColor);
        // Eyes
        Raylib.DrawRectangle((int)X - 2, (int)sy - 3, 1, 1, Color.White);
        Raylib.DrawRectangle((int)X + 1, (int)sy - 3, 1, 1, Color.White);
    }

    float GetAimX()
    {
        if (Raylib.IsKeyDown(KeyboardKey.Left)) return -1;
        if (Raylib.IsKeyDown(KeyboardKey.Right)) return 1;
        return GetJoyX();
    }

    float GetAimY()
    {
        if (Raylib.IsKeyDown(KeyboardKey.Up)) return -1;
        if (Raylib.IsKeyDown(KeyboardKey.Down)) return 1;
        return GetJoyY();
    }

    float GetJoyX() => Raylib.IsGamepadAvailable(0) ? Raylib.GetGamepadAxisMovement(0, GamepadAxis.LeftX) : 0f;
    float GetJoyY() => Raylib.IsGamepadAvailable(0) ? Raylib.GetGamepadAxisMovement(0, GamepadAxis.LeftY) : 0f;
}
