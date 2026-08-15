using System;
using Godot;

namespace Dack;

public readonly record struct PlatformerPlayerRuntimeState(
    Vector2 Position,
    Vector2 Velocity,
    bool OnGround);

public readonly record struct PlatformerProgressState(
    int Score,
    int Lives,
    int Health,
    int MaxHealth,
    int Deaths,
    string Status,
    bool GoalReached);

public readonly record struct PlatformerRuntimeTimers(
    double ContactInvulnerabilitySeconds,
    double HazardArmDelaySeconds,
    double DeathPreviewSeconds,
    double ShootAnimationSeconds);

public readonly record struct PlatformerRuntimeSnapshot(
    long Revision,
    PlatformerPlayerRuntimeState Player,
    PlatformerProgressState Progress,
    PlatformerRuntimeTimers Timers);

public enum PlatformerDamageOutcome
{
    Ignored,
    Hurt,
    LifeLost
}

public readonly record struct PlatformerDamageResult(
    PlatformerDamageOutcome Outcome,
    int Damage,
    int Health,
    int Lives,
    string Status);

public enum PlatformerDeathPreviewResult
{
    None,
    Active,
    RespawnReady
}

/// <summary>
/// Authoritative, transient Platformer play state. Motion and timers are kept
/// outside document history and can change every simulation frame. Progress
/// changes publish compact snapshots for HUDs and other read-only projections.
/// </summary>
public sealed class PlatformerRuntimeSession
{
    private long _revision;
    private Vector2 _position;
    private Vector2 _velocity;
    private bool _onGround;
    private int _score;
    private int _lives = 3;
    private int _health = 3;
    private int _maxHealth = 3;
    private int _deaths;
    private string _status = "READY";
    private bool _goalReached;
    private double _contactInvulnerabilitySeconds;
    private double _hazardArmDelaySeconds;
    private double _deathPreviewSeconds;
    private double _shootAnimationSeconds;

    public long Revision => _revision;
    public event Action<PlatformerRuntimeSnapshot>? ProgressChanged;

    public Vector2 Position
    {
        get => _position;
        set => _position = value;
    }

    public Vector2 Velocity
    {
        get => _velocity;
        set => _velocity = value;
    }

    public bool OnGround
    {
        get => _onGround;
        set => _onGround = value;
    }

    public int Score
    {
        get => _score;
        set => SetProgress(ref _score, Math.Max(0, value));
    }

    public int Lives
    {
        get => _lives;
        set => SetProgress(ref _lives, Math.Max(0, value));
    }

    public int Health
    {
        get => _health;
        set => SetProgress(ref _health, Math.Clamp(value, 0, _maxHealth));
    }

    public int MaxHealth
    {
        get => _maxHealth;
        set
        {
            int resolved = Math.Max(1, value);
            if (_maxHealth == resolved)
                return;
            _maxHealth = resolved;
            _health = Math.Min(_health, _maxHealth);
            PublishProgress();
        }
    }

    public int Deaths
    {
        get => _deaths;
        set => SetProgress(ref _deaths, Math.Max(0, value));
    }

    public string Status
    {
        get => _status;
        set
        {
            string resolved = string.IsNullOrWhiteSpace(value) ? "READY" : value.Trim();
            if (string.Equals(_status, resolved, StringComparison.Ordinal))
                return;
            _status = resolved;
            PublishProgress();
        }
    }

    public bool GoalReached
    {
        get => _goalReached;
        set => SetProgress(ref _goalReached, value);
    }

    public double ContactInvulnerabilitySeconds
    {
        get => _contactInvulnerabilitySeconds;
        set => _contactInvulnerabilitySeconds = Math.Max(0, value);
    }

    public double HazardArmDelaySeconds
    {
        get => _hazardArmDelaySeconds;
        set => _hazardArmDelaySeconds = Math.Max(0, value);
    }

    public double DeathPreviewSeconds
    {
        get => _deathPreviewSeconds;
        set => _deathPreviewSeconds = Math.Max(0, value);
    }

    public double ShootAnimationSeconds
    {
        get => _shootAnimationSeconds;
        set => _shootAnimationSeconds = Math.Max(0, value);
    }

    public PlatformerRuntimeSnapshot Snapshot()
        => new(
            _revision,
            new PlatformerPlayerRuntimeState(_position, _velocity, _onGround),
            new PlatformerProgressState(_score, _lives, _health, _maxHealth, _deaths, _status, _goalReached),
            new PlatformerRuntimeTimers(
                _contactInvulnerabilitySeconds,
                _hazardArmDelaySeconds,
                _deathPreviewSeconds,
                _shootAnimationSeconds));

    public void SetMotion(Vector2 position, Vector2 velocity, bool onGround)
    {
        _position = position;
        _velocity = velocity;
        _onGround = onGround;
    }

    public void RestoreProgress(int score, int lives, int health, int maxHealth, int deaths, string status, bool goalReached = false)
    {
        int resolvedMaxHealth = Math.Max(1, maxHealth);
        PlatformerProgressState before = Snapshot().Progress;
        _score = Math.Max(0, score);
        _lives = Math.Max(0, lives);
        _maxHealth = resolvedMaxHealth;
        _health = Math.Clamp(health, 0, resolvedMaxHealth);
        _deaths = Math.Max(0, deaths);
        _status = string.IsNullOrWhiteSpace(status) ? "READY" : status.Trim();
        _goalReached = goalReached;
        if (Snapshot().Progress != before)
            PublishProgress();
    }

