using Godot;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Dack;

public partial class BrickbatOverlay : Control
{
    private readonly List<BrickbatTarget> _bricks = [];
    private readonly List<Vector2> _ballPositions = [];
    private readonly List<Vector2> _ballVelocities = [];
    private readonly List<float> _ballCurveSeconds = [];
    private readonly List<float> _ballCurveRates = [];
    private readonly PsychedelicEffects _effects = new();
    private readonly List<string> _recentDestroyedWords = [];
    private BrickbatHudView _hud = null!;
    private Rect2 _paddle;
    private Rect2 _laserBeam;
    private bool _initialized;
    private bool _roundEnded;
    private int _score;
    private int _hits;
    private int _bonusEvery = 18;
    private int _reserveBalls;
    private int _laserStrength;
    private double _laserFlashSeconds;
    private double _laserDelaySeconds = -1;
    private double _multiballCooldownSeconds;
    private double _debrisSweepSeconds;
    private double _deadlineExtensionSeconds;
    private double _wideMarginsSeconds;
    private int _curvedReturnsRemaining;
    private string? _destructionTranscriptPath;
    private int _destructionSequence;
    private DateTime _roundStartedUtc;
    private readonly RandomNumberGenerator _random = new();
    private TextCollisionMode _textCollisionMode = TextCollisionMode.Bounce;

