using System;
using System.Collections.Generic;
using System.Linq;

namespace Dack;

public enum ScreenPuzzlePreset
{
    TileSwap,
    SlidingNumbers,
    Jigsaw
}

public readonly record struct ScreenPuzzleRecipe(
    ScreenPuzzlePreset Preset,
    int Columns,
    int Rows,
    int Seed)
{
    public int CellCount => Columns * Rows;
}

public readonly record struct ScreenPuzzleMoveResult(
    bool Changed,
    IReadOnlyList<int> AffectedSlots,
    bool Completed);

/// <summary>
/// Rendering-independent slice/slot model shared by screen-reassembly games.
/// A slot stores the source-piece index currently occupying it; -1 is the
/// sliding-puzzle vacancy. Geometry and effects remain presentation concerns.
/// </summary>
public sealed class ScreenPuzzleBoard
{
    private int[] _slots = [];

    public ScreenPuzzleRecipe Recipe { get; private set; }
    public int SelectedSlot { get; private set; } = -1;
    public int SlotCount => _slots.Length;
    public bool Completed => _slots.Length > 0 && Enumerable.Range(0, _slots.Length).All(IsCorrect);
    public int CorrectCount => Enumerable.Range(0, _slots.Length).Count(IsCorrect);
    public int ScoredSlotCount => Recipe.Preset == ScreenPuzzlePreset.SlidingNumbers ? Math.Max(0, SlotCount - 1) : SlotCount;
    public int[] Layout => (int[])_slots.Clone();

    public void Reset(ScreenPuzzleRecipe recipe)
    {
        if (recipe.Columns < 2 || recipe.Rows < 2 || recipe.Columns > 12 || recipe.Rows > 12)
            throw new ArgumentOutOfRangeException(nameof(recipe), "Puzzle grids must be between 2x2 and 12x12.");

        Recipe = recipe;
        SelectedSlot = -1;
        _slots = Enumerable.Range(0, recipe.CellCount).ToArray();
        if (recipe.Preset == ScreenPuzzlePreset.SlidingNumbers)
        {
            _slots[^1] = -1;
            ShuffleSliding(new Random(recipe.Seed));
        }
        else
        {
            ShuffleSwap(new Random(recipe.Seed));
        }
    }

    public void Restore(ScreenPuzzleRecipe recipe, IReadOnlyList<int> layout)
    {
        if (layout.Count != recipe.CellCount)
            throw new ArgumentException("Saved puzzle layout does not match its recipe.", nameof(layout));

        int expectedVacancies = recipe.Preset == ScreenPuzzlePreset.SlidingNumbers ? 1 : 0;
        if (layout.Count(value => value == -1) != expectedVacancies)
            throw new ArgumentException("Saved puzzle layout has an invalid vacancy count.", nameof(layout));

        int expectedPieces = recipe.CellCount - expectedVacancies;
        if (!layout.Where(value => value >= 0).OrderBy(value => value).SequenceEqual(Enumerable.Range(0, expectedPieces)))
            throw new ArgumentException("Saved puzzle layout is not a valid piece permutation.", nameof(layout));

        Recipe = recipe;
        _slots = layout.ToArray();
        SelectedSlot = -1;
    }

    public int PieceAt(int slot) => slot >= 0 && slot < _slots.Length ? _slots[slot] : -1;

    public bool IsCorrect(int slot)
    {
        if (slot < 0 || slot >= _slots.Length)
            return false;
        if (Recipe.Preset == ScreenPuzzlePreset.SlidingNumbers && slot == _slots.Length - 1)
            return _slots[slot] == -1;
        return _slots[slot] == slot;
    }

    public ScreenPuzzleMoveResult Activate(int slot)
    {
        if (slot < 0 || slot >= _slots.Length || Completed)
            return new ScreenPuzzleMoveResult(false, Array.Empty<int>(), Completed);

        return Recipe.Preset == ScreenPuzzlePreset.SlidingNumbers
            ? Slide(slot)
            : SwapSelection(slot);
    }

    public ScreenPuzzleMoveResult MovePiece(int fromSlot, int toSlot)
    {
        if (Recipe.Preset != ScreenPuzzlePreset.Jigsaw
            || fromSlot < 0 || fromSlot >= _slots.Length
            || toSlot < 0 || toSlot >= _slots.Length
            || fromSlot == toSlot
            || Completed
            || IsCorrect(fromSlot)
            || IsCorrect(toSlot))
            return new ScreenPuzzleMoveResult(false, Array.Empty<int>(), Completed);

        (_slots[fromSlot], _slots[toSlot]) = (_slots[toSlot], _slots[fromSlot]);
        return new ScreenPuzzleMoveResult(true, new[] { fromSlot, toSlot }, Completed);
    }

    private ScreenPuzzleMoveResult SwapSelection(int slot)
    {
        if (SelectedSlot < 0)
        {
            SelectedSlot = slot;
            return new ScreenPuzzleMoveResult(false, new[] { slot }, false);
        }

        int first = SelectedSlot;
        SelectedSlot = -1;
        if (first == slot)
            return new ScreenPuzzleMoveResult(false, new[] { slot }, false);

        (_slots[first], _slots[slot]) = (_slots[slot], _slots[first]);
        return new ScreenPuzzleMoveResult(true, new[] { first, slot }, Completed);
    }

    private ScreenPuzzleMoveResult Slide(int slot)
    {
        int empty = Array.IndexOf(_slots, -1);
        if (!AreAdjacent(slot, empty))
            return new ScreenPuzzleMoveResult(false, new[] { slot }, false);

        (_slots[slot], _slots[empty]) = (_slots[empty], _slots[slot]);
        return new ScreenPuzzleMoveResult(true, new[] { slot, empty }, Completed);
    }

    private bool AreAdjacent(int a, int b)
    {
        int ax = a % Recipe.Columns;
        int ay = a / Recipe.Columns;
        int bx = b % Recipe.Columns;
        int by = b / Recipe.Columns;
        return Math.Abs(ax - bx) + Math.Abs(ay - by) == 1;
    }

    private void ShuffleSwap(Random random)
    {
        for (int index = _slots.Length - 1; index > 0; index--)
        {
            int other = random.Next(index + 1);
            (_slots[index], _slots[other]) = (_slots[other], _slots[index]);
        }
        if (Completed)
            (_slots[0], _slots[1]) = (_slots[1], _slots[0]);
    }

    private void ShuffleSliding(Random random)
    {
        int empty = _slots.Length - 1;
        int previous = -1;
        int moves = Math.Max(80, _slots.Length * 14);
        for (int move = 0; move < moves; move++)
        {
            List<int> candidates = SlidingNeighbors(empty).Where(value => value != previous).ToList();
            if (candidates.Count == 0)
                candidates = SlidingNeighbors(empty).ToList();
            int next = candidates[random.Next(candidates.Count)];
            (_slots[empty], _slots[next]) = (_slots[next], _slots[empty]);
            previous = empty;
            empty = next;
        }
        if (Completed)
        {
            int next = SlidingNeighbors(empty).First();
            (_slots[empty], _slots[next]) = (_slots[next], _slots[empty]);
        }
    }

    private IEnumerable<int> SlidingNeighbors(int slot)
    {
        int x = slot % Recipe.Columns;
        int y = slot / Recipe.Columns;
        if (x > 0) yield return slot - 1;
        if (x + 1 < Recipe.Columns) yield return slot + 1;
        if (y > 0) yield return slot - Recipe.Columns;
        if (y + 1 < Recipe.Rows) yield return slot + Recipe.Columns;
    }
}
