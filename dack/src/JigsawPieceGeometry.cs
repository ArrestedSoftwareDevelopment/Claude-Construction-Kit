using Godot;
using System;
using System.Collections.Generic;

namespace Dack;

/// <summary>
/// Deterministic complementary jigsaw edges. Edge identity belongs to the
/// source piece, while destination geometry supplies its current scale/position.
/// Adjacent pieces therefore share the exact same boundary when both are home.
/// </summary>
public static class JigsawPieceGeometry
{
    private static readonly float[] CurveT = [0f, 0.26f, 0.34f, 0.40f, 0.50f, 0.60f, 0.66f, 0.74f, 1f];
    private static readonly float[] CurveHeight = [0f, 0f, 0.18f, 0.72f, 1f, 0.72f, 0.18f, 0f, 0f];

    public static Vector2[] BuildPolygon(int piece, ScreenPuzzleRecipe recipe, Rect2 destination)
    {
        int column = piece % recipe.Columns;
        int row = piece / recipe.Columns;
        float amplitude = Mathf.Clamp(Mathf.Min(destination.Size.X, destination.Size.Y) * 0.16f, 10f, 42f);
        List<Vector2> points = [];

        AddEdge(points,
            destination.Position,
            new Vector2(destination.End.X, destination.Position.Y),
            Vector2.Up,
            row == 0 ? 0 : -HorizontalBoundarySign(column, row - 1, recipe.Seed),
            amplitude,
            includeFirst: true);
        AddEdge(points,
            new Vector2(destination.End.X, destination.Position.Y),
            destination.End,
            Vector2.Right,
            column == recipe.Columns - 1 ? 0 : VerticalBoundarySign(column, row, recipe.Seed),
            amplitude,
            includeFirst: false);
        AddEdge(points,
            destination.End,
            new Vector2(destination.Position.X, destination.End.Y),
            Vector2.Down,
            row == recipe.Rows - 1 ? 0 : HorizontalBoundarySign(column, row, recipe.Seed),
            amplitude,
            includeFirst: false);
        AddEdge(points,
            new Vector2(destination.Position.X, destination.End.Y),
            destination.Position,
            Vector2.Left,
            column == 0 ? 0 : -VerticalBoundarySign(column - 1, row, recipe.Seed),
            amplitude,
            includeFirst: false);
        if (points.Count > 1 && points[^1].IsEqualApprox(points[0]))
            points.RemoveAt(points.Count - 1);
        return points.ToArray();
    }

    public static Vector2[] BuildUvs(Vector2[] polygon, Rect2 destination, Rect2 source)
    {
        Vector2[] uvs = new Vector2[polygon.Length];
        for (int index = 0; index < polygon.Length; index++)
        {
            Vector2 normalized = new(
                (polygon[index].X - destination.Position.X) / destination.Size.X,
                (polygon[index].Y - destination.Position.Y) / destination.Size.Y);
            uvs[index] = source.Position + normalized * source.Size;
        }
        return uvs;
    }

    public static bool ContainsPoint(Vector2[] polygon, Vector2 point)
    {
        bool inside = false;
        for (int current = 0, previous = polygon.Length - 1; current < polygon.Length; previous = current++)
        {
            Vector2 a = polygon[current];
            Vector2 b = polygon[previous];
            bool crosses = (a.Y > point.Y) != (b.Y > point.Y)
                && point.X < (b.X - a.X) * (point.Y - a.Y) / ((b.Y - a.Y) + 0.00001f) + a.X;
            if (crosses)
                inside = !inside;
        }
        return inside;
    }

    private static void AddEdge(List<Vector2> points, Vector2 start, Vector2 end, Vector2 outward, int sign, float amplitude, bool includeFirst)
    {
        int startIndex = includeFirst ? 0 : 1;
        for (int index = startIndex; index < CurveT.Length; index++)
        {
            float t = CurveT[index];
            Vector2 point = start.Lerp(end, t);
            if (sign != 0)
                point += outward * sign * CurveHeight[index] * amplitude;
            points.Add(point);
        }
    }

    private static int VerticalBoundarySign(int column, int row, int seed)
        => HashSign(column, row, seed, 0x51ED270B);

    private static int HorizontalBoundarySign(int column, int row, int seed)
        => HashSign(column, row, seed, 0x2C1B3C6D);

    private static int HashSign(int column, int row, int seed, int salt)
    {
        // Explicit integer mixing keeps saved recipe geometry stable across
        // processes and runtime versions; System.HashCode is not a file format.
        uint hash = unchecked((uint)seed ^ (uint)salt);
        hash ^= unchecked((uint)column * 0x9E3779B9u);
        hash = (hash << 13) | (hash >> 19);
        hash ^= unchecked((uint)row * 0x85EBCA6Bu);
        hash ^= hash >> 16;
        hash *= 0x7FEB352Du;
        hash ^= hash >> 15;
        return (hash & 1u) == 0 ? -1 : 1;
    }
}
