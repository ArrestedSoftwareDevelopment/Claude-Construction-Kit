using Godot;
using System;
using System.Collections.Generic;
using System.Text;

namespace Dack;

public enum GeneratedGridCell : byte
{
    Wall,
    Floor
}

public sealed class GeneratedGrid
{
    private readonly GeneratedGridCell[] _cells;

    public int Width { get; }
    public int Height { get; }
    public int Seed { get; }
    public Vector2I Entrance { get; internal set; }
    public Vector2I Exit { get; internal set; }

    internal GeneratedGrid(int width, int height, int seed)
    {
        Width = width;
        Height = height;
        Seed = seed;
        _cells = new GeneratedGridCell[width * height];
    }

    public bool Contains(Vector2I point)
        => point.X >= 0 && point.Y >= 0 && point.X < Width && point.Y < Height;

    public GeneratedGridCell this[int x, int y]
    {
        get => Contains(new Vector2I(x, y)) ? _cells[(y * Width) + x] : GeneratedGridCell.Wall;
        internal set
        {
            if (!Contains(new Vector2I(x, y)))
                throw new ArgumentOutOfRangeException();
            _cells[(y * Width) + x] = value;
        }
    }

    public bool IsWalkable(Vector2I point)
        => Contains(point) && this[point.X, point.Y] == GeneratedGridCell.Floor;

    public string Signature()
    {
        StringBuilder builder = new(Width * Height);
        foreach (GeneratedGridCell cell in _cells)
            builder.Append(cell == GeneratedGridCell.Floor ? '.' : '#');
        return builder.ToString();
    }
}

/// <summary>
/// Seeded, engine-independent grid generation. Maze is the first generator;
/// rooms, caves, and document-derived masks can join this service without
/// coupling their output to a particular game family.
/// </summary>
public static class GridGenerationService
{
    private static readonly Vector2I[] CardinalTwoSteps =
    [
        new(2, 0),
        new(-2, 0),
        new(0, 2),
        new(0, -2)
    ];

    public static GeneratedGrid GenerateMaze(int width, int height, int seed)
    {
        if (width < 5 || height < 5)
            throw new ArgumentOutOfRangeException(nameof(width), "A maze must be at least 5x5 cells.");

        GeneratedGrid grid = new(width, height, seed);
        Vector2I entrance = new(1, 1);
        Vector2I exit = new(LargestOddInterior(width), LargestOddInterior(height));
        SeededRng random = new(seed);
        Stack<Vector2I> path = new();
        Vector2I[] candidates = new Vector2I[4];
        grid[entrance.X, entrance.Y] = GeneratedGridCell.Floor;
        path.Push(entrance);

        while (path.Count > 0)
        {
            Vector2I current = path.Peek();
            int candidateCount = 0;
            foreach (Vector2I step in CardinalTwoSteps)
            {
                Vector2I next = current + step;
                if (next.X <= 0 || next.Y <= 0 || next.X >= width - 1 || next.Y >= height - 1)
                    continue;
                if (!grid.IsWalkable(next))
                    candidates[candidateCount++] = next;
            }

            if (candidateCount == 0)
            {
                path.Pop();
                continue;
            }

            Vector2I chosen = candidates[random.Next(candidateCount)];
            Vector2I between = (current + chosen) / 2;
            grid[between.X, between.Y] = GeneratedGridCell.Floor;
            grid[chosen.X, chosen.Y] = GeneratedGridCell.Floor;
            path.Push(chosen);
        }

        grid.Entrance = entrance;
        grid.Exit = exit;
        return grid;
    }

    private static int LargestOddInterior(int dimension)
    {
        int value = dimension - 2;
        return (value & 1) == 1 ? value : value - 1;
    }

    private struct SeededRng
    {
        private uint _state;

        public SeededRng(int seed)
        {
            _state = unchecked((uint)seed);
            if (_state == 0)
                _state = 0x6D2B79F5u;
        }

        public int Next(int exclusiveMaximum)
        {
            if (exclusiveMaximum <= 0)
                throw new ArgumentOutOfRangeException(nameof(exclusiveMaximum));
            uint value = _state;
            value ^= value << 13;
            value ^= value >> 17;
            value ^= value << 5;
            _state = value;
            return (int)(value % (uint)exclusiveMaximum);
        }
    }
}
