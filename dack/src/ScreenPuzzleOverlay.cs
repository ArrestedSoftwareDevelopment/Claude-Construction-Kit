using Godot;
using System;
using System.Linq;

namespace Dack;

/// <summary>
/// Native-resolution presentation and input surface for the Reassembly family.
/// It draws source regions from one working-clone texture; no tile textures are
/// generated and no screenshot pixels are resampled.
/// </summary>
public partial class ScreenPuzzleOverlay : Control
{
    private readonly ScreenPuzzleBoard _board = new();
    private readonly ShapePlacementEffects _effects = new();
    private Texture2D? _source;
    private Rect2I _sourceBoundary;
    private ScreenPuzzlePreset _preset = ScreenPuzzlePreset.TileSwap;
    private int _columns = 4;
    private int _rows = 3;
    private bool _paused = true;
    private bool _initialized;
    private int _seedOffset;
    private int _dragSlot = -1;
    private Vector2 _dragOffset;
    private Vector2 _dragTopLeft;

    public PlayfieldSurface? Playfield { get; set; }
    public event Action<string>? SoundRequested;
    public event Action? PuzzleCompleted;
    public ScreenPuzzlePreset Preset => _preset;
    public int Columns => _columns;
    public int Rows => _rows;
    public ScreenPuzzleBoard Board => _board;

    public bool Paused
    {
        get => _paused;
        set
        {
            _paused = value;
            MouseFilter = value ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop;
        }
    }

    public override void _Ready()
    {
        ClipContents = true;
        MouseFilter = MouseFilterEnum.Ignore;
        SetProcess(true);
    }

    public void Configure(ScreenPuzzlePreset preset, int columns, int rows)
    {
        _preset = preset;
        _columns = Mathf.Clamp(columns, 2, 12);
        _rows = Mathf.Clamp(rows, 2, 12);
        ResetPuzzle();
    }

    public void ResetPuzzle()
    {
        _effects.Clear();
        _dragSlot = -1;
        _initialized = Playfield?.TryGetScreenPuzzleSource(out _source, out _sourceBoundary) == true;
        if (!_initialized)
        {
            _source = null;
            QueueRedraw();
            return;
        }

        int seed = unchecked((int)Time.GetTicksMsec() + (++_seedOffset * 7919));
        _board.Reset(new ScreenPuzzleRecipe(_preset, _columns, _rows, seed));
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (!Visible)
            return;
        if (!_initialized)
            ResetPuzzle();
        if (!Paused)
            _effects.Update((float)delta);
        if (_effects.HasActiveEffects)
            QueueRedraw();
    }

    public override void _GuiInput(InputEvent inputEvent)
    {
        if (Paused || !_initialized || _board.Completed)
            return;

        if (_preset == ScreenPuzzlePreset.Jigsaw)
        {
            HandleJigsawInput(inputEvent);
            return;
        }
        if (inputEvent is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } mouse)
            return;

        int slot = SlotAt(mouse.Position);
        if (slot < 0)
            return;

        bool[] correctBefore = new bool[_board.SlotCount];
        for (int index = 0; index < correctBefore.Length; index++)
            correctBefore[index] = _board.IsCorrect(index);

        ScreenPuzzleMoveResult move = _board.Activate(slot);
        if (!move.Changed)
        {
            SoundRequested?.Invoke("ui-tick");
            QueueRedraw();
            AcceptEvent();
            return;
        }

