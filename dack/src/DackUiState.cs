using System;
using System.Collections.Generic;

namespace Dack;

public enum DackSimulationState
{
    Running,
    Frozen,
    Stopped
}

public enum DackAuthoringMode
{
    Play,
    Build,
    Understand
}

public enum DackOwnedSurface
{
    Canvas,
    Cockpit,
    SpriteStudio,
    Modal
}

public enum DackSafetyState
{
    Normal,
    Boss
}

/// <summary>
/// Shared shell state for input ownership and safe mode transitions.
/// Detailed simulation and level state remain in their owning systems.
/// </summary>
public sealed class UiWorkspaceState
{
    private readonly Stack<DackWorkspaceId> _workspaceBackStack = new();
    public DackSimulationState Simulation { get; private set; } = DackSimulationState.Frozen;
    public DackAuthoringMode Authoring { get; private set; } = DackAuthoringMode.Build;
    public DackOwnedSurface Surface { get; private set; } = DackOwnedSurface.Canvas;
    public DackSafetyState Safety { get; private set; } = DackSafetyState.Normal;
    public DackWorkspaceId ActiveWorkspace { get; private set; } = DackWorkspaceId.Overview;

    public event Action? Changed;

    public void GoToWorkspace(DackWorkspaceId workspace, bool rememberCurrent = true)
    {
        if (workspace == ActiveWorkspace)
            return;
        if (rememberCurrent)
            _workspaceBackStack.Push(ActiveWorkspace);
        ActiveWorkspace = workspace;
        Changed?.Invoke();
    }

    public bool TryReturnWorkspace()
    {
        if (!_workspaceBackStack.TryPop(out DackWorkspaceId previous))
            return false;
        ActiveWorkspace = previous;
        Changed?.Invoke();
        return true;
    }

    public void ClearWorkspaceHistory() => _workspaceBackStack.Clear();

    public void Set(
        DackSimulationState simulation,
        DackAuthoringMode authoring,
        DackOwnedSurface surface,
        DackSafetyState safety)
    {
        if (Simulation == simulation
            && Authoring == authoring
            && Surface == surface
            && Safety == safety)
        {
            return;
        }

        Simulation = simulation;
        Authoring = authoring;
        Surface = surface;
        Safety = safety;
        Changed?.Invoke();
    }
}
