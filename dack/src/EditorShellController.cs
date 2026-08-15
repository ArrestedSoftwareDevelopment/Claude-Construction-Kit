namespace Dack;

public enum EditorShellEscapeAction
{
    ToggleEditor,
    ReleaseDesktopInteraction
}

public readonly record struct EditorShellContext(bool DesktopInteractionArmed);

/// <summary>
/// Owns editor navigation priority without knowing Godot Controls or domain
/// state. Main remains a temporary adapter that performs the returned action.
/// </summary>
public sealed class EditorShellController(UiWorkspaceState state)
{
    public UiWorkspaceState State { get; } = state;

    public EditorShellEscapeAction ResolveEscape(EditorShellContext context)
    {
        if (context.DesktopInteractionArmed)
            return EditorShellEscapeAction.ReleaseDesktopInteraction;
        return EditorShellEscapeAction.ToggleEditor;
    }
}
