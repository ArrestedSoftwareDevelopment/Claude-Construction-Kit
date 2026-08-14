using System;
using System.Collections.Generic;
using System.Linq;

namespace Dack;

public enum AnimationTimelineEventKind
{
    Sound,
    Projectile,
    HitboxOn,
    HitboxOff,
    Impact,
    Effect,
    Custom
}

public sealed record AnimationTimelineEvent(
    int SequenceIndex,
    AnimationTimelineEventKind Kind,
    string Payload = ""
);

/// <summary>
/// A reusable animation clip whose sequence may repeat, skip, or revisit any
/// imported frame. Events are attached to sequence positions rather than raw
/// source frames, so the same source image can fire at different moments.
/// </summary>
public sealed record AnimationClipDefinition
{
    public string Name { get; init; }
    public IReadOnlyList<int> FrameSequence { get; init; }
    public float FramesPerSecond { get; init; }
    public bool Loop { get; init; }
    public IReadOnlyList<AnimationTimelineEvent> Events { get; init; }

    public AnimationClipDefinition(
        string name,
        IEnumerable<int> frameSequence,
        float framesPerSecond = 10f,
        bool loop = true,
        IEnumerable<AnimationTimelineEvent>? events = null)
    {
        Name = string.IsNullOrWhiteSpace(name) ? "Animation" : name.Trim();
        FrameSequence = frameSequence.ToArray();
        FramesPerSecond = Math.Max(0.1f, framesPerSecond);
        Loop = loop;
        Events = events?.ToArray() ?? [];

        if (FrameSequence.Count == 0)
            throw new ArgumentException("An animation clip needs at least one frame.", nameof(frameSequence));
        if (FrameSequence.Any(index => index < 0))
            throw new ArgumentOutOfRangeException(nameof(frameSequence), "Frame indexes cannot be negative.");
        if (Events.Any(item => item.SequenceIndex < 0 || item.SequenceIndex >= FrameSequence.Count))
            throw new ArgumentOutOfRangeException(nameof(events), "Timeline events must point to a sequence position.");
    }

    public static AnimationClipDefinition FromRange(
        string name,
        int start,
        int end,
        bool pingPong = false,
        float framesPerSecond = 10f,
        bool loop = true,
        IEnumerable<AnimationTimelineEvent>? events = null)
        => new(name, ExpandRange(start, end, pingPong), framesPerSecond, loop, events);

    public static IReadOnlyList<int> ExpandRange(int start, int end, bool pingPong)
    {
        if (start < 0 || end < 0)
            throw new ArgumentOutOfRangeException(nameof(start), "Frame indexes cannot be negative.");

        int direction = start <= end ? 1 : -1;
        List<int> result = [];
        for (int index = start; ; index += direction)
        {
            result.Add(index);
            if (index == end)
                break;
        }

        return pingPong ? ExpandPingPong(result) : result;
    }

    public static IReadOnlyList<int> ExpandPingPong(IEnumerable<int> frameSequence)
    {
        List<int> result = frameSequence.ToList();
        if (result.Count <= 2)
            return result;

        int forwardCount = result.Count;
        for (int index = forwardCount - 2; index >= 0; index--)
            result.Add(result[index]);
        return result;
    }

    public T[] Resolve<T>(IReadOnlyList<T> sourceFrames)
    {
        if (FrameSequence.Any(index => index >= sourceFrames.Count))
            throw new ArgumentOutOfRangeException(nameof(sourceFrames), "The clip references a frame outside the source set.");

        return FrameSequence.Select(index => sourceFrames[index]).ToArray();
    }
}
