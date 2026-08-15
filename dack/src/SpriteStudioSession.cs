using System;

namespace Dack;

public readonly record struct SpriteStudioSessionChanged(long Revision, string Reason);

/// <summary>
/// Draft authority for Sprite Studio. Godot row controls remain temporary view
/// adapters; source, frames, focused sequence, scrub position, and draft state
/// live here and survive view reconstruction.
/// </summary>
public sealed class SpriteStudioSession
{
    private long _revision;
    private bool _animationDraftDirty;
    private string _animationDirtyReason = "";

    public string TargetActorId { get; private set; } = "";
    public string SourceName { get; set; } = "TGC Player";
    public string SourcePath { get; set; } = "raw base assets/The Game Creator's Pack/The Game Creator's Pack/Graphic Pack/Player_DarkOutline.png";
    public string SourceKind { get; set; } = "raw-local-evaluation";
    public string SourceId { get; set; } = "tgc-player";
    public string SourceFolder { get; set; } = "game-creators-pack-graphics-prep";
    public string ManifestFileName { get; set; } = "tgc-player.dackanim.json";
    public SpriteFrame[] Frames { get; private set; } = [];
    public SpriteFrame[] FocusedFrames { get; private set; } = [];
    public string FocusedClipLabel { get; private set; } = "";
    public int FocusedFrameIndex { get; private set; } = -1;
    public bool FocusedClipPlaying => FocusedFrameIndex < 0;
    public SpritePadDraftSession PixelPad { get; } = new();
    public bool IsDirty => _animationDraftDirty || PixelPad.IsDirty;
    public string DirtyReason => PixelPad.IsDirty ? "Live pixel draft changed" : _animationDirtyReason;
    public long Revision => _revision;
    public event Action<SpriteStudioSessionChanged>? Changed;

    public SpriteStudioSession()
    {
        PixelPad.Changed += () => Publish(PixelPad.IsDirty ? "Live pixel draft changed" : "Live pixel draft clean");
    }

    public void BindTarget(string targetActorId, SpriteFrame[] frames)
    {
        TargetActorId = targetActorId ?? "";
        Frames = frames ?? [];
        FocusedClipLabel = "";
        FocusedFrames = [];
        FocusedFrameIndex = -1;
        _animationDraftDirty = false;
        _animationDirtyReason = "";
        Publish("Studio target bound");
    }

    public void SetFocusedFrames(SpriteFrame[] frames)
    {
        FocusedFrames = frames ?? [];
        if (FocusedFrameIndex >= FocusedFrames.Length)
            FocusedFrameIndex = -1;
        Publish("Focused sequence changed");
    }

    public void FocusClip(string label, SpriteFrame[] frames, bool play = true)
    {
        FocusedClipLabel = string.IsNullOrWhiteSpace(label) ? "Animation" : label.Trim();
        FocusedFrames = frames ?? [];
        FocusedFrameIndex = play ? -1 : FocusedFrames.Length > 0 ? 0 : -1;
        Publish("Focused clip changed");
    }

    public void ClearFocus(string label = "")
    {
        FocusedClipLabel = label?.Trim() ?? "";
        FocusedFrames = [];
        FocusedFrameIndex = -1;
        Publish("Focused clip cleared");
    }

    public int StepFocusedFrame(int delta)
    {
        if (FocusedFrames.Length == 0)
        {
            FocusedFrameIndex = -1;
            return -1;
        }

        FocusedFrameIndex = FocusedFrameIndex < 0
            ? delta >= 0 ? 0 : FocusedFrames.Length - 1
            : ((FocusedFrameIndex + delta) % FocusedFrames.Length + FocusedFrames.Length) % FocusedFrames.Length;
        Publish("Focused frame stepped");
        return FocusedFrameIndex;
    }

    public void PlayFocusedClip()
    {
        FocusedFrameIndex = -1;
        Publish("Focused clip playing");
    }

    public void SetFocusedFrameIndex(int index)
    {
        FocusedFrameIndex = FocusedFrames.Length == 0 ? -1 : Math.Clamp(index, -1, FocusedFrames.Length - 1);
        Publish("Focused frame changed");
    }

    public void MarkDirty(string reason)
    {
        _animationDraftDirty = true;
        _animationDirtyReason = string.IsNullOrWhiteSpace(reason) ? "Animation draft changed" : reason.Trim();
        Publish(_animationDirtyReason);
    }

    public void CommitDraft(string reason = "Animation draft committed")
    {
        _animationDraftDirty = false;
        _animationDirtyReason = "";
        Publish(reason);
    }

    private void Publish(string reason)
    {
        _revision++;
        Changed?.Invoke(new SpriteStudioSessionChanged(_revision, reason));
    }
}
