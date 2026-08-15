using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Dack;

/// <summary>
/// LO-0's deliberately tiny presentation surface: an independently animated
/// cat and a diagnostic global-pointer marker. It never captures the desktop.
/// </summary>
public partial class DesktopOverlaySurface : Control
{
    private readonly ActorView _cat;
    private Vector2I _desktopOrigin;
    private Vector2I _desktopSize = Vector2I.One;
    private Rect2I _usableDesktopRect;
    private Vector2 _pointerPosition;
    private bool _suspended;
    private bool _interactionMode;
    private Vector2 _usableLocalTopLeft;
    private Vector2 _usableLocalSize;
    private readonly RandomNumberGenerator _random = new();
    private Vector2 _laserTarget;
    private Vector2 _laserDestination;
    private float _laserRetargetSeconds;
    private bool _laserVisible;
    private LiveTextSurfaceMap? _sourceTextMap;
    private Rect2[] _textSurfaces = [];
    private float _catVerticalVelocity;
    private bool _catGrounded = true;
    private bool _catClimbing;
    private float _catClimbDestinationY;
    private TextSurfaceRoutePlanner? _routePlanner;
    private TextSurfaceRouteStep? _routeStep;
    private Vector2 _routeGoal;
    private float _routeReplanSeconds;

    public string TextMapStatus { get; private set; } = "Desktop floor only";

    public event Action<ActorView>? CatInspectionRequested;

    public ActorView Cat => _cat;

    public bool InteractionMode
    {
        get => _interactionMode;
        set
        {
            _interactionMode = value;
            _cat.EditorMode = value;
            _cat.MouseFilter = value ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore;
            QueueRedraw();
        }
    }

    public bool Suspended
    {
        get => _suspended;
        set
        {
            _suspended = value;
            _cat.Visible = !value;
            QueueRedraw();
        }
    }

    public DesktopOverlaySurface()
    {
        Name = "LiveOverlay0";
        MouseFilter = MouseFilterEnum.Ignore;
        ZIndex = 1000;
        _cat = new ActorView
        {
            Name = "DesktopCat",
            ActorName = "Desk Cat",
            AnimationSourceId = "mattz-cat-free",
            Model = EditableSpriteModel.CreateProcedural(),
            AnimationSet = SpriteAnimationSet.TryLoadMattzCat(),
            MotionState = ActorMotionState.Idle,
            EditorMode = false,
            AnimationPaused = false,
            ShadowEnabled = true,
            NativeFacesRight = false,
            MouseFilter = MouseFilterEnum.Ignore,
            Size = new Vector2(96f, 84f)
        };
        _random.Randomize();
        _cat.InspectionRequested += actor => CatInspectionRequested?.Invoke(actor);
        AddChild(_cat);
        Resized += LayoutCat;
        SetProcess(true);
    }

    public void ConfigureDesktop(Vector2I origin, Vector2I size, Rect2I usableRect)
    {
        _desktopOrigin = origin;
        _desktopSize = new Vector2I(Mathf.Max(1, size.X), Mathf.Max(1, size.Y));
        _usableDesktopRect = usableRect;
        LayoutCat();
    }

    public bool BindTextSurfaceMap(LiveTextSurfaceMap? map)
    {
        _sourceTextMap = null;
        _textSurfaces = [];
        if (map is null || map.PixelSize.X <= 0 || map.PixelSize.Y <= 0)
        {
            TextMapStatus = "Desktop floor only — no frozen text map";
            return false;
        }

        if (map.PixelSize.X > _desktopSize.X || map.PixelSize.Y > _desktopSize.Y)
        {
            TextMapStatus = $"Desktop floor only — Snapshot {map.PixelSize.X}×{map.PixelSize.Y} exceeds monitor {_desktopSize.X}×{_desktopSize.Y}";
            return false;
        }

        _sourceTextMap = map;
        RebuildTextSurfaces();
        TextMapStatus = $"Frozen native map {map.PixelSize.X}×{map.PixelSize.Y} at top-left • {_textSurfaces.Length} line surfaces";
        return _textSurfaces.Length > 0;
    }

