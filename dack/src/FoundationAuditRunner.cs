using Godot;
using System;

namespace Dack;

/// <summary>Minimal scene entry point so foundation checks never boot the editor UI.</summary>
public partial class FoundationAuditRunner : Node
{
    public override void _Ready()
    {
        try
        {
            FoundationFixtureAudit.Run();
            GetTree().Quit(0);
        }
        catch (Exception exception)
        {
            GD.PushError(exception.ToString());
            GetTree().Quit(1);
        }
    }
}
