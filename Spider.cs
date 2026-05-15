using Raylib_cs;
using System.Numerics;

namespace SpiderMan2600;

enum SpiderState { Idle, Hanging, Climbing, Falling, Dead }

class Spider
{
    public float X { get; private set; }
    public float Y { get; private set; }
    public float CameraY { get; private set; }
    public float WebFluid { get; private set; } = 1f;
    public bool HasWeb => _state == SpiderState.Hanging || _state == SpiderState.Climbing;

    public float FluidDrainRate = 0.012f;

    const float Gravity = 200f;
    const float ClimbSpeed = 50f;
    const float SwingSpeed = 80f;
    const float MinWebLen = 12f;
    const float MaxWebLen = 200f;

    SpiderState _state = SpiderState.Falling;
    float _vy;

    float _webAnchorX, _webAnchorY;
    float _webLength;
    Vector2 _webDir;

    Building _building;

    public Spider(Building building)
    {
        _building = building;
        X = Game.VW / 2f;
        // Start standing on the bottom ledge
        Y = building.Rows * Building.CellH - Building.CellH;
        CameraY = Math.Max(0, Y - Game.VH + 40);
        _state = SpiderState.Idle;  // safe on ground, not falling
    }

    public float GroundY => _building.Rows * Building.CellH - Building.CellH;

    public void Update(float dt, Building building, ref int score, Action onDie, Action onLevelComplete)
    {
        _building = building;

        WebFluid = Math.Max(0, WebFluid - FluidDrainRate * dt);
        if (WebFluid <= 0 && _state != SpiderState.Falling)
            StartFall();

        switch (_state)
        {
            case SpiderState.Falling:  UpdateFalling(dt, onDie); break;
            case SpiderState.Idle:     UpdateIdle(); break;
            case SpiderState.Hanging:
            case SpiderState.Climbing: UpdateHanging(dt, onLevelComplete); break;
        }

        float targetCamY = Y - Game.VH * 0.55f;
        targetCamY = Math.Clamp(targetCamY, 0, _building.Rows * Building.CellH - Game.VH);
        CameraY += (targetCamY - CameraY) * Math.Min(dt * 6f, 1f);
    }

    void UpdateIdle()
    {
        bool fireDown = Raylib.IsKeyDown(KeyboardKey.Space) || Raylib.IsGamepadButtonDown(0, GamepadButton.RightFaceDown);
        if (!fireDown) return;

        float dx = GetAimX();
        float dy = GetAimY();
        if (dx == 0 && dy == 0) dy = -1;

        _webDir = Vector2.Normalize(new Vector2(dx, dy));
        TryShootWeb();
    }

    void UpdateHanging(float dt, Action onLevelComplete)
    {
        float jx = GetAimX();
        float jy = GetAimY();
        bool upHeld   = Raylib.IsKeyDown(KeyboardKey.Up)   || jy < -0.3f;
        bool leftHeld  = Raylib.IsKeyDown(KeyboardKey.Left)  || jx < -0.3f;
        bool rightHeld = Raylib.IsKeyDown(KeyboardKey.Right) || jx >  0.3f;
        bool fireDown  = Raylib.IsKeyDown(KeyboardKey.Space) || Raylib.IsGamepadButtonDown(0, GamepadButton.RightFaceDown);
        bool firePressed = Raylib.IsKeyPressed(KeyboardKey.Space) || Raylib.IsGamepadButtonPressed(0, GamepadButton.RightFaceDown);

        // Tap fire while climbing = stop
        if (firePressed && _state == SpiderState.Climbing)
        {
            _state = SpiderState.Hanging;
            return;
        }

        // Shoot new web from hanging position
        if (fireDown && _state == SpiderState.Hanging)
        {
            float dx = GetAimX();
            float dy = GetAimY();
            if (dx == 0 && dy == 0) dy = -1;
            _webDir = Vector2.Normalize(new Vector2(dx, dy));
            TryShootWeb();
            return;
        }

        // Climb toward anchor (up) — move along current direction to anchor
        if (upHeld && !fireDown)
        {
            _state = SpiderState.Climbing;
            float dx = _webAnchorX - X;
            float dy = _webAnchorY - Y;
            float dist = MathF.Sqrt(dx * dx + dy * dy);
            if (dist <= ClimbSpeed * dt)
            {
                X = _webAnchorX;
                Y = _webAnchorY;
                _state = SpiderState.Idle;
            }
            else
            {
                X += dx / dist * ClimbSpeed * dt;
                Y += dy / dist * ClimbSpeed * dt;
            }
            return;
        }

        // Pendulum swing: X slides, Y adjusts to maintain web length arc
        if ((leftHeld || rightHeld) && _state == SpiderState.Hanging)
        {
            float dir = rightHeld ? 1f : -1f;
            X += dir * SwingSpeed * dt;
            // Clamp so spider can't exceed web length horizontally
            float maxSwingX = MathF.Sqrt(Math.Max(0, _webLength * _webLength - 4));
            X = Math.Clamp(X, _webAnchorX - maxSwingX, _webAnchorX + maxSwingX);
            X = Math.Clamp(X, 4, Game.VW - 4);
            // Arc: Y drops as X moves away from directly below anchor
            float dx = X - _webAnchorX;
            float sinA = dx / _webLength;
            float cosA = MathF.Sqrt(Math.Max(0, 1 - sinA * sinA));
            Y = _webAnchorY + cosA * _webLength;
        }

        if (Y <= Building.CellH * 6)
            onLevelComplete();
    }