    public override void _Process(double delta)
    {
        if (!Visible || Suspended)
            return;

        Vector2I global = DisplayServer.MouseGetPosition();
        Vector2 physical = new(global.X - _desktopOrigin.X, global.Y - _desktopOrigin.Y);
        _pointerPosition = new Vector2(
            physical.X / _desktopSize.X * Size.X,
            physical.Y / _desktopSize.Y * Size.Y);
        Vector2 target = ResolveTarget((float)delta, physical, out bool targetAvailable);
        UpdateCat((float)delta, target, targetAvailable);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (Suspended)
            return;

        const float radius = 8f;
        DrawCircle(_pointerPosition, radius + 2f, new Color(0.06f, 0.03f, 0.08f, 0.72f), false, 3f, true);
        DrawCircle(_pointerPosition, radius, new Color(1f, 0.22f, 0.76f, 0.95f), false, 2f, true);
        DrawLine(_pointerPosition - new Vector2(12f, 0f), _pointerPosition + new Vector2(12f, 0f), Colors.White, 1f, true);
        DrawLine(_pointerPosition - new Vector2(0f, 12f), _pointerPosition + new Vector2(0f, 12f), Colors.White, 1f, true);

        if (_laserVisible)
        {
            DrawCircle(_laserTarget, 13f, new Color(1f, 0.05f, 0.12f, 0.12f), true, -1f, true);
            DrawCircle(_laserTarget, 7f, new Color(1f, 0.08f, 0.16f, 0.30f), true, -1f, true);
            DrawCircle(_laserTarget, 3.5f, new Color(1f, 0.16f, 0.20f, 1f), true, -1f, true);
            DrawCircle(_laserTarget, 1.3f, Colors.White, true, -1f, true);
        }

        if (InteractionMode)
        {
            const string message = "INTERACTION ARMED  •  Right-click cat  •  Esc or Ctrl+Alt+I releases desktop";
            Font font = ThemeDB.FallbackFont;
            float width = Mathf.Max(
                font.GetStringSize(message, HorizontalAlignment.Left, -1, 15).X,
                font.GetStringSize(TextMapStatus, HorizontalAlignment.Left, -1, 12).X);
            DrawRect(new Rect2(14f, 14f, width + 24f, 54f), new Color(0.10f, 0.12f, 0.15f, 0.88f), true);
            DrawString(font, new Vector2(26f, 37f), message, HorizontalAlignment.Left, -1, 15, Colors.White);
            DrawString(font, new Vector2(26f, 57f), TextMapStatus, HorizontalAlignment.Left, -1, 12, new Color(0.72f, 0.90f, 0.86f));
        }
    }

    private void LayoutCat()
    {
        if (Size.X <= 0f || Size.Y <= 0f)
            return;

        _usableLocalTopLeft = new Vector2(
            (_usableDesktopRect.Position.X - _desktopOrigin.X) / (float)_desktopSize.X * Size.X,
            (_usableDesktopRect.Position.Y - _desktopOrigin.Y) / (float)_desktopSize.Y * Size.Y);
        _usableLocalSize = new Vector2(
            _usableDesktopRect.Size.X / (float)_desktopSize.X * Size.X,
            _usableDesktopRect.Size.Y / (float)_desktopSize.Y * Size.Y);
        _cat.Position = new Vector2(
            _usableLocalTopLeft.X + 28f,
            _usableLocalTopLeft.Y + _usableLocalSize.Y - _cat.Size.Y - 14f);
        RebuildTextSurfaces();
    }

