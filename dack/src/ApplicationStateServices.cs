using System;
using System.Collections.Generic;

namespace Dack;

[Flags]
public enum DackSessionChange
{
    None = 0,
    Workspace = 1,
    Play = 2,
    Selection = 4,
    History = 8,
    SpriteStudio = 16,
    PresentationSafety = 32,
    LevelDocument = 64,
    RuntimeTelemetry = 128
}

public readonly record struct DackSessionChanged(DackSessionChange Scope, long Revision);

/// <summary>
/// Phase-A aggregate for the one DACK product session. Existing RAD systems
/// project through these state slices while Source/Analysis/Level/Clone move
/// behind the same boundary incrementally.
/// </summary>
public sealed class DackSession
{
    private long _revision;
    public WorkspaceSession Workspace { get; } = new();
    public PlaySession Play { get; } = new();
    public SelectionService Selection { get; } = new();
    public CommandHistory History { get; } = new();
    public SpriteStudioSession SpriteStudio { get; } = new();
    public PresentationSafetyService PresentationSafety { get; } = new();
    public OverlaySessionCoordinator Overlay { get; }
    public LevelDocumentSession Level { get; } = new();
    public PlatformerRuntimeSession PlatformerRuntime { get; } = new();
    public OverheadRuntimeSession OverheadRuntime { get; } = new();
    public long Revision => _revision;
    public event Action<DackSessionChanged>? Changed;

    public DackSession()
    {
        Overlay = new OverlaySessionCoordinator(PresentationSafety);
        Workspace.Changed += _ => Publish(DackSessionChange.Workspace);
        Play.Changed += _ => Publish(DackSessionChange.Play);
        Selection.Changed += _ => Publish(DackSessionChange.Selection);
        History.Changed += () => Publish(DackSessionChange.History);
        SpriteStudio.Changed += _ => Publish(DackSessionChange.SpriteStudio);
        PresentationSafety.Changed += _ => Publish(DackSessionChange.PresentationSafety);
        Level.Changed += _ => Publish(DackSessionChange.LevelDocument);
        PlatformerRuntime.ProgressChanged += _ => Publish(DackSessionChange.RuntimeTelemetry);
        OverheadRuntime.Changed += _ => Publish(DackSessionChange.RuntimeTelemetry);
    }

    public void Execute(IWorkspaceCommand command, bool marksWorkspaceDirty = true)
    {
        History.Execute(command);
        if (marksWorkspaceDirty)
            Workspace.MarkDirty(command.Description);
    }

    public void RecordExecuted(IWorkspaceCommand command, bool marksWorkspaceDirty = true)
    {
        History.RecordExecuted(command);
        if (marksWorkspaceDirty)
            Workspace.MarkDirty(command.Description);
    }

    private void Publish(DackSessionChange scope)
    {
        _revision++;
        Changed?.Invoke(new DackSessionChanged(scope, _revision));
    }
}

public readonly record struct LevelDocumentChanged(long Revision, LevelDocument? Document);

public sealed class LevelDocumentSession
{
    private long _revision;
    public LevelDocument? Current { get; private set; }
    public long Revision => _revision;
    public event Action<LevelDocumentChanged>? Changed;

    public void Bind(LevelDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        Current = document;
        _revision++;
        Changed?.Invoke(new LevelDocumentChanged(_revision, Current));
    }

    public void Clear()
    {
        if (Current is null)
            return;
        Current = null;
        _revision++;
        Changed?.Invoke(new LevelDocumentChanged(_revision, null));
    }
}

public readonly record struct WorkspaceSnapshotIdentity(
    string SnapshotId,
    string AnalysisRevisionId,
    string SourceName);

public readonly record struct WorkspaceSessionState(
    long Revision,
    bool IsDirty,
    string DirtyReason,
    WorkspaceSnapshotIdentity? Snapshot);

public sealed class WorkspaceSession
{
    public WorkspaceSessionState State { get; private set; } = new(0, false, "", null);
    public bool IsDirty => State.IsDirty;
    public string DirtyReason => State.DirtyReason;
    public event Action<WorkspaceSessionState>? Changed;

    public void MarkDirty(string reason)
    {
        string resolvedReason = string.IsNullOrWhiteSpace(reason) ? "Workspace changed" : reason.Trim();
        State = State with { Revision = State.Revision + 1, IsDirty = true, DirtyReason = resolvedReason };
        Changed?.Invoke(State);
    }

    public void MarkClean()
    {
        if (!State.IsDirty && string.IsNullOrEmpty(State.DirtyReason))
            return;
        State = State with { Revision = State.Revision + 1, IsDirty = false, DirtyReason = "" };
        Changed?.Invoke(State);
    }

    public void BindSnapshot(WorkspaceSnapshotIdentity identity)
    {
        if (State.Snapshot == identity)
            return;
        State = State with { Revision = State.Revision + 1, Snapshot = identity };
        Changed?.Invoke(State);
    }
}

