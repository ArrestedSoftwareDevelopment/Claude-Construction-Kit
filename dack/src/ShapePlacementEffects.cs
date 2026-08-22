using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Dack;

public enum ShapePlacementEffectKind
{
    Glow,
    Glitter,
    Explosion,
    LaserTrace
}

/// <summary>
/// Shape-oriented effects service. Correct placement is the event; the shape
/// supplies position, scale, and perimeter so puzzle rules never own particles.
/// The same contract can later serve cards, slots, targets, regions, and UI.
/// </summary>
public sealed class ShapePlacementEffects
{
    private readonly List<ShapePulse> _pulses = [];
    private readonly PsychedelicEffects _particles = new();
    private readonly RandomNumberGenerator _random = new();
    private static readonly Color[] Palette =
    [
        new("#FF2BD6"), new("#00E5FF"), new("#FFF13B"), new("#7DFF4A"),
        new("#FF5C35"), new("#9A5CFF"), new("#FFFFFF")
    ];

    public ShapePlacementEffects() => _random.Randomize();
    public bool HasActiveEffects => _pulses.Count > 0 || _particles.HasActiveEffects;

    public void Clear()
    {
        _pulses.Clear();
        _particles.Clear();
    }

    public void Update(float delta)
    {
        _particles.Update(delta);
        for (int index = _pulses.Count - 1; index >= 0; index--)
        {
            ShapePulse pulse = _pulses[index];
            pulse.Age += delta;
            if (pulse.Age >= pulse.Life)
                _pulses.RemoveAt(index);
        }
    }

    public void Draw(Control canvas)
    {
        foreach (ShapePulse pulse in _pulses)
            DrawPulse(canvas, pulse);
        _particles.Draw(canvas);
    }

    public void CelebratePlacement(Rect2 shape)
        => CelebratePlacement(RectContour(shape));

    public void CelebratePlacement(Vector2[] shape)
    {
        Emit(shape, ShapePlacementEffectKind.Glow);
        Emit(shape, _random.Randf() < 0.58f ? ShapePlacementEffectKind.Glitter : ShapePlacementEffectKind.LaserTrace);
        if (_random.Randf() < 0.35f)
            Emit(shape, ShapePlacementEffectKind.Explosion);
    }

    public void CelebrateCompletion(Rect2 shape)
    {
        foreach (ShapePlacementEffectKind kind in System.Enum.GetValues<ShapePlacementEffectKind>())
            Emit(shape, kind, 1.65f);
        _particles.RoundBanner(shape.GetCenter(), "SCREEN REASSEMBLED", Colors.White);
    }

    public void Emit(Rect2 shape, ShapePlacementEffectKind kind, float intensity = 1f)
        => Emit(RectContour(shape), kind, intensity);

    public void Emit(Vector2[] shape, ShapePlacementEffectKind kind, float intensity = 1f)
    {
        if (shape.Length < 3)
            return;
        Color color = Palette[_random.RandiRange(0, Palette.Length - 1)];
        float life = kind switch
        {
            ShapePlacementEffectKind.Glow => 0.8f,
            ShapePlacementEffectKind.Glitter => 0.9f,
            ShapePlacementEffectKind.LaserTrace => 0.7f,
            _ => 0.65f
        };
        ShapePulse pulse = new(shape, kind, color, life, intensity, _random.RandfRange(0f, 1000f));
        _pulses.Add(pulse);
        if (kind == ShapePlacementEffectKind.Explosion)
            _particles.ImpactBurst(pulse.Center, color, Mathf.Clamp(intensity * 1.25f, 0.7f, 2.3f));
    }

    private static void DrawPulse(Control canvas, ShapePulse pulse)
    {
        float t = Mathf.Clamp(pulse.Age / pulse.Life, 0f, 1f);
        float alpha = Mathf.Pow(1f - t, 1.35f);
        Color color = new(pulse.Color, alpha * 0.86f);
        switch (pulse.Kind)
        {
            case ShapePlacementEffectKind.Glow:
                for (int ring = 0; ring < 4; ring++)
                {
                    float grow = (4f + ring * 5f + t * 18f) * pulse.Intensity;
                    DrawClosedPolyline(canvas, ExpandContour(pulse.Contour, pulse.Center, grow), new Color(color, alpha * (0.5f - ring * 0.08f)), 3f + ring);
                }
                break;
            case ShapePlacementEffectKind.Glitter:
                DrawGlitter(canvas, pulse, t, color);
                break;
            case ShapePlacementEffectKind.LaserTrace:
                DrawLaserTrace(canvas, pulse, t, color);
                break;
            case ShapePlacementEffectKind.Explosion:
                canvas.DrawCircle(pulse.Center, Mathf.Lerp(4f, pulse.Bounds.Size.Length() * 0.22f, t), new Color(color, alpha * 0.18f));
                break;
        }
    }