    private Vector2 ResolveTarget(float delta, Vector2 physicalPointer, out bool targetAvailable)
    {
        bool pointerOnThisScreen = physicalPointer.X >= 0f
            && physicalPointer.Y >= 0f
            && physicalPointer.X < _desktopSize.X
            && physicalPointer.Y < _desktopSize.Y;

        if (_cat.AmbientTarget == AmbientTargetMode.AutonomousLaser)
        {
            _laserRetargetSeconds -= delta;
            if (_laserRetargetSeconds <= 0f || _laserDestination == Vector2.Zero)
            {
                _laserDestination = ChooseAutonomousLaserDestination();
                _laserRetargetSeconds = _random.RandfRange(1.1f, 2.8f);
            }

            if (_laserTarget == Vector2.Zero)
                _laserTarget = _laserDestination;
            _laserTarget = _laserTarget.MoveToward(_laserDestination, 360f * delta);
            _laserVisible = true;
            targetAvailable = true;
            return _laserTarget;
        }

        if (_cat.AmbientTarget == AmbientTargetMode.LaserPointer && pointerOnThisScreen)
        {
            float angle = Mathf.DegToRad(_cat.LaserOffsetAngleDegrees);
            Vector2 offset = new(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 minimum = _usableLocalTopLeft + new Vector2(8f, 8f);
            Vector2 maximum = _usableLocalTopLeft + _usableLocalSize - new Vector2(8f, 8f);
            _laserTarget = new Vector2(
                Mathf.Clamp(_pointerPosition.X + offset.X * _cat.LaserOffsetDistance, minimum.X, maximum.X),
                Mathf.Clamp(_pointerPosition.Y + offset.Y * _cat.LaserOffsetDistance, minimum.Y, maximum.Y));
            _laserVisible = true;
            targetAvailable = true;
            return _laserTarget;
        }

        _laserVisible = false;
        targetAvailable = pointerOnThisScreen;
        return _pointerPosition;
    }

    private void UpdateCat(float delta, Vector2 target, bool targetAvailable)
    {
        if (!targetAvailable || _cat.AmbientTarget == AmbientTargetMode.Observe)
        {
            _cat.MotionState = ActorMotionState.Idle;
            UpdateTextLocomotion(delta, target, targetAvailable, 0f);
            return;
        }

        float catCenter = _cat.Position.X + _cat.Size.X * 0.5f;
        float deltaX = target.X - catCenter;
        if (Mathf.Abs(deltaX) > 3f)
            _cat.FacingRight = deltaX > 0f;

        if (_cat.AmbientTarget == AmbientTargetMode.WatchPointer)
        {
            _cat.MotionState = ActorMotionState.Idle;
            // Watch changes gaze only. It must not make the cat climb the page
            // because the pointer passed over a toolbar or high heading.
            UpdateTextLocomotion(delta, target, false, deltaX);
            return;
        }

        Vector2 movementTarget = ResolveRoutedTarget(delta, target, targetAvailable);

        const float stopDistance = 54f;
        catCenter = _cat.Position.X + _cat.Size.X * 0.5f;
        deltaX = movementTarget.X - catCenter;
        if (Mathf.Abs(deltaX) > 3f)
            _cat.FacingRight = deltaX > 0f;
        if (Mathf.Abs(deltaX) <= stopDistance)
        {
            _cat.MotionState = ActorMotionState.Idle;
            UpdateTextLocomotion(delta, movementTarget, targetAvailable, deltaX);
            return;
        }

        float speed = _cat.AmbientTarget is AmbientTargetMode.LaserPointer or AmbientTargetMode.AutonomousLaser ? 250f : 175f;
        float desiredX = _cat.Position.X + Mathf.Sign(deltaX) * speed * delta;
        float minimumX = _usableLocalTopLeft.X;
        float maximumX = _usableLocalTopLeft.X + _usableLocalSize.X - _cat.Size.X;
        _cat.Position = new Vector2(Mathf.Clamp(desiredX, minimumX, maximumX), _cat.Position.Y);
        _cat.MotionState = ActorMotionState.Run;
        UpdateTextLocomotion(delta, movementTarget, targetAvailable, deltaX);
    }

    private Vector2 ResolveRoutedTarget(float delta, Vector2 target, bool targetAvailable)
    {
        _routeReplanSeconds -= delta;
        if (!targetAvailable || !_cat.TextAware || _routePlanner is null || _textSurfaces.Length == 0)
        {
            _routeStep = null;
            return target;
        }

        Vector2 feet = new(_cat.Position.X + _cat.Size.X * 0.5f, _cat.Position.Y + _cat.Size.Y);
        bool targetMoved = _routeGoal.DistanceTo(target) > 72f;
        bool stepReached = _routeStep is { } current
            && Mathf.Abs(feet.Y - current.DestinationSurface.Position.Y) <= 14f
            && HorizontalDistance(current.DestinationSurface, feet.X) <= 8f;
        if (_routeReplanSeconds <= 0f || targetMoved || stepReached)
        {
            _routeGoal = target;
            _routeReplanSeconds = 0.18f;
            _routeStep = _routePlanner.TryPlan(feet, target, _cat.Size.X * 0.5f, out TextSurfaceRouteStep planned)
                ? planned
                : null;
        }

        return _routeStep?.Waypoint ?? target;
    }

    private void RebuildTextSurfaces()
    {
        if (_sourceTextMap is null || Size.X <= 0f || Size.Y <= 0f)
        {
            _textSurfaces = [];
            _routePlanner = null;
            _routeStep = null;
            return;
        }

        // Snapshot semantics retain native source pixels. A smaller captured
        // application occupies the top-left of monitor 0; unused monitor space
        // remains outside the map instead of stretching and blurring alignment.
        float scaleX = Size.X / _desktopSize.X;
        float scaleY = Size.Y / _desktopSize.Y;
        _textSurfaces = _sourceTextMap.LineSurfaces
            .Select(source => new Rect2(
                source.Position.X * scaleX,
                source.Position.Y * scaleY,
                source.Size.X * scaleX,
                Mathf.Max(3f, source.Size.Y * scaleY)))
            .Where(surface => surface.Intersects(new Rect2(_usableLocalTopLeft, _usableLocalSize), true))
            .OrderBy(surface => surface.Position.Y)
            .ThenBy(surface => surface.Position.X)
            .ToArray();
        float floorY = _usableLocalTopLeft.Y + _usableLocalSize.Y - 14f;
        Rect2 desktopFloor = new(_usableLocalTopLeft.X, floorY, _usableLocalSize.X, 4f);
        _routePlanner = new TextSurfaceRoutePlanner(_textSurfaces, desktopFloor);
        _routeStep = null;
        _routeReplanSeconds = 0f;
    }

    private void UpdateTextLocomotion(float delta, Vector2 target, bool targetAvailable, float horizontalDelta)
    {
        float floorY = _usableLocalTopLeft.Y + _usableLocalSize.Y - 14f;
        float previousFeet = _cat.Position.Y + _cat.Size.Y;
        float catCenterX = _cat.Position.X + _cat.Size.X * 0.5f;

        if (_catClimbing)
        {
            float climbedY = Mathf.MoveToward(_cat.Position.Y, _catClimbDestinationY, 115f * delta);
            _cat.Position = new Vector2(_cat.Position.X, climbedY);
            _catVerticalVelocity = 0f;
            _cat.MotionState = ActorMotionState.Crawl;
            if (Mathf.Abs(climbedY - _catClimbDestinationY) <= 1f)
            {
                _cat.Position = new Vector2(_cat.Position.X, _catClimbDestinationY);
                _catClimbing = false;
                _catGrounded = true;
            }
            return;
        }

        Rect2? support = FindSupportAt(catCenterX, previousFeet, 7f);
        bool onDesktopFloor = Mathf.Abs(previousFeet - floorY) <= 8f;
        if (onDesktopFloor && _catVerticalVelocity >= 0f)
            _catGrounded = true;
        else if (support is not null && _catVerticalVelocity >= 0f)
            _catGrounded = true;
        else if (_catGrounded)
            _catGrounded = false;

        bool laserTarget = _cat.AmbientTarget is AmbientTargetMode.LaserPointer or AmbientTargetMode.AutonomousLaser;
        float targetRise = previousFeet - target.Y;
        bool acceptsVerticalIntent = laserTarget || targetRise <= 220f;
        if (_catGrounded && targetAvailable && acceptsVerticalIntent && target.Y < previousFeet - 28f)
        {
            Rect2? climbStep = FindNextSurfaceAbove(catCenterX, previousFeet, 48f);
            if (climbStep is not null && target.Y <= climbStep.Value.Position.Y + 12f)
            {
                _catClimbDestinationY = climbStep.Value.Position.Y - _cat.Size.Y;
                _catClimbing = true;
                _catVerticalVelocity = 0f;
                _catGrounded = false;
                _cat.MotionState = ActorMotionState.Crawl;
                return;
            }

            Rect2? jumpTarget = FindReachableSurface(target, previousFeet);
            if (jumpTarget is not null)
            {
                _catVerticalVelocity = -600f;
                _catGrounded = false;
                _cat.MotionState = ActorMotionState.JumpUp;
            }
        }

        if (_catGrounded)
        {
            float supportY = support?.Position.Y ?? floorY;
            _cat.Position = new Vector2(_cat.Position.X, supportY - _cat.Size.Y);

            return;
        }

        _catVerticalVelocity += 980f * delta;
        float nextY = _cat.Position.Y + _catVerticalVelocity * delta;
        float nextFeet = nextY + _cat.Size.Y;
        if (_catVerticalVelocity >= 0f)
        {
            Rect2? landing = FindCrossedSupport(catCenterX, previousFeet, nextFeet);
            if (landing is not null)
            {
                nextY = landing.Value.Position.Y - _cat.Size.Y;
                _catVerticalVelocity = 0f;
                _catGrounded = true;
            }
            else if (nextFeet >= floorY)
            {
                nextY = floorY - _cat.Size.Y;
                _catVerticalVelocity = 0f;
                _catGrounded = true;
            }
        }

        _cat.Position = new Vector2(_cat.Position.X, nextY);
        if (!_catGrounded)
            _cat.MotionState = _catVerticalVelocity < 0f ? ActorMotionState.JumpUp : ActorMotionState.Fall;
        else
            _cat.MotionState = Mathf.Abs(horizontalDelta) > 54f ? ActorMotionState.Run : ActorMotionState.Idle;
    }

    private Rect2? FindSupportAt(float x, float feetY, float tolerance)
    {
        if (!_cat.TextAware)
            return null;
        foreach (Rect2 surface in _textSurfaces)
        {
            if (x >= surface.Position.X - 5f
                && x <= surface.End.X + 5f
                && Mathf.Abs(feetY - surface.Position.Y) <= tolerance)
                return surface;
        }
        return null;
    }

    private Rect2? FindCrossedSupport(float x, float previousFeet, float nextFeet)
    {
        if (!_cat.TextAware)
            return null;
        return _textSurfaces
            .Where(surface => x >= surface.Position.X - 5f
                && x <= surface.End.X + 5f
                && previousFeet <= surface.Position.Y + 3f
                && nextFeet >= surface.Position.Y)
            .OrderBy(surface => surface.Position.Y)
            .Cast<Rect2?>()
            .FirstOrDefault();
    }

    private Rect2? FindNextSurfaceAbove(float x, float feetY, float maximumStep)
    {
        if (!_cat.TextAware)
            return null;
        return _textSurfaces
            .Where(surface => x >= surface.Position.X - 8f
                && x <= surface.End.X + 8f
                && surface.Position.Y < feetY - 4f
                && feetY - surface.Position.Y <= maximumStep)
            .OrderByDescending(surface => surface.Position.Y)
            .Cast<Rect2?>()
            .FirstOrDefault();
    }

    private Rect2? FindReachableSurface(Vector2 target, float feetY)
    {
        if (!_cat.TextAware)
            return null;
        float catCenterX = _cat.Position.X + _cat.Size.X * 0.5f;
        return _textSurfaces
            .Where(surface => surface.Position.Y < feetY - 18f
                && feetY - surface.Position.Y <= 180f
                && HorizontalDistance(surface, catCenterX) <= 300f)
            .OrderBy(surface => Mathf.Abs(surface.Position.Y - target.Y) + HorizontalDistance(surface, target.X) * 0.4f)
            .Cast<Rect2?>()
            .FirstOrDefault();
    }

    private static float HorizontalDistance(Rect2 surface, float x)
    {
        if (x < surface.Position.X)
            return surface.Position.X - x;
        if (x > surface.End.X)
            return x - surface.End.X;
        return 0f;
    }

    private Vector2 ChooseAutonomousLaserDestination()
    {
        if (_cat.TextAware && _textSurfaces.Length > 0)
        {
            Rect2[] usableLines = _textSurfaces
                .Where(surface => surface.Size.X >= 10f
                    && surface.Position.Y >= _usableLocalTopLeft.Y + 12f
                    && surface.Position.Y <= _usableLocalTopLeft.Y + _usableLocalSize.Y - 12f)
                .ToArray();
            if (usableLines.Length > 0)
            {
                Rect2 line = usableLines[_random.RandiRange(0, usableLines.Length - 1)];
                float inset = Mathf.Min(18f, line.Size.X * 0.2f);
                float minimumX = line.Position.X + inset;
                float maximumX = Mathf.Max(minimumX, line.End.X - inset);
                return new Vector2(
                    _random.RandfRange(minimumX, maximumX),
                    line.Position.Y - 8f);
            }
        }

        float margin = 42f;
        return new Vector2(
            _random.RandfRange(_usableLocalTopLeft.X + margin, _usableLocalTopLeft.X + _usableLocalSize.X - margin),
            _random.RandfRange(_usableLocalTopLeft.Y + _usableLocalSize.Y * 0.45f, _usableLocalTopLeft.Y + _usableLocalSize.Y - margin));
    }
}
