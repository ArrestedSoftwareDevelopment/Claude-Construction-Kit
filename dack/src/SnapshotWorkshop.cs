using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Dack;

public sealed record SnapshotWorkshopCommit(
    Rect2I ApplicationBoundary,
    IReadOnlyList<Rect2I> Words,
    IReadOnlyList<Rect2I> Paragraphs,
    bool PlatformerFloor);

/// <summary>
/// A full-screen, derived view of an immutable Snapshot. It edits only native-
/// coordinate intake regions. Automatic word registration remains an internal
/// analysis layer; committing produces creator-confirmed boundary guides;
/// it never repaints or resizes the source image.
/// </summary>
public partial class SnapshotWorkshop : Control
{
    private readonly SnapshotWorkshopCanvas _canvas = new();
    private readonly Label _status = new();
    private readonly Label _selection = new();
    private readonly CheckBox _platformerFloor = new() { Text = "Use lower boundary as floor", ButtonPressed = true };
    private SnapshotWorkshopSource? _source;

    public event Action? CloseRequested;
    public event Action<SnapshotWorkshopCommit>? CommitRequested;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        ZIndex = 900;

        ColorRect backdrop = new() { Color = new Color("#111820") };
        backdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(backdrop);

        VBoxContainer root = new();
        root.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        root.AddThemeConstantOverride("separation", 0);
        AddChild(root);

        PanelContainer header = Panel("#202A34");
        header.CustomMinimumSize = new Vector2(0, 58);
        root.AddChild(header);
        MarginContainer headerMargin = Margin(16, 10, 12, 10);
        header.AddChild(headerMargin);
        HBoxContainer headerRow = new();
        headerRow.AddThemeConstantOverride("separation", 8);
        headerMargin.AddChild(headerRow);

        Label title = Label("DACK  //  SNAPSHOT WORKSHOP", 19, "#F7F5EF");
        title.ThemeTypeVariation = "DackChromeHeading";
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        headerRow.AddChild(title);
        headerRow.AddChild(ActionButton("Fit", () => _canvas.FitImage()));
        headerRow.AddChild(ActionButton("−", () => _canvas.ZoomBy(0.82f)));
        headerRow.AddChild(ActionButton("+", () => _canvas.ZoomBy(1.22f)));
        Button close = ActionButton("Close", () => CloseRequested?.Invoke());
        close.ThemeTypeVariation = "DackDangerButton";
        headerRow.AddChild(close);

