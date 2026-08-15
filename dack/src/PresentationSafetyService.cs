using System;

namespace Dack;

public enum SnapshotCandidatePhase
{
    None,
    WaitingForCapture,
    ReadyForReview
}

public readonly record struct PresentationSafetyChanged(long Revision, string Reason);

/// <summary>
/// Authoritative lifecycle for Boss safety, the native desktop overlay,
/// temporary pointer ownership, and immutable Snapshot refresh candidates.
/// Godot window/Control side effects remain in Main as projections of this state.
/// </summary>
public sealed class PresentationSafetyService
{
    private long _revision;
    private int _captureDelayFrames;

    public bool BossActive { get; private set; }
    public bool OverlayActive { get; private set; }
    public bool InteractionArmed { get; private set; }
    public double InteractionSecondsRemaining { get; private set; }
    public SnapshotCandidatePhase RefreshPhase { get; private set; }
    public CapturedPageFrame? RefreshCandidate { get; private set; }
    public bool RefreshInProgress => RefreshPhase == SnapshotCandidatePhase.WaitingForCapture;
    public long Revision => _revision;
    public event Action<PresentationSafetyChanged>? Changed;

    public void EnterOverlay()
    {
        OverlayActive = true;
        BossActive = false;
        ReleaseInteractionCore();
        CancelRefreshCore();
        Publish("Desktop overlay entered");
    }

    public void ExitOverlay(bool restoreBossState)
    {
        OverlayActive = false;
        BossActive = restoreBossState;
        ReleaseInteractionCore();
        CancelRefreshCore();
        Publish("Desktop overlay exited");
    }

    public bool SetBoss(bool enabled)
    {
        if (BossActive == enabled)
            return false;
        BossActive = enabled;
        if (enabled)
        {
            ReleaseInteractionCore();
            CancelRefreshCore();
        }
        Publish(enabled ? "Boss safety entered" : "Boss safety released");
        return true;
    }

    public bool TryArmInteraction(double timeoutSeconds)
    {
        if (!OverlayActive || BossActive)
            return false;
        InteractionArmed = true;
        InteractionSecondsRemaining = Math.Max(0.1, timeoutSeconds);
        Publish("Desktop interaction armed");
        return true;
    }

    public bool ReleaseInteraction(string reason = "Desktop interaction released")
    {
        if (!InteractionArmed)
            return false;
        ReleaseInteractionCore();
        Publish(reason);
        return true;
    }

    public void ExtendInteraction(double timeoutSeconds)
    {
        if (!InteractionArmed)
            return;
        InteractionSecondsRemaining = Math.Max(0.1, timeoutSeconds);
        Publish("Desktop interaction timeout extended");
    }

    public bool ShouldExpireInteraction(double delta)
    {
        if (!InteractionArmed)
            return false;
        InteractionSecondsRemaining = Math.Max(0, InteractionSecondsRemaining - Math.Max(0, delta));
        return InteractionSecondsRemaining <= 0;
    }

    public bool TryBeginRefresh(int captureDelayFrames)
    {
        if (!OverlayActive || BossActive || RefreshPhase != SnapshotCandidatePhase.None)
            return false;
        ReleaseInteractionCore();
        RefreshPhase = SnapshotCandidatePhase.WaitingForCapture;
        _captureDelayFrames = Math.Max(1, captureDelayFrames);
        Publish("Snapshot refresh requested");
        return true;
    }

    public bool AdvanceRefreshCaptureDelay()
    {
        if (RefreshPhase != SnapshotCandidatePhase.WaitingForCapture)
            return false;
        _captureDelayFrames--;
        if (_captureDelayFrames > 0)
            return false;
        RefreshPhase = SnapshotCandidatePhase.None;
        Publish("Snapshot capture due");
        return true;
    }

    public void PresentCandidate(CapturedPageFrame candidate)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        RefreshCandidate = candidate;
        RefreshPhase = SnapshotCandidatePhase.ReadyForReview;
        Publish("Snapshot candidate ready");
    }

    public CapturedPageFrame? TakeCandidate()
    {
        CapturedPageFrame? candidate = RefreshCandidate;
        RefreshCandidate = null;
        RefreshPhase = SnapshotCandidatePhase.None;
        if (candidate is not null)
            Publish("Snapshot candidate accepted");
        return candidate;
    }

    public bool CancelRefresh(string reason = "Snapshot refresh cancelled")
    {
        if (RefreshPhase == SnapshotCandidatePhase.None && RefreshCandidate is null)
            return false;
        CancelRefreshCore();
        Publish(reason);
        return true;
    }

    private void ReleaseInteractionCore()
    {
        InteractionArmed = false;
        InteractionSecondsRemaining = 0;
    }

    private void CancelRefreshCore()
    {
        RefreshPhase = SnapshotCandidatePhase.None;
        RefreshCandidate = null;
        _captureDelayFrames = 0;
    }

    private void Publish(string reason)
    {
        _revision++;
        Changed?.Invoke(new PresentationSafetyChanged(_revision, reason));
    }
}
