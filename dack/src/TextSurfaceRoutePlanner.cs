using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Dack;

public enum TextSurfaceTraversal
{
    Walk,
    Jump,
    Climb,
    Drop
}

public readonly record struct TextSurfaceRouteStep(
    TextSurfaceTraversal Traversal,
    Vector2 Waypoint,
    Rect2 DestinationSurface,
    int RemainingSteps,
    float EstimatedCost);

/// <summary>
/// A bounded, immutable navigation graph over the frozen text mesh. It plans
/// only geometry; input/AI intent and actor motion remain separate consumers.
/// </summary>
public sealed class TextSurfaceRoutePlanner
{
    private readonly Rect2[] _surfaces;

    public TextSurfaceRoutePlanner(IEnumerable<Rect2> surfaces, Rect2 desktopFloor)
    {
        _surfaces = surfaces
            .Append(desktopFloor)
            .Where(surface => surface.Size.X >= 4f)
            .Distinct()
            .OrderBy(surface => surface.Position.Y)
            .ThenBy(surface => surface.Position.X)
            .Take(512)
            .ToArray();
    }

    public int SurfaceCount => _surfaces.Length;

    public bool TryPlan(Vector2 actorFeet, Vector2 target, float actorHalfWidth, out TextSurfaceRouteStep step)
    {
        step = default;
        if (_surfaces.Length < 2)
            return false;

        int start = FindSupport(actorFeet);
        int goal = FindGoal(target);
        if (start < 0 || goal < 0 || start == goal)
            return false;

        float[] costs = Enumerable.Repeat(float.PositiveInfinity, _surfaces.Length).ToArray();
        int[] previous = Enumerable.Repeat(-1, _surfaces.Length).ToArray();
        TextSurfaceTraversal[] incoming = new TextSurfaceTraversal[_surfaces.Length];
        PriorityQueue<int, float> frontier = new();
        costs[start] = 0f;
        frontier.Enqueue(start, Heuristic(_surfaces[start], target));

        int expansions = 0;
        while (frontier.Count > 0 && expansions++ < 96)
        {
            int current = frontier.Dequeue();
            if (current == goal)
                break;

            for (int candidate = 0; candidate < _surfaces.Length; candidate++)
            {
                if (candidate == current || !TryClassifyEdge(_surfaces[current], _surfaces[candidate], out TextSurfaceTraversal traversal, out float edgeCost))
                    continue;

                float nextCost = costs[current] + edgeCost;
                if (nextCost >= costs[candidate])
                    continue;

                costs[candidate] = nextCost;
                previous[candidate] = current;
                incoming[candidate] = traversal;
                frontier.Enqueue(candidate, nextCost + Heuristic(_surfaces[candidate], target));
            }
        }

        if (previous[goal] < 0)
            return false;

        List<int> route = [goal];
        for (int cursor = goal; cursor != start && previous[cursor] >= 0;)
        {
            cursor = previous[cursor];
            route.Add(cursor);
        }
        route.Reverse();
        if (route.Count < 2 || route[0] != start)
            return false;

        int next = route[1];
        TextSurfaceTraversal nextTraversal = incoming[next];
        Vector2 waypoint = BuildWaypoint(
            _surfaces[start],
            _surfaces[next],
            target,
            actorFeet.X,
            actorHalfWidth,
            nextTraversal);
        step = new TextSurfaceRouteStep(nextTraversal, waypoint, _surfaces[next], route.Count - 1, costs[goal]);
        return true;
    }

    private int FindSupport(Vector2 feet)
    {
        int best = -1;
        float bestScore = float.PositiveInfinity;
        for (int i = 0; i < _surfaces.Length; i++)
        {
            Rect2 surface = _surfaces[i];
            float horizontal = HorizontalDistance(surface, feet.X);
            float vertical = Mathf.Abs(surface.Position.Y - feet.Y);
            if (horizontal > 12f || vertical > 16f)
                continue;
            float score = horizontal + vertical * 2f;
            if (score < bestScore)
            {
                best = i;
                bestScore = score;
            }
        }
        return best;
    }