        HSplitContainer body = new()
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
            SplitOffsets = [1280]
        };
        root.AddChild(body);

        PanelContainer canvasPanel = Panel("#0B1016");
        canvasPanel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        canvasPanel.SizeFlagsVertical = SizeFlags.ExpandFill;
        canvasPanel.AddChild(_canvas);
        _canvas.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        body.AddChild(canvasPanel);

        PanelContainer tools = Panel("#F2EFE8");
        tools.CustomMinimumSize = new Vector2(310, 0);
        body.AddChild(tools);
        MarginContainer toolsMargin = Margin(14, 14, 14, 14);
        tools.AddChild(toolsMargin);
        VBoxContainer toolColumn = new();
        toolColumn.AddThemeConstantOverride("separation", 8);
        toolsMargin.AddChild(toolColumn);

        toolColumn.AddChild(Label("PLAYFIELD REGION", 16, "#202A34"));
        toolColumn.AddChild(Note(
            "Drag the orange corners to choose the part of the captured application that belongs to the game. Word registration, OCR, collision, and erasure are automatic and remain hidden."));
        toolColumn.AddChild(ActionButton("Adjust Playfield Boundary", () => _canvas.Mode = WorkshopEditMode.ApplicationBoundary));
        toolColumn.AddChild(_platformerFloor);
        toolColumn.AddChild(Label("CREATOR REGIONS", 16, "#202A34"));
        toolColumn.AddChild(Note(
            "Draw a paragraph or other major text block here. After intake it becomes a clone-safe object that can be dragged, scaled, and rotated over the playfield."));
        toolColumn.AddChild(ActionButton("Draw Paragraph Object", () => _canvas.Mode = WorkshopEditMode.AddParagraph));
        toolColumn.AddChild(Note(
            "Creator-drawn gameplay regions will live on this layer without exposing the internal word map or changing the source pixels."));

        Control spacer = new() { SizeFlagsVertical = SizeFlags.ExpandFill };
        toolColumn.AddChild(spacer);
        Button commit = ActionButton("Use Snapshot Region", Commit);
        commit.ThemeTypeVariation = "DackPrimaryButton";
        toolColumn.AddChild(commit);

        PanelContainer footer = Panel("#202A34");
        footer.CustomMinimumSize = new Vector2(0, 32);
        root.AddChild(footer);
        MarginContainer footerMargin = Margin(12, 5, 12, 5);
        footer.AddChild(footerMargin);
        _status.Text = "Preparing Snapshot proposals…";
        _status.AddThemeColorOverride("font_color", new Color("#C7D2DC"));
        _status.AddThemeFontSizeOverride("font_size", 12);
        footerMargin.AddChild(_status);

        _canvas.SelectionChanged += OnSelectionChanged;
        _canvas.RegionsChanged += UpdateStatus;
        _canvas.ViewChanged += UpdateStatus;
        _canvas.Mode = WorkshopEditMode.ApplicationBoundary;
        if (_source is not null)
            LoadSource(_source);
    }

    public void Configure(SnapshotWorkshopSource source)
    {
        _source = source;
        if (IsNodeReady())
            LoadSource(source);
    }

    private void LoadSource(SnapshotWorkshopSource source)
    {
        _canvas.SetSource(source.Texture, source.PixelSize, source.ApplicationBoundary, source.ProposedWords);
        UpdateStatus();
    }

    private void ResetProposals()
    {
        if (_source is null)
            return;
        _canvas.SetRegions(_source.ProposedWords);
        UpdateStatus();
    }

    private void Commit()
    {
        Rect2I[] regions = _canvas.GetRegions();
        if (regions.Length == 0)
        {
            _status.Text = "No words were registered inside this capture. Adjust the boundary or refresh the Snapshot analysis.";
            return;
        }
        if (_canvas.OverlapCount > 0)
        {
            _status.Text = $"Automatic analysis found {_canvas.OverlapCount} overlapping word faces. Refresh the Snapshot analysis before using this region.";
            return;
        }
        CommitRequested?.Invoke(new SnapshotWorkshopCommit(
            _canvas.ApplicationBoundary,
            regions,
            _canvas.GetParagraphs(),
            _platformerFloor.ButtonPressed));
    }

    private void OnSelectionChanged(Rect2I? bounds)
    {
        _selection.Text = bounds is Rect2I rect
            ? $"X {rect.Position.X}   Y {rect.Position.Y}\nW {rect.Size.X}   H {rect.Size.Y}"
            : "No word cell selected.";
        UpdateStatus();
    }

    private void UpdateStatus()
    {
        string name = _source?.SourceName ?? "No Snapshot";
        _status.Text = $"{name}  •  {_canvas.RegionCount} registered words  •  {_canvas.ZoomPercent}% view  •  source pixels remain unchanged";
    }

    private static PanelContainer Panel(string color)
    {
        PanelContainer panel = new();
        panel.AddThemeStyleboxOverride("panel", DackUiTheme.Surface(color, "#465765", 0, 1));
        return panel;
    }

    private static Button ActionButton(string text, Action action)
    {
        Button button = new()
        {
            Text = text,
            CustomMinimumSize = new Vector2(38, 34),
            SizeFlagsHorizontal = SizeFlags.ShrinkBegin
        };
        button.Pressed += action;
        return button;
    }

    private static Label Label(string text, int size, string color)
    {
        Label label = new() { Text = text };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color(color));
        return label;
    }

    private static Label Note(string text)
    {
        Label label = Label(text, 12, "#4C5965");
        label.ThemeTypeVariation = "DackMutedLabel";
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return label;
    }

    private static MarginContainer Margin(int left, int top, int right, int bottom)
    {
        MarginContainer margin = new();
        margin.AddThemeConstantOverride("margin_left", left);
        margin.AddThemeConstantOverride("margin_top", top);
        margin.AddThemeConstantOverride("margin_right", right);
        margin.AddThemeConstantOverride("margin_bottom", bottom);
        return margin;
    }

    private static StyleBoxFlat Style(string color, int radius)
    {
        StyleBoxFlat style = new() { BgColor = new Color(color) };
        style.SetCornerRadiusAll(radius);
        return style;
    }
}

