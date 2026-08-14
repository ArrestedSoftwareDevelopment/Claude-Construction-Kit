using Godot;
using System;
using System.Collections.Generic;

namespace Dack;

/// <summary>
/// Describes a regular sprite-sheet grid without making assumptions about the
/// artwork inside each cell. A zero column or row count means "use every full
/// cell that fits"; partial cells are never admitted.
/// </summary>
public readonly record struct SpriteSheetGridSpec(
    Vector2I CellSize,
    Vector2I Origin,
    Vector2I Gap,
    int Columns = 0,
    int Rows = 0
);

/// <summary>
/// Shared, deterministic source-rectangle generation for the runtime importer
/// and the future interactive intake grid. It deliberately separates geometry
/// from texture creation so the same rules are cheap to test and preview.
/// </summary>
public static class SpriteSheetSlicer
{
    public static IReadOnlyList<Rect2I> CalculateCells(Vector2I imageSize, SpriteSheetGridSpec spec)
    {
        if (imageSize.X <= 0 || imageSize.Y <= 0)
            throw new ArgumentOutOfRangeException(nameof(imageSize), "Image dimensions must be positive.");
        if (spec.CellSize.X <= 0 || spec.CellSize.Y <= 0)
            throw new ArgumentOutOfRangeException(nameof(spec), "Cell dimensions must be positive.");
        if (spec.Origin.X < 0 || spec.Origin.Y < 0 || spec.Gap.X < 0 || spec.Gap.Y < 0)
            throw new ArgumentOutOfRangeException(nameof(spec), "Origin and gap values cannot be negative.");

        int availableWidth = imageSize.X - spec.Origin.X;
        int availableHeight = imageSize.Y - spec.Origin.Y;
        int maximumColumns = FullCellCount(availableWidth, spec.CellSize.X, spec.Gap.X);
        int maximumRows = FullCellCount(availableHeight, spec.CellSize.Y, spec.Gap.Y);
        int columns = spec.Columns > 0 ? spec.Columns : maximumColumns;
        int rows = spec.Rows > 0 ? spec.Rows : maximumRows;

        if (columns <= 0 || rows <= 0)
            return [];
        if (columns > maximumColumns || rows > maximumRows)
            throw new ArgumentOutOfRangeException(nameof(spec),
                $"Requested {columns}x{rows} cells, but only {maximumColumns}x{maximumRows} full cells fit.");

        List<Rect2I> cells = new(columns * rows);
        int strideX = spec.CellSize.X + spec.Gap.X;
        int strideY = spec.CellSize.Y + spec.Gap.Y;
        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                Vector2I position = spec.Origin + new Vector2I(column * strideX, row * strideY);
                cells.Add(new Rect2I(position, spec.CellSize));
            }
        }

        return cells;
    }

    public static bool HasVisiblePixels(Image image, Rect2I source, float alphaThreshold = 0.03f)
    {
        int xMax = Math.Min(image.GetWidth(), source.End.X);
        int yMax = Math.Min(image.GetHeight(), source.End.Y);
        for (int y = Math.Max(0, source.Position.Y); y < yMax; y++)
        {
            for (int x = Math.Max(0, source.Position.X); x < xMax; x++)
            {
                if (image.GetPixel(x, y).A > alphaThreshold)
                    return true;
            }
        }

        return false;
    }

    private static int FullCellCount(int available, int cell, int gap)
        => available < cell ? 0 : 1 + ((available - cell) / (cell + gap));
}
