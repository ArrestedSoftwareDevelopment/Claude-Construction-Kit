using System;

namespace Dack;

public enum OverlaySessionPhase
{
    Off,
    Passive,
    InteractionArmed,
    RefreshCapturing,
    RefreshReview,
    BossSuspended
}

public readonly record struct OverlaySessionSnapshot(
    long Revision,
    OverlaySessionPhase Phase,
    bool OverlayActive,
    bool BossActive,
    bool InteractionArmed,
    double InteractionSecondsRemaining,
    SnapshotCandidatePhase RefreshPhase);

public readonly record struct OverlayTransition(
    bool Accepted,
    OverlaySessionSnapshot State,
    string Reason);

/// <summary>
/// Application-facing lifecycle seam for Live Desktop. PresentationSafetyService
/// remains the single state owner; this coordinator supplies named commands,
/// validation, deterministic snapshots, and one future routing point for native
/// window/view effects. It intentionally contains no Godot Node, Window, HWND,
/// capture API, actor, or mutable UI reference.
/// </summary>
public sealed class OverlaySessionCoordinator
{
    private readonly PresentationSafetyService _safety;

    public OverlaySessionCoordinator(PresentationSafetyService safety)
    {
        _safety = safety ?? throw new ArgumentNullException(nameof(safety));
    }

    public OverlaySessionSnapshot State => Snapshot();

    public OverlayTransition EnterOverlay()
    {
        if (_safety.OverlayActive)
            return Rejected("Live Overlay is already active.");
        _safety.EnterOverlay();
        return Accepted("Live Overlay entered.");
    }

    public OverlayTransition ExitOverlay(bool restoreBossState = false, string reason = "Live Overlay exited.")
    {
        if (!_safety.OverlayActive && !_safety.BossActive)
            return Rejected("Live Overlay is already inactive.");
        _safety.ExitOverlay(restoreBossState);
        return Accepted(reason);
    }

    public OverlayTransition ArmInteraction(double timeoutSeconds)
    {
        if (!_safety.TryArmInteraction(timeoutSeconds))
            return Rejected("Interaction requires an active, unsuspended Live Overlay.");
        return Accepted("Live Overlay interaction armed.");
    }

    public OverlayTransition ReleaseInteraction(string reason = "Live Overlay interaction released.")
    {
        if (!_safety.ReleaseInteraction(reason))
            return Rejected("Live Overlay interaction is not armed.");
        return Accepted(reason);
    }

    public OverlayTransition TickInteraction(double deltaSeconds)
    {
        if (!_safety.InteractionArmed)
            return Rejected("Live Overlay interaction is not armed.");
        bool expired = _safety.ShouldExpireInteraction(deltaSeconds);
        return Accepted(expired
            ? "Live Overlay interaction timeout is due."
            : "Live Overlay interaction timeout advanced.");
    }

    public OverlayTransition ExtendInteraction(double timeoutSeconds)
    {
        if (!_safety.InteractionArmed)
            return Rejected("Live Overlay interaction is not armed.");
        _safety.ExtendInteraction(timeoutSeconds);
        return Accepted("Live Overlay interaction timeout extended.");
    }

    public OverlayTransition BeginRefresh(int captureDelayFrames)
    {
        if (!_safety.TryBeginRefresh(captureDelayFrames))
            return Rejected("Snapshot refresh is unavailable in the current Live Overlay phase.");
        return Accepted("Snapshot refresh capture requested.");
    }

    public OverlayTransition AdvanceRefreshCaptureDelay(out bool captureDue)
    {
        captureDue = _safety.AdvanceRefreshCaptureDelay();
        if (!_safety.RefreshInProgress && !captureDue)
            return Rejected("No Snapshot refresh capture is pending.");
        return Accepted(captureDue ? "Snapshot refresh capture is due." : "Snapshot refresh capture delay advanced.");
    }

    public OverlayTransition CancelRefresh(string reason = "Snapshot refresh cancelled.")
    {
        if (!_safety.CancelRefresh(reason))
            return Rejected("No Snapshot refresh is active.");
        return Accepted(reason);
    }

    public OverlayTransition SetBoss(bool enabled)
    {
        if (!_safety.SetBoss(enabled))
            return Rejected(enabled ? "Boss safety is already active." : "Boss safety is already released.");
        return Accepted(enabled ? "Boss safety entered." : "Boss safety released.");
    }

    public OverlayTransition Shutdown()
    {
        if (_safety.OverlayActive || _safety.BossActive)
            _safety.ExitOverlay(false);
        else
        {
            _safety.ReleaseInteraction("Shutdown released Live Overlay interaction.");
            _safety.CancelRefresh("Shutdown cancelled Snapshot refresh.");
        }
        return Accepted("Live Desktop lifecycle shut down safely.");
    }

    private OverlayTransition Accepted(string reason) => new(true, Snapshot(), reason);
    private OverlayTransition Rejected(string reason) => new(false, Snapshot(), reason);

    private OverlaySessionSnapshot Snapshot()
        => new(
            _safety.Revision,
            ResolvePhase(),
            _safety.OverlayActive,
            _safety.BossActive,
            _safety.InteractionArmed,
            _safety.InteractionSecondsRemaining,
            _safety.RefreshPhase);

    private OverlaySessionPhase ResolvePhase()
    {
        if (_safety.BossActive)
            return OverlaySessionPhase.BossSuspended;
        if (!_safety.OverlayActive)
            return OverlaySessionPhase.Off;
        if (_safety.RefreshPhase == SnapshotCandidatePhase.WaitingForCapture)
            return OverlaySessionPhase.RefreshCapturing;
        if (_safety.RefreshPhase == SnapshotCandidatePhase.ReadyForReview)
            return OverlaySessionPhase.RefreshReview;
        if (_safety.InteractionArmed)
            return OverlaySessionPhase.InteractionArmed;
        return OverlaySessionPhase.Passive;
    }
}
