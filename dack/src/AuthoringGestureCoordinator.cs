using System;
using System.Collections.Generic;
using System.Linq;

namespace Dack;

/// <summary>
/// Converts continuous editor previews into one stable-ID command at gesture
/// completion. It owns no Godot nodes and never applies preview values itself.
/// </summary>
public sealed class AuthoringGestureCoordinator<T>
{
    private readonly Dictionary<string, PendingGesture> _pending = new(StringComparer.Ordinal);
    private readonly IEqualityComparer<T> _equality;

    private readonly record struct PendingGesture(string Description, T Before);

    public AuthoringGestureCoordinator(IEqualityComparer<T>? equality = null)
    {
        _equality = equality ?? EqualityComparer<T>.Default;
    }

    public bool AnyActive => _pending.Count > 0;
    public string SingleActiveId => _pending.Count == 1 ? _pending.Keys.Single() : "";

    public bool Begin(string stableId, string description, T before)
    {
        if (string.IsNullOrWhiteSpace(stableId) || _pending.ContainsKey(stableId))
            return false;
        _pending.Add(stableId, new PendingGesture(description, before));
        return true;
    }

    public bool TryCommit(string stableId, T after, Action<T> apply, out IWorkspaceCommand? command)
    {
        ArgumentNullException.ThrowIfNull(apply);
        command = null;
        if (!_pending.Remove(stableId, out PendingGesture pending)
            || _equality.Equals(pending.Before, after))
            return false;
        command = new ValueChangeCommand<T>(pending.Description, pending.Before, after, apply);
        return true;
    }

    public bool Cancel(string stableId) => _pending.Remove(stableId);
    public void CancelAll() => _pending.Clear();
}
