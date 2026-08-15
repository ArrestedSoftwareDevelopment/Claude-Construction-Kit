using Godot;
using System;

namespace Dack;

/// <summary>
/// Live-linked pixel transaction. The working model updates immediately for
/// in-context preview; baseline pixels make Cancel exact and Apply undoable.
/// </summary>
public sealed class SpritePadDraftSession
{
    private EditableSpriteModel? _model;
    private Image? _baseline;
    private bool _suppressModelChange;

    public string TargetActorId { get; private set; } = "";
    public EditableSpriteModel? Model => _model;
    public bool IsDirty { get; private set; }
    public event Action? Changed;

    public bool TryBind(string targetActorId, EditableSpriteModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (ReferenceEquals(_model, model) && TargetActorId == targetActorId)
            return true;
        if (IsDirty)
            return false;

        Unsubscribe();
        TargetActorId = targetActorId ?? "";
        _model = model;
        _baseline = model.CopyPixels();
        _model.Changed += OnModelChanged;
        IsDirty = false;
        Changed?.Invoke();
        return true;
    }

    public bool Cancel()
    {
        if (_model is null || _baseline is null || !IsDirty)
            return false;
        ApplyPixels(_baseline, updateBaseline: true);
        return true;
    }

    public IWorkspaceCommand? CreateApplyCommand()
    {
        if (_model is null || _baseline is null || !IsDirty)
            return null;

        Image before = Clone(_baseline);
        Image after = _model.CopyPixels();
        IsDirty = false;
        _baseline = Clone(after);
        Changed?.Invoke();
        return new SpritePixelChangeCommand(this, _model, before, after);
    }

    private void OnModelChanged()
    {
        if (_suppressModelChange)
            return;
        IsDirty = true;
        Changed?.Invoke();
    }

    private void ApplyPixels(Image pixels, bool updateBaseline)
        => ApplyPixels(_model, pixels, updateBaseline);

    private void ApplyPixels(EditableSpriteModel? target, Image pixels, bool updateBaseline)
    {
        if (target is null)
            return;
        bool isCurrentTarget = ReferenceEquals(_model, target);
        if (isCurrentTarget)
            _suppressModelChange = true;
        try
        {
            target.ReplacePixels(pixels);
            if (isCurrentTarget && updateBaseline)
                _baseline = Clone(pixels);
            if (isCurrentTarget)
                IsDirty = false;
        }
        finally
        {
            if (isCurrentTarget)
                _suppressModelChange = false;
        }
        if (isCurrentTarget)
            Changed?.Invoke();
    }

    private void Unsubscribe()
    {
        if (_model is not null)
            _model.Changed -= OnModelChanged;
    }

    private static Image Clone(Image image)
        => Image.CreateFromData(image.GetWidth(), image.GetHeight(), false, image.GetFormat(), image.GetData());

    private sealed class SpritePixelChangeCommand(
        SpritePadDraftSession session,
        EditableSpriteModel target,
        Image before,
        Image after) : IWorkspaceCommand
    {
        public string Description => "Apply live sprite-pad pixels";
        public void Execute() => session.ApplyPixels(target, after, updateBaseline: true);
        public void Undo() => session.ApplyPixels(target, before, updateBaseline: true);
    }
}
