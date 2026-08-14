using Godot;
using System;

namespace Dack;

public partial class NewAssetIntakeAuditRunner : Node
{
    public override void _Ready()
    {
        try
        {
            NewAssetIntakeAudit.Run();
            GetTree().Quit(0);
        }
        catch (Exception exception)
        {
            GD.PushError(exception.ToString());
            GetTree().Quit(1);
        }
    }
}
