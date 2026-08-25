using Godot;
using System;

namespace Dack;

public readonly record struct OverheadRuntimeSnapshot(long Revision, OverheadMovementModel MovementModel, float Heading);

public sealed class OverheadRuntimeSession
{
    private long _revision;
    private OverheadMovementModel _movementModel = OverheadMovementModel.FreeEightWay;
    private float _heading;
    public event Action<OverheadRuntimeSnapshot>? Changed;
    public OverheadMovementModel MovementModel
    {
        get => _movementModel;
        set
        {
            if (_movementModel == value) return;
            _movementModel = value;
            Publish();
        }
    }
    public float Heading { get => _heading; set => _heading = value; }
    public OverheadRuntimeSnapshot Snapshot() => new(_revision, _movementModel, _heading);
    public void ResetHeading(float heading = 0f) { _heading = heading; Publish(); }
    private void Publish() { _revision++; Changed?.Invoke(Snapshot()); }
}