public enum WorkshopEditMode
{
    Select,
    MovePoint,
    ApplicationBoundary,
    AddWord,
    SplitWord,
    AddParagraph
}

public partial class SnapshotWorkshopCanvas : Control
{
    private readonly List<Rect2I> _regions = [];
    private readonly List<Rect2I> _paragraphs = [];
    private Texture2D? _texture;
    private Vector2I _sourceSize;
    private float _zoom = 1f;
    private Vector2 _offset;
    private bool _fitPending;
    private int _selected = -1;
    private int _dragMode;
    private Vector2 _dragStartSource;
    private Rect2I _dragStartBounds;
    private Vector2 _panStart;
    private Vector2 _panStartOffset;
    private Rect2 _draft;
    private WorkshopEditMode _mode;
    private Rect2I _applicationBoundary;
    private GridPoint? _dragPoint;
    private Rect2I[] _pointStartRegions = [];
    private Rect2I _boundaryStart;
    private int _boundaryCorner = -1;

    public event Action<Rect2I?>? SelectionChanged;
    public event Action? RegionsChanged;
    public event Action? ViewChanged;

    public int RegionCount => _regions.Count;
    public int OverlapCount => CountOverlaps();
    public Rect2I ApplicationBoundary => _applicationBoundary;
    public int ZoomPercent => Mathf.RoundToInt(_zoom * 100f);
    public WorkshopEditMode Mode
    {
        get => _mode;
        set
        {
            _mode = value;
            MouseDefaultCursorShape = value is WorkshopEditMode.AddWord or WorkshopEditMode.MovePoint
                ? CursorShape.Cross
                : CursorShape.Arrow;
            QueueRedraw();
        }
    }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;
        FocusMode = FocusModeEnum.All;
        ClipContents = true;
        Resized += () =>
        {
            if (_fitPending || _sourceSize == Vector2I.Zero)
                FitImage();
        };
        _fitPending = true;
    }

    public void SetSource(Texture2D texture, Vector2I sourceSize, Rect2I applicationBoundary, IReadOnlyList<Rect2I> regions)
    {
        _texture = texture;
        _sourceSize = sourceSize;
        _applicationBoundary = ClampBoundary(applicationBoundary);
        _paragraphs.Clear();
        SetRegions(regions);
        _fitPending = true;
        CallDeferred(nameof(FitImage));
    }

    public void SetRegions(IReadOnlyList<Rect2I> regions)
    {
        _regions.Clear();
        _regions.AddRange(regions.Where(IsUsable).Select(ClampToSource));
        _selected = -1;
        SelectionChanged?.Invoke(null);
        RegionsChanged?.Invoke();
        QueueRedraw();
    }

    public Rect2I[] GetRegions() => _regions.OrderBy(rect => rect.Position.Y).ThenBy(rect => rect.Position.X).ToArray();
    public Rect2I[] GetParagraphs() => _paragraphs.ToArray();

    public void FitImage()
    {
        if (_sourceSize.X <= 0 || _sourceSize.Y <= 0 || Size.X <= 0 || Size.Y <= 0)
            return;
        _zoom = Math.Min((Size.X - 24f) / _sourceSize.X, (Size.Y - 24f) / _sourceSize.Y);
        _zoom = Mathf.Clamp(_zoom, 0.1f, 8f);
        _offset = (Size - new Vector2(_sourceSize.X, _sourceSize.Y) * _zoom) * 0.5f;
        _fitPending = false;
        ViewChanged?.Invoke();
        QueueRedraw();
    }

    public void ZoomBy(float factor)
    {
        ZoomAt(Size * 0.5f, factor);
    }

    public void DeleteSelected()
    {
        if (_selected < 0 || _selected >= _regions.Count)
            return;
        _regions.RemoveAt(_selected);
        _selected = -1;
        SelectionChanged?.Invoke(null);
        RegionsChanged?.Invoke();
        QueueRedraw();
    }

    public void MergeSelectedRight()
    {
        if (_selected < 0 || _selected >= _regions.Count)
            return;
        Rect2I selected = _regions[_selected];
        int neighbor = -1;
        int bestGap = int.MaxValue;
        for (int i = 0; i < _regions.Count; i++)
        {
            if (i == _selected)
                continue;
            Rect2I candidate = _regions[i];
            int overlap = Math.Min(selected.End.Y, candidate.End.Y) - Math.Max(selected.Position.Y, candidate.Position.Y);
            int gap = candidate.Position.X - selected.End.X;
            if (overlap > Math.Min(selected.Size.Y, candidate.Size.Y) / 3 && gap >= -2 && gap < bestGap)
            {
                neighbor = i;
                bestGap = gap;
            }
        }
        if (neighbor < 0)
            return;
        Rect2I merged = selected.Merge(_regions[neighbor]);
        int keep = Math.Min(_selected, neighbor);
        int remove = Math.Max(_selected, neighbor);
        _regions[keep] = merged;
        _regions.RemoveAt(remove);
        _selected = keep;
        SelectionChanged?.Invoke(merged);
        RegionsChanged?.Invoke();
        QueueRedraw();
    }

    public override void _GuiInput(InputEvent inputEvent)
    {
        if (inputEvent is InputEventMouseButton button)
        {
            if (button.ButtonIndex == MouseButton.WheelUp && button.Pressed)
            {
                ZoomAt(button.Position, 1.16f);
                AcceptEvent();
                return;
            }
            if (button.ButtonIndex == MouseButton.WheelDown && button.Pressed)
            {
                ZoomAt(button.Position, 0.86f);
                AcceptEvent();
                return;
            }
            if (button.ButtonIndex == MouseButton.Middle)
            {
                if (button.Pressed)
                {
                    _dragMode = 3;
                    _panStart = button.Position;
                    _panStartOffset = _offset;
                }
                else if (_dragMode == 3)
                    _dragMode = 0;
                AcceptEvent();
                return;
            }
            if (button.ButtonIndex == MouseButton.Left)
            {
                GrabFocus();
                if (button.Pressed)
                    BeginLeftAction(button.Position);
                else
                    EndLeftAction(button.Position);
                AcceptEvent();
                return;
            }
        }
        else if (inputEvent is InputEventMouseMotion motion && _dragMode != 0)
        {
            ContinueDrag(motion.Position);
            AcceptEvent();
        }
        else if (inputEvent is InputEventKey key && key.Pressed && !key.Echo)
        {
            if (key.Keycode == Key.Delete || key.Keycode == Key.Backspace)
            {
                DeleteSelected();
                AcceptEvent();
                return;
            }
            Vector2I delta = key.Keycode switch
            {
                Key.Left => Vector2I.Left,
                Key.Right => Vector2I.Right,
                Key.Up => Vector2I.Up,
                Key.Down => Vector2I.Down,
                _ => Vector2I.Zero
            };
            if (delta != Vector2I.Zero && _selected >= 0)
            {
                Rect2I rect = _regions[_selected];
                rect = key.ShiftPressed
                    ? new Rect2I(rect.Position, new Vector2I(Math.Max(2, rect.Size.X + delta.X), Math.Max(2, rect.Size.Y + delta.Y)))
                    : new Rect2I(rect.Position + delta, rect.Size);
                _regions[_selected] = ClampToSource(rect);
                SelectionChanged?.Invoke(_regions[_selected]);
                RegionsChanged?.Invoke();
                QueueRedraw();
                AcceptEvent();
            }
        }
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("#0B1016"), true);
        if (_texture is null)
            return;
        Rect2 imageRect = new(_offset, new Vector2(_sourceSize.X, _sourceSize.Y) * _zoom);
        DrawTextureRect(_texture, imageRect, false);

        DrawApplicationBoundary();
        foreach (Rect2I paragraph in _paragraphs)
        {
            Rect2 rect = ToScreen(paragraph);
            DrawRect(rect, new Color("#5CB8A7"), false, 2.2f);
            DrawString(ThemeDB.FallbackFont, rect.Position + new Vector2(4f, 16f), "PARAGRAPH OBJECT", HorizontalAlignment.Left, -1f, 12, new Color("#5CB8A7"));
        }
        if (_dragMode == 7 && _draft.Size.LengthSquared() > 0f)
        {
            Rect2 draftScreen = new(_offset + _draft.Position * _zoom, _draft.Size * _zoom);
            DrawRect(draftScreen, new Color("#FFF0A8"), false, 2f);
        }
    }

    private void DrawVariableWordGrid()
    {
        Color gridColor = new(0.1f, 0.86f, 0.96f, 0.78f);
        foreach (List<Rect2I> segment in BuildGridSegments())
            DrawGridSegment(segment, gridColor);
    }

    private List<List<Rect2I>> BuildGridSegments()
    {
        List<List<Rect2I>> segments = [];
        foreach (List<Rect2I> row in BuildGridRows())
        {
            List<Rect2I> ordered = row.OrderBy(rect => rect.Position.X).ToList();
            int segmentStart = 0;
            for (int i = 1; i <= ordered.Count; i++)
            {
                int rowHeight = ordered.Skip(segmentStart).Take(i - segmentStart)
                    .Select(rect => rect.Size.Y).DefaultIfEmpty(12).Max();
                int maximumBridge = Math.Max(36, rowHeight * 5);
                bool split = i == ordered.Count
                    || ordered[i].Position.X - ordered[i - 1].End.X > maximumBridge;
                if (!split)
                    continue;
                segments.Add(ordered.GetRange(segmentStart, i - segmentStart));
                segmentStart = i;
            }
        }
        return segments;
    }

    private void DrawApplicationBoundary()
    {
        Rect2 boundary = ToScreen(_applicationBoundary);
        Color color = new("#FF9D2E");
        DrawRect(boundary, color, false, _mode == WorkshopEditMode.ApplicationBoundary ? 2.4f : 1.2f);
        if (_mode != WorkshopEditMode.ApplicationBoundary)
            return;
        foreach (Vector2 corner in BoundaryCorners(boundary))
            DrawCircle(corner, 5.5f, color);
    }

    private void DrawGridPoints()
    {
        Color pointColor = new("#FFF06A");
        foreach (GridPoint point in BuildGridPoints())
            DrawCircle(_offset + point.Source * _zoom, 3.8f, pointColor);
    }

    private List<GridPoint> BuildGridPoints()
    {
        List<GridPoint> points = [];
        foreach (List<Rect2I> segment in BuildGridSegments())
        {
            int top = segment.Min(rect => rect.Position.Y);
            int bottom = segment.Max(rect => rect.End.Y);
            int[] indices = segment.SelectMany(rect => _regions
                    .Select((candidate, index) => (candidate, index))
                    .Where(pair => pair.candidate == rect)
                    .Select(pair => pair.index))
                .Distinct()
                .ToArray();
            foreach (int x in segment.SelectMany(rect => new[] { rect.Position.X, rect.End.X }).Distinct())
            {
                int[] leftEdges = indices.Where(index => _regions[index].Position.X == x).ToArray();
                int[] rightEdges = indices.Where(index => _regions[index].End.X == x).ToArray();
                points.Add(new GridPoint(new Vector2(x, top), indices, leftEdges, rightEdges, true));
                points.Add(new GridPoint(new Vector2(x, bottom), indices, leftEdges, rightEdges, false));
            }
        }
        return points;
    }

    private List<List<Rect2I>> BuildGridRows()
    {
        List<List<Rect2I>> rows = [];
        foreach (Rect2I region in _regions.OrderBy(rect => rect.End.Y).ThenBy(rect => rect.Position.X))
        {
            List<Rect2I>? match = null;
            foreach (List<Rect2I> row in rows)
            {
                int baseline = Mathf.RoundToInt(row.Average(rect => rect.End.Y));
                int rowHeight = row.Max(rect => rect.Size.Y);
                int tolerance = Math.Max(2, Mathf.RoundToInt(Math.Max(rowHeight, region.Size.Y) * 0.24f));
                if (Math.Abs(baseline - region.End.Y) <= tolerance)
                {
                    match = row;
                    break;
                }
            }

            if (match is null)
                rows.Add([region]);
            else
                match.Add(region);
        }
        return rows;
    }

    private void DrawGridSegment(IReadOnlyList<Rect2I> cells, Color color)
    {
        if (cells.Count == 0)
            return;
        int left = cells.Min(rect => rect.Position.X);
        int right = cells.Max(rect => rect.End.X);
        int top = cells.Min(rect => rect.Position.Y);
        int bottom = cells.Max(rect => rect.End.Y);
        Vector2 topLeft = _offset + new Vector2(left, top) * _zoom;
        Vector2 topRight = _offset + new Vector2(right, top) * _zoom;
        Vector2 bottomLeft = _offset + new Vector2(left, bottom) * _zoom;
        Vector2 bottomRight = _offset + new Vector2(right, bottom) * _zoom;
        DrawLine(topLeft, topRight, color, 1.2f);
        DrawLine(bottomLeft, bottomRight, color, 1.2f);

        HashSet<int> separators = [];
        foreach (Rect2I cell in cells)
        {
            separators.Add(cell.Position.X);
            separators.Add(cell.End.X);
        }
        foreach (int x in separators)
        {
            Vector2 start = _offset + new Vector2(x, top) * _zoom;
            Vector2 end = _offset + new Vector2(x, bottom) * _zoom;
            DrawLine(start, end, color, 1.2f);
        }
    }

    private void BeginLeftAction(Vector2 screen)
    {
        Vector2 source = ToSource(screen);
        if (_mode == WorkshopEditMode.MovePoint)
        {
            float radius = 11f / Math.Max(0.1f, _zoom);
            _dragPoint = BuildGridPoints()
                .OrderBy(point => point.Source.DistanceTo(source))
                .FirstOrDefault(point => point.Source.DistanceTo(source) <= radius);
            if (_dragPoint is not null)
            {
                _dragMode = 5;
                _dragStartSource = source;
                _pointStartRegions = _regions.ToArray();
            }
            return;
        }
        if (_mode == WorkshopEditMode.ApplicationBoundary)
        {
            Rect2 screenBoundary = ToScreen(_applicationBoundary);
            Vector2[] corners = BoundaryCorners(screenBoundary);
            _boundaryCorner = Enumerable.Range(0, corners.Length)
                .OrderBy(index => corners[index].DistanceTo(screen))
                .First();
            if (corners[_boundaryCorner].DistanceTo(screen) <= 18f)
            {
                _dragMode = 6;
                _dragStartSource = source;
                _boundaryStart = _applicationBoundary;
            }
            return;
        }
        if (_mode == WorkshopEditMode.AddWord)
        {
            _dragMode = 4;
            _dragStartSource = source;
            _draft = new Rect2(source, Vector2.Zero);
            return;
        }
        if (_mode == WorkshopEditMode.AddParagraph)
        {
            _dragMode = 7;
            _dragStartSource = source;
            _draft = new Rect2(source, Vector2.Zero);
            return;
        }
        if (_mode == WorkshopEditMode.SplitWord)
        {
            int hit = FindRegion(source);
            if (hit >= 0)
                SplitRegionAt(hit, Mathf.RoundToInt(source.X));
            Mode = WorkshopEditMode.Select;
            return;
        }

        _selected = FindRegion(source);
        SelectionChanged?.Invoke(_selected >= 0 ? _regions[_selected] : null);
        if (_selected < 0)
        {
            QueueRedraw();
            return;
        }
        Rect2 selectedScreen = ToScreen(_regions[_selected]);
        _dragMode = selectedScreen.End.DistanceTo(screen) <= 14f ? 2 : 1;
        _dragStartSource = source;
        _dragStartBounds = _regions[_selected];
        QueueRedraw();
    }

    private void ContinueDrag(Vector2 screen)
    {
        if (_dragMode == 3)
        {
            _offset = _panStartOffset + screen - _panStart;
            ViewChanged?.Invoke();
            QueueRedraw();
            return;
        }
        Vector2 source = ToSource(screen);
        if (_dragMode is 4 or 7)
        {
            _draft = RectFromPoints(_dragStartSource, source);
            QueueRedraw();
            return;
        }
        if (_dragMode == 5 && _dragPoint is not null)
        {
            MoveGridPoint(source);
            return;
        }
        if (_dragMode == 6)
        {
            MoveBoundaryCorner(source);
            return;
        }
        if (_selected < 0 || _selected >= _regions.Count)
            return;
        Vector2I delta = new(
            Mathf.RoundToInt(source.X - _dragStartSource.X),
            Mathf.RoundToInt(source.Y - _dragStartSource.Y));
        Rect2I changed = _dragMode == 2
            ? new Rect2I(_dragStartBounds.Position, new Vector2I(
                Math.Max(2, _dragStartBounds.Size.X + delta.X),
                Math.Max(2, _dragStartBounds.Size.Y + delta.Y)))
            : new Rect2I(_dragStartBounds.Position + delta, _dragStartBounds.Size);
        _regions[_selected] = ClampToSource(changed);
        SelectionChanged?.Invoke(_regions[_selected]);
        QueueRedraw();
    }

    private void EndLeftAction(Vector2 screen)
    {
        if (_dragMode == 4)
        {
            Rect2 rect = RectFromPoints(_dragStartSource, ToSource(screen));
            Rect2I native = ClampToSource(ToRect2I(rect));
            if (IsUsable(native))
            {
                _regions.Add(native);
                _selected = _regions.Count - 1;
                SelectionChanged?.Invoke(native);
                RegionsChanged?.Invoke();
            }
            _draft = new Rect2();
            Mode = WorkshopEditMode.Select;
        }
        else if (_dragMode == 7)
        {
            Rect2 rect = RectFromPoints(_dragStartSource, ToSource(screen));
            Rect2I native = ClampToSource(ToRect2I(rect));
            if (native.Size.X >= 12 && native.Size.Y >= 8)
            {
                _paragraphs.Add(native);
                RegionsChanged?.Invoke();
            }
            _draft = new Rect2();
            Mode = WorkshopEditMode.ApplicationBoundary;
        }
        else if (_dragMode is 1 or 2 or 5 or 6)
            RegionsChanged?.Invoke();
        _dragMode = 0;
        QueueRedraw();
    }

    private void SplitRegionAt(int index, int sourceX)
    {
        Rect2I original = _regions[index];
        int splitX = Math.Clamp(sourceX, original.Position.X + 2, original.End.X - 2);
        if (splitX <= original.Position.X + 1 || splitX >= original.End.X - 1)
            return;
        Rect2I left = new(original.Position, new Vector2I(splitX - original.Position.X, original.Size.Y));
        Rect2I right = new(new Vector2I(splitX, original.Position.Y), new Vector2I(original.End.X - splitX, original.Size.Y));
        _regions[index] = left;
        _regions.Insert(index + 1, right);
        _selected = index + 1;
        SelectionChanged?.Invoke(right);
        RegionsChanged?.Invoke();
        QueueRedraw();
    }

    private int FindRegion(Vector2 source)
    {
        int found = -1;
        int smallestArea = int.MaxValue;
        for (int i = 0; i < _regions.Count; i++)
        {
            if (!_regions[i].HasPoint(new Vector2I(Mathf.FloorToInt(source.X), Mathf.FloorToInt(source.Y))))
                continue;
            int area = _regions[i].Size.X * _regions[i].Size.Y;
            if (area < smallestArea)
            {
                found = i;
                smallestArea = area;
            }
        }
        return found;
    }

    private void MoveGridPoint(Vector2 source)
    {
        if (_dragPoint is null || _pointStartRegions.Length != _regions.Count)
            return;
        Vector2I delta = new(
            Mathf.RoundToInt(source.X - _dragStartSource.X),
            Mathf.RoundToInt(source.Y - _dragStartSource.Y));
        HashSet<int> affected = _dragPoint.RowIndices
            .Concat(_dragPoint.LeftEdgeIndices)
            .Concat(_dragPoint.RightEdgeIndices)
            .ToHashSet();
        int targetY = Mathf.RoundToInt(_dragPoint.Source.Y) + delta.Y;
        foreach (int index in affected)
        {
            Rect2I original = _pointStartRegions[index];
            int left = original.Position.X;
            int right = original.End.X;
            int top = original.Position.Y;
            int bottom = original.End.Y;
            if (_dragPoint.LeftEdgeIndices.Contains(index))
                left = Math.Min(right - 2, left + delta.X);
            if (_dragPoint.RightEdgeIndices.Contains(index))
                right = Math.Max(left + 2, right + delta.X);
            if (_dragPoint.IsTop)
                top = Math.Min(bottom - 2, targetY);
            else
                bottom = Math.Max(top + 2, targetY);
            _regions[index] = ClampToSource(new Rect2I(left, top, right - left, bottom - top));
        }
        SelectionChanged?.Invoke(null);
        QueueRedraw();
    }

    private void MoveBoundaryCorner(Vector2 source)
    {
        Vector2I delta = new(
            Mathf.RoundToInt(source.X - _dragStartSource.X),
            Mathf.RoundToInt(source.Y - _dragStartSource.Y));
        int left = _boundaryStart.Position.X;
        int top = _boundaryStart.Position.Y;
        int right = _boundaryStart.End.X;
        int bottom = _boundaryStart.End.Y;
        if (_boundaryCorner is 0 or 2)
            left = Math.Min(right - 8, left + delta.X);
        else
            right = Math.Max(left + 8, right + delta.X);
        if (_boundaryCorner is 0 or 1)
            top = Math.Min(bottom - 8, top + delta.Y);
        else
            bottom = Math.Max(top + 8, bottom + delta.Y);
        _applicationBoundary = ClampBoundary(new Rect2I(left, top, right - left, bottom - top));
        QueueRedraw();
    }

    private int CountOverlaps()
    {
        int count = 0;
        for (int i = 0; i < _regions.Count; i++)
        {
            for (int j = i + 1; j < _regions.Count; j++)
            {
                Rect2I overlap = _regions[i].Intersection(_regions[j]);
                if (overlap.Size.X > 0 && overlap.Size.Y > 0)
                    count++;
            }
        }
        return count;
    }

    private void ZoomAt(Vector2 screenPoint, float factor)
    {
        Vector2 sourcePoint = ToSource(screenPoint);
        _zoom = Mathf.Clamp(_zoom * factor, 0.1f, 8f);
        _offset = screenPoint - sourcePoint * _zoom;
        ViewChanged?.Invoke();
        QueueRedraw();
    }

    private Rect2 ToScreen(Rect2I source) => new(_offset + new Vector2(source.Position.X, source.Position.Y) * _zoom, new Vector2(source.Size.X, source.Size.Y) * _zoom);
    private Vector2 ToSource(Vector2 screen) => (screen - _offset) / Math.Max(0.001f, _zoom);

    private Rect2I ClampToSource(Rect2I rect)
    {
        if (_sourceSize == Vector2I.Zero)
            return rect;
        int width = Math.Clamp(rect.Size.X, 2, _sourceSize.X);
        int height = Math.Clamp(rect.Size.Y, 2, _sourceSize.Y);
        int x = Math.Clamp(rect.Position.X, 0, Math.Max(0, _sourceSize.X - width));
        int y = Math.Clamp(rect.Position.Y, 0, Math.Max(0, _sourceSize.Y - height));
        return new Rect2I(x, y, width, height);
    }

    private Rect2I ClampBoundary(Rect2I rect)
    {
        if (_sourceSize == Vector2I.Zero)
            return rect;
        int width = Math.Clamp(rect.Size.X, 8, _sourceSize.X);
        int height = Math.Clamp(rect.Size.Y, 8, _sourceSize.Y);
        int x = Math.Clamp(rect.Position.X, 0, Math.Max(0, _sourceSize.X - width));
        int y = Math.Clamp(rect.Position.Y, 0, Math.Max(0, _sourceSize.Y - height));
        return new Rect2I(x, y, width, height);
    }

    private static Vector2[] BoundaryCorners(Rect2 rect) =>
    [
        rect.Position,
        new Vector2(rect.End.X, rect.Position.Y),
        new Vector2(rect.Position.X, rect.End.Y),
        rect.End
    ];

    private static bool IsUsable(Rect2I rect) => rect.Size.X >= 2 && rect.Size.Y >= 2;
    private static Rect2I ToRect2I(Rect2 rect) => new(
        Mathf.RoundToInt(rect.Position.X),
        Mathf.RoundToInt(rect.Position.Y),
        Math.Max(1, Mathf.RoundToInt(rect.Size.X)),
        Math.Max(1, Mathf.RoundToInt(rect.Size.Y)));
    private static Rect2 RectFromPoints(Vector2 first, Vector2 second)
    {
        Vector2 position = new(Math.Min(first.X, second.X), Math.Min(first.Y, second.Y));
        Vector2 end = new(Math.Max(first.X, second.X), Math.Max(first.Y, second.Y));
        return new Rect2(position, end - position);
    }

    private sealed record GridPoint(
        Vector2 Source,
        int[] RowIndices,
        int[] LeftEdgeIndices,
        int[] RightEdgeIndices,
        bool IsTop);
}
