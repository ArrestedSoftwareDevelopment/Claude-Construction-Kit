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
            if (instance.FindChild("CombatFxOverlay", true, false) is not CombatFxOverlay combatFx
                || combatFx.MouseFilter != Control.MouseFilterEnum.Ignore)
                throw new InvalidOperationException("The draw-only combat-effects layer can intercept editor or playfield input.");
            TabContainer tabs = instance.FindChild("StableWorkspaceTabs", true, false) as TabContainer
                ?? throw new InvalidOperationException("Stable workspace tabs were not mounted.");
            string[] expected = Enum.GetNames<DackWorkspaceId>();
            string[] actual = Enumerable.Range(0, tabs.GetTabCount()).Select(tabs.GetTabTitle).ToArray();
            if (!actual.SequenceEqual(expected))
                throw new InvalidOperationException($"Workspace tabs differ. Expected {string.Join(", ", expected)}; found {string.Join(", ", actual)}.");
            SendKey(main, Key.Escape);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            TabBar workspaceTabBar = tabs.GetTabBar();
            workspaceTabBar.EmitSignal(TabBar.SignalName.TabClicked, 2);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (tabs.CurrentTab != 2)
                throw new InvalidOperationException($"Workspace tab click did not activate Actors (2); found {tabs.CurrentTab}.");
            if (instance.FindChild("FamilyPresetPicker", true, false) is not OptionButton family || family.ItemCount != 5)
                throw new InvalidOperationException("Family/preset selector is missing or incomplete.");
            if (instance.FindChild("ScreenPuzzleOverlay", true, false) is not ScreenPuzzleOverlay screenPuzzle
                || screenPuzzle.Playfield is null)
                throw new InvalidOperationException("Reassembly's native-resolution screen-puzzle surface was not mounted.");
            family.Select((int)PlaysetMode.Reassembly);
            family.EmitSignal(OptionButton.SignalName.ItemSelected, (long)PlaysetMode.Reassembly);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!screenPuzzle.Visible
                || instance.FindChild("ReassemblyTileSwap", true, false) is not Button
                || instance.FindChild("ReassemblySlidingNumbers", true, false) is not Button
                || instance.FindChild("ReassemblyJigsaw", true, false) is not Button
                || instance.FindChild("ReassemblyShuffle", true, false) is not Button)
                throw new InvalidOperationException("Reassembly family controls did not project into Overview.");
            if (screenPuzzle.MouseFilter != Control.MouseFilterEnum.Ignore
                || editorShell.ZIndex <= screenPuzzle.ZIndex)
                throw new InvalidOperationException("Reassembly's full-screen play surface obscured or intercepted the Editor after family selection.");
            Button jigsawPreset = (Button)instance.FindChild("ReassemblyJigsaw", true, false);
            jigsawPreset.EmitSignal(BaseButton.SignalName.Pressed);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (screenPuzzle.Preset != ScreenPuzzlePreset.Jigsaw || screenPuzzle.Board.Completed)
                throw new InvalidOperationException("Jigsaw preset did not create an unsolved native-screen puzzle.");
            family.Select((int)PlaysetMode.Platformer);
            family.EmitSignal(OptionButton.SignalName.ItemSelected, (long)PlaysetMode.Platformer);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (instance.FindChild("ActorOutliner", true, false) is not VBoxContainer)
                throw new InvalidOperationException("Actor outliner was not mounted.");
            if (instance.FindChild("WorldOutliner", true, false) is not VBoxContainer)
                throw new InvalidOperationException("World outliner was not mounted.");
            if (instance.FindChild("OcrImportProfilePicker", true, false) is not OptionButton ocrProfile
                || ocrProfile.ItemCount != 3
                || ocrProfile.GetItemText((int)OcrImportProfile.Balanced) != "Balanced"
                || instance.FindChild("ReanalyzeSnapshotOcr", true, false) is not Button)
                throw new InvalidOperationException("Fast/Balanced/Thorough OCR import controls were not mounted in Understand.");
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
            Vector2 actorPositionBeforeDrag = enemyTemplate.Position;
            SendLeftMouse(enemyTemplate, pressed: true);
            SendMouseMotion(enemyTemplate, new Vector2(24f, 12f));
            if (!editorShell.Visible)
                throw new InvalidOperationException("Dragging/selecting an actor still auto-hid the editor interface.");
            SendLeftMouse(enemyTemplate, pressed: false);
            Vector2 actorPositionAfterDrag = enemyTemplate.Position;
            if (actorPositionAfterDrag.IsEqualApprox(actorPositionBeforeDrag))
                throw new InvalidOperationException("Actor placement gesture did not move the selected actor.");
            SendHistoryKey(main, Key.Z);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!enemyTemplate.Position.IsEqualApprox(actorPositionBeforeDrag))
                throw new InvalidOperationException("One Undo did not restore the complete actor drag.");
            SendHistoryKey(main, Key.Y);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!enemyTemplate.Position.IsEqualApprox(actorPositionAfterDrag))
                throw new InvalidOperationException("One Redo did not restore the complete actor drag.");
            HSlider actorRadar = instance.FindChild("ActorRadarSlider", true, false) as HSlider
                ?? throw new InvalidOperationException("Actor radar Inspector control was not mounted.");
            double radarBefore = enemyTemplate.RadarRangeUnits;
            actorRadar.Value = radarBefore + 3;
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            double radarAfter = enemyTemplate.RadarRangeUnits;
            if (Mathf.IsEqualApprox(radarAfter, radarBefore))
                throw new InvalidOperationException("Actor Inspector edit did not apply its preview value.");
            SendHistoryKey(main, Key.Z);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!Mathf.IsEqualApprox(enemyTemplate.RadarRangeUnits, radarBefore))
                throw new InvalidOperationException("Actor Inspector property did not undo through its stable-ID command.");
            SendHistoryKey(main, Key.Y);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!Mathf.IsEqualApprox(enemyTemplate.RadarRangeUnits, radarAfter))
                throw new InvalidOperationException("Actor Inspector property did not redo through its stable-ID command.");
            playfield.SelectWorldObject(spawnMarker.InstanceId);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (bindSpawn.Disabled || !bindSpawn.Text.Contains("Spawn Audit Guard", StringComparison.Ordinal))
                throw new InvalidOperationException("Enemy Spawn Bind control did not retain the selected enemy template.");
            double intervalBefore = spawnMarker.SpeedUnits;
            interval.Value = intervalBefore == 4 ? 5 : 4;
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            WorldObject intervalEdited = playfield.GetSelectedWorldObject()
                ?? throw new InvalidOperationException("Enemy Spawn Point selection was lost during Inspector editing.");
            double intervalAfter = intervalEdited.SpeedUnits;
            SendHistoryKey(main, Key.Z);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!Mathf.IsEqualApprox(playfield.GetSelectedWorldObject()?.SpeedUnits ?? -1, intervalBefore))
                throw new InvalidOperationException("World-object Inspector property did not undo through its stable-ID command.");
            SendHistoryKey(main, Key.Y);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!Mathf.IsEqualApprox(playfield.GetSelectedWorldObject()?.SpeedUnits ?? -1, intervalAfter))
                throw new InvalidOperationException("World-object Inspector property did not redo through its stable-ID command.");
            bindSpawn.EmitSignal(BaseButton.SignalName.Pressed);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Button clearSpawn = (Button)instance.FindChild("ClearEnemySpawnBinding", true, false);
            if (!bindSpawn.Text.StartsWith("Bound: Spawn Audit Guard", StringComparison.Ordinal)
                || clearSpawn.Disabled)
                throw new InvalidOperationException("Enemy Spawn binding did not visibly take/stick after pressing Bind.");
            Button duplicateActor = instance.FindChild("DuplicateActorInstance", true, false) as Button
                ?? throw new InvalidOperationException("Actor duplicate command was not mounted.");
            Button deleteActor = instance.FindChild("DeleteActorInstance", true, false) as Button
                ?? throw new InvalidOperationException("Actor delete command was not mounted.");
            string[] actorIdsBeforeDuplicate = playfield.GetChildren().OfType<ActorView>()
                .Where(actor => actor.Visible && !actor.IsPlayable)
                .Select(actor => actor.EntityId)
                .ToArray();
            duplicateActor.EmitSignal(BaseButton.SignalName.Pressed);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            ActorView duplicatedActor = playfield.GetChildren().OfType<ActorView>()
                .Single(actor => actor.Visible && !actor.IsPlayable && !actorIdsBeforeDuplicate.Contains(actor.EntityId));
            string duplicatedActorId = duplicatedActor.EntityId;
            SendHistoryKey(main, Key.Z);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (duplicatedActor.Visible)
                throw new InvalidOperationException("Undo did not remove only the duplicated actor variant.");
            SendHistoryKey(main, Key.Y);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!duplicatedActor.Visible || duplicatedActor.EntityId != duplicatedActorId)
                throw new InvalidOperationException("Redo did not restore the duplicated actor's stable identity.");
            deleteActor.EmitSignal(BaseButton.SignalName.Pressed);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (duplicatedActor.Visible)
                throw new InvalidOperationException("Actor delete command did not remove the selected variant.");
            SendHistoryKey(main, Key.Z);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!duplicatedActor.Visible || duplicatedActor.EntityId != duplicatedActorId)
                throw new InvalidOperationException("Undo did not restore the deleted actor variant.");
            while (playfield.GetChildren().OfType<ActorView>().Count(actor => actor.Visible && !actor.IsPlayable) < 6)
            {
                duplicateActor.EmitSignal(BaseButton.SignalName.Pressed);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            int boundedVariantCount = playfield.GetChildren().OfType<ActorView>().Count(actor => actor.Visible && !actor.IsPlayable);
            duplicateActor.EmitSignal(BaseButton.SignalName.Pressed);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (boundedVariantCount != 6
                || playfield.GetChildren().OfType<ActorView>().Count(actor => actor.Visible && !actor.IsPlayable) != boundedVariantCount)
                throw new InvalidOperationException("Enemy variant authoring exceeded the base-plus-five per-source limit.");
            Button duplicateWorld = instance.FindChild("DuplicateWorldObject", true, false) as Button
                ?? throw new InvalidOperationException("World-object duplicate command was not mounted.");
            Button deleteWorld = instance.FindChild("DeleteWorldObject", true, false) as Button
                ?? throw new InvalidOperationException("World-object delete command was not mounted.");
            int worldCountBeforeDuplicate = playfield.GetPlacedWorldObjects().Length;
            duplicateWorld.EmitSignal(BaseButton.SignalName.Pressed);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            WorldObject duplicatedWorld = playfield.GetSelectedWorldObject()
                ?? throw new InvalidOperationException("Duplicating a world object did not select the new instance.");
            if (playfield.GetPlacedWorldObjects().Length != worldCountBeforeDuplicate + 1
                || duplicatedWorld.InstanceId == spawnMarker.InstanceId)
                throw new InvalidOperationException("World-object duplication did not create one independent stable identity.");
            SendHistoryKey(main, Key.Z);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (playfield.GetPlacedWorldObjects().Length != worldCountBeforeDuplicate)
                throw new InvalidOperationException("Undo did not remove only the duplicated world object.");
            SendHistoryKey(main, Key.Y);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (playfield.GetPlacedWorldObjects().Length != worldCountBeforeDuplicate + 1
                || playfield.GetSelectedWorldObject()?.InstanceId != duplicatedWorld.InstanceId)
                throw new InvalidOperationException("Redo did not restore the duplicated world object identity.");
            deleteWorld.EmitSignal(BaseButton.SignalName.Pressed);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (playfield.GetPlacedWorldObjects().Length != worldCountBeforeDuplicate)
                throw new InvalidOperationException("World-object delete command did not remove one instance.");
            SendHistoryKey(main, Key.Z);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (playfield.GetPlacedWorldObjects().Length != worldCountBeforeDuplicate + 1
                || !playfield.GetPlacedWorldObjects().Any(item => item.InstanceId == duplicatedWorld.InstanceId))
                throw new InvalidOperationException("Undo did not restore the deleted world object identity.");
            playfield.SelectWorldObject(spawnMarker.InstanceId);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            deleteWorld.EmitSignal(BaseButton.SignalName.Pressed);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            SendHistoryKey(main, Key.Z);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!bindSpawn.Text.StartsWith("Bound: Spawn Audit Guard", StringComparison.Ordinal)
                || clearSpawn.Disabled)
                throw new InvalidOperationException("Undo restored a spawn marker but lost its enemy Card binding.");
            SendLeftMouse(enemyTemplate, pressed: true);
            SendLeftMouse(enemyTemplate, pressed: false);
            deleteActor.EmitSignal(BaseButton.SignalName.Pressed);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (enemyTemplate.Visible)
                throw new InvalidOperationException("Deleting a bound actor did not remove its authored template.");
            SendHistoryKey(main, Key.Z);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            playfield.SelectWorldObject(spawnMarker.InstanceId);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!enemyTemplate.Visible
                || !bindSpawn.Text.StartsWith("Bound: Spawn Audit Guard", StringComparison.Ordinal))
                throw new InvalidOperationException("Undo restored a bound actor but lost the actor or Spawn Point relationship.");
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
            GD.Print("UI SHELL SMOKE PASS: shell/Inspector/Sprite Studio/Boss safety, mode HUDs, stable tab/drag UI, bounded actor/world command Undo, contextual spawn controls, and independent P/E/Esc authority");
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

    private static void SendMouseMotion(ActorView actor, Vector2 relative)
    {
        using InputEventMouseMotion input = new() { Relative = relative };
        actor._GuiInput(input);
    }

    private static void SendHistoryKey(Main main, Key key)
    {
        using InputEventKey input = new() { Keycode = key, Pressed = true, CtrlPressed = true };
        main._UnhandledKeyInput(input);
    }

}