    public void ResetForNewRun(string status = "RESET")
    {
        _score = 0;
        _lives = 3;
        _health = _maxHealth;
        _deaths = 0;
        _status = string.IsNullOrWhiteSpace(status) ? "RESET" : status.Trim();
        _goalReached = false;
        _contactInvulnerabilitySeconds = 1.25;
        _hazardArmDelaySeconds = 1.0;
        _deathPreviewSeconds = 0;
        _shootAnimationSeconds = 0;
        PublishProgress();
    }

    public void EnterPlay(string status = "PLAY")
    {
        _lives = Math.Max(1, _lives);
        _health = _maxHealth;
        _status = string.IsNullOrWhiteSpace(status) ? "PLAY" : status.Trim();
        _goalReached = false;
        _contactInvulnerabilitySeconds = 1.25;
        _hazardArmDelaySeconds = 1.0;
        _deathPreviewSeconds = 0;
        _shootAnimationSeconds = 0;
        PublishProgress();
    }

    public void EnterEditor()
    {
        Status = "EDITOR";
    }

    public void AwardScore(int points, string? status = null)
    {
        int awarded = Math.Max(0, points);
        string resolvedStatus = string.IsNullOrWhiteSpace(status) ? _status : status.Trim();
        if (awarded == 0 && string.Equals(_status, resolvedStatus, StringComparison.Ordinal))
            return;
        _score = Math.Max(0, _score + awarded);
        _status = resolvedStatus;
        PublishProgress();
    }

    public PlatformerDamageResult TryApplyDamage(
        string reason,
        int amount,
        bool partialDamage,
        double hurtInvulnerabilitySeconds = 0.55,
        double deathInvulnerabilitySeconds = 1.0,
        double deathPreviewSeconds = 1.55)
    {
        string resolvedReason = string.IsNullOrWhiteSpace(reason) ? "PLAYER HIT" : reason.Trim();
        int resolvedDamage = Math.Max(1, amount);
        if (_deathPreviewSeconds > 0 || _contactInvulnerabilitySeconds > 0)
            return new PlatformerDamageResult(PlatformerDamageOutcome.Ignored, 0, _health, _lives, _status);

        if (partialDamage)
        {
            _health = Math.Max(0, _health - resolvedDamage);
            if (_health > 0)
            {
                _status = $"{resolvedReason} -{resolvedDamage}";
                _contactInvulnerabilitySeconds = Math.Max(0, hurtInvulnerabilitySeconds);
                PublishProgress();
                return new PlatformerDamageResult(PlatformerDamageOutcome.Hurt, resolvedDamage, _health, _lives, _status);
            }
        }

        _lives = Math.Max(0, _lives - 1);
        _health = _maxHealth;
        _deaths++;
        _status = resolvedReason;
        _contactInvulnerabilitySeconds = Math.Max(0, deathInvulnerabilitySeconds);
        _deathPreviewSeconds = Math.Max(0, deathPreviewSeconds);
        _velocity = Vector2.Zero;
        PublishProgress();
        return new PlatformerDamageResult(PlatformerDamageOutcome.LifeLost, resolvedDamage, _health, _lives, _status);
    }

    public PlatformerDeathPreviewResult AdvanceDeathPreview(double delta)
    {
        if (_deathPreviewSeconds <= 0)
            return PlatformerDeathPreviewResult.None;

        _deathPreviewSeconds = Math.Max(0, _deathPreviewSeconds - Math.Max(0, delta));
        if (_deathPreviewSeconds > 0)
            return PlatformerDeathPreviewResult.Active;

        if (_lives <= 0)
        {
            _lives = 3;
            _health = _maxHealth;
            _status = "TRY AGAIN";
            PublishProgress();
        }

        return PlatformerDeathPreviewResult.RespawnReady;
    }

    public bool TryCompleteGoal(int scoreBonus = 1000, string status = "GOAL!")
    {
        if (_goalReached)
            return false;
        _goalReached = true;
        _score = Math.Max(0, _score + Math.Max(0, scoreBonus));
        _status = string.IsNullOrWhiteSpace(status) ? "GOAL!" : status.Trim();
        PublishProgress();
        return true;
    }

    public void AdvanceTimers(double delta, bool includeDeathPreview = true)
    {
        double elapsed = Math.Max(0, delta);
        _contactInvulnerabilitySeconds = Math.Max(0, _contactInvulnerabilitySeconds - elapsed);
        _hazardArmDelaySeconds = Math.Max(0, _hazardArmDelaySeconds - elapsed);
        _shootAnimationSeconds = Math.Max(0, _shootAnimationSeconds - elapsed);
        if (includeDeathPreview)
            _deathPreviewSeconds = Math.Max(0, _deathPreviewSeconds - elapsed);
    }

    private void SetProgress<T>(ref T field, T value) where T : IEquatable<T>
    {
        if (field.Equals(value))
            return;
        field = value;
        PublishProgress();
    }

    private void PublishProgress()
    {
        _revision++;
        ProgressChanged?.Invoke(Snapshot());
    }
}
