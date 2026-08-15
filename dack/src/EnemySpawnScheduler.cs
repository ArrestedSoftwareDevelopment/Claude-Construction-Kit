using System;
using System.Collections.Generic;
using System.Linq;

namespace Dack;

public readonly record struct EnemySpawnBinding(
    string MarkerId,
    string EnemyTemplateId);

public readonly record struct EnemySpawnRequest(
    string MarkerId,
    string EnemyTemplateId,
    Godot.Vector2 Position,
    int Ordinal);

/// <summary>
/// Deterministic timer/burst policy for explicitly bound enemy-spawn markers.
/// Actor creation, pooling, and scene mutation are deliberately outside it.
/// </summary>
public sealed class EnemySpawnScheduler
{
    private sealed class MarkerClock
    {
        public double RemainingSeconds;
        public int NextOrdinal = 1;
    }

    private readonly Dictionary<string, MarkerClock> _clocks = new(StringComparer.Ordinal);

    public void Reset() => _clocks.Clear();

    public IReadOnlyList<EnemySpawnRequest> Advance(
        double delta,
        IReadOnlyList<PlatformerSpawnRule> rules,
        IReadOnlyDictionary<string, string> bindings,
        IReadOnlyDictionary<string, int> activeByMarker)
    {
        double elapsed = Math.Max(0, delta);
        HashSet<string> currentMarkers = rules.Select(rule => rule.MarkerId).ToHashSet(StringComparer.Ordinal);
        foreach (string stale in _clocks.Keys.Where(markerId => !currentMarkers.Contains(markerId)).ToArray())
            _clocks.Remove(stale);

        List<EnemySpawnRequest> requests = [];
        foreach (PlatformerSpawnRule rule in rules.OrderBy(rule => rule.MarkerId, StringComparer.Ordinal))
        {
            if (!bindings.TryGetValue(rule.MarkerId, out string? templateId)
                || string.IsNullOrWhiteSpace(templateId))
                continue;

            if (!_clocks.TryGetValue(rule.MarkerId, out MarkerClock? clock))
            {
                clock = new MarkerClock();
                _clocks.Add(rule.MarkerId, clock);
            }

            double interval = Math.Clamp(rule.IntervalSeconds, 1, 10);
            clock.RemainingSeconds -= elapsed;
            if (clock.RemainingSeconds > 0)
                continue;

            int dueWaves = 1 + (int)Math.Floor(-clock.RemainingSeconds / interval);
            clock.RemainingSeconds += dueWaves * interval;
            int active = activeByMarker.TryGetValue(rule.MarkerId, out int activeCount)
                ? Math.Max(0, activeCount)
                : 0;
            int capacity = Math.Max(0, Math.Clamp(rule.MaxActive, 1, 10) - active);
            int requested = Math.Min(capacity, Math.Clamp(rule.BurstCount, 1, 10) * dueWaves);
            for (int index = 0; index < requested; index++)
            {
                requests.Add(new EnemySpawnRequest(
                    rule.MarkerId,
                    templateId,
                    rule.Position,
                    clock.NextOrdinal++));
            }
        }

        return requests;
    }
}