    void UpdateFalling(float dt, Action onDie)
    {
        _vy += Gravity * dt;
        Y += _vy * dt;

        bool fireDown = Raylib.IsKeyDown(KeyboardKey.Space) || Raylib.IsGamepadButtonDown(0, GamepadButton.RightFaceDown);
        if (fireDown && WebFluid > 0)
        {
            float dx = GetAimX();
            float dy = GetAimY();
            if (dx == 0 && dy == 0) dy = -1;
            _webDir = Vector2.Normalize(new Vector2(dx, dy));
            TryShootWeb();
        }

        // Safe on ground ledge — stop falling and stand
        if (Y >= GroundY)
        {
            Y = GroundY;
            _state = SpiderState.Idle;
            _vy = 0;
            return;
        }

        // Fell below world = die
        if (Y >= _building.Rows * Building.CellH)
            onDie();
    }

    void TryShootWeb()
    {
        float maxLen = MaxWebLen;
        float step = 2f;
        for (float t = MinWebLen; t <= maxLen; t += step)
        {
            float rx = X + _webDir.X * t;
            float ry = Y + _webDir.Y * t;
            int col = (int)(rx / Building.CellW);
            int row = (int)(ry / Building.CellH);
            var cell = _building.GetCell(row, col);
            if (cell == Cell.Wall || cell == Cell.Tower || cell == Cell.Ledge)
            {
                _webAnchorX = rx;
                _webAnchorY = ry;
                _webLength = t;

                _state = SpiderState.Hanging;
                _vy = 0;
                return;
            }
            if (col < 0 || col >= Building.Cols || row < 0)
                break;
        }
    }

    public void CutWeb()
    {
        if (_state == SpiderState.Hanging || _state == SpiderState.Climbing)
            StartFall();
    }

    public void ReplenishFluid(float amount) =>
        WebFluid = Math.Min(1f, WebFluid + amount);

    void StartFall()
    {
        _state = SpiderState.Falling;
        _vy = 0;
    }

    public void Draw(float cameraY)
    {
        float sy = Y - cameraY;

        if (HasWeb)
        {
            float ay = _webAnchorY - cameraY;
            // Dark web like the original (visible against yellow building and blue sky)
            DrawDashedLine(X, sy, _webAnchorX, ay, new Color(20, 20, 20, 255));
        }

        Sprites.DrawSpiderMan((int)X - 8, (int)sy - 5);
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

    static void DrawDashedLine(float x1, float y1, float x2, float y2, Color color)
    {
        float dx = x2 - x1, dy = y2 - y1;
        float len = MathF.Sqrt(dx * dx + dy * dy);
        if (len < 1f) return;
        float nx = dx / len, ny = dy / len;
        float t = 0;
        bool drawing = true;
        while (t < len)
        {
            float segLen = drawing ? 3f : 2f;
            float t2 = Math.Min(t + segLen, len);
            if (drawing)
                Raylib.DrawLine(
                    (int)(x1 + nx * t),  (int)(y1 + ny * t),
                    (int)(x1 + nx * t2), (int)(y1 + ny * t2),
                    color);
            t = t2;
            drawing = !drawing;
        }
    }
}