    private static void DrawGlitter(Control canvas, ShapePulse pulse, float t, Color color)
    {
        const int count = 22;
        float perimeter = PolygonPerimeter(pulse.Contour);
        for (int index = 0; index < count; index++)
        {
            float distance = ((index / (float)count) * perimeter + pulse.Seed + t * 90f) % perimeter;
            Vector2 point = PerimeterPoint(pulse.Contour, distance);
            float wobble = Mathf.Sin(index * 2.37f + pulse.Seed + t * 18f) * 8f * pulse.Intensity;
            point += (point - pulse.Center).Normalized() * wobble;
            canvas.DrawCircle(point, Mathf.Lerp(4.5f, 0.5f, t) * pulse.Intensity, color);
        }
    }

    private static void DrawLaserTrace(Control canvas, ShapePulse pulse, float t, Color color)
    {
        float perimeter = PolygonPerimeter(pulse.Contour);
        float head = Mathf.Lerp(0f, perimeter, Mathf.Min(1f, t * 1.35f));
        int steps = 52;
        Vector2 previous = PerimeterPoint(pulse.Contour, 0f);
        for (int index = 1; index <= steps; index++)
        {
            float distance = perimeter * index / steps;
            if (distance > head)
                break;
            Vector2 next = PerimeterPoint(pulse.Contour, distance);
            canvas.DrawLine(previous, next, new Color(color, color.A * 0.35f), 8f * pulse.Intensity);
            canvas.DrawLine(previous, next, color, 2.2f * pulse.Intensity);
            previous = next;
        }
        canvas.DrawCircle(PerimeterPoint(pulse.Contour, head), 5f * pulse.Intensity, Colors.White);
    }

    private static float PolygonPerimeter(Vector2[] contour)
    {
        float perimeter = 0f;
        for (int index = 0; index < contour.Length; index++)
            perimeter += contour[index].DistanceTo(contour[(index + 1) % contour.Length]);
        return perimeter;
    }

    private static Vector2 PerimeterPoint(Vector2[] contour, float distance)
    {
        float perimeter = PolygonPerimeter(contour);
        distance = Mathf.PosMod(distance, perimeter);
        for (int index = 0; index < contour.Length; index++)
        {
            Vector2 start = contour[index];
            Vector2 end = contour[(index + 1) % contour.Length];
            float length = start.DistanceTo(end);
            if (distance <= length)
                return start.Lerp(end, length <= 0.001f ? 0f : distance / length);
            distance -= length;
        }
        return contour[0];
    }

    private static Vector2[] ExpandContour(Vector2[] contour, Vector2 center, float amount)
        => contour.Select(point => point + (point - center).Normalized() * amount).ToArray();

    private static void DrawClosedPolyline(Control canvas, Vector2[] contour, Color color, float width)
    {
        Vector2[] closed = new Vector2[contour.Length + 1];
        Array.Copy(contour, closed, contour.Length);
        closed[^1] = contour[0];
        canvas.DrawPolyline(closed, color, width, true);
    }

    private static Vector2[] RectContour(Rect2 shape)
        => [shape.Position, new Vector2(shape.End.X, shape.Position.Y), shape.End, new Vector2(shape.Position.X, shape.End.Y)];

    private sealed class ShapePulse(Vector2[] contour, ShapePlacementEffectKind kind, Color color, float life, float intensity, float seed)
    {
        public Vector2[] Contour { get; } = (Vector2[])contour.Clone();
        public Rect2 Bounds { get; } = BoundsFor(contour);
        public Vector2 Center => Bounds.GetCenter();
        public ShapePlacementEffectKind Kind { get; } = kind;
        public Color Color { get; } = color;
        public float Life { get; } = life;
        public float Intensity { get; } = intensity;
        public float Seed { get; } = seed;
        public float Age { get; set; }

        private static Rect2 BoundsFor(Vector2[] points)
        {
            float minX = points.Min(point => point.X);
            float minY = points.Min(point => point.Y);
            float maxX = points.Max(point => point.X);
            float maxY = points.Max(point => point.Y);
            return new Rect2(minX, minY, maxX - minX, maxY - minY);
        }
    }
}