    public PlayfieldSurface Playfield { get; set; } = null!;
    public IReadOnlyList<ActorView> Actors { get; set; } = Array.Empty<ActorView>();
    public bool Paused { get; set; } = true;
    public bool SidePaddle { get; set; }
    public TextObjectGranularity BrickGranularity => TextObjectGranularity.Word;
    public TextCollisionMode TextCollisionMode
    {
        get => _textCollisionMode;
        set
        {
            _textCollisionMode = value;
            RefreshHud();
        }
    }
    public bool OnomatopoeiaEnabled
    {
        get => _effects.OnomatopoeiaEnabled;
        set => _effects.OnomatopoeiaEnabled = value;
    }
    public event Action<string>? SoundRequested;
    public bool HudEditable
    {
        get => _hud?.HudEditable ?? false;
        set
        {
            if (_hud is not null)
                _hud.HudEditable = value;
            RefreshHud();
        }
    }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        _random.Randomize();
        PackedScene hudScene = GD.Load<PackedScene>("res://BrickbatHud.tscn");
        _hud = hudScene.Instantiate<BrickbatHudView>();
        AddChild(_hud);
        RefreshHud();
        Resized += () =>
        {
            QueueRedraw();
            RefreshHud();
        };
    }

    public override void _Process(double delta)
    {
        if (!Visible || Playfield is null || Paused)
            return;

        if (!_initialized)
            ResetGame();

        UpdatePaddle();
        QueueNearbyOcrTargets();
        UpdateBall((float)delta);
        UpdateEffects((float)delta);
        RefreshHud();
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (!Visible)
            return;

        DrawDeadZoneCover();
        DrawRect(_paddle, new Color("#202A34"), true);
        DrawRect(_paddle, new Color("#F7F5EF"), false, 2f);
        DrawSemanticTargets();
        DrawDeadlineGate();

        if (_laserFlashSeconds > 0 && Playfield is not null)
        {
            Color beamColor = new("#FF2BD6", 0.15f + 0.23f * Mathf.Sin((float)_laserFlashSeconds * 42f) * Mathf.Sin((float)_laserFlashSeconds * 42f));
            DrawRect(_laserBeam.Grow(7f), new Color("#5CB8FF", 0.09f), true);
            DrawRect(_laserBeam.Grow(3f), beamColor, true);
            DrawRect(_laserBeam, new Color("#FFF0A8", 0.46f), true);
        }

        _effects.Draw(this);

        foreach (Vector2 ballPosition in _ballPositions)
            DrawBall(ballPosition);

    }

    private void DrawBall(Vector2 ballPosition)
    {
        if (_effects.HasActiveEffects)
        {
            DrawCircle(ballPosition, 10f, new Color("#101820", 0.88f));
            DrawCircle(ballPosition, 7f, new Color("#F7F5EF", 0.96f));
            DrawCircle(ballPosition + new Vector2(Mathf.Sin((float)Time.GetTicksMsec() * 0.024f), 0), 3f, new Color("#FF2BD6", 0.82f));
            DrawCircle(ballPosition, 10f, new Color("#F7F5EF"), false, 1.4f);
            DrawCircle(ballPosition, 6f, new Color("#101820"), false, 1.2f);
            return;
        }

        DrawCircle(ballPosition, 6f, new Color("#F4C95D"));
        DrawCircle(ballPosition + new Vector2(Mathf.Sin((float)Time.GetTicksMsec() * 0.018f), 0), 2.5f, new Color("#FF5C35", 0.75f));
        DrawCircle(ballPosition, 6f, new Color("#202A34"), false, 1.5f);
    }

    public void ResetGame()
    {
        _bricks.Clear();
        _effects.Clear();
        Playfield?.ResetDocumentImage();
        _roundEnded = false;

        if (Playfield is not null)
        {
            Rect2 playBounds = Playfield.PlayBounds;
            UpdatePaddle();
            Rect2 paddleApron = GetPaddleApronRect(playBounds);
            PlayfieldAnalysisTarget[] textTargets = Playfield.GetTextObjectTargets(BrickGranularity);
            foreach (PlayfieldAnalysisTarget platform in textTargets)
            {
                if (platform.Bounds.Size.X >= 3f
                    && platform.Bounds.Position.Y > playBounds.Position.Y + 2f
                    && !platform.Bounds.Intersects(paddleApron, true))
                    _bricks.Add(new BrickbatTarget(
                        platform.Bounds,
                        BrickGranularity == TextObjectGranularity.Word,
                        null,
                        null,
                        BrickGranularity == TextObjectGranularity.Word ? "word" : "letter",
                        platform.RegionId));
            }

            foreach (PlayfieldAnalysisTarget anchor in Playfield.GetDestructibleObjectTargets())
            {
                if (anchor.Bounds.Position.Y > playBounds.Position.Y + 2f
                    && !anchor.Bounds.Intersects(paddleApron, true)
                    && !OverlapsAcceptedText(anchor.Bounds, textTargets))
                    _bricks.Add(new BrickbatTarget(anchor.Bounds, false, null, null, "object", anchor.RegionId));
            }

            foreach (ActorView actor in Actors)
            {
                if (actor.IsPlayable || !actor.Visible || actor.AnimationSet is null)
                    continue;

                Rect2 actorBounds = new(actor.Position, actor.Size);
                if (actorBounds.Size.X < 4f
                    || actorBounds.Size.Y < 4f
                    || !actorBounds.Intersects(playBounds, true)
                    || actorBounds.Intersects(paddleApron, true))
                    continue;

                _bricks.Add(new BrickbatTarget(actorBounds.Grow(-Mathf.Min(actorBounds.Size.X, actorBounds.Size.Y) * 0.12f), false, actor, actor.ActorName, "actor", null));
            }
            ClassifySemanticTargets();
        }

        Rect2 bounds = Playfield?.PlayBounds ?? new Rect2(Vector2.Zero, Size);
        _ballPositions.Clear();
        _ballVelocities.Clear();
        _ballCurveSeconds.Clear();
        _ballCurveRates.Clear();
        _reserveBalls = 3;
        LaunchReserveBall(bounds);

        _score = 0;
        _hits = 0;
        _recentDestroyedWords.Clear();
        BeginDestructionTranscript();
        _laserStrength = 0;
        _laserFlashSeconds = 0;
        _laserDelaySeconds = -1;
        _multiballCooldownSeconds = 0;
        _debrisSweepSeconds = 0;
        _deadlineExtensionSeconds = 0;
        _wideMarginsSeconds = 0;
        _curvedReturnsRemaining = 0;
        UpdatePaddle();
        _initialized = true;
        RefreshHud();
        QueueRedraw();
    }

    public void ResetHudPosition()
    {
        _hud?.ResetPosition();
    }

    private void UpdatePaddle()
    {
        Vector2 mouse = GetLocalMousePosition();
        Rect2 bounds = Playfield?.PlayBounds ?? new Rect2(Vector2.Zero, Size);
        if (SidePaddle)
        {
            float height = _wideMarginsSeconds > 0 ? 150f : 96f;
            float y = Mathf.Clamp(mouse.Y - height * 0.5f, bounds.Position.Y + 40f, Mathf.Max(bounds.Position.Y + 40f, bounds.End.Y - height - 12f));
            _paddle = new Rect2(bounds.End.X - 32f, y, 12f, height);
        }
        else
        {
            float width = _wideMarginsSeconds > 0 ? 186f : 120f;
            float x = Mathf.Clamp(mouse.X - width * 0.5f, bounds.Position.X + 12f, Mathf.Max(bounds.Position.X + 12f, bounds.End.X - width - 12f));
            _paddle = new Rect2(x, bounds.End.Y - 36f, width, 12f);
        }
    }

    private void UpdateBall(float delta)
    {
        if (_roundEnded)
            return;

        Rect2 bounds = Playfield?.PlayBounds ?? new Rect2(Vector2.Zero, Size);
        _debrisSweepSeconds += delta;
        bool sweepDebris = _debrisSweepSeconds >= 0.10;
        if (sweepDebris)
            _debrisSweepSeconds %= 0.10;
        for (int ballIndex = _ballPositions.Count - 1; ballIndex >= 0; ballIndex--)
        {
            Vector2 previousBallPosition = _ballPositions[ballIndex];
            Vector2 ballVelocity = _ballVelocities[ballIndex];
            if (_ballCurveSeconds[ballIndex] > 0f)
            {
                ballVelocity = ballVelocity.Rotated(_ballCurveRates[ballIndex] * delta);
                _ballCurveSeconds[ballIndex] = Mathf.Max(0f, _ballCurveSeconds[ballIndex] - delta);
            }
            Vector2 ballPosition = previousBallPosition + ballVelocity * delta;

            if (ballPosition.X <= bounds.Position.X + 5f)
            {
                ballPosition.X = bounds.Position.X + 5f;
                ballVelocity.X = Mathf.Abs(ballVelocity.X);
            }
            else if (!SidePaddle && ballPosition.X >= bounds.End.X - 5f)
            {
                ballPosition.X = bounds.End.X - 5f;
                ballVelocity.X = -Mathf.Abs(ballVelocity.X);
            }

            if (SidePaddle && ballPosition.Y >= bounds.End.Y - 5f)
            {
                ballPosition.Y = bounds.End.Y - 5f;
                ballVelocity.Y = -Mathf.Abs(ballVelocity.Y);
            }

            if (_deadlineExtensionSeconds > 0)
            {
                if (SidePaddle && ballPosition.X >= bounds.End.X - 5f)
                {
                    ballPosition.X = bounds.End.X - 5f;
                    ballVelocity.X = -Mathf.Abs(ballVelocity.X);
                    _effects.PaddleSpark(ballPosition);
                }
                else if (!SidePaddle && ballPosition.Y >= bounds.End.Y - 5f)
                {
                    ballPosition.Y = bounds.End.Y - 5f;
                    ballVelocity.Y = -Mathf.Abs(ballVelocity.Y);
                    _effects.PaddleSpark(ballPosition);
                }
            }

            if (ballPosition.Y <= bounds.Position.Y + 5f)
            {
                ballPosition.Y = bounds.Position.Y + 5f;
                ballVelocity.Y = Mathf.Abs(ballVelocity.Y);
            }

            if ((SidePaddle && ballPosition.X > bounds.End.X + 24f) || (!SidePaddle && ballPosition.Y > bounds.End.Y + 24f))
            {
                RemoveBall(ballIndex);
                continue;
            }

            Rect2 ball = new(ballPosition - new Vector2(5, 5), new Vector2(10, 10));
            if (ball.Intersects(_paddle, true))
            {
                BounceFromPaddle(ref ballPosition, ref ballVelocity);
                ArmCurvedReturn(ballIndex, ballVelocity);
                _effects.PaddleSpark(ballPosition);
                RequestSound("brickbat-paddle");
                ApplyBallSpeedTiers();
            }

            int hitTargetIndex = FindBestBallTarget(ball);
            if (hitTargetIndex >= 0)
            {
                if (TextCollisionMode == TextCollisionMode.Bounce)
                    BounceFrom(_bricks[hitTargetIndex].Bounds, ref ballPosition, ref ballVelocity);

                HitBrick(hitTargetIndex, ballPosition);
            }

            if (sweepDebris)
            {
                Rect2 previousBall = new(previousBallPosition - new Vector2(8f, 8f), new Vector2(16f, 16f));
                Rect2 currentBall = new(ballPosition - new Vector2(8f, 8f), new Vector2(16f, 16f));
                Playfield?.SweepDocumentDebris(previousBall.Merge(currentBall).Grow(3f));
            }

            _ballPositions[ballIndex] = ballPosition;
            _ballVelocities[ballIndex] = ballVelocity;
        }

        if (!_roundEnded && _ballPositions.Count == 0)
        {
            if (_reserveBalls > 0)
                LaunchReserveBall(bounds);
            else
                EndRound("OUT OF COPY", new Color("#FF5C35"));
        }

        if (!_roundEnded && _bricks.Count == 0)
            EndRound("PAGE CLEARED", new Color("#5CB8A7"));
    }

    private void BounceFromPaddle(ref Vector2 ballPosition, ref Vector2 ballVelocity)
    {
        float speed = Mathf.Max(ballVelocity.Length() * 1.025f, 385f);
        if (SidePaddle)
        {
            float relative = Mathf.Clamp((ballPosition.Y - _paddle.GetCenter().Y) / (_paddle.Size.Y * 0.5f), -1f, 1f);
            ballPosition.X = _paddle.Position.X - 6f;
            ballVelocity = new Vector2(-1f, relative * 1.15f).Normalized() * Mathf.Min(speed, 560f);
        }
        else
        {
            float relative = Mathf.Clamp((ballPosition.X - _paddle.GetCenter().X) / (_paddle.Size.X * 0.5f), -1f, 1f);
            ballPosition.Y = _paddle.Position.Y - 6f;
            ballVelocity = new Vector2(relative * 1.15f, -1f).Normalized() * Mathf.Min(speed, 560f);
        }
    }

    private void BounceFrom(Rect2 target, ref Vector2 ballPosition, ref Vector2 ballVelocity)
    {
        Vector2 targetCenter = target.GetCenter();
        Vector2 delta = ballPosition - targetCenter;

        if (Mathf.Abs(delta.X / Mathf.Max(target.Size.X, 1f)) > Mathf.Abs(delta.Y / Mathf.Max(target.Size.Y, 1f)))
            ballVelocity.X = delta.X >= 0 ? Mathf.Abs(ballVelocity.X) : -Mathf.Abs(ballVelocity.X);
        else
            ballVelocity.Y = delta.Y >= 0 ? Mathf.Abs(ballVelocity.Y) : -Mathf.Abs(ballVelocity.Y);

        ballVelocity = ballVelocity.Normalized() * Mathf.Min(ballVelocity.Length() * 1.015f, 420f);
    }

    private void HitBrick(int brickIndex, Vector2 hitPosition)
    {
        BrickbatTarget brick = _bricks[brickIndex];
        string? label = TryGetTargetLabel(brick);
        RemoveBrickAt(brickIndex);

        bool actorTarget = brick.Actor is not null;
        int points = actorTarget ? 100 : BrickGranularity == TextObjectGranularity.Word ? 50 : 10;
        _score += points;
        _hits++;
        _effects.TextHit(hitPosition, points, actorTarget || BrickGranularity == TextObjectGranularity.Word, label);
        if (actorTarget)
            _effects.ComicImpact(hitPosition, RandomBrickbatImpactWord(), 1.55f);

        RememberDestroyedWord(label);
        RequestSound(actorTarget
            ? "brickbat-enemy-defeat"
            : BrickGranularity == TextObjectGranularity.Word
                ? "brickbat-word-break"
                : "brickbat-text-hit");

        bool semanticBonus = TriggerSemanticPowerup(brick.Powerup, hitPosition);
        if (!semanticBonus && _hits % _bonusEvery == 0)
            TriggerBonus(hitPosition);
    }

    private string RandomBrickbatImpactWord()
    {
        return OnomatopoeiaVocabulary.Pick("brickbat", _random.RandiRange(0, 1_000_000));
    }

    private void TriggerBonus(Vector2 position)
    {
        bool wantsMultiball = (_hits / _bonusEvery) % 2 == 1;
        if (wantsMultiball && SpawnMultiball())
        {
            _effects.Multiball(position);
            RequestSound("power-up");
            _multiballCooldownSeconds = 30;
        }
        else
        {
            ArmLaser(position);
            RequestSound("power-up");
        }
    }

    private void ClassifySemanticTargets()
    {
        for (int i = 0; i < _bricks.Count; i++)
        {
            BrickbatTarget target = _bricks[i];
            BrickbatSemanticPowerup powerup = BrickbatSemanticPowerups.Resolve(TryGetTargetLabel(target));
            if (powerup.Kind != BrickbatPowerupKind.None)
                _bricks[i] = target with { Powerup = powerup };
        }
    }

    private bool TriggerSemanticPowerup(BrickbatSemanticPowerup powerup, Vector2 position)
    {
        if (powerup.Kind == BrickbatPowerupKind.None)
            return false;

        switch (powerup.Kind)
        {
            case BrickbatPowerupKind.Duplicate:
                if (SpawnMultiball())
                {
                    _multiballCooldownSeconds = 30;
                    _effects.Multiball(position);
                }
                else
                {
                    ArmLaser(position);
                }
                break;
            case BrickbatPowerupKind.Redact:
                ArmLaser(position);
                break;
            case BrickbatPowerupKind.DeadlineExtension:
                _deadlineExtensionSeconds = Math.Max(_deadlineExtensionSeconds, 12d);
                break;
            case BrickbatPowerupKind.ReturnArc:
                _curvedReturnsRemaining = Math.Max(_curvedReturnsRemaining, 6);
                break;
            case BrickbatPowerupKind.WideMargins:
                _wideMarginsSeconds = Math.Max(_wideMarginsSeconds, 15d);
                UpdatePaddle();
                break;
        }

        Color color = PowerupColor(powerup.Kind);
        _effects.NeonText(powerup.DisplayName, position + new Vector2(0, -18f), color, 1.4f, 1.6f);
        _effects.ImpactBurst(position, color, 1.5f);
        RequestSound("power-up");
        return true;
    }

    private void ArmCurvedReturn(int ballIndex, Vector2 velocity)
    {
        if (_curvedReturnsRemaining <= 0
            || ballIndex < 0
            || ballIndex >= _ballCurveSeconds.Count)
            return;

        float tangent = SidePaddle ? velocity.Y : velocity.X;
        _ballCurveSeconds[ballIndex] = 0.95f;
        _ballCurveRates[ballIndex] = tangent >= 0f ? 0.82f : -0.82f;
        _curvedReturnsRemaining--;
        _effects.NeonText("CURVED RETURN", _paddle.GetCenter(), PowerupColor(BrickbatPowerupKind.ReturnArc), 1.05f, 0.9f);
    }

    private void DrawSemanticTargets()
    {
        foreach (BrickbatTarget target in _bricks)
        {
            if (target.Powerup.Kind == BrickbatPowerupKind.None)
                continue;
            Color color = PowerupColor(target.Powerup.Kind);
            DrawRect(target.Bounds.Grow(2f), new Color(color, 0.13f), true);
            DrawRect(target.Bounds.Grow(2f), new Color(color, 0.78f), false, 1.5f);
        }
    }

    private void DrawDeadlineGate()
    {
        if (_deadlineExtensionSeconds <= 0 || Playfield is null)
            return;
        Rect2 bounds = Playfield.PlayBounds;
        Color glow = PowerupColor(BrickbatPowerupKind.DeadlineExtension);
        if (SidePaddle)
        {
            float x = bounds.End.X - 5f;
            DrawLine(new Vector2(x, bounds.Position.Y), new Vector2(x, bounds.End.Y), new Color(glow, 0.26f), 11f);
            DrawLine(new Vector2(x, bounds.Position.Y), new Vector2(x, bounds.End.Y), new Color(glow, 0.92f), 2f);
        }
        else
        {
            float y = bounds.End.Y - 5f;
            DrawLine(new Vector2(bounds.Position.X, y), new Vector2(bounds.End.X, y), new Color(glow, 0.26f), 11f);
            DrawLine(new Vector2(bounds.Position.X, y), new Vector2(bounds.End.X, y), new Color(glow, 0.92f), 2f);
        }
    }

    private static Color PowerupColor(BrickbatPowerupKind kind) => kind switch
    {
        BrickbatPowerupKind.Duplicate => new Color("#5CB8FF"),
        BrickbatPowerupKind.Redact => new Color("#FF2BD6"),
        BrickbatPowerupKind.DeadlineExtension => new Color("#F4C95D"),
        BrickbatPowerupKind.ReturnArc => new Color("#9D7BFF"),
        BrickbatPowerupKind.WideMargins => new Color("#5CB8A7"),
        _ => Colors.White
    };

    private void ArmLaser(Vector2 position)
    {
        _laserDelaySeconds = _random.RandfRange(0.45f, 1.25f);
        _laserStrength = _random.RandiRange(1, 10);
        _effects.LaserArmed(position, _laserStrength);
    }

    private bool SpawnMultiball()
    {
        if (_ballPositions.Count == 0 || _ballPositions.Count >= 3)
            return false;

        if (_multiballCooldownSeconds > 0)
            return false;

        int existing = _ballPositions.Count;
        for (int i = 0; i < existing && _ballPositions.Count < 3; i++)
        {
            Vector2 velocity = _ballVelocities[i].Rotated(i % 2 == 0 ? 0.35f : -0.35f);
            _ballPositions.Add(_ballPositions[i] + new Vector2(8f, -8f));
            _ballVelocities.Add(velocity);
            _ballCurveSeconds.Add(0f);
            _ballCurveRates.Add(0f);
        }

        ApplyBallSpeedTiers();
        return _ballPositions.Count > existing;
    }

    private void RemoveBall(int index)
    {
        _ballPositions.RemoveAt(index);
        _ballVelocities.RemoveAt(index);
        _ballCurveSeconds.RemoveAt(index);
        _ballCurveRates.RemoveAt(index);
        RequestSound("brickbat-ball-lost");
    }

    private void UpdateEffects(float delta)
    {
        _laserFlashSeconds = Mathf.Max(0, _laserFlashSeconds - delta);
        _multiballCooldownSeconds = Mathf.Max(0, _multiballCooldownSeconds - delta);
        _deadlineExtensionSeconds = Mathf.Max(0, _deadlineExtensionSeconds - delta);
        _wideMarginsSeconds = Mathf.Max(0, _wideMarginsSeconds - delta);
        if (_laserDelaySeconds > 0)
        {
            _laserDelaySeconds -= delta;
            if (_laserDelaySeconds <= 0)
                FireLaser();
        }

        _effects.Update(delta);
    }

    private void RefreshHud()
    {
        if (_hud is null)
            return;

        Rect2 bounds = Playfield?.PlayBounds ?? new Rect2(Vector2.Zero, Size);
        Rect2? whitespace = Playfield?.FindWhitespaceRect(HudSize);
        Vector2 suggestedPosition = whitespace?.Position ?? GetHudRect(bounds).Position;
        string ocrStatus = _recentDestroyedWords.Count >= 10
            ? "WORD CACHE READY"
            : Playfield?.Ocr.StatusText ?? "OCR OFF";
        string activePowerup = ActivePowerupStatus();
        if (!string.IsNullOrEmpty(activePowerup))
            ocrStatus = activePowerup;
        _hud.ApplyTelemetry(new BrickbatHudTelemetry(
            _score,
            _hits,
            _bricks.Count,
            _reserveBalls,
            _ballPositions.Count,
            Mathf.CeilToInt((float)_multiballCooldownSeconds),
            BrickGranularity,
            TextCollisionMode,
            ocrStatus,
            string.Join("\u001f", WordsInReadingOrder()),
            bounds,
            suggestedPosition,
            Visible));
    }

    private string[] WordsInReadingOrder()
    {
        string[] words = new string[_recentDestroyedWords.Count];
        for (int i = 0; i < _recentDestroyedWords.Count; i++)
            words[i] = _recentDestroyedWords[_recentDestroyedWords.Count - 1 - i];
        return words;
    }

    private void DrawDeadZoneCover()
    {
        if (Playfield is null)
            return;

        Rect2 bounds = Playfield.PlayBounds;
        Rect2 cover = GetPaddleApronRect(bounds);
        if (cover.Size.Y <= 0)
            return;

        // Keep the source document visibly present beneath the protected loss
        // lane. The region remains non-playable; translucency is presentation,
        // not a return of targets near or behind the paddle.
        DrawRect(cover, new Color("#202A34", 0.58f), true);
        if (SidePaddle)
        {
            DrawLine(new Vector2(cover.Position.X, cover.Position.Y), new Vector2(cover.Position.X, cover.End.Y), new Color("#8A97A5", 0.52f), 2f);
            for (float y = cover.Position.Y - cover.Size.X; y < cover.End.Y; y += 18f)
                DrawLine(new Vector2(cover.Position.X, y), new Vector2(cover.End.X, y + cover.Size.X), new Color("#52606D", 0.20f), 1f);
            return;
        }

        DrawLine(new Vector2(cover.Position.X, cover.Position.Y), new Vector2(cover.End.X, cover.Position.Y), new Color("#8A97A5", 0.52f), 2f);
        for (float x = cover.Position.X - cover.Size.Y; x < cover.End.X; x += 18f)
            DrawLine(new Vector2(x, cover.Position.Y), new Vector2(x + cover.Size.Y, cover.End.Y), new Color("#52606D", 0.20f), 1f);
    }

    private Rect2 GetPaddleApronRect(Rect2 bounds)
    {
        // Reserve roughly the nearest tenth of the page so document fragments can
        // never masquerade as targets in the paddle's operating/loss region.
        if (SidePaddle)
        {
            float width = Mathf.Clamp(bounds.Size.X * 0.09f, 64f, 104f);
            return new Rect2(bounds.End.X - width, bounds.Position.Y, width, bounds.Size.Y);
        }

        float height = Mathf.Clamp(bounds.Size.Y * 0.09f, 72f, 108f);
        return new Rect2(bounds.Position.X, bounds.End.Y - height, bounds.Size.X, height);
    }

    private int FindBestBallTarget(Rect2 ball)
    {
        int bestIndex = -1;
        int bestPriority = int.MaxValue;
        float bestArea = float.PositiveInfinity;
        string preferredTextKind = BrickGranularity == TextObjectGranularity.Word ? "word" : "letter";

        if (Playfield is not null)
        {
            for (int i = _bricks.Count - 1; i >= 0; i--)
            {
                if (_bricks[i].Actor is null
                    && (_bricks[i].RegionId is string regionId
                        ? !Playfield.IsAnalysisRegionActive(regionId)
                        : !Playfield.IsTextRegionStillActive(_bricks[i].Bounds)))
                    _bricks.RemoveAt(i);
            }
        }

        for (int i = _bricks.Count - 1; i >= 0; i--)
        {
            BrickbatTarget target = _bricks[i];
            if (!ball.Intersects(target.Bounds, true))
                continue;

            int priority = target.Actor is not null
                ? 0
                : target.Kind == preferredTextKind
                    ? 1
                    : 2;
            float area = Mathf.Max(1f, target.Bounds.Size.X * target.Bounds.Size.Y);
            if (priority > bestPriority || (priority == bestPriority && area >= bestArea))
                continue;

            bestIndex = i;
            bestPriority = priority;
            bestArea = area;
        }

        return bestIndex;
    }

    private static bool OverlapsAcceptedText(Rect2 objectBounds, IReadOnlyList<PlayfieldAnalysisTarget> textTargets)
    {
        float objectArea = Mathf.Max(1f, objectBounds.Size.X * objectBounds.Size.Y);
        float coveredArea = 0f;
        foreach (PlayfieldAnalysisTarget textTarget in textTargets)
        {
            Rect2 overlap = objectBounds.Intersection(textTarget.Bounds);
            if (overlap.Size.X <= 0f || overlap.Size.Y <= 0f)
                continue;

            coveredArea += overlap.Size.X * overlap.Size.Y;
            if (objectBounds.HasPoint(textTarget.Bounds.GetCenter()) && coveredArea / objectArea >= 0.035f)
                return true;
        }
        return coveredArea / objectArea >= 0.08f;
    }

    private void RemoveBrickAt(int brickIndex)
    {
        if (brickIndex < 0 || brickIndex >= _bricks.Count)
            return;

        RemoveTargetFromPlayfield(_bricks[brickIndex]);
        _bricks.RemoveAt(brickIndex);
    }

    private void RemoveTargetFromPlayfield(BrickbatTarget target, string cause = "impact")
    {
        AppendDestructionTranscript(target, cause);
        if (target.Actor is not null)
        {
            target.Actor.Visible = false;
            return;
        }

        if (target.RegionId is string regionId)
            Playfield?.EraseAnalysisRegion(regionId, target.Bounds);
        else
            Playfield?.EraseDocumentText(target.Bounds);
    }

    private void BeginDestructionTranscript()
    {
        _destructionSequence = 0;
        _roundStartedUtc = DateTime.UtcNow;
        _destructionTranscriptPath = null;

        try
        {
            string projectRoot = ProjectSettings.GlobalizePath("res://");
            string directory = Path.GetFullPath(Path.Combine(projectRoot, "snapshots"));
            Directory.CreateDirectory(directory);
            _destructionTranscriptPath = Path.Combine(directory, "brickbat-destruction-latest.txt");

            StringBuilder header = new();
            header.AppendLine("DACK BRICKBAT DESTRUCTION TRANSCRIPT");
            header.AppendLine($"Started UTC: {_roundStartedUtc:O}");
            header.AppendLine($"Snapshot ID: {Playfield?.SnapshotId ?? string.Empty}");
            header.AppendLine($"Granularity: {BrickGranularity}");
            header.AppendLine($"Text collision: {TextCollisionMode}");
            header.AppendLine();
            header.AppendLine("SEQ\tSECONDS\tCAUSE\tTARGET\tLABEL_SOURCE\tLABEL\tX\tY\tWIDTH\tHEIGHT");
            File.WriteAllText(_destructionTranscriptPath, header.ToString(), Encoding.UTF8);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Brickbat destruction transcript could not be created: {exception.Message}");
            _destructionTranscriptPath = null;
        }
    }

    private void AppendDestructionTranscript(BrickbatTarget target, string cause)
    {
        if (string.IsNullOrWhiteSpace(_destructionTranscriptPath))
            return;

        TargetLabelResolution resolution = ResolveTargetLabel(target);
        string label = SanitizeTranscriptField(resolution.Label ?? "[UNREAD]");
        Rect2 bounds = target.Bounds;
        double elapsedSeconds = Math.Max(0d, (DateTime.UtcNow - _roundStartedUtc).TotalSeconds);
        string line = string.Join('\t',
            (++_destructionSequence).ToString(CultureInfo.InvariantCulture),
            elapsedSeconds.ToString("0.000", CultureInfo.InvariantCulture),
            SanitizeTranscriptField(cause),
            target.Kind,
            resolution.Source,
            label,
            bounds.Position.X.ToString("0.0", CultureInfo.InvariantCulture),
            bounds.Position.Y.ToString("0.0", CultureInfo.InvariantCulture),
            bounds.Size.X.ToString("0.0", CultureInfo.InvariantCulture),
            bounds.Size.Y.ToString("0.0", CultureInfo.InvariantCulture));

        try
        {
            File.AppendAllText(_destructionTranscriptPath, line + System.Environment.NewLine, Encoding.UTF8);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Brickbat destruction transcript stopped: {exception.Message}");
            _destructionTranscriptPath = null;
        }
    }

    private static string SanitizeTranscriptField(string value)
    {
        return value.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ').Trim();
    }

    private void LaunchReserveBall(Rect2 bounds)
    {
        if (_reserveBalls <= 0)
            return;

        float spread = _random.RandfRange(-0.2f, 0.2f);
        if (SidePaddle)
        {
            _ballPositions.Add(new Vector2(bounds.End.X - _random.RandfRange(72f, 142f), _random.RandfRange(bounds.Position.Y + 90f, bounds.End.Y - 130f)));
            _ballVelocities.Add(new Vector2(-1f, spread).Normalized() * 385f);
        }
        else
        {
            _ballPositions.Add(new Vector2(_random.RandfRange(bounds.Position.X + 90f, bounds.End.X - 90f), bounds.End.Y - _random.RandfRange(86f, 148f)));
            _ballVelocities.Add(new Vector2(spread, -1f).Normalized() * 385f);
        }
        _ballCurveSeconds.Add(0f);
        _ballCurveRates.Add(0f);

        _reserveBalls--;
        ApplyBallSpeedTiers();
    }

    private void ApplyBallSpeedTiers()
    {
        float targetSpeed = _ballPositions.Count switch
        {
            >= 3 => 520f,
            2 => 455f,
            _ => 385f
        };

        for (int i = 0; i < _ballVelocities.Count; i++)
        {
            if (_ballVelocities[i].LengthSquared() <= 0.01f)
                continue;

            _ballVelocities[i] = _ballVelocities[i].Normalized() * targetSpeed;
        }
    }

    private void QueueNearbyOcrTargets()
    {
        // The rolling poem is Brickbat's only speculative OCR consumer today.
        // Once its semantic window is full, stop background recognition; exact
        // cached labels continue to resolve at impact with no additional work.
        if (Playfield is null
            || !Playfield.BackgroundOcrEnabled
            || _bricks.Count == 0
            || _recentDestroyedWords.Count >= 10)
            return;

        for (int queued = 0; queued < 2; queued++)
        {
            Rect2? bestWord = null;
            float bestScore = float.PositiveInfinity;
            foreach (Rect2 word in Playfield.GetTextObjectRegions(TextObjectGranularity.Word))
            {
                if (Playfield.Ocr.TryGetLabel(word, out _))
                    continue;

                float score = DistanceToPlayHotspots(word);
                if (score < bestScore)
                {
                    bestScore = score;
                    bestWord = word;
                }
            }

            if (bestWord is not Rect2 targetToQueue)
                return;

            if (Playfield.TryCreateOcrSample(targetToQueue, out Image? sample) && sample is not null)
                Playfield.Ocr.QueueRegion(targetToQueue, sample);
        }
    }

    private float DistanceToPlayHotspots(Rect2 region)
    {
        Vector2 center = region.GetCenter();
        float best = center.DistanceSquaredTo(_paddle.GetCenter()) * 0.55f;
        foreach (Vector2 ball in _ballPositions)
            best = Mathf.Min(best, center.DistanceSquaredTo(ball));

        return best;
    }

    private string? TryGetTargetLabel(BrickbatTarget target)
    {
        return ResolveTargetLabel(target).Label;
    }

    private TargetLabelResolution ResolveTargetLabel(BrickbatTarget target)
    {
        if (!string.IsNullOrWhiteSpace(target.Label))
            return new TargetLabelResolution(target.Label, "assigned");

        if (target.CanOcr && Playfield.Ocr.TryGetLabel(target.Bounds, out string label))
            return new TargetLabelResolution(label, "ocr-exact");

        // Stable word targets must never borrow another region's recognized
        // label. If lazy OCR has not completed for this exact rectangle, an
        // unread result is more truthful and avoids contaminating the poem.
        if (target.CanOcr && target.RegionId is not null)
            return new TargetLabelResolution(null, "unread");

        // A physical letter/glyph target must not borrow the label of an entire
        // nearby word. Character-aware OCR needs an explicit character mapping;
        // until then, unread is more truthful than mixing the two granularities.
        if (target.Kind == "letter")
            return new TargetLabelResolution(null, "unread");

        if (Playfield is null)
            return new TargetLabelResolution(null, "unread");

        Rect2 probe = target.Bounds.Grow(4f);
        foreach (Rect2 word in Playfield.GetTextObjectRegions(TextObjectGranularity.Word))
        {
            if (!word.Intersects(probe, true))
                continue;

            if (Playfield.Ocr.TryGetLabel(word, out label))
                return new TargetLabelResolution(label, "ocr-nearby");

            if (Playfield.TryCreateOcrSample(word, out Image? sample) && sample is not null)
                Playfield.Ocr.QueueRegion(word, sample);
        }

        return new TargetLabelResolution(null, "unread");
    }

    private void RememberDestroyedWord(string? label)
    {
        if (string.IsNullOrWhiteSpace(label))
            return;

        // OCR may truthfully return several tokens when a provisional geometry
        // target still spans a phrase. Keep those boundaries in the poem rather
        // than welding the phrase into a synthetic word such as ANDGAME.
        foreach (string token in label.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            _recentDestroyedWords.Insert(0, token);
            while (_recentDestroyedWords.Count > 10)
                _recentDestroyedWords.RemoveAt(_recentDestroyedWords.Count - 1);
        }
    }

    private void FireLaser()
    {
        if (Playfield is null)
            return;

        RequestSound("brickbat-laser");
        _laserFlashSeconds = 0.45f;
        int strength = _laserStrength <= 0 ? _random.RandiRange(1, 10) : _laserStrength;
        Rect2 playBounds = Playfield.PlayBounds;
        Rect2 beam = CreateLaserBeam(playBounds, strength);
        _laserBeam = beam;

        int destroyed = 0;
        Rect2 hitBeam = beam.Grow(1.5f + strength * 1.5f);
        for (int i = _bricks.Count - 1; i >= 0; i--)
        {
            if (!_bricks[i].Bounds.Intersects(hitBeam, true))
                continue;

            BrickbatTarget target = _bricks[i];
            RememberDestroyedWord(TryGetTargetLabel(target));
            RemoveTargetFromPlayfield(target, "laser");
            _bricks.RemoveAt(i);
            destroyed++;
        }

        if (destroyed > 0)
        {
            int points = destroyed * (BrickGranularity == TextObjectGranularity.Word ? 50 : 10);
            _score += points;
            _hits += destroyed;
            _effects.LaserColumn(beam, _paddle.GetCenter() + new Vector2(0, -32), strength, destroyed, points);
        }
        else
        {
            _effects.LaserColumn(beam, _paddle.GetCenter() + new Vector2(0, -32), strength, destroyed, 0);
        }

        _laserStrength = 0;
        _laserDelaySeconds = -1;
    }

    private Rect2 CreateLaserBeam(Rect2 playBounds, int strength)
    {
        float percentage = Mathf.Clamp(strength / 10f, 0.1f, 1f);
        float thickness = 8f + strength * 3.5f;
        Vector2 paddleCenter = _paddle.GetCenter();

        if (SidePaddle)
        {
            float length = playBounds.Size.X * percentage;
            float y = SnapLaserYToTarget(paddleCenter.Y, _paddle.Position.X - length, _paddle.Position.X, strength);
            return new Rect2(_paddle.Position.X - length, y - thickness * 0.5f, length, thickness);
        }

        float height = playBounds.Size.Y * percentage;
        float x = SnapLaserXToTarget(paddleCenter.X, _paddle.Position.Y - height, _paddle.Position.Y, strength);
        return new Rect2(x - thickness * 0.5f, _paddle.Position.Y - height, thickness, height);
    }

    private float SnapLaserXToTarget(float fallbackX, float minY, float maxY, int strength)
    {
        float lockRange = 18f + strength * 10f;
        float bestScore = float.PositiveInfinity;
        float bestX = fallbackX;

        foreach (BrickbatTarget target in _bricks)
        {
            Vector2 center = target.Bounds.GetCenter();
            if (center.Y < minY || center.Y > maxY)
                continue;

            float lateral = Mathf.Abs(center.X - fallbackX);
            if (lateral > lockRange)
                continue;

            float distanceFromPaddle = Mathf.Abs(_paddle.Position.Y - center.Y);
            float score = lateral * 3f + distanceFromPaddle * 0.05f;
            if (score >= bestScore)
                continue;

            bestScore = score;
            bestX = center.X;
        }

        return bestX;
    }

    private float SnapLaserYToTarget(float fallbackY, float minX, float maxX, int strength)
    {
        float lockRange = 18f + strength * 10f;
        float bestScore = float.PositiveInfinity;
        float bestY = fallbackY;

        foreach (BrickbatTarget target in _bricks)
        {
            Vector2 center = target.Bounds.GetCenter();
            if (center.X < minX || center.X > maxX)
                continue;

            float lateral = Mathf.Abs(center.Y - fallbackY);
            if (lateral > lockRange)
                continue;

            float distanceFromPaddle = Mathf.Abs(_paddle.Position.X - center.X);
            float score = lateral * 3f + distanceFromPaddle * 0.05f;
            if (score >= bestScore)
                continue;

            bestScore = score;
            bestY = center.Y;
        }

        return bestY;
    }

    private void EndRound(string message, Color color)
    {
        _roundEnded = true;
        _effects.RoundBanner(Playfield.PlayBounds.GetCenter(), message, color);
    }

    private string ActivePowerupStatus()
    {
        if (_deadlineExtensionSeconds > 0)
            return $"DEADLINE +{Mathf.CeilToInt((float)_deadlineExtensionSeconds)}s";
        if (_curvedReturnsRemaining > 0)
            return $"CURVED RETURNS {_curvedReturnsRemaining}";
        if (_wideMarginsSeconds > 0)
            return $"WIDE MARGINS {Mathf.CeilToInt((float)_wideMarginsSeconds)}s";
        if (_laserDelaySeconds > 0)
            return $"REDACTION BEAM {_laserStrength}/10";
        return "";
    }

    private void RequestSound(string key)
    {
        SoundRequested?.Invoke(key);
    }

    private Rect2 GetHudRect(Rect2 bounds)
    {
        if (Size.X - bounds.End.X >= 150f)
            return new Rect2(bounds.End.X + 14f, bounds.Position.Y + 18f, 132f, 92f);

        if (Size.Y - bounds.End.Y >= 104f)
            return new Rect2(bounds.Position.X + 14f, bounds.End.Y + 10f, 150f, 86f);

        return new Rect2(bounds.End.X - 164f, bounds.Position.Y + 18f, 150f, 86f);
    }

    private static Vector2 HudSize => new(224, 218);

    private readonly record struct BrickbatTarget(
        Rect2 Bounds,
        bool CanOcr,
        ActorView? Actor,
        string? Label,
        string Kind,
        string? RegionId,
        BrickbatSemanticPowerup Powerup = default);
    private readonly record struct TargetLabelResolution(string? Label, string Source);
}
