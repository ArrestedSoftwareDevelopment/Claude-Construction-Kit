using Godot;
using System.Collections.Generic;

namespace Dack;

public sealed record AnimationClipLabel(
    string Name,
    AnimationFrameRange Range,
    Color Color,
    bool PingPong = false,
    bool Strobe = false,
    int StrobeCount = 0,
    IReadOnlyList<int>? FrameSequence = null,
    IReadOnlyList<AnimationTimelineEvent>? Events = null
);
