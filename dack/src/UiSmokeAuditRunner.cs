using Godot;
using System;
using System.Linq;

namespace Dack;

public partial class UiSmokeAuditRunner : Node
{
    public override async void _Ready()
    {
        try
        {
            PackedScene mainScene = GD.Load<PackedScene>("res://Main.tscn");
            Node instance = mainScene.Instantiate();
            AddChild(instance);
            for (int i = 0; i < 8; i++)
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

            if (instance.FindChild("EditorShell", true, false) is not EditorShellView editorShell)
                throw new InvalidOperationException("EditorShell scene was not mounted as the interface authority.");
            Main main = instance as Main
                ?? throw new InvalidOperationException("Main scene root was unavailable for keyboard-authority verification.");
            if (instance.FindChild("InspectorModal", true, false) is not InspectorModalView)
                throw new InvalidOperationException("InspectorModal scene was not mounted as an owned surface.");
            if (instance.FindChild("BossOverlay", true, false) is not BossOverlayView)
                throw new InvalidOperationException("BossOverlay scene was not mounted as the independent safety cover.");
            if (instance.FindChild("SpriteStudioView", true, false) is not SpriteStudioView studio)
                throw new InvalidOperationException("Sprite Studio was not mounted as the focused Assets-workspace surface.");
            if (studio.ContentHost.GetChildCount() == 0 || studio.DraftStatusText != "DRAFT CLEAN")
                throw new InvalidOperationException("Sprite Studio content or initial draft projection was not mounted.");
            if (instance.FindChild("ApplySpritePixels", true, false) is not Button
                || instance.FindChild("CancelSpritePixels", true, false) is not Button
                || instance.FindChild("SpritePadDraftStatus", true, false) is not Label)
                throw new InvalidOperationException("Sprite Studio live pixel transaction controls were not mounted.");
            if (instance.FindChild("PlatformerHud", true, false) is not PlatformerHudView platformerHud)
                throw new InvalidOperationException("PlatformerHud scene was not mounted as an independent telemetry projection.");
            if (platformerHud is not IPlaysetHud<PlatformerHudTelemetry>)
                throw new InvalidOperationException("PlatformerHud does not implement the shared HUD lifecycle contract.");
            if (!platformerHud.TelemetryText.Contains("SCORE", StringComparison.Ordinal)
                || !platformerHud.TelemetryText.Contains("READY", StringComparison.Ordinal))
                throw new InvalidOperationException("PlatformerHud did not receive its initial runtime telemetry.");
            if (instance.FindChild("BrickbatHud", true, false) is not BrickbatHudView brickbatHud)
                throw new InvalidOperationException("BrickbatHud scene was not mounted as an independent telemetry projection.");
            if (brickbatHud is not IPlaysetHud<BrickbatHudTelemetry>)
                throw new InvalidOperationException("BrickbatHud does not implement the shared HUD lifecycle contract.");
            brickbatHud.ApplyTelemetry(new BrickbatHudTelemetry(
                120,
                3,
                17,
                2,
                1,
                9,
                TextObjectGranularity.Word,
                TextCollisionMode.Bounce,
                "WORD CACHE READY",
                "A\u001fSMALL\u001fPOEM",
                new Rect2(0, 0, 1280, 720),
                new Vector2(24, 80),
                true));
            if (!brickbatHud.TelemetrySummary.Contains("SCORE 120", StringComparison.Ordinal)
                || !brickbatHud.TelemetrySummary.Contains("LEFT 17", StringComparison.Ordinal))
                throw new InvalidOperationException("BrickbatHud did not project supplied runtime telemetry.");
            if (instance.FindChild("PinballHud", true, false) is not PinballHudView pinballHud)
                throw new InvalidOperationException("PinballHud scene was not mounted as an independent telemetry projection.");
            if (pinballHud is not IPlaysetHud<PinballHudTelemetry>)
                throw new InvalidOperationException("PinballHud does not implement the shared HUD lifecycle contract.");
            pinballHud.ApplyTelemetry(new PinballHudTelemetry(
                4500,
                2,
                3,
                "JACKPOT LIT",
                new Rect2(0, 0, 1280, 720),
                true));
            if (!pinballHud.TelemetrySummary.Contains("SCORE 4500", StringComparison.Ordinal)
                || !pinballHud.TelemetrySummary.Contains("BALLS 2/3", StringComparison.Ordinal))
                throw new InvalidOperationException("PinballHud did not project supplied runtime telemetry.");
            TabContainer tabs = instance.FindChild("StableWorkspaceTabs", true, false) as TabContainer
                ?? throw new InvalidOperationException("Stable workspace tabs were not mounted.");
            string[] expected = Enum.GetNames<DackWorkspaceId>();
            string[] actual = Enumerable.Range(0, tabs.GetTabCount()).Select(tabs.GetTabTitle).ToArray();
            if (!actual.SequenceEqual(expected))
                throw new InvalidOperationException($"Workspace tabs differ. Expected {string.Join(", ", expected)}; found {string.Join(", ", actual)}.");
            SendKey(main, Key.Escape);
            SendKey(main, Key.Escape);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            TabBar workspaceTabBar = tabs.GetTabBar();
            await ClickControlAt(workspaceTabBar, workspaceTabBar.GetTabRect(2).GetCenter());
            if (tabs.CurrentTab != 2)
                throw new InvalidOperationException($"Workspace tab click was intercepted; expected Actors (2), found {tabs.CurrentTab}; shell visible={editorShell.Visible} rect={editorShell.GetGlobalRect()}; tabs={tabs.GetGlobalRect()}; bar={workspaceTabBar.GetGlobalRect()}; hovered {GetViewport().GuiGetHoveredControl()?.GetPath()}.");
            if (instance.FindChild("FamilyPresetPicker", true, false) is not OptionButton family || family.ItemCount != 4)
                throw new InvalidOperationException("Family/preset selector is missing or incomplete.");
            if (instance.FindChild("ActorOutliner", true, false) is not VBoxContainer)
                throw new InvalidOperationException("Actor outliner was not mounted.");
            if (instance.FindChild("WorldOutliner", true, false) is not VBoxContainer)
                throw new InvalidOperationException("World outliner was not mounted.");
            if (instance.FindChild("BindEnemySpawn", true, false) is not Button
                || instance.FindChild("ClearEnemySpawnBinding", true, false) is not Button)
                throw new InvalidOperationException("Enemy-spawn Card binding controls were not mounted in the Inspector.");
            if (instance.FindChild("SpawnIntervalOrSpeed", true, false) is not HSlider
                || instance.FindChild("SpawnBurstOrThickness", true, false) is not HSlider
                || instance.FindChild("SpawnMaxActiveOrRange", true, false) is not HSlider)
                throw new InvalidOperationException("Contextual Enemy Spawn sliders were not mounted in the authoritative Inspector.");
            PlayfieldSurface playfield = instance.FindChild("MainPlayfield", true, false) as PlayfieldSurface
                ?? throw new InvalidOperationException("Main playfield was not mounted for contextual Inspector verification.");
            playfield.AddMarker(MarkerRole.EnemySpawn, false);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Button bindSpawn = (Button)instance.FindChild("BindEnemySpawn", true, false);
            HSlider interval = (HSlider)instance.FindChild("SpawnIntervalOrSpeed", true, false);
            HSlider burst = (HSlider)instance.FindChild("SpawnBurstOrThickness", true, false);
            HSlider maximum = (HSlider)instance.FindChild("SpawnMaxActiveOrRange", true, false);
            Label intervalLabel = (Label)instance.FindChild("SpeedAttributeLabel", true, false);
            Label burstLabel = (Label)instance.FindChild("ThicknessAttributeLabel", true, false);
            Label maximumLabel = (Label)instance.FindChild("RangeAttributeLabel", true, false);
            if (!bindSpawn.Visible
                || interval.MinValue != 1 || interval.MaxValue != 10
                || burst.MinValue != 1 || burst.MaxValue != 10
                || maximum.MinValue != 1 || maximum.MaxValue != 10
                || intervalLabel.Text != "Spawn interval (seconds)"
                || burstLabel.Text != "Burst count"
                || maximumLabel.Text != "Maximum active copies")
                throw new InvalidOperationException("Selecting an Enemy Spawn Point did not expose its contextual Inspector controls.");
            WorldObject spawnMarker = playfield.GetSelectedWorldObject()
                ?? throw new InvalidOperationException("Enemy Spawn Point did not remain the selected world object.");
            ActorView[] actors = playfield.GetChildren().OfType<ActorView>().ToArray();
            if (actors.Length < 2)
                throw new InvalidOperationException("Actor fixture slots were unavailable for Spawn binding verification.");
            ActorView enemyTemplate = actors[1];
            enemyTemplate.ActorName = "Spawn Audit Guard";
            enemyTemplate.AnimationSet = actors[0].AnimationSet;
            enemyTemplate.Visible = true;
            SendKey(main, Key.E);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!editorShell.Visible || !actors[0].EditorMode)
                throw new InvalidOperationException("E did not establish visible Edit mode before drag verification.");
            SendLeftMouse(enemyTemplate, pressed: true);
            if (!editorShell.Visible)
                throw new InvalidOperationException("Dragging/selecting an actor still auto-hid the editor interface.");
            SendLeftMouse(enemyTemplate, pressed: false);
            playfield.SelectWorldObject(spawnMarker.InstanceId);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (bindSpawn.Disabled || !bindSpawn.Text.Contains("Spawn Audit Guard", StringComparison.Ordinal))
                throw new InvalidOperationException("Enemy Spawn Bind control did not retain the selected enemy template.");
            bindSpawn.EmitSignal(BaseButton.SignalName.Pressed);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Button clearSpawn = (Button)instance.FindChild("ClearEnemySpawnBinding", true, false);
            if (!bindSpawn.Text.StartsWith("Bound: Spawn Audit Guard", StringComparison.Ordinal)
                || clearSpawn.Disabled)
                throw new InvalidOperationException("Enemy Spawn binding did not visibly take/stick after pressing Bind.");
            SendKey(main, Key.P);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (editorShell.Visible || actors[0].EditorMode)
                throw new InvalidOperationException("P did not enter Play mode and remove the editor interface.");
            SendKey(main, Key.E);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!editorShell.Visible || !actors[0].EditorMode)
                throw new InvalidOperationException("E did not enter Edit mode and expose the editor interface.");
            SendKey(main, Key.Escape);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (editorShell.Visible || !actors[0].EditorMode)
                throw new InvalidOperationException("Esc did not hide the interface independently of Edit mode.");
            SendKey(main, Key.Escape);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!editorShell.Visible || !actors[0].EditorMode)
                throw new InvalidOperationException("Esc did not restore the interface without changing Edit mode.");
            GD.Print("UI SHELL SMOKE PASS: shell/Inspector/Sprite Studio/Boss safety, mode HUDs, contextual spawn controls, stable drag UI, and independent P/E/Esc authority");
            GetTree().Quit(0);
        }
        catch (Exception exception)
        {
            GD.PushError(exception.ToString());
            GetTree().Quit(1);
        }
    }

    private static void SendKey(Main main, Key key)
    {
        using InputEventKey input = new() { Keycode = key, Pressed = true };
        main._UnhandledKeyInput(input);
    }

    private static void SendLeftMouse(ActorView actor, bool pressed)
    {
        using InputEventMouseButton input = new()
        {
            ButtonIndex = MouseButton.Left,
            Pressed = pressed
        };
        actor._GuiInput(input);
    }

    private async System.Threading.Tasks.Task ClickControlAt(Control control, Vector2 localPosition)
    {
        Vector2 position = control.GlobalPosition + localPosition;
        using InputEventMouseMotion motion = new() { Position = position, GlobalPosition = position };
        Input.ParseInputEvent(motion);
        using InputEventMouseButton press = new()
        {
            ButtonIndex = MouseButton.Left,
            Pressed = true,
            Position = position,
            GlobalPosition = position
        };
        Input.ParseInputEvent(press);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        using InputEventMouseButton release = new()
        {
            ButtonIndex = MouseButton.Left,
            Pressed = false,
            Position = position,
            GlobalPosition = position
        };
        Input.ParseInputEvent(release);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }
}