public enum PlaySessionPhase
{
    Build,
    Play,
    Frozen,
    Stopped
}

public readonly record struct PlaySessionState(
    long Revision,
    PlaysetMode Playset,
    bool EditorMode,
    bool SimulationFrozen,
    bool SimulationStopped)
{
    public PlaySessionPhase Phase => EditorMode
        ? (SimulationStopped ? PlaySessionPhase.Stopped : PlaySessionPhase.Build)
        : SimulationStopped
            ? PlaySessionPhase.Stopped
            : SimulationFrozen ? PlaySessionPhase.Frozen : PlaySessionPhase.Play;
}

public sealed class PlaySession
{
    public PlaySessionState State { get; private set; } = new(0, PlaysetMode.Platformer, true, true, false);
    public PlaysetMode Playset => State.Playset;
    public bool EditorMode => State.EditorMode;
    public bool SimulationFrozen => State.SimulationFrozen;
    public bool SimulationStopped => State.SimulationStopped;
    public event Action<PlaySessionState>? Changed;

    public void SetPlayset(PlaysetMode playset) => Set(State with { Playset = playset });
    public void SetEditorMode(bool enabled) => Set(State with { EditorMode = enabled });
    public void SetSimulationFrozen(bool frozen) => Set(State with { SimulationFrozen = frozen });
    public void SetSimulationStopped(bool stopped) => Set(State with { SimulationStopped = stopped });
    public void EnterPlay() => Set(State with { EditorMode = false, SimulationFrozen = false, SimulationStopped = false });
    public void EnterEdit() => Set(State with { EditorMode = true, SimulationFrozen = true, SimulationStopped = false });

    private void Set(PlaySessionState candidate)
    {
        candidate = candidate with { Revision = State.Revision };
        if (candidate == State)
            return;
        State = candidate with { Revision = State.Revision + 1 };
        Changed?.Invoke(State);
    }
}

public enum SelectionKind
{
    None,
    Actor,
    WorldObject,
    RegionObject
}

public readonly record struct SelectionRef(
    SelectionKind Kind,
    string Id,
    string DisplayName,
    long SourceRevision = 0)
{
    public static SelectionRef None => new(SelectionKind.None, "", "");
}

public readonly record struct SelectionChanged(SelectionRef Previous, SelectionRef Current);

public sealed class SelectionService
{
    public SelectionRef Current { get; private set; } = SelectionRef.None;
    public event Action<SelectionChanged>? Changed;

    public void Select(SelectionRef selection)
    {
        if (selection.Kind == SelectionKind.None || string.IsNullOrWhiteSpace(selection.Id))
        {
            Clear();
            return;
        }
        if (selection == Current)
            return;
        SelectionRef previous = Current;
        Current = selection;
        Changed?.Invoke(new SelectionChanged(previous, Current));
    }

    public void Clear()
    {
        if (Current.Kind == SelectionKind.None)
            return;
        SelectionRef previous = Current;
        Current = SelectionRef.None;
        Changed?.Invoke(new SelectionChanged(previous, Current));
    }
}

public interface IWorkspaceCommand
{
    string Description { get; }
    void Execute();
    void Undo();
}

public sealed class ValueChangeCommand<T>(string description, T before, T after, Action<T> apply) : IWorkspaceCommand
{
    public string Description { get; } = description;
    public void Execute() => apply(after);
    public void Undo() => apply(before);
}

public sealed class CommandHistory
{
    private readonly Stack<IWorkspaceCommand> _undo = new();
    private readonly Stack<IWorkspaceCommand> _redo = new();
    public int UndoCount => _undo.Count;
    public int RedoCount => _redo.Count;
    public string UndoDescription => _undo.TryPeek(out IWorkspaceCommand? command) ? command.Description : "";
    public string RedoDescription => _redo.TryPeek(out IWorkspaceCommand? command) ? command.Description : "";
    public event Action? Changed;

    public void Execute(IWorkspaceCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        command.Execute();
        _undo.Push(command);
        _redo.Clear();
        Changed?.Invoke();
    }

    public void RecordExecuted(IWorkspaceCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        _undo.Push(command);
        _redo.Clear();
        Changed?.Invoke();
    }

    public bool TryUndo()
    {
        if (!_undo.TryPop(out IWorkspaceCommand? command))
            return false;
        command.Undo();
        _redo.Push(command);
        Changed?.Invoke();
        return true;
    }

    public bool TryRedo()
    {
        if (!_redo.TryPop(out IWorkspaceCommand? command))
            return false;
        command.Execute();
        _undo.Push(command);
        Changed?.Invoke();
        return true;
    }

    public void Clear()
    {
        if (_undo.Count == 0 && _redo.Count == 0)
            return;
        _undo.Clear();
        _redo.Clear();
        Changed?.Invoke();
    }
}
