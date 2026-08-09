using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Dack;

public readonly record struct CloneMutationResult(Rect2I DirtyBounds, int RegionsChanged, int PixelsChanged)
{
    public static CloneMutationResult None => new(new Rect2I(), 0, 0);
}

/// <summary>
/// The sole pixel-erasure path for analyzed Snapshot content. Collision and
/// drawing observe the same RegionRuntimeState changed here.
/// </summary>
public static class WorkingCloneMutationService
{
    public static CloneMutationResult Erase(CapturedPageFrame frame, AnalysisRegion targetRegion)
    {
        Rect2I imageBounds = new(Vector2I.Zero, frame.PixelSize);
        AnalysisRegion[] glyphs;
        if (targetRegion.Kind == AnalysisRegionKind.Glyph)
        {
            glyphs = frame.RegionState.IsActive(targetRegion.Id) ? [targetRegion] : [];
        }
        else if (targetRegion.MemberIds.Length > 0)
        {
            glyphs = targetRegion.MemberIds
                .Select(memberId => frame.Analysis.TryGetRegion(memberId, out AnalysisRegion member) ? member : null)
                .Where(member => member is not null
                    && member.Kind == AnalysisRegionKind.Glyph
                    && frame.RegionState.IsActive(member.Id))
                .Cast<AnalysisRegion>()
                .ToArray();
        }
        else
        {
            glyphs = [];
        }

        int pixelsChanged = 0;
        Rect2I dirty = new();
        foreach (AnalysisRegion glyph in glyphs)
        {
            Rect2I glyphDirty = glyph.Bounds.Grow(1).Intersection(imageBounds);
            pixelsChanged += RestoreAnalyzedInk(frame, glyphDirty);
            frame.RegionState.Deactivate(glyph.Id);
            dirty = Union(dirty, glyphDirty);
        }

        if (glyphs.Length == 0 && frame.RegionState.IsActive(targetRegion.Id))
        {
            Rect2I fallback = targetRegion.Bounds.Grow(1).Intersection(imageBounds);
            pixelsChanged += RestoreAnalyzedInk(frame, fallback);
            dirty = fallback;
        }

        frame.RegionState.Deactivate(targetRegion.Id);
        return new CloneMutationResult(dirty, glyphs.Length, pixelsChanged);
    }

    public static CloneMutationResult Erase(CapturedPageFrame frame, Rect2I requestedBounds)
    {
        Rect2I imageBounds = new(Vector2I.Zero, frame.PixelSize);
        Rect2I target = requestedBounds.Intersection(imageBounds);
        if (target.Size.X <= 0 || target.Size.Y <= 0)
            return CloneMutationResult.None;

        AnalysisRegion[] glyphs = frame.Analysis.Query(target.Grow(2), AnalysisRegionKind.Glyph)
            .Where(region => frame.RegionState.IsActive(region.Id) && MeaningfullyIntersects(region.Bounds, target))
            .ToArray();
        int pixelsChanged = 0;
        Rect2I dirty = new();

        foreach (AnalysisRegion glyph in glyphs)
        {
            Rect2I glyphDirty = glyph.Bounds.Grow(1).Intersection(imageBounds);
            pixelsChanged += RestoreAnalyzedInk(frame, glyphDirty);
            frame.RegionState.Deactivate(glyph.Id);
            dirty = Union(dirty, glyphDirty);
        }

        // Geometry-only fallback: a creator can still damage a missed glyph or
        // icon. It uses the same confidence field instead of a second ink test.
        if (glyphs.Length == 0)
        {
            Rect2I fallback = target.Grow(2).Intersection(imageBounds);
            pixelsChanged += RestoreAnalyzedInk(frame, fallback);
            dirty = fallback;
        }

        return new CloneMutationResult(dirty, glyphs.Length, pixelsChanged);
    }

    private static int RestoreAnalyzedInk(CapturedPageFrame frame, Rect2I bounds)
    {
        int changed = 0;
        Color background = EstimateLocalBackground(frame, bounds);
        for (int y = bounds.Position.Y; y < bounds.End.Y; y++)
        {
            for (int x = bounds.Position.X; x < bounds.End.X; x++)
            {
                if (frame.Analysis.InkAt(x, y) < 24)
                    continue;

                Color current = frame.Image.GetPixel(x, y);
                if (ColorDistance(current, background) < 0.018f)
                    continue;
                frame.Image.SetPixel(x, y, background);
                changed++;
            }
        }
        return changed;
    }

    private static Color EstimateLocalBackground(CapturedPageFrame frame, Rect2I innerBounds)
    {
        Rect2I imageBounds = new(Vector2I.Zero, frame.PixelSize);
        Rect2I ring = innerBounds.Grow(7).Intersection(imageBounds);
        Rect2I excluded = innerBounds.Grow(1).Intersection(imageBounds);
        Dictionary<int, ColorAccumulator> buckets = [];
        for (int y = ring.Position.Y; y < ring.End.Y; y++)
        {
            for (int x = ring.Position.X; x < ring.End.X; x++)
            {
                if (excluded.HasPoint(new Vector2I(x, y)) || frame.Analysis.InkAt(x, y) >= 32)
                    continue;
                Color sample = frame.OriginalImage.GetPixel(x, y);
                int key = Quantize(sample);
                buckets.TryGetValue(key, out ColorAccumulator accumulator);
                accumulator.Add(sample);
                buckets[key] = accumulator;
            }
        }

        if (buckets.Count == 0)
            return frame.Analysis.Background.At(innerBounds.GetCenter().X, innerBounds.GetCenter().Y);
        ColorAccumulator best = buckets.Values.OrderByDescending(bucket => bucket.Count).First();
        return best.Average();
    }

    private static int Quantize(Color color)
    {
        int r = Math.Clamp(Mathf.RoundToInt(color.R * 31f), 0, 31);
        int g = Math.Clamp(Mathf.RoundToInt(color.G * 31f), 0, 31);
        int b = Math.Clamp(Mathf.RoundToInt(color.B * 31f), 0, 31);
        return (r << 10) | (g << 5) | b;
    }

    private static bool MeaningfullyIntersects(Rect2I region, Rect2I target)
    {
        Rect2I overlap = region.Intersection(target);
        if (overlap.Size.X <= 0 || overlap.Size.Y <= 0)
            return false;
        if (target.HasPoint(region.GetCenter()) || region.HasPoint(target.GetCenter()))
            return true;
        int overlapArea = overlap.Size.X * overlap.Size.Y;
        int smallerArea = Math.Max(1, Math.Min(region.Size.X * region.Size.Y, target.Size.X * target.Size.Y));
        return overlapArea / (float)smallerArea >= 0.12f;
    }

    private static Rect2I Union(Rect2I left, Rect2I right)
    {
        if (left.Size.X <= 0 || left.Size.Y <= 0)
            return right;
        int minX = Math.Min(left.Position.X, right.Position.X);
        int minY = Math.Min(left.Position.Y, right.Position.Y);
        int maxX = Math.Max(left.End.X, right.End.X);
        int maxY = Math.Max(left.End.Y, right.End.Y);
        return new Rect2I(minX, minY, maxX - minX, maxY - minY);
    }

    private static float ColorDistance(Color a, Color b)
        => (Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B)) / 3f;

    private struct ColorAccumulator
    {
        private float _r, _g, _b, _a;
        public int Count { get; private set; }
        public void Add(Color color) { _r += color.R; _g += color.G; _b += color.B; _a += color.A; Count++; }
        public readonly Color Average() => Count == 0 ? Colors.White : new Color(_r / Count, _g / Count, _b / Count, _a / Count);
    }
}
