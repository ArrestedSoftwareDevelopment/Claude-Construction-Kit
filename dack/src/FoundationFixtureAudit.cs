using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Dack;

/// <summary>
/// Fast, generated regression fixtures for importer/animation/grid foundations.
/// No third-party artwork is read or copied by this audit.
/// </summary>
public static class FoundationFixtureAudit
{
    public const string CommandLineSwitch = "--audit-foundations";

    public static bool IsRequested()
        => OS.GetCmdlineUserArgs().Any(argument =>
            argument.Equals(CommandLineSwitch, StringComparison.OrdinalIgnoreCase));

    public static void Run()
    {
        AuditNineteenCellStrip();
        AuditArbitraryAnimationSequence();
        AuditSeededMaze();
        GD.Print("FOUNDATION FIXTURE AUDIT PASS: sprite grid, animation sequence/events, seeded maze");
    }

    private static void AuditNineteenCellStrip()
    {
        const int cellSize = 16;
        const int cellCount = 19;
        Image fixture = Image.CreateEmpty(cellSize * cellCount, cellSize, false, Image.Format.Rgba8);
        fixture.Fill(Colors.Transparent);
        for (int index = 0; index < cellCount; index++)
        {
            Color marker = Color.FromHsv(index / (float)cellCount, 0.8f, 1f);
            fixture.SetPixel((index * cellSize) + 2, 2, marker);
            fixture.SetPixel((index * cellSize) + 13, 13, marker);
        }

        IReadOnlyList<Rect2I> cells = SpriteSheetSlicer.CalculateCells(
            fixture.GetSize(),
            new SpriteSheetGridSpec(new Vector2I(cellSize, cellSize), Vector2I.Zero, Vector2I.Zero)
        );
        Require(cells.Count == cellCount, $"Expected {cellCount} cells, found {cells.Count}.");
        Require(cells[0] == new Rect2I(0, 0, cellSize, cellSize), "First source cell is misaligned.");
        Require(cells[^1] == new Rect2I(288, 0, cellSize, cellSize), "Last source cell is misaligned.");
        Require(cells.All(cell => SpriteSheetSlicer.HasVisiblePixels(fixture, cell)), "A marked fixture cell was lost.");
        for (int index = 1; index < cells.Count; index++)
            Require(!cells[index - 1].Intersects(cells[index]), "Adjacent source cells overlap.");
    }

    private static void AuditArbitraryAnimationSequence()
    {
        int[] source = Enumerable.Range(0, 19).ToArray();
        int[] expected = [2, 7, 8, 9, 10, 11, 12, 13, 14, 8];
        AnimationClipDefinition clip = new(
            "PixelMob attack",
            expected,
            12f,
            false,
            [new AnimationTimelineEvent(3, AnimationTimelineEventKind.Projectile, "default-shot")]
        );

        Require(clip.Resolve(source).SequenceEqual(expected), "Arbitrary animation sequence did not round-trip.");
        Require(clip.Events.Count == 1 && clip.Events[0].SequenceIndex == 3, "Timeline event was not retained.");
        Require(
            AnimationClipDefinition.ExpandRange(0, 2, true).SequenceEqual(new[] { 0, 1, 2, 1, 0 }),
            "Ping-pong range expansion regressed."
        );
    }

    private static void AuditSeededMaze()
    {
        GeneratedGrid first = GridGenerationService.GenerateMaze(31, 21, 8675309);
        GeneratedGrid second = GridGenerationService.GenerateMaze(31, 21, 8675309);
        GeneratedGrid different = GridGenerationService.GenerateMaze(31, 21, 42);
        Require(first.Signature() == second.Signature(), "Identical maze seeds produced different output.");
        Require(first.Signature() != different.Signature(), "Different maze seeds produced identical output.");
        Require(first.IsWalkable(first.Entrance) && first.IsWalkable(first.Exit), "Maze endpoints are blocked.");

        HashSet<Vector2I> visited = [];
        Queue<Vector2I> open = new();
        open.Enqueue(first.Entrance);
        visited.Add(first.Entrance);
        Vector2I[] directions = [Vector2I.Left, Vector2I.Right, Vector2I.Up, Vector2I.Down];
        while (open.Count > 0)
        {
            Vector2I current = open.Dequeue();
            foreach (Vector2I direction in directions)
            {
                Vector2I next = current + direction;
                if (!first.IsWalkable(next) || !visited.Add(next))
                    continue;
                open.Enqueue(next);
            }
        }

        Require(visited.Contains(first.Exit), "Maze exit cannot be reached from its entrance.");
        for (int x = 0; x < first.Width; x++)
            Require(!first.IsWalkable(new Vector2I(x, 0)) && !first.IsWalkable(new Vector2I(x, first.Height - 1)), "Maze opened its horizontal boundary.");
        for (int y = 0; y < first.Height; y++)
            Require(!first.IsWalkable(new Vector2I(0, y)) && !first.IsWalkable(new Vector2I(first.Width - 1, y)), "Maze opened its vertical boundary.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException("FOUNDATION FIXTURE AUDIT FAIL: " + message);
    }
}