        ApplyMove(move, correctBefore);
        AcceptEvent();
    }

    private void ApplyMove(ScreenPuzzleMoveResult move, bool[] correctBefore)
    {
        SoundRequested?.Invoke("ui-accept");
        foreach (int affected in move.AffectedSlots)
        {
            if (!correctBefore[affected] && _board.IsCorrect(affected))
            {
                if (_preset == ScreenPuzzlePreset.Jigsaw)
                    _effects.CelebratePlacement(JigsawPieceGeometry.BuildPolygon(affected, _board.Recipe, SlotRect(affected)));
                else
                    _effects.CelebratePlacement(SlotRect(affected));
            }
        }
        if (move.Completed)
        {
            _effects.CelebrateCompletion(new Rect2(_sourceBoundary.Position, _sourceBoundary.Size));
            SoundRequested?.Invoke("round-win");
            PuzzleCompleted?.Invoke();
        }
        QueueRedraw();
    }

    private void HandleJigsawInput(InputEvent inputEvent)
    {
        if (inputEvent is InputEventMouseButton { ButtonIndex: MouseButton.Left } mouse)
        {
            if (mouse.Pressed)
            {
                int slot = JigsawPieceAt(mouse.Position);
                if (slot < 0 || _board.IsCorrect(slot))
                    return;
                _dragSlot = slot;
                _dragOffset = mouse.Position - SlotRect(slot).Position;
                _dragTopLeft = SlotRect(slot).Position;
                SoundRequested?.Invoke("ui-tick");
                QueueRedraw();
                AcceptEvent();
                return;
            }

            if (_dragSlot >= 0)
            {
                Rect2 origin = SlotRect(_dragSlot);
                Vector2 center = mouse.Position - _dragOffset + origin.Size * 0.5f;
                int destination = SlotAt(center);
                bool[] correctBefore = Enumerable.Range(0, _board.SlotCount).Select(_board.IsCorrect).ToArray();
                ScreenPuzzleMoveResult move = _board.MovePiece(_dragSlot, destination);
                _dragSlot = -1;
                if (move.Changed)
                    ApplyMove(move, correctBefore);
                else
                {
                    SoundRequested?.Invoke("ui-tick");
                    QueueRedraw();
                }
                AcceptEvent();
            }
            return;
        }

        if (inputEvent is InputEventMouseMotion motion && _dragSlot >= 0)
        {
            _dragTopLeft = motion.Position - _dragOffset;
            QueueRedraw();
            AcceptEvent();
        }
    }

    public override void _Draw()
    {
        if (!_initialized || _source is null)
        {
            DrawString(ThemeDB.FallbackFont, new Vector2(24, 72), "Reassembly needs a captured Snapshot.", HorizontalAlignment.Left, 420, 16, new Color("#202A34"));
            return;
        }

        Rect2 boardBounds = new(_sourceBoundary.Position, _sourceBoundary.Size);
        DrawRect(boardBounds, new Color("#101820"), true);
        if (_preset == ScreenPuzzlePreset.Jigsaw)
        {
            DrawJigsawBoard();
            DrawStatus(boardBounds);
            _effects.Draw(this);
            return;
        }
        for (int slot = 0; slot < _board.SlotCount; slot++)
        {
            int piece = _board.PieceAt(slot);
            Rect2 destination = SlotRect(slot);
            if (piece >= 0)
            {
                Rect2 source = SlotRect(piece);
                DrawTextureRectRegion(_source, destination, source);
                if (_preset == ScreenPuzzlePreset.SlidingNumbers)
                    DrawPieceNumber(destination, piece + 1);
            }

            Color border = slot == _board.SelectedSlot
                ? new Color("#FF2BD6", 0.96f)
                : new Color("#D9E3EA", 0.28f);
            DrawRect(destination, border, false, slot == _board.SelectedSlot ? 4f : 1f);
            if (_board.IsCorrect(slot) && piece >= 0)
            {
                Vector2 corner = destination.Position + new Vector2(8, 8);
                DrawCircle(corner, 4f, new Color("#7DFF4A", 0.84f));
            }
        }

        DrawStatus(boardBounds);
        _effects.Draw(this);
    }

    private void DrawJigsawBoard()
    {
        // Home silhouettes are quiet registration hints, not a second image.
        for (int home = 0; home < _board.SlotCount; home++)
        {
            Vector2[] guide = JigsawPieceGeometry.BuildPolygon(home, _board.Recipe, SlotRect(home));
            DrawClosedPolyline(guide, new Color("#D9E3EA", 0.20f), 1.2f);
        }

        for (int slot = 0; slot < _board.SlotCount; slot++)
        {
            if (slot == _dragSlot)
                continue;
            DrawJigsawPiece(slot, SlotRect(slot), dragged: false);
        }

        if (_dragSlot >= 0)
        {
            Rect2 origin = SlotRect(_dragSlot);
            DrawJigsawPiece(_dragSlot, new Rect2(_dragTopLeft, origin.Size), dragged: true);
        }
    }

    private void DrawJigsawPiece(int slot, Rect2 destination, bool dragged)
    {
        int piece = _board.PieceAt(slot);
        if (piece < 0 || _source is null)
            return;
        Rect2 source = SlotRect(piece);
        Vector2[] polygon = JigsawPieceGeometry.BuildPolygon(piece, _board.Recipe, destination);
        Vector2[] uvs = JigsawPieceGeometry.BuildUvs(polygon, destination, source);
        Color tint = dragged ? new Color(1f, 1f, 1f, 0.92f) : Colors.White;
        Color[] colors = Enumerable.Repeat(tint, polygon.Length).ToArray();
        DrawPolygon(polygon, colors, uvs, _source);

        Color outline = _board.IsCorrect(slot)
            ? new Color("#7DFF4A", 0.88f)
            : dragged ? new Color("#FF2BD6", 0.98f) : new Color("#D9E3EA", 0.58f);
        DrawClosedPolyline(polygon, outline, dragged ? 4f : 1.5f);
        if (_board.IsCorrect(slot))
            DrawCircle(destination.Position + new Vector2(9, 9), 4f, new Color("#7DFF4A", 0.9f));
    }

    private void DrawClosedPolyline(Vector2[] polygon, Color color, float width)
    {
        if (polygon.Length < 2)
            return;
        Vector2[] closed = new Vector2[polygon.Length + 1];
        Array.Copy(polygon, closed, polygon.Length);
        closed[^1] = polygon[0];
        DrawPolyline(closed, color, width, true);
    }

    private int JigsawPieceAt(Vector2 point)
    {
        for (int slot = _board.SlotCount - 1; slot >= 0; slot--)
        {
            int piece = _board.PieceAt(slot);
            if (piece < 0)
                continue;
            Vector2[] polygon = JigsawPieceGeometry.BuildPolygon(piece, _board.Recipe, SlotRect(slot));
            if (JigsawPieceGeometry.ContainsPoint(polygon, point))
                return slot;
        }
        return -1;
    }

    private Rect2 SlotRect(int index)
    {
        int column = index % _columns;
        int row = index / _columns;
        int x0 = _sourceBoundary.Position.X + (_sourceBoundary.Size.X * column / _columns);
        int x1 = _sourceBoundary.Position.X + (_sourceBoundary.Size.X * (column + 1) / _columns);
        int y0 = _sourceBoundary.Position.Y + (_sourceBoundary.Size.Y * row / _rows);
        int y1 = _sourceBoundary.Position.Y + (_sourceBoundary.Size.Y * (row + 1) / _rows);
        return new Rect2(x0, y0, x1 - x0, y1 - y0);
    }

    private int SlotAt(Vector2 point)
    {
        Rect2 bounds = new(_sourceBoundary.Position, _sourceBoundary.Size);
        if (!bounds.HasPoint(point))
            return -1;
        float localX = point.X - bounds.Position.X;
        float localY = point.Y - bounds.Position.Y;
        int column = Mathf.Clamp(Mathf.FloorToInt(localX * _columns / bounds.Size.X), 0, _columns - 1);
        int row = Mathf.Clamp(Mathf.FloorToInt(localY * _rows / bounds.Size.Y), 0, _rows - 1);
        return row * _columns + column;
    }

    private void DrawPieceNumber(Rect2 cell, int number)
    {
        Rect2 badge = new(cell.Position + new Vector2(8, 8), new Vector2(34, 28));
        DrawRect(badge, new Color("#101820", 0.76f), true);
        DrawRect(badge, new Color("#FFF13B", 0.86f), false, 1.5f);
        DrawString(ThemeDB.FallbackFont, badge.Position + new Vector2(0, 20), number.ToString(), HorizontalAlignment.Center, badge.Size.X, 14, Colors.White);
    }

    private void DrawStatus(Rect2 bounds)
    {
        int correct = _preset == ScreenPuzzlePreset.SlidingNumbers
            ? Math.Min(_board.CorrectCount, _board.ScoredSlotCount)
            : _board.CorrectCount;
        string title = _preset switch
        {
            ScreenPuzzlePreset.TileSwap => "TILE SWAP",
            ScreenPuzzlePreset.SlidingNumbers => "SLIDING NUMBERS",
            _ => "JIGSAW"
        };
        string instruction = _preset switch
        {
            ScreenPuzzlePreset.TileSwap => "CLICK TWO PIECES",
            ScreenPuzzlePreset.SlidingNumbers => "CLICK BESIDE THE GAP",
            _ => "DRAG PIECES HOME"
        };
        string text = _board.Completed
            ? $"{title}  •  COMPLETE"
            : $"{title}  •  {correct}/{_board.ScoredSlotCount}  •  {instruction}";
        float width = Mathf.Min(390f, bounds.Size.X - 24f);
        Rect2 panel = new(bounds.Position + new Vector2(12, 12), new Vector2(width, 34));
        DrawRect(panel, new Color("#101820", 0.78f), true);
        DrawRect(panel, new Color("#00E5FF", 0.68f), false, 1f);
        DrawString(ThemeDB.FallbackFont, panel.Position + new Vector2(10, 22), text, HorizontalAlignment.Left, panel.Size.X - 20, 13, Colors.White);
    }
}