    private int FindGoal(Vector2 target)
    {
        int best = -1;
        float bestScore = float.PositiveInfinity;
        for (int i = 0; i < _surfaces.Length; i++)
        {
            Rect2 surface = _surfaces[i];
            float score = HorizontalDistance(surface, target.X) + Mathf.Abs(surface.Position.Y - target.Y) * 1.15f;
            if (score < bestScore)
            {
                best = i;
                bestScore = score;
            }
        }
        return best;
    }

    private static bool TryClassifyEdge(Rect2 from, Rect2 to, out TextSurfaceTraversal traversal, out float cost)
    {
        traversal = default;
        cost = 0f;
        float rise = from.Position.Y - to.Position.Y;
        float gap = HorizontalGap(from, to);
        float overlap = HorizontalOverlap(from, to);

        if (Mathf.Abs(rise) <= 14f && gap <= 34f)
        {
            traversal = gap <= 5f ? TextSurfaceTraversal.Walk : TextSurfaceTraversal.Jump;
            cost = 20f + gap * 1.4f + Mathf.Abs(rise);
            return true;
        }

        if (rise > 0f)
        {
            if (rise <= 60f && overlap >= 8f)
            {
                traversal = TextSurfaceTraversal.Climb;
                cost = 38f + rise * 0.75f;
                return true;
            }
            if (rise <= 190f && gap <= 300f)
            {
                traversal = TextSurfaceTraversal.Jump;
                cost = 75f + rise * 1.1f + gap * 0.7f;
                return true;
            }
            return false;
        }

        float fall = -rise;
        if (fall <= 360f && (overlap >= 8f || gap <= 80f))
        {
            traversal = TextSurfaceTraversal.Drop;
            cost = 52f + fall * 0.45f + gap;
            return true;
        }
        return false;
    }

    private static Vector2 BuildWaypoint(Rect2 from, Rect2 to, Vector2 finalTarget, float actorX, float actorHalfWidth, TextSurfaceTraversal traversal)
    {
        if (traversal == TextSurfaceTraversal.Drop)
        {
            bool leaveLeft = finalTarget.X < from.GetCenter().X;
            if (finalTarget.X >= from.Position.X && finalTarget.X <= from.End.X)
                leaveLeft = actorX - from.Position.X < from.End.X - actorX;
            float clearance = Mathf.Max(18f, actorHalfWidth + 8f);
            return new Vector2(leaveLeft ? from.Position.X - clearance : from.End.X + clearance, from.Position.Y);
        }

        float inset = Mathf.Min(Mathf.Max(5f, actorHalfWidth * 0.35f), to.Size.X * 0.35f);
        float minimumX = to.Position.X + inset;
        float maximumX = Mathf.Max(minimumX, to.End.X - inset);
        float preferredX = Mathf.Clamp(finalTarget.X, minimumX, maximumX);
        if (traversal == TextSurfaceTraversal.Climb)
        {
            float overlapStart = Mathf.Max(from.Position.X, to.Position.X);
            float overlapEnd = Mathf.Min(from.End.X, to.End.X);
            preferredX = (overlapStart + overlapEnd) * 0.5f;
        }
        return new Vector2(preferredX, to.Position.Y - 8f);
    }

    private static float Heuristic(Rect2 surface, Vector2 target)
        => HorizontalDistance(surface, target.X) * 0.35f + Mathf.Abs(surface.Position.Y - target.Y) * 0.45f;

    private static float HorizontalDistance(Rect2 surface, float x)
    {
        if (x < surface.Position.X)
            return surface.Position.X - x;
        if (x > surface.End.X)
            return x - surface.End.X;
        return 0f;
    }

    private static float HorizontalGap(Rect2 left, Rect2 right)
    {
        if (left.End.X < right.Position.X)
            return right.Position.X - left.End.X;
        if (right.End.X < left.Position.X)
            return left.Position.X - right.End.X;
        return 0f;
    }

    private static float HorizontalOverlap(Rect2 left, Rect2 right)
        => Mathf.Max(0f, Mathf.Min(left.End.X, right.End.X) - Mathf.Max(left.Position.X, right.Position.X));
}
