using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.Json;

namespace Dack;

public partial class Main : Control
{
    private Theme _editorTheme = null!;
    private readonly List<ActorView> _actors = [];
    private readonly UiWorkspaceState _uiState = new();
    private readonly DackSession _session = new();
    private readonly WorkspaceRegistry _workspaceRegistry = WorkspaceRegistry.CreateDefault();
    private readonly IPlatformerIntentSource _platformerIntentSource = new GodotPlatformerIntentSource();
    private readonly RandomNumberGenerator _enemyPlacementRandom = new();
    private readonly List<PlayerShot> _playerShots = [];
    private readonly List<EnemyShot> _enemyShots = [];
    private readonly List<ImpactEffect> _impactEffects = [];
    private readonly Dictionary<ActorView, float> _enemyShotTimers = [];
    private readonly Dictionary<ActorView, Vector2> _enemyVelocities = [];
    private readonly Dictionary<ActorView, float> _enemyPatrolDirections = [];
    private readonly Dictionary<ActorView, int> _enemyHealth = [];
    private readonly HashSet<ActorView> _defeatedEnemies = [];
    private readonly Dictionary<string, AudioStreamPlayer> _soundPlayers = [];
    private readonly Dictionary<string, string> _soundCardBindings = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _legacySoundFallbacks = new(StringComparer.OrdinalIgnoreCase);
    private SoundCardPlayer _soundCardPlayer = null!;
    private int _kenneyAuditionSourcesLoaded;
    private readonly Vector2[] _actorAnchors =
    [
        new(0.16f, 0.66f),
        new(0.43f, 0.34f),
        new(0.70f, 0.62f)
    ];

    private Control _workspace = null!;
    private BossOverlayView _bossOverlay = null!;
    private PanelContainer _playfieldFrame = null!;
    private PlayfieldSurface _playfield = null!;
    private CombatFxOverlay _combatFxOverlay = null!;
    private SpritePad _spritePad = null!;
    private Label _selectionLabel = null!;
    private LineEdit _characterNameEdit = null!;
    private Label _bindingLabel = null!;
    private Label _focusedClipLabel = null!;
    private Label _toolLabel = null!;
    private Label _spritePadDraftStatus = null!;
    private Label _motionLabel = null!;
    private PlatformerHudView _platformerHud = null!;
    private HSlider _scaleSlider = null!;
    private SpriteStudioView _sidebar = null!;
    private Button _spritePanelButton = null!;
    private PanelContainer _playsetToolbar = null!;
    private HBoxContainer _playsetToolbarRow = null!;
    private Button _playsetToolbarToggle = null!;
    private Button _onomatopoeiaToggleButton = null!;
    private Control _launchScreen = null!;
    private TextureRect _launchLogo = null!;
    private Label _launchHint = null!;
    private PanelContainer _cockpit = null!;
    private Window? _cockpitWindow;
    private TabContainer _cockpitTabs = null!;
    private OptionButton _familyPresetPicker = null!;
    private readonly Dictionary<DackWorkspaceId, VBoxContainer> _workspaceContributionHosts = [];
    private VBoxContainer _actorOutliner = null!;
    private VBoxContainer _worldOutliner = null!;
    private Label _legacyLibraryStatus = null!;
    private Label _playfieldProfileLabel = null!;
    private VBoxContainer _playfieldRecommendationButtons = null!;
    private List<LegacyAssetBundle> _legacyBundles = [];
    private CharacterPreviewPanel _characterPreview = null!;
    private CharacterPreviewPanel _spriteEditorPreview = null!;
    private Label _characterWorkbenchStatus = null!;
    private readonly List<Button> _editorPlayButtons = [];
    private Label _cockpitStatus = null!;
    private Button _transportModeButton = null!;
    private Button _transportFreezeButton = null!;
    private Button _transportStopButton = null!;
    private Label _inspectorText = null!;
    private Label _actorInspectorSummary = null!;
    private Control _actorInspectorSection = null!;
    private LineEdit _actorInspectorName = null!;
    private OptionButton _actorAiPicker = null!;
    private CheckBox _actorProjectileCheck = null!;
    private CheckBox _actorTextAwareCheck = null!;
    private CheckBox _actorVisibleCheck = null!;
    private CheckBox _actorShadowCheck = null!;
    private HSlider _actorRadarSlider = null!;
    private HSlider _actorToughnessSlider = null!;
    private HSlider _actorScaleSlider = null!;
    private HSlider _actorOpacitySlider = null!;
    private ColorPickerButton _actorTintPicker = null!;
    private CardSlot _actorProjectileInspectorSlot = null!;
    private CardSlot _actorEffectInspectorSlot = null!;
    private bool _updatingActorInspector;
    private Control _inspectorPanel = null!;
    private SnapshotWorkshop? _snapshotWorkshop;
    private Control _dockedInspectorHost = null!;
    private PanelContainer _floatingInspector = null!;
    private VBoxContainer _floatingInspectorHost = null!;
    private PopupPanel _catBehaviorPopup = null!;
    private Label _catBehaviorName = null!;
    private OptionButton _catTargetPicker = null!;
    private SpinBox _catLaserDistance = null!;
    private SpinBox _catLaserAngle = null!;
    private CheckBox _catBashTextCheck = null!;
    private CheckBox _catTextAwareCheck = null!;
    private CheckBox _catWanderCheck = null!;
    private CheckBox _catNapCheck = null!;
    private bool _updatingCatBehavior;
    private Label _attributeText = null!;
    private Button _bindEnemySpawnButton = null!;
    private Button _clearEnemySpawnButton = null!;
    private Label _speedAttributeLabel = null!;
    private Label _thicknessAttributeLabel = null!;
    private Label _rangeAttributeLabel = null!;
    private HSlider _speedSlider = null!;
    private HSlider _thicknessSlider = null!;
    private HSlider _rangeSlider = null!;
    private HSlider _opacitySlider = null!;
    private HSlider _gravitySlider = null!;
    private AnimationStripPreview _tgcStripPreview = null!;
    private SpinBox _tgcNumberBase = null!;
    private VBoxContainer _tgcClipRows = null!;
    private readonly List<TgcClipRow> _tgcClipRowModels = [];
    private SpriteStudioSession SpriteStudio => _session.SpriteStudio;
    private string _animationEditorName { get => SpriteStudio.SourceName; set => SpriteStudio.SourceName = value; }
    private string _animationEditorSource { get => SpriteStudio.SourcePath; set => SpriteStudio.SourcePath = value; }
    private string _animationEditorSourceKind { get => SpriteStudio.SourceKind; set => SpriteStudio.SourceKind = value; }
    private string _animationEditorSourceId { get => SpriteStudio.SourceId; set => SpriteStudio.SourceId = value; }
    private string _animationEditorFolder { get => SpriteStudio.SourceFolder; set => SpriteStudio.SourceFolder = value; }
    private string _animationEditorFileName { get => SpriteStudio.ManifestFileName; set => SpriteStudio.ManifestFileName = value; }
    private SpriteFrame[] _animationEditorFrames => SpriteStudio.Frames;
    private SpriteFrame[] _focusedClipFrames { get => SpriteStudio.FocusedFrames; set => SpriteStudio.SetFocusedFrames(value); }
    private TgcClipRow? _focusedClipRow;
    private int _focusedClipFrameIndex { get => SpriteStudio.FocusedFrameIndex; set => SpriteStudio.SetFocusedFrameIndex(value); }
    private int _animationEditorFrameCount => SpriteStudio.Frames.Length;
    private bool _syncingClipUnavailable;
    private bool _syncingCharacterName;
    private readonly string[] _tgcPresetLabels =
    [
        "Idle",
        "Run Shoot",
        "Jump Shoot",
        "Fall",
        "Climb Up",
        "Climb Down",
        "Dig Up",
        "Dig Down",
        "Shoot Up",
        "Shoot Down",
        "Bounce",
        "Turn",
        "Land",
        "Climb",
        "Dig",
        "Shoot",
        "Punch",
        "Pounce",
        "Hurt",
        "Death",
        "Special"
    ];
    private ColorPickerButton _tintPicker = null!;
    private CheckBox _customTintCheck = null!;
    private BrickbatOverlay _brickbatOverlay = null!;
    private PinballOverlay _pinballOverlay = null!;
    private ActorView _selectedActor = null!;
    private ActorView _player = null!;
    private EditableSpriteModel _initialModel = null!;
    private PresentationSafetyService PresentationSafety => _session.PresentationSafety;
    private bool _bossMode => PresentationSafety.BossActive;
    private bool _desktopParked;
    private bool _launchScreenActive = true;
    private double _launchScreenClock;
    private double _elapsed;
    private PlatformerRuntimeSession PlatformerRuntime => _session.PlatformerRuntime;
    private Vector2 _playerPosition { get => PlatformerRuntime.Position; set => PlatformerRuntime.Position = value; }
    private Vector2 _playerVelocity { get => PlatformerRuntime.Velocity; set => PlatformerRuntime.Velocity = value; }
    private bool _playerOnGround { get => PlatformerRuntime.OnGround; set => PlatformerRuntime.OnGround = value; }
    private readonly Dictionary<WorldObject, RollingBarrelState> _rollingBarrelStates = [];
    private readonly Dictionary<string, string> _enemySpawnBindings = new(StringComparer.Ordinal);
    private readonly EnemySpawnScheduler _enemySpawnScheduler = new();
    private readonly Dictionary<ActorView, SpawnedEnemyRuntime> _spawnedEnemies = [];
    private readonly record struct SpawnedEnemyRuntime(string MarkerId, string TemplateActorId);
    private sealed class RollingBarrelState(Vector2 position, Vector2 velocity)
    {
        public Vector2 Position { get; set; } = position;
        public Vector2 Velocity { get; set; } = velocity;
    }
    private bool _platformerSafetyFloor = true;
    private bool _textTerrainEnabled = true;
    private bool _textDestructionEnabled = true;
    private bool _gunEnabled = true;
    private bool _editorMode { get => _session.Play.EditorMode; set => _session.Play.SetEditorMode(value); }
    private bool _simulationFrozen { get => _session.Play.SimulationFrozen; set => _session.Play.SetSimulationFrozen(value); }
    private bool _simulationStopped { get => _session.Play.SimulationStopped; set => _session.Play.SetSimulationStopped(value); }
    private bool _dualMonitorLayout;
    private int _singleMonitorScreen;
    private int _editorMonitorScreen;
    private int _playfieldMonitorScreen;
    private readonly DesktopOverlayHost _desktopOverlayHost = new();
    private DesktopOverlaySurface? _desktopOverlaySurface;
    private WindowsGlobalHotkeyService? _globalHotkeys;
    private bool _desktopOverlayActive => PresentationSafety.OverlayActive;
    private bool _overlayWorkspaceWasVisible;
    private bool _overlayBossWasVisible;
    private bool _overlayBossModeWasActive;
    private bool _overlayLaunchWasVisible;
    private bool _overlayLaunchWasActive;
    private bool _overlayCockpitWindowWasVisible;
    private bool _overlayWorkshopWasVisible;
    private bool _overlayInteractionMode => PresentationSafety.InteractionArmed;
    private ActorView? _overlayPreviousSelectedActor;
    private const double OverlayInteractionTimeoutSeconds = 20.0;
    private bool _liveRefreshInProgress => PresentationSafety.RefreshInProgress;
    private CapturedPageFrame? _liveRefreshCandidate => PresentationSafety.RefreshCandidate;
    private ConfirmationDialog? _liveRefreshDialog;

    private const int FileOpenCommand = 1;
    private const int FileSaveCommand = 2;
    private const int FileSnapshotCommand = 3;
    private const int FileResetCommand = 4;
    private const int FileSnapshotHistoryCommand = 5;
    private const int FileDesktopCommand = 6;
    private const int FileSnapshotWorkshopCommand = 7;
    private const int FileRefreshLiveSourceCommand = 8;
    private const int TransportRunCommand = 1;
    private const int TransportFreezeCommand = 2;
    private const int TransportStopCommand = 3;
    private const int TransportPlayCommand = 4;
    private const int TransportEditCommand = 5;
    private const int EditUndoCommand = 1;
    private const int EditRedoCommand = 2;
    private bool _enemyAiEnabled = true;
    private bool _enemyTracksPlayer = true;
    private bool _enemyProjectilesEnabled = true;
    private bool _explosionsDamageText = true;
    private bool _onomatopoeiaEnabled = true;
    private bool _partialDamageEnabled = true;
    private bool _soundEnabled = true;
    private bool _updatingAttributeControls;
    private bool _goalReached { get => PlatformerRuntime.GoalReached; set => PlatformerRuntime.GoalReached = value; }
    private double _deathTestSeconds { get => PlatformerRuntime.DeathPreviewSeconds; set => PlatformerRuntime.DeathPreviewSeconds = value; }
    private double _shootAnimSeconds { get => PlatformerRuntime.ShootAnimationSeconds; set => PlatformerRuntime.ShootAnimationSeconds = value; }
    private double _punchPreviewSeconds;
    private ActorView? _motionPreviewActor;
    private double _motionPreviewSeconds;
    private ActorMotionState _motionPreviewReturnState = ActorMotionState.Idle;
    private double _contactInvulnerabilitySeconds { get => PlatformerRuntime.ContactInvulnerabilitySeconds; set => PlatformerRuntime.ContactInvulnerabilitySeconds = value; }
    private double _hazardArmDelaySeconds { get => PlatformerRuntime.HazardArmDelaySeconds; set => PlatformerRuntime.HazardArmDelaySeconds = value; }
    private int _platformerScore { get => PlatformerRuntime.Score; set => PlatformerRuntime.Score = value; }
    private int _platformerLives { get => PlatformerRuntime.Lives; set => PlatformerRuntime.Lives = value; }
    private int _playerHealth { get => PlatformerRuntime.Health; set => PlatformerRuntime.Health = value; }
    private int _playerMaxHealth { get => PlatformerRuntime.MaxHealth; set => PlatformerRuntime.MaxHealth = value; }
    private int _enemyShotDamage = 1;
    private int _playerShotPower = 1;
    private int _platformerDeaths { get => PlatformerRuntime.Deaths; set => PlatformerRuntime.Deaths = value; }
    private string _platformerStatus { get => PlatformerRuntime.Status; set => PlatformerRuntime.Status = value; }
    private float _actorSizeMultiplier = 2f;
    private float _minLandingSupportRatio = 0.45f;
    private float _fallDeathHeightUnits = 18f;
    private float _enemyShotRangeUnits = 34f;
    private float _lastGroundY;
    private PlatformerMode _platformerMode = PlatformerMode.Horizontal;
    private PlaysetMode _playsetMode { get => _session.Play.Playset; set => _session.Play.SetPlayset(value); }
    private float _gravityScale = 1f;
    private float _textUnitPixels = 7f;

    public override void _Ready()
    {
        if (FoundationFixtureAudit.IsRequested())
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
            return;
        }

        _editorTheme = DackUiTheme.Create();
        Theme = _editorTheme;
        EnsureInputActions();
        BuildInterface();
        CreateActors();
        InitializeGlobalHotkeys();
        SyncEditorModeToScene();
        _playfield.Resized += OnPlayfieldResized;
        SelectActor(_actors[0]);
        RefreshPlayfieldProfile();
        UpdateCursorMode();
        SetProcess(true);
    }

    public override void _Process(double delta)
    {
        ProcessGlobalHotkeys();
        ProcessLiveSourceRefresh();
        if (PresentationSafety.ShouldExpireInteraction(delta))
            EndOverlayInteraction("Interaction timed out; the live desktop is click-through again.");
        _elapsed += delta;
        _playfield.ElapsedSeconds = (float)_elapsed;
        UpdateLaunchScreen((float)delta);
        UpdateActorMotionPreview(delta);
        if (_dualMonitorLayout && DisplayServer.GetScreenCount() < 2)
            DisableDualMonitorLayout("Second monitor disconnected; returned to the single-monitor layout.");
        if (_cockpit is not null && _cockpit.Visible)
        {
            FitCockpitToViewport();
            RefreshCockpitStatus();
        }

        if (_editorMode)
        {
            // Build mode remains interactive even while simulation is frozen:
            // placement, selection, and animation previews still need to update.
            UpdateActorPresentation((float)delta);
            UpdatePunchPreview(delta);
        }
        else if (!_simulationFrozen)
        {
            PlatformerWorldQuery? platformerWorld = _playsetMode == PlaysetMode.Platformer
                ? CapturePlatformerWorldQuery()
                : null;
            UpdatePlayer(delta, platformerWorld);
            UpdateOverheadPlayer(delta);
            UpdateActorPresentation((float)delta);
            UpdatePunchPreview(delta);

            if (!_editorMode)
            {
                UpdateRollingBarrels((float)delta);
                UpdateEnemySpawns(delta, platformerWorld);
                UpdateEnemies((float)delta, platformerWorld);
                UpdateEnemyShots((float)delta);
            }

            UpdateImpactEffects((float)delta);
        }

        RefreshPlatformerHud();
    }

    public override void _ExitTree()
    {
        if (_desktopOverlayHost.IsActive)
            _desktopOverlayHost.Restore(GetWindow());
        _globalHotkeys?.Dispose();
        _globalHotkeys = null;
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is InputEventKey key
            && key.Pressed
            && !key.Echo
            && key.CtrlPressed
            && key.AltPressed
            && key.Keycode == Key.B)
        {
            // RegisterHotKey owns this chord while available. Handling it here
            // as well would turn Boss mode on and immediately back off.
            if (_globalHotkeys?.IsActive != true)
            {
                DismissLaunchScreen();
                ToggleBossMode();
            }
            GetViewport().SetInputAsHandled();
        }
        else if (@event is InputEventKey interactionKey
                 && interactionKey.Pressed
                 && !interactionKey.Echo
                 && interactionKey.Keycode == Key.Escape
                 && _overlayInteractionMode)
        {
            EndOverlayInteraction("Interaction released with Esc; the live desktop is click-through again.");
            GetViewport().SetInputAsHandled();
        }
        else if (@event is InputEventKey historyKey
                 && historyKey.Pressed
                 && !historyKey.Echo
                 && historyKey.CtrlPressed
                 && !historyKey.AltPressed
                 && !historyKey.MetaPressed
                 && !IsTextEntryFocused()
                 && historyKey.Keycode is Key.Z or Key.Y)
        {
            if (historyKey.Keycode == Key.Z && !historyKey.ShiftPressed)
                UndoWorkspaceCommand();
            else
                RedoWorkspaceCommand();
            GetViewport().SetInputAsHandled();
        }
        else if (@event is InputEventKey resetKey
                 && resetKey.Pressed
                 && !resetKey.Echo
                 && resetKey.Keycode == Key.R
                 && !resetKey.CtrlPressed
                 && !resetKey.AltPressed
                 && !resetKey.ShiftPressed
                 && !resetKey.MetaPressed
                 && !_editorMode
                 && !_launchScreenActive
                 && !_desktopParked
                 && !IsTextEntryFocused())
        {
            ResetGameplayFromHotkey();
            GetViewport().SetInputAsHandled();
        }
        else if (@event is InputEventKey authorityKey
                 && authorityKey.Pressed
                 && !authorityKey.Echo
                 && !authorityKey.CtrlPressed
                 && !authorityKey.AltPressed
                 && !authorityKey.ShiftPressed
                 && !authorityKey.MetaPressed
                 && authorityKey.Keycode is Key.P or Key.E
                 && !_desktopOverlayActive
                 && !_bossMode
                 && !_desktopParked
                 && !IsTextEntryFocused())
        {
            if (authorityKey.Keycode == Key.P)
                EnterPlayMode();
            else
                EnterEditMode();
            GetViewport().SetInputAsHandled();
        }
        else if (@event is InputEventKey toolbarKey
                 && toolbarKey.Pressed
                 && !toolbarKey.Echo
                 && toolbarKey.Keycode == Key.F1)
        {
            TogglePlaysetToolbar();
            GetViewport().SetInputAsHandled();
        }
        else if (@event is InputEventKey playModeKey
                 && playModeKey.Pressed
                 && !playModeKey.Echo
                 && playModeKey.Keycode == Key.F6)
        {
            DismissLaunchScreen();
            ToggleBuildPlayMode();
            GetViewport().SetInputAsHandled();
        }
        else if (@event is InputEventKey freezeKey
                 && freezeKey.Pressed
                 && !freezeKey.Echo
                 && freezeKey.Keycode == Key.F7)
        {
            DismissLaunchScreen();
            ToggleSimulationFreeze();
            GetViewport().SetInputAsHandled();
        }
        else if (@event is InputEventKey escKey
                 && escKey.Pressed
                 && !escKey.Echo
                 && escKey.Keycode == Key.Escape)
        {
            DismissLaunchScreen();
            ToggleCockpit();
            GetViewport().SetInputAsHandled();
        }
    }

    private void BuildInterface()
    {
        _workspace = new VBoxContainer();
        _workspace.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_workspace);

        PanelContainer header = new()
        {
            CustomMinimumSize = new Vector2(0, 62)
        };
        header.AddThemeStyleboxOverride("panel", DackUiTheme.Surface(DackUiTheme.Chrome.ToHtml(), "#425261", 0, 0));
        header.Visible = false;
        _workspace.AddChild(header);

        MarginContainer headerMargin = Margins(20, 14, 20, 12);
        header.AddChild(headerMargin);
        HBoxContainer headerRow = new();
        headerMargin.AddChild(headerRow);

        Label title = new()
        {
            Text = "DACK  //  LIVE SPRITE LAB",
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            ThemeTypeVariation = "DackChromeHeading"
        };
        title.AddThemeFontSizeOverride("font_size", 22);
        headerRow.AddChild(title);

        Label status = new()
        {
            Text = "RAD 01   â€¢   LOCAL PLAYFIELD",
            VerticalAlignment = VerticalAlignment.Center
        };
        status.AddThemeColorOverride("font_color", new Color("#AAB7C4"));
        status.AddThemeFontSizeOverride("font_size", 13);
        headerRow.AddChild(status);

        Button bossButton = Button("Boss Key  Ctrl+Alt+B");
        bossButton.Pressed += ToggleBossMode;
        headerRow.AddChild(bossButton);

        _spritePanelButton = Button("Show Sprite Pad");
        _spritePanelButton.Pressed += ToggleSpritePanel;
        headerRow.AddChild(_spritePanelButton);

        HSplitContainer body = new()
        {
            SizeFlagsVertical = SizeFlags.ExpandFill,
            SplitOffsets = [1280]
        };
        _workspace.AddChild(body);

        _playfieldFrame = new PanelContainer
        {
            CustomMinimumSize = Vector2.Zero
        };
        _playfieldFrame.AddThemeStyleboxOverride("panel", FlatStyle("#111820", 0));
        body.AddChild(_playfieldFrame);

        MarginContainer playfieldMargin = Margins(0, 0, 0, 0);
        _playfieldFrame.AddChild(playfieldMargin);
        _playfield = new PlayfieldSurface
        {
            Name = "MainPlayfield",
            ClipContents = true,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        playfieldMargin.AddChild(_playfield);
        _playfield.WorldObjectSelectionChanged += text =>
        {
            if (_inspectorText is not null)
                _inspectorText.Text = text;
        };
        _playfield.WorldObjectSelectionObjectChanged += selected =>
        {
            if (_actorInspectorSection is not null)
                _actorInspectorSection.Visible = false;
            UpdateAttributeControls(selected);
            if (selected is not null)
            {
                _session.Selection.Select(new SelectionRef(SelectionKind.WorldObject, selected.InstanceId, selected.Kind.ToString()));
                RefreshWorldOutliner();
            }
        };
        _playfield.WorldObjectChanged += reason =>
        {
            PruneEnemySpawnBindings();
            MarkSessionDirty(reason);
            RefreshWorldOutliner();
        };
        _playfield.WorldObjectInspectionRequested += selected =>
        {
            if (selected is not null)
                ShowFloatingInspector($"{selected.Kind} Card Instance", GetViewport().GetMousePosition(), actorContext: false);
        };
        _playfield.CardDroppedOnPlayfield += OnPlayfieldCardDropped;
        BuildAudioDeck();
        BuildKenneySoundCardDeck();
        BuildPlaysetToolbar();
        BuildCockpit();
        BuildFloatingInspector();
        BuildCatBehaviorPopup();
        BuildPlatformerHud();
        BuildLaunchScreen();

        PackedScene studioScene = GD.Load<PackedScene>("res://SpriteStudioView.tscn");
        _sidebar = studioScene.Instantiate<SpriteStudioView>();
        _sidebar.ApplyStudioTheme(_editorTheme);
        _sidebar.BindSession(SpriteStudio);
        _sidebar.CloseRequested += CloseSpritePanel;
        body.AddChild(_sidebar);

        VBoxContainer side = _sidebar.ContentHost;

        HBoxContainer spriteEditorTopBlock = new()
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill
        };
        spriteEditorTopBlock.AddThemeConstantOverride("separation", 14);
        side.AddChild(spriteEditorTopBlock);

        _spriteEditorPreview = new CharacterPreviewPanel
        {
            CustomMinimumSize = new Vector2(340, 240),
            BackgroundColor = new Color("#FFFFFF"),
            BorderColor = new Color("#D9DEE5"),
            TitleColor = new Color("#202A34"),
            TextColor = new Color("#202A34"),
            MutedTextColor = new Color("#52606D")
        };
        spriteEditorTopBlock.AddChild(_spriteEditorPreview);

        VBoxContainer editSpriteColumn = new()
        {
            CustomMinimumSize = new Vector2(260, 0)
        };
        editSpriteColumn.AddThemeConstantOverride("separation", 6);
        spriteEditorTopBlock.AddChild(editSpriteColumn);

        editSpriteColumn.AddChild(Heading("EDIT FRAME SPRITE"));
        _spritePad = new SpritePad
        {
            DisplaySize = 240f,
            CustomMinimumSize = new Vector2(240, 240)
        };
        editSpriteColumn.AddChild(_spritePad);

        HBoxContainer tools = new();
        tools.AddThemeConstantOverride("separation", 6);
        editSpriteColumn.AddChild(tools);

        Button paint = Button("Paint");
        paint.Pressed += () =>
        {
            _spritePad.Erasing = false;
            _toolLabel.Text = "Tool: paint";
        };
        tools.AddChild(paint);

        Button erase = Button("Erase");
        erase.Pressed += () =>
        {
            _spritePad.Erasing = true;
            _toolLabel.Text = "Tool: erase";
        };
        tools.AddChild(erase);

        HBoxContainer swatches = new();
        swatches.AddThemeConstantOverride("separation", 5);
        editSpriteColumn.AddChild(swatches);
        foreach (Color color in new[]
                 {
                     new Color("#181A1F"),
                     new Color("#FF5C35"),
                     new Color("#F4C95D"),
                     new Color("#5CB8A7"),
                     new Color("#4378B8")
                 })
        {
            Button swatch = new()
            {
                CustomMinimumSize = new Vector2(34, 34),
                TooltipText = $"Paint {color.ToHtml(false)}"
            };
            swatch.AddThemeStyleboxOverride("normal", FlatStyle(color.ToHtml(false), 3));
            swatch.AddThemeStyleboxOverride("hover", FlatStyle(color.Lightened(0.15f).ToHtml(false), 3));
            swatch.Pressed += () =>
            {
                _spritePad.PaintColor = color;
                _spritePad.Erasing = false;
                _toolLabel.Text = $"Tool: paint #{color.ToHtml(false)}";
            };
            swatches.AddChild(swatch);
        }

        _toolLabel = new Label
        {
            Text = "Tool: paint",
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        _toolLabel.AddThemeColorOverride("font_color", new Color("#52606D"));
        _toolLabel.AddThemeFontSizeOverride("font_size", 12);
        editSpriteColumn.AddChild(_toolLabel);

        HBoxContainer pixelDraftActions = new();
        pixelDraftActions.AddThemeConstantOverride("separation", 6);
        editSpriteColumn.AddChild(pixelDraftActions);

        Button applySpritePixels = Button("Apply Pixels");
        applySpritePixels.Name = "ApplySpritePixels";
        applySpritePixels.TooltipText = "Commit the live-linked pixel draft as one undoable workspace change.";
        applySpritePixels.Pressed += ApplySpritePadDraft;
        pixelDraftActions.AddChild(applySpritePixels);

        Button cancelSpritePixels = Button("Cancel Pixels");
        cancelSpritePixels.Name = "CancelSpritePixels";
        cancelSpritePixels.TooltipText = "Restore the sprite exactly as it was before this pixel draft.";
        cancelSpritePixels.Pressed += CancelSpritePadDraft;
        pixelDraftActions.AddChild(cancelSpritePixels);

        _spritePadDraftStatus = new Label
        {
            Name = "SpritePadDraftStatus",
            Text = "PIXEL DRAFT CLEAN",
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        _spritePadDraftStatus.AddThemeColorOverride("font_color", new Color("#52606D"));
        _spritePadDraftStatus.AddThemeFontSizeOverride("font_size", 12);
        editSpriteColumn.AddChild(_spritePadDraftStatus);
        SpriteStudio.PixelPad.Changed += RefreshSpritePadDraftStatus;

        VBoxContainer spriteEditorActorInfo = new()
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        spriteEditorActorInfo.AddThemeConstantOverride("separation", 8);
        spriteEditorTopBlock.AddChild(spriteEditorActorInfo);

        Label selectedHeading = Heading("SELECTED ACTOR");
        spriteEditorActorInfo.AddChild(selectedHeading);

        _selectionLabel = new Label();
        _selectionLabel.AddThemeFontSizeOverride("font_size", 20);
        _selectionLabel.AddThemeColorOverride("font_color", new Color("#202A34"));
        spriteEditorActorInfo.AddChild(_selectionLabel);

        _characterNameEdit = new LineEdit
        {
            PlaceholderText = "Character name",
            CustomMinimumSize = new Vector2(0, 32),
            SelectAllOnFocus = true
        };
        _characterNameEdit.TextChanged += RenameSelectedCharacter;
        spriteEditorActorInfo.AddChild(_characterNameEdit);

        _bindingLabel = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        _bindingLabel.AddThemeColorOverride("font_color", new Color("#52606D"));
        _bindingLabel.AddThemeFontSizeOverride("font_size", 12);
        spriteEditorActorInfo.AddChild(_bindingLabel);

        _focusedClipLabel = new Label
        {
            Text = "Focused clip: click an animation row",
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        _focusedClipLabel.AddThemeColorOverride("font_color", new Color("#202A34"));
        _focusedClipLabel.AddThemeFontSizeOverride("font_size", 13);
        spriteEditorActorInfo.AddChild(_focusedClipLabel);

        Button previousFrame = Button("Prev Frame");
        previousFrame.TooltipText = "Step backward through the focused animation sequence.";
        previousFrame.Pressed += () => StepFocusedClipFrame(-1);

        Button playFocusedClip = Button("Play Clip");
        playFocusedClip.TooltipText = "Return the preview to looping the focused animation sequence.";
        playFocusedClip.Pressed += PlayFocusedClipSequence;

        Button nextFrame = Button("Next Frame");
        nextFrame.TooltipText = "Step forward through the focused animation sequence.";
        nextFrame.Pressed += () => StepFocusedClipFrame(1);
        spriteEditorActorInfo.AddChild(ButtonRow(previousFrame, playFocusedClip, nextFrame));

        side.AddChild(Heading("CHARACTER PICKER"));

        GridContainer characterPicker = new()
        {
            Columns = 3,
            SizeFlagsHorizontal = SizeFlags.ExpandFill
        };
        characterPicker.AddThemeConstantOverride("h_separation", 6);
        characterPicker.AddThemeConstantOverride("v_separation", 6);
        side.AddChild(characterPicker);

        Button stickman2 = Button("Stickman 2.0");
        stickman2.TooltipText = "Use the OctoPyte v0.2 stick figure set with Melee/Punch and Death sheets.";
        stickman2.Pressed += () =>
        {
            LoadStickmanV2EditorDefaults();
            ApplyTgcClipRanges();
        };
        characterPicker.AddChild(stickman2);

        Button stickman = Button("Classic Stickman");
        stickman.TooltipText = "Use the OctoPyte v0.1 thin stick figure animation set.";
        stickman.Pressed += () =>
        {
            LoadStickmanEditorDefaults();
            ApplyTgcClipRanges();
        };
        characterPicker.AddChild(stickman);

        Button gameCreatorPlayer = Button("TGC Player");
        gameCreatorPlayer.TooltipText = "Use The Game Creator's Pack player strip via local blob-detected frames.";
        gameCreatorPlayer.Pressed += () =>
        {
            LoadTgcEditorDefaults();
            ApplyTgcClipRanges();
        };
        characterPicker.AddChild(gameCreatorPlayer);

        Button dungeonRunner = Button("Dungeon Runner");
        dungeonRunner.TooltipText = "Use the CC0 8-Bit Dungeon climber with Lode Runner-style ladder frames.";
        dungeonRunner.Pressed += () =>
        {
            LoadDungeonRunnerEditorDefaults();
            ApplyTgcClipRanges();
        };
        characterPicker.AddChild(dungeonRunner);

        Button knight = Button("Knight");
        knight.TooltipText = "Use the discrete transparent Knight strips with Idle, Run, Jump/Fall, Roll, Attack, Shield, and Death animations.";
        knight.Pressed += () =>
        {
            LoadKnightEditorDefaults();
            ApplyTgcClipRanges();
        };
        characterPicker.AddChild(knight);

        Button sunnyDragon = Button("Sunny Dragon");
        sunnyDragon.TooltipText = "Add the Legacy Collection Sunny Dragon fly strip as the first animated enemy.";
        sunnyDragon.Pressed += () =>
        {
            LoadSunnyDragonEditorDefaults();
            SetEnemyCharacter("Sunny Dragon", SpriteAnimationSet.TryLoadSunnyDragon(), "Sunny Dragon added as the first animated enemy. Its fly strip is a 9-frame grid source that can be renamed, labeled, saved, and loaded.");
        };
        characterPicker.AddChild(sunnyDragon);

        Button tgcOrange = Button("Orange Worker");
        tgcOrange.TooltipText = "Add the TGC Orange Worker as an enemy.";
        tgcOrange.Pressed += () => AddTgcEnemy(
            "Orange Worker",
            SpriteAnimationSet.TryLoadTgcOrangeWorker(),
            "TGC Orange Worker added as an enemy. Good for simple ground patrol/blocker roles."
        );
        characterPicker.AddChild(tgcOrange);

        Button tgcRed = Button("Red Runner");
        tgcRed.TooltipText = "Add the TGC Red Runner as an enemy.";
        tgcRed.Pressed += () => AddTgcEnemy(
            "Red Runner",
            SpriteAnimationSet.TryLoadTgcRedRunner(),
            "TGC Red Runner added as an enemy. Good for faster patrol/chase roles."
        );
        characterPicker.AddChild(tgcRed);

        Button tgcBlue = Button("Blue Guard");
        tgcBlue.TooltipText = "Add the TGC Blue Guard as an enemy.";
        tgcBlue.Pressed += () => AddTgcEnemy(
            "Blue Guard",
            SpriteAnimationSet.TryLoadTgcBlueGuard(),
            "TGC Blue Guard added as an enemy. Good for patrol/guard roles."
        );
        characterPicker.AddChild(tgcBlue);

        Button tgcGreen = Button("Green Crawler");
        tgcGreen.TooltipText = "Add the TGC Green Crawler as an enemy.";
        tgcGreen.Pressed += () => AddTgcEnemy(
            "Green Crawler",
            SpriteAnimationSet.TryLoadTgcGreenCrawler(),
            "TGC Green Crawler added as an enemy. Good for crawling/slime/insect-style hazards."
        );
        characterPicker.AddChild(tgcGreen);

        Button tgcSnake = Button("Green Snake");
        tgcSnake.TooltipText = "Add the lower TGC snake/crawler animation as its own enemy.";
        tgcSnake.Pressed += () => AddTgcEnemy(
            "Green Snake",
            SpriteAnimationSet.TryLoadTgcGreenSnake(),
            "TGC Green Snake added as an enemy. Good for snake/maze/crawler experiments."
        );
        characterPicker.AddChild(tgcSnake);

        Button tgcBoss = Button("Shooter Boss");
        tgcBoss.TooltipText = "Add the TGC Shooter Boss as a static/large enemy.";
        tgcBoss.Pressed += () => AddTgcEnemy(
            "Shooter Boss",
            SpriteAnimationSet.TryLoadTgcShooterBoss(),
            "TGC Shooter Boss added as an enemy/boss/pinball toy candidate."
        );
        characterPicker.AddChild(tgcBoss);

        Button tgcFleet = Button("Shooter Fleet");
        tgcFleet.TooltipText = "Add the TGC Shooter Fleet sheet as an enemy.";
        tgcFleet.Pressed += () => AddTgcEnemy(
            "Shooter Fleet",
            SpriteAnimationSet.TryLoadTgcShooterFleet(),
            "TGC Shooter Fleet added as an enemy. This is a rough first atlas import; exact per-ship slicing comes later."
        );
        characterPicker.AddChild(tgcFleet);

        Button battleShip = Button("Battle Ship");
        battleShip.TooltipText = "Use the Legacy top-down shooter ship as the Overhead/space player.";
        battleShip.Pressed += () => SetPlayerCharacter(
            "Battle Ship 01",
            SpriteAnimationSet.TryLoadBattleFleetRedShip01(),
            "Battle Ship 01 loaded as the Overhead player. Its five frames are heading bins, not walk frames: movement chooses the visible ship direction.",
            "battle-fleet-red-ship-01"
        );
        characterPicker.AddChild(battleShip);

        side.AddChild(Heading("ANIMATION FRAME EDITOR"));
        side.AddChild(CockpitNote("Name actions, edit start/end frame numbers, and add labels. The preview highlights every labeled range."));
        _tgcStripPreview = new AnimationStripPreview
        {
            Columns = 8,
            SizeFlagsHorizontal = SizeFlags.ExpandFill
        };
        side.AddChild(_tgcStripPreview);

        HBoxContainer numbering = new();
        numbering.AddThemeConstantOverride("separation", 6);
        Label numberLabel = new()
        {
            Text = "Number from",
            CustomMinimumSize = new Vector2(92, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        numberLabel.AddThemeColorOverride("font_color", new Color("#202A34"));
        numberLabel.AddThemeFontSizeOverride("font_size", 12);
        numbering.AddChild(numberLabel);
        _tgcNumberBase = ClipEndpointSpin(0, 999);
        _tgcNumberBase.ValueChanged += _ =>
        {
            MarkSpriteStudioDraftDirty("Frame numbering changed");
            UpdateTgcStripPreview();
        };
        numbering.AddChild(_tgcNumberBase);
        side.AddChild(numbering);

        _tgcClipRows = new VBoxContainer();
        _tgcClipRows.AddThemeConstantOverride("separation", 4);
        side.AddChild(_tgcClipRows);
        LoadTgcEditorDefaults();

        Button addPreset = Button("Add Preset Label");
        addPreset.Pressed += () =>
        {
            string label = NextMissingPresetLabel();
            int maxFrame = Mathf.Max(0, _animationEditorFrameCount - 1);
            int frame = Mathf.Clamp(_tgcClipRowModels.Count * 2, 0, maxFrame);
            AddTgcClipRow(label, frame, frame, maxFrame);
            MarkSpriteStudioDraftDirty($"{label} label added");
            UpdateTgcStripPreview();
            _inspectorText.Text = $"{label} animation label added from the preset vocabulary. Edit its frame numbers to match the strip.";
        };

        Button addLabel = Button("Add Label");
        addLabel.Pressed += () =>
        {
            int maxFrame = Mathf.Max(0, _animationEditorFrameCount - 1);
            int frame = Mathf.Clamp(_tgcClipRowModels.Count * 2, 0, maxFrame);
            AddTgcClipRow($"Action {_tgcClipRowModels.Count + 1}", frame, frame, maxFrame);
            MarkSpriteStudioDraftDirty("Animation label added");
            UpdateTgcStripPreview();
            _inspectorText.Text = "New animation label added. Rename it, then edit its start/end frame numbers.";
        };
        side.AddChild(ButtonRow(addPreset, addLabel));

        Button applyTgcClips = Button("Apply Anim Labels");
        applyTgcClips.Pressed += ApplyTgcClipRanges;

        Button reloadDefaultAnim = Button("Reload Default Anim");
        reloadDefaultAnim.Pressed += ReloadSelectedAnimationDefaults;
        side.AddChild(ButtonRow(applyTgcClips, reloadDefaultAnim));

        Button testDeath = Button("Test Death");
        testDeath.Pressed += TriggerDeathAnimation;

        Button loadTgcClips = Button("Load Anim Labels");
        loadTgcClips.Pressed += LoadAnimationClipLabels;

        Button saveTgcClips = Button("Save Anim Labels");
        saveTgcClips.Pressed += SaveTgcClipLabels;
        side.AddChild(ButtonRow(testDeath, loadTgcClips, saveTgcClips));

        HBoxContainer actions = new();
        side.AddChild(actions);

        Button fork = Button("Fork Selected");
        fork.TooltipText = "Give this actor its own independent sprite.";
        fork.Pressed += ForkSelected;
        actions.AddChild(fork);

        Button reset = Button("Reset Figure");
        reset.Pressed += ResetSelectedFigure;
        actions.AddChild(reset);

        Label transparentNote = new()
        {
            Text = "32 Ã— 32 live pad  â€¢  white imports as transparent",
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        transparentNote.AddThemeColorOverride("font_color", new Color("#737F8C"));
        transparentNote.AddThemeFontSizeOverride("font_size", 12);
        side.AddChild(transparentNote);

        Label motionHeading = Heading("CHARACTER MOTION");
        side.AddChild(motionHeading);

        HBoxContainer motionButtons = new();
        side.AddChild(motionButtons);

        Button horizontal = Button("Pitfall");
        horizontal.TooltipText = "Horizontal platformer tuning.";
        horizontal.Pressed += () => SetPlatformerMode(PlatformerMode.Horizontal);
        motionButtons.AddChild(horizontal);

        Button vertical = Button("Climber");
        vertical.TooltipText = "Vertical platformer tuning with ladders.";
        vertical.Pressed += () => SetPlatformerMode(PlatformerMode.Vertical);
        motionButtons.AddChild(vertical);

        _scaleSlider = new HSlider
        {
            MinValue = 4,
            MaxValue = 18,
            Step = 1,
            Value = _textUnitPixels,
            TooltipText = "Match actor size to apparent text height."
        };
        _scaleSlider.ValueChanged += value =>
        {
            _textUnitPixels = (float)value;
            _playfield.TextUnitPixels = _textUnitPixels;
            ApplyActorScale();
            SnapPlayerToStart();
            _playfield.QueueRedraw();
            RefreshMotionText();
        };
        side.AddChild(_scaleSlider);

        HBoxContainer actorSizeRow = new();
        actorSizeRow.AddThemeConstantOverride("separation", 6);
        Button halfSize = Button("Actor 1/2x");
        halfSize.Pressed += () => SetActorSizeMultiplier(0.5f);
        actorSizeRow.AddChild(halfSize);
        Button normalSize = Button("Actor 1x");
        normalSize.Pressed += () => SetActorSizeMultiplier(1f);
        actorSizeRow.AddChild(normalSize);
        Button doubleSize = Button("Actor 2x");
        doubleSize.Pressed += () => SetActorSizeMultiplier(2f);
        actorSizeRow.AddChild(doubleSize);
        side.AddChild(actorSizeRow);

        side.AddChild(CockpitNote("Gap/fall tuning: minimum support decides how much of the actor must overlap a surface. Higher values make narrow holes easier to fall through."));
        HSlider supportSlider = AttributeSlider(0.15, 0.95, _minLandingSupportRatio, 0.05);
        supportSlider.ValueChanged += value =>
        {
            _minLandingSupportRatio = (float)value;
            RefreshMotionText();
        };
        side.AddChild(supportSlider);

        HSlider fallDeath = AttributeSlider(4, 40, _fallDeathHeightUnits, 1);
        fallDeath.ValueChanged += value =>
        {
            _fallDeathHeightUnits = (float)value;
            RefreshMotionText();
        };
        side.AddChild(fallDeath);

        _motionLabel = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        _motionLabel.AddThemeColorOverride("font_color", new Color("#52606D"));
        _motionLabel.AddThemeFontSizeOverride("font_size", 12);
        side.AddChild(_motionLabel);

        _sidebar.Visible = false;
        _cockpit.Visible = false;
        _playfield.ShowEditorOnlyObjects = false;
        BuildBossOverlay();
    }

    private void BuildAudioDeck()
    {
        AddSound("player-shot", "res://assets/project/sounds/player-shot.ogg", -11f);
        AddSound("enemy-hit", "res://assets/project/sounds/enemy-hit.ogg", -8f);
        AddSound("enemy-defeat", "res://assets/project/sounds/enemy-defeat.ogg", -7f);
        AddSound("player-hurt", "res://assets/project/sounds/player-hurt.ogg", -7f);
        AddSound("power-up", "res://assets/project/sounds/power-up.ogg", -8f);
        AddSound("brickbat-paddle", "res://assets/project/sounds/brickbat-paddle.ogg", -13f);
        AddSound("brickbat-text-hit", "res://assets/project/sounds/brickbat-text-hit.ogg", -11f);
        AddSound("brickbat-word-break", "res://assets/project/sounds/brickbat-word-break.ogg", -10f);
        AddSound("brickbat-laser", "res://assets/project/sounds/brickbat-laser.ogg", -9f);
        AddSound("brickbat-ball-lost", "res://assets/project/sounds/brickbat-ball-lost.ogg", -9f);
    }

    private void BuildKenneySoundCardDeck()
    {
        const string root = "res://assets/third_party/kenney-audio";
        _soundCardPlayer = new SoundCardPlayer { Name = "SoundCardPlayer" };
        AddChild(_soundCardPlayer);

        void Register(SoundCardDefinition card)
        {
            _kenneyAuditionSourcesLoaded += _soundCardPlayer.RegisterCard(card);
        }

        Register(new SoundCardDefinition(
            "kenney.ui.accept",
            "UI Accept",
            "DACK UI",
            "A compact confirmation click for Cockpit buttons and card activation.",
            [
                new($"{root}/ui-pack/ui-accept.ogg", "UI Pack / click-a"),
                new($"{root}/ui-pack/ui-accept-v2.ogg", "UI Pack / click-b"),
                new($"{root}/ui-pack/ui-accept-v3.ogg", "UI Pack / tap-a")
            ]
        )
        {
            Tags = ["interface", "accept", "click"],
            SelectionMode = SoundVariantSelectionMode.RandomNoRepeat,
            VolumeDb = -15f,
            MaxVoices = 1
        });

        Register(new SoundCardDefinition(
            "kenney.ui.toggle",
            "UI Toggle",
            "DACK UI",
            "A physical switch sound for checkboxes, playset rules, and Inspector toggles.",
            [
                new($"{root}/ui-pack/ui-toggle.ogg", "UI Pack / switch-a"),
                new($"{root}/ui-pack/ui-toggle-v2.ogg", "UI Pack / switch-b"),
                new($"{root}/ui-pack/ui-toggle-v3.ogg", "UI Pack / tap-b")
            ]
        )
        {
            Tags = ["interface", "toggle", "switch"],
            SelectionMode = SoundVariantSelectionMode.RandomNoRepeat,
            VolumeDb = -15f,
            MaxVoices = 1
        });

        Register(new SoundCardDefinition(
            "kenney.document.book-open",
            "Document / Book Open",
            "Document / RPG",
            "Document-native punctuation for opening a page level, book, Snapshot, or inventory panel.",
            [new($"{root}/rpg-audio/document-rpg-interaction.ogg", "RPG Audio / bookOpen")]
        )
        {
            Tags = ["document", "book", "page", "rpg"],
            SelectionMode = SoundVariantSelectionMode.Fixed,
            VolumeDb = -12f,
            MaxVoices = 1
        });

        Register(new SoundCardDefinition(
            "kenney.platformer.player-shot",
            "Player Shot",
            "Platformer",
            "First candidate for the player projectile fire slot.",
            [
                new($"{root}/desert-shooter/player-shot.ogg", "Desert Shooter / shoot-a"),
                new($"{root}/desert-shooter/player-shot-v2.ogg", "Desert Shooter / shoot-b"),
                new($"{root}/desert-shooter/player-shot-v3.ogg", "Desert Shooter / shoot-c")
            ]
        )
        {
            Tags = ["platformer", "projectile", "fire"],
            SelectionMode = SoundVariantSelectionMode.RandomNoRepeat,
            VolumeDb = -11f,
            PitchMin = 0.97f,
            PitchMax = 1.03f,
            MaxVoices = 3,
            CooldownSeconds = 0.03f
        });

        Register(new SoundCardDefinition(
            "kenney.platformer.contact-hit",
            "Enemy / Contact Hit",
            "Platformer",
            "Short bump candidate for enemy contact, armor, or a nonlethal collision.",
            [
                new($"{root}/new-platformer/enemy-contact-hit.ogg", "New Platformer / sfx_bump"),
                new($"{root}/new-platformer/enemy-contact-hit-v2.ogg", "Impact Sounds / generic light 000"),
                new($"{root}/new-platformer/enemy-contact-hit-v3.ogg", "Impact Sounds / generic light 001")
            ]
        )
        {
            Tags = ["platformer", "enemy", "contact", "hit"],
            SelectionMode = SoundVariantSelectionMode.RandomNoRepeat,
            VolumeDb = -9f,
            PitchMin = 0.96f,
            PitchMax = 1.04f,
            MaxVoices = 2,
            CooldownSeconds = 0.05f
        });

        Register(new SoundCardDefinition(
            "kenney.platformer.enemy-defeat",
            "Enemy Defeat",
            "Platformer",
            "A clean disappearance cue for an enemy reaching zero toughness.",
            [
                new($"{root}/new-platformer/enemy-defeat.ogg", "New Platformer / sfx_disappear"),
                new($"{root}/new-platformer/enemy-defeat-v2.ogg", "Desert Shooter / explosion-a"),
                new($"{root}/new-platformer/enemy-defeat-v3.ogg", "Desert Shooter / explosion-b")
            ]
        )
        {
            Tags = ["platformer", "enemy", "defeat"],
            SelectionMode = SoundVariantSelectionMode.RandomNoRepeat,
            VolumeDb = -8f,
            PitchMin = 0.96f,
            PitchMax = 1.04f,
            MaxVoices = 3
        });

        Register(new SoundCardDefinition(
            "kenney.platformer.player-hurt",
            "Player Hurt",
            "Platformer",
            "Damage cue for hearts or instant-death modes.",
            [
                new($"{root}/new-platformer/player-hurt.ogg", "New Platformer / sfx_hurt"),
                new($"{root}/new-platformer/player-hurt-v2.ogg", "Desert Shooter / hurt-a"),
                new($"{root}/new-platformer/player-hurt-v3.ogg", "Desert Shooter / hurt-b")
            ]
        )
        {
            Tags = ["platformer", "player", "hurt"],
            SelectionMode = SoundVariantSelectionMode.RandomNoRepeat,
            VolumeDb = -8f,
            MaxVoices = 1
        });

        Register(new SoundCardDefinition(
            "kenney.platformer.power-up",
            "Power-Up / Magic",
            "Platformer",
            "Power-up candidate for player cards, pickups, and word bonuses.",
            [
                new($"{root}/new-platformer/power-up.ogg", "New Platformer / sfx_magic"),
                new($"{root}/new-platformer/power-up-v2.ogg", "New Platformer / sfx_coin"),
                new($"{root}/new-platformer/power-up-v3.ogg", "New Platformer / sfx_gem")
            ]
        )
        {
            Tags = ["platformer", "power-up", "magic", "pickup"],
            SelectionMode = SoundVariantSelectionMode.RandomNoRepeat,
            VolumeDb = -9f,
            MaxVoices = 2
        });

        Register(new SoundCardDefinition(
            "kenney.platformer.jump",
            "Platformer Jump",
            "Platformer",
            "First jump-slot candidate for player movement cards.",
            [
                new($"{root}/new-platformer/platformer-jump.ogg", "New Platformer / sfx_jump"),
                new($"{root}/new-platformer/platformer-jump-v2.ogg", "New Platformer / sfx_jump-high"),
                new($"{root}/new-platformer/platformer-jump-v3.ogg", "Desert Shooter / jump-a")
            ]
        )
        {
            Tags = ["platformer", "player", "jump"],
            SelectionMode = SoundVariantSelectionMode.RandomNoRepeat,
            VolumeDb = -10f,
            MaxVoices = 1
        });

        Register(new SoundCardDefinition(
            "kenney.brickbat.text-hit",
            "Brickbat Text Hit",
            "Brickbat",
            "Dry retro impact for a ball or projectile striking a letter target.",
            [
                new($"{root}/retro-sounds-2/brickbat-text-hit.ogg", "Retro Sounds 2 / hit1"),
                new($"{root}/retro-sounds-2/brickbat-text-hit-v2.ogg", "Retro Sounds 2 / hit2"),
                new($"{root}/retro-sounds-2/brickbat-text-hit-v3.ogg", "Retro Sounds 2 / hit3")
            ]
        )
        {
            Tags = ["brickbat", "text", "impact"],
            SelectionMode = SoundVariantSelectionMode.RandomNoRepeat,
            VolumeDb = -11f,
            PitchMin = 0.97f,
            PitchMax = 1.03f,
            MaxVoices = 3,
            CooldownSeconds = 0.025f
        });

        Register(new SoundCardDefinition(
            "kenney.brickbat.word-break",
            "Brickbat Word Break",
            "Brickbat",
            "Retro explosion candidate for a destroyed word or literary bonus target.",
            [
                new($"{root}/retro-sounds-2/brickbat-word-break.ogg", "Retro Sounds 2 / explosion1"),
                new($"{root}/retro-sounds-2/brickbat-word-break-v2.ogg", "Retro Sounds 2 / explosion2"),
                new($"{root}/retro-sounds-2/brickbat-word-break-v3.ogg", "Retro Sounds 2 / explosion3")
            ]
        )
        {
            Tags = ["brickbat", "word", "break", "explosion"],
            SelectionMode = SoundVariantSelectionMode.RandomNoRepeat,
            VolumeDb = -10f,
            PitchMin = 0.96f,
            PitchMax = 1.04f,
            MaxVoices = 3,
            CooldownSeconds = 0.04f
        });

        Register(new SoundCardDefinition(
            "kenney.brickbat.ball-lost",
            "Brickbat Ball Lost",
            "Brickbat",
            "Short lose cue for a drained ball or exhausted reserve.",
            [
                new($"{root}/retro-sounds-2/ball-lost.ogg", "Retro Sounds 2 / lose1"),
                new($"{root}/retro-sounds-2/ball-lost-v2.ogg", "Retro Sounds 2 / lose2"),
                new($"{root}/retro-sounds-2/ball-lost-v3.ogg", "Retro Sounds 2 / lose3")
            ]
        )
        {
            Tags = ["brickbat", "ball", "lost"],
            SelectionMode = SoundVariantSelectionMode.RandomNoRepeat,
            VolumeDb = -9f,
            MaxVoices = 1
        });

        Register(new SoundCardDefinition(
            "kenney.brickbat.laser",
            "Brickbat Laser",
            "Brickbat",
            "Large sci-fi laser candidate for the percentage-strength text-clearing beam.",
            [
                new($"{root}/sci-fi-sounds/brickbat-laser.ogg", "Sci-Fi Sounds / laserLarge 000"),
                new($"{root}/sci-fi-sounds/brickbat-laser-v2.ogg", "Sci-Fi Sounds / laserLarge 001"),
                new($"{root}/sci-fi-sounds/brickbat-laser-v3.ogg", "Sci-Fi Sounds / laserLarge 002")
            ]
        )
        {
            Tags = ["brickbat", "laser", "power-up"],
            SelectionMode = SoundVariantSelectionMode.RandomNoRepeat,
            VolumeDb = -10f,
            PitchMin = 0.98f,
            PitchMax = 1.02f,
            MaxVoices = 2
        });

        Register(new SoundCardDefinition(
            "kenney.pinball.light-rail",
            "Paddle / Light Rail",
            "Pinball",
            "Light metal impact for Brickbat paddles, pinball rails, gates, or small flipper contact.",
            [
                new($"{root}/impact-sounds/paddle-light-rail.ogg", "Impact Sounds / metal light 000"),
                new($"{root}/impact-sounds/paddle-light-rail-v2.ogg", "Impact Sounds / metal light 001"),
                new($"{root}/impact-sounds/paddle-light-rail-v3.ogg", "Impact Sounds / metal light 002")
            ]
        )
        {
            Tags = ["pinball", "brickbat", "metal", "rail", "paddle"],
            SelectionMode = SoundVariantSelectionMode.RandomNoRepeat,
            VolumeDb = -13f,
            PitchMin = 0.98f,
            PitchMax = 1.02f,
            MaxVoices = 4,
            CooldownSeconds = 0.02f
        });

        Register(new SoundCardDefinition(
            "kenney.pinball.bumper",
            "Pinball Bell Bumper",
            "Pinball",
            "Bell-like heavy impact for a pop bumper, score target, or bonus insert.",
            [
                new($"{root}/impact-sounds/pinball-bumper.ogg", "Impact Sounds / bell heavy 000"),
                new($"{root}/impact-sounds/pinball-bumper-v2.ogg", "Impact Sounds / bell heavy 001"),
                new($"{root}/impact-sounds/pinball-bumper-v3.ogg", "Impact Sounds / bell heavy 002")
            ]
        )
        {
            Tags = ["pinball", "bumper", "bell", "score"],
            SelectionMode = SoundVariantSelectionMode.RandomNoRepeat,
            VolumeDb = -11f,
            PitchMin = 0.98f,
            PitchMax = 1.02f,
            MaxVoices = 4,
            CooldownSeconds = 0.025f
        });

        Register(new SoundCardDefinition(
            "kenney.space.projectile",
            "Space / Actor Projectile",
            "Space / Combat",
            "Small laser candidate for ships, turrets, guards, and compact enemy fire.",
            [
                new($"{root}/sci-fi-sounds/space-actor-projectile.ogg", "Sci-Fi Sounds / laserSmall 000"),
                new($"{root}/sci-fi-sounds/space-actor-projectile-v2.ogg", "Sci-Fi Sounds / laserSmall 001"),
                new($"{root}/sci-fi-sounds/space-actor-projectile-v3.ogg", "Sci-Fi Sounds / laserSmall 002")
            ]
        )
        {
            Tags = ["space", "combat", "projectile", "laser"],
            SelectionMode = SoundVariantSelectionMode.RandomNoRepeat,
            VolumeDb = -11f,
            PitchMin = 0.97f,
            PitchMax = 1.03f,
            MaxVoices = 4,
            CooldownSeconds = 0.025f
        });

        Register(new SoundCardDefinition(
            "kenney.combat.explosion",
            "Projectile Explosion",
            "Space / Combat",
            "Crunchy sci-fi explosion for projectile impact, enemy defeat, and letter-shrapnel blasts.",
            [
                new($"{root}/sci-fi-sounds/projectile-explosion.ogg", "Sci-Fi Sounds / explosionCrunch 000"),
                new($"{root}/sci-fi-sounds/projectile-explosion-v2.ogg", "Sci-Fi Sounds / explosionCrunch 001"),
                new($"{root}/sci-fi-sounds/projectile-explosion-v3.ogg", "Sci-Fi Sounds / explosionCrunch 002")
            ]
        )
        {
            Tags = ["space", "combat", "projectile", "explosion"],
            SelectionMode = SoundVariantSelectionMode.RandomNoRepeat,
            VolumeDb = -9f,
            PitchMin = 0.96f,
            PitchMax = 1.04f,
            MaxVoices = 3,
            CooldownSeconds = 0.04f
        });

        Register(new SoundCardDefinition(
            "kenney.racing.engine",
            "Retro Racing Engine",
            "Racing",
            "First low-cost engine candidate for track-builder and vehicle prototypes; not yet a seamless loop.",
            [new($"{root}/retro-sounds-2/racing-engine.ogg", "Retro Sounds 2 / engine1")]
        )
        {
            Tags = ["racing", "vehicle", "engine"],
            SelectionMode = SoundVariantSelectionMode.Fixed,
            VolumeDb = -12f,
            MaxVoices = 1
        });

        BindApprovedSoundCards();
    }

    private void BindApprovedSoundCards()
    {
        _soundCardBindings.Clear();

        _soundCardBindings["ui-accept"] = "kenney.ui.accept";
        _soundCardBindings["ui-toggle"] = "kenney.ui.toggle";
        _soundCardBindings["document-book-open"] = "kenney.document.book-open";

        _soundCardBindings["player-shot"] = "kenney.platformer.player-shot";
        _soundCardBindings["enemy-shot"] = "kenney.space.projectile";
        _soundCardBindings["enemy-contact"] = "kenney.platformer.contact-hit";
        _soundCardBindings["enemy-hit"] = "kenney.platformer.contact-hit";
        _soundCardBindings["enemy-defeat"] = "kenney.platformer.enemy-defeat";
        _soundCardBindings["player-hurt"] = "kenney.platformer.player-hurt";
        _soundCardBindings["power-up"] = "kenney.platformer.power-up";
        _soundCardBindings["platformer-jump"] = "kenney.platformer.jump";
        _soundCardBindings["combat-explosion"] = "kenney.combat.explosion";

        _soundCardBindings["brickbat-paddle"] = "kenney.pinball.light-rail";
        _soundCardBindings["brickbat-text-hit"] = "kenney.brickbat.text-hit";
        _soundCardBindings["brickbat-word-break"] = "kenney.brickbat.word-break";
        _soundCardBindings["brickbat-enemy-defeat"] = "kenney.combat.explosion";
        _soundCardBindings["brickbat-laser"] = "kenney.brickbat.laser";
        _soundCardBindings["brickbat-ball-lost"] = "kenney.brickbat.ball-lost";

        _soundCardBindings["pinball-launch"] = "kenney.pinball.light-rail";
        _soundCardBindings["pinball-flipper"] = "kenney.pinball.light-rail";
        _soundCardBindings["pinball-flipper-hit"] = "kenney.pinball.light-rail";
        _soundCardBindings["pinball-bumper"] = "kenney.pinball.bumper";
        _soundCardBindings["pinball-rollover"] = "kenney.ui.toggle";
        _soundCardBindings["pinball-text-plow"] = "kenney.brickbat.text-hit";
        _soundCardBindings["pinball-drain"] = "kenney.brickbat.ball-lost";

        _legacySoundFallbacks.Clear();
        _legacySoundFallbacks["enemy-shot"] = "player-shot";
        _legacySoundFallbacks["enemy-contact"] = "enemy-hit";
        _legacySoundFallbacks["combat-explosion"] = "enemy-defeat";
        _legacySoundFallbacks["platformer-jump"] = "power-up";
        _legacySoundFallbacks["brickbat-enemy-defeat"] = "brickbat-word-break";
        _legacySoundFallbacks["pinball-launch"] = "brickbat-paddle";
        _legacySoundFallbacks["pinball-flipper"] = "brickbat-paddle";
        _legacySoundFallbacks["pinball-flipper-hit"] = "brickbat-paddle";
        _legacySoundFallbacks["pinball-bumper"] = "power-up";
        _legacySoundFallbacks["pinball-rollover"] = "brickbat-text-hit";
        _legacySoundFallbacks["pinball-text-plow"] = "brickbat-text-hit";
        _legacySoundFallbacks["pinball-drain"] = "brickbat-ball-lost";
    }

    private void AddSound(string key, string resourcePath, float volumeDb)
    {
        AudioStream? stream = GD.Load<AudioStream>(resourcePath);
        if (stream is null)
            return;

        AudioStreamPlayer player = new()
        {
            Stream = stream,
            VolumeDb = volumeDb,
            Bus = "Master"
        };
        _soundPlayers[key] = player;
        AddChild(player);
    }

    private void PlaySound(string key)
    {
        if (!_soundEnabled)
            return;

        if (_soundCardBindings.TryGetValue(key, out string? cardId)
            && _soundCardPlayer.AvailableVariantCount(cardId) > 0)
        {
            _soundCardPlayer.TryPlayCard(cardId, out _);
            return;
        }

        string legacyKey = _legacySoundFallbacks.TryGetValue(key, out string? fallbackKey) ? fallbackKey : key;
        if (!_soundPlayers.TryGetValue(legacyKey, out AudioStreamPlayer? player))
            return;

        if (player.Playing)
            player.Stop();
        player.Play();
    }

    private void StopAllAudio()
    {
        if (_soundCardPlayer is not null)
            _soundCardPlayer.StopAll();
        foreach (AudioStreamPlayer player in _soundPlayers.Values)
            player.Stop();
    }

    private void BuildCockpit()
    {
        PackedScene shellScene = GD.Load<PackedScene>("res://EditorShell.tscn");
        EditorShellView shell = shellScene.Instantiate<EditorShellView>();
        shell.ApplyShellTheme(_editorTheme);
        shell.CloseRequested += ToggleCockpit;
        _cockpit = shell;
        _cockpitStatus = shell.StatusLabel;
        _cockpitTabs = shell.WorkspaceTabs;
        _dockedInspectorHost = shell.InspectorHost;
        _playfield.AddChild(shell);
        shell.GlobalBarsHost.AddChild(BuildMenuBar());
        shell.GlobalBarsHost.AddChild(BuildTransportBar());
        shell.ContextHost.AddChild(BuildWorkspaceContextBar());

        AddCockpitTab(_cockpitTabs, "Overview", BuildStableWorkspace(DackWorkspaceId.Overview, BuildOverviewWorkspaceCore()));
        AddCockpitTab(_cockpitTabs, "Player", BuildStableWorkspace(DackWorkspaceId.Player, BuildPlayerPanel()));
        AddCockpitTab(_cockpitTabs, "Actors", BuildStableWorkspace(DackWorkspaceId.Actors, BuildActorsWorkspaceCore()));
        AddCockpitTab(_cockpitTabs, "World", BuildStableWorkspace(DackWorkspaceId.World, BuildWorldWorkspaceCore()));
        AddCockpitTab(_cockpitTabs, "Logic", BuildStableWorkspace(DackWorkspaceId.Logic, BuildLogicWorkspaceCore()));
        AddCockpitTab(_cockpitTabs, "Effects", BuildStableWorkspace(DackWorkspaceId.Effects, BuildEffectsWorkspaceCore()));
        AddCockpitTab(_cockpitTabs, "Assets", BuildStableWorkspace(DackWorkspaceId.Assets, BuildAssetsWorkspaceCore()));
        AddCockpitTab(_cockpitTabs, "Understand", BuildStableWorkspace(DackWorkspaceId.Understand, BuildUnderstandingPanel()));
        _cockpitTabs.TabChanged += index =>
        {
            if (index >= 0 && index < _workspaceRegistry.Workspaces.Count)
                _uiState.GoToWorkspace(_workspaceRegistry.Workspaces[(int)index].Id, rememberCurrent: false);
        };

        _inspectorPanel = BuildInspectorPanel();
        _dockedInspectorHost.AddChild(_inspectorPanel);

        FitCockpitToViewport();
        UpdateCockpitToolkitPanels();
    }

    private Control BuildWorkspaceContextBar()
    {
        PanelContainer panel = new();
        panel.AddThemeStyleboxOverride("panel", DackUiTheme.Surface("#E9EEF1", "#AAB7C2", 7, 1));
        MarginContainer margin = Margins(10, 6, 10, 6);
        panel.AddChild(margin);
        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 10);
        margin.AddChild(row);

        Label familyLabel = new()
        {
            Text = "FAMILY / PRESET",
            VerticalAlignment = VerticalAlignment.Center,
            ThemeTypeVariation = "DackHeading"
        };
        row.AddChild(familyLabel);

        _familyPresetPicker = new OptionButton
        {
            Name = "FamilyPresetPicker",
            CustomMinimumSize = new Vector2(220, 36),
            TooltipText = "Filter the eight stable workspaces without changing the active workspace or level."
        };
        _familyPresetPicker.AddItem("Platformer / Side View", (int)PlaysetMode.Platformer);
        _familyPresetPicker.AddItem("Brickbat / Paddle-Clearing", (int)PlaysetMode.Brickbat);
        _familyPresetPicker.AddItem("Pinball / Ball-Table", (int)PlaysetMode.Pinball);
        _familyPresetPicker.AddItem("Overhead / Combat-Driving-RPG", (int)PlaysetMode.Overhead);
        _familyPresetPicker.Select((int)_playsetMode);
        _familyPresetPicker.ItemSelected += index => SetPlaysetMode((PlaysetMode)_familyPresetPicker.GetItemId((int)index));
        row.AddChild(_familyPresetPicker);

        Label rule = CockpitNote("The workspace stays put. The selected family contributes relevant Cards, rules, effects, and diagnostics inside it.");
        rule.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(rule);
        return panel;
    }

    private Control BuildStableWorkspace(DackWorkspaceId workspace, Control core)
    {
        WorkspaceDescriptor descriptor = _workspaceRegistry.Workspaces.First(item => item.Id == workspace);
        VBoxContainer page = new()
        {
            Name = descriptor.Title,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        page.AddThemeConstantOverride("separation", 8);

        PanelContainer identity = new();
        identity.AddThemeStyleboxOverride("panel", DackUiTheme.Surface("#F5F7F8", "#C6CFD5", 6, 1));
        MarginContainer identityMargin = Margins(10, 7, 10, 7);
        identity.AddChild(identityMargin);
        HBoxContainer identityRow = new();
        identityMargin.AddChild(identityRow);
        Label title = CockpitHeading(descriptor.Title.ToUpperInvariant());
        title.CustomMinimumSize = new Vector2(125, 0);
        identityRow.AddChild(title);
        Label purpose = CockpitNote(descriptor.Purpose);
        purpose.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        identityRow.AddChild(purpose);
        page.AddChild(identity);

        VBoxContainer contributions = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        contributions.AddThemeConstantOverride("separation", 6);
        _workspaceContributionHosts[workspace] = contributions;
        page.AddChild(contributions);

        core.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        core.SizeFlagsVertical = SizeFlags.ExpandFill;
        page.AddChild(core);
        return page;
    }

    private Control BuildOverviewWorkspaceCore()
    {
        PanelContainer panel = CockpitPanel(300);
        VBoxContainer body = PanelVBox(panel);
        body.AddChild(CockpitHeading("SESSION OVERVIEW"));
        body.AddChild(CockpitNote("One source, one Snapshot/Analysis, one working clone, one level, one selection, and one command history remain active while you change workspaces or families."));
        HBoxContainer actions = ButtonRow(
            Button("Open Snapshot Workshop"),
            Button("Refresh Live Source"));
        ((Button)actions.GetChild(0)).Pressed += OpenSnapshotWorkshop;
        ((Button)actions.GetChild(1)).Pressed += RequestLiveSourceRefresh;
        body.AddChild(actions);
        Button officeFixture = Button("Load Office Platformer Test");
        officeFixture.TooltipText = "Load the tiered Office Game document without changing the stable workspace layout.";
        officeFixture.Pressed += LoadOfficePlatformerFixture;
        body.AddChild(officeFixture);
        body.AddChild(CockpitNote("Use the family selector above to change the current ruleset contribution. It never resets document deformation or placed objects."));
        return panel;
    }

    private Control BuildActorsWorkspaceCore()
    {
        HBoxContainer row = new()
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        row.AddThemeConstantOverride("separation", 8);

        PanelContainer outlinerPanel = CockpitPanel(230);
        outlinerPanel.CustomMinimumSize = new Vector2(230, 0);
        VBoxContainer outlinerRoot = PanelVBox(outlinerPanel);
        outlinerRoot.AddChild(CockpitHeading("LEVEL ACTORS"));
        outlinerRoot.AddChild(CockpitNote("Select obscured or overlapping actors here. The shared Inspector follows the same stable selection."));
        ScrollContainer scroll = new()
        {
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        _actorOutliner = new VBoxContainer { Name = "ActorOutliner", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _actorOutliner.AddThemeConstantOverride("separation", 4);
        scroll.AddChild(_actorOutliner);
        outlinerRoot.AddChild(scroll);
        row.AddChild(outlinerPanel);

        Control shelf = BuildEnemiesPanel();
        shelf.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(shelf);
        return row;
    }

    private Control BuildWorldWorkspaceCore()
    {
        HBoxContainer root = new()
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        root.AddThemeConstantOverride("separation", 7);

        PanelContainer outlinerPanel = CockpitPanel(240);
        outlinerPanel.CustomMinimumSize = new Vector2(240, 0);
        VBoxContainer outlinerRoot = PanelVBox(outlinerPanel);
        outlinerRoot.AddChild(CockpitHeading("LEVEL CONTENTS"));
        outlinerRoot.AddChild(CockpitNote("Select overlapping or invisible construction objects by stable instance ID."));
        ScrollContainer scroll = new()
        {
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        _worldOutliner = new VBoxContainer { Name = "WorldOutliner", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _worldOutliner.AddThemeConstantOverride("separation", 4);
        scroll.AddChild(_worldOutliner);
        outlinerRoot.AddChild(scroll);
        root.AddChild(outlinerPanel);

        Control objects = BuildObjectsPanel();
        objects.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        objects.SizeFlagsVertical = SizeFlags.ExpandFill;
        root.AddChild(objects);
        return root;
    }

    private Control BuildLogicWorkspaceCore()
    {
        PanelContainer panel = CockpitPanel(300);
        VBoxContainer body = PanelVBox(panel);
        body.AddChild(CockpitHeading("LOGIC / RULE CARDS"));
        body.AddChild(CreateCardShelf("Shared Markers and Triggers", MarkerCardDefinitions(), definition => ActivateWorldObjectCard(definition.EffectiveId, null)));
        body.AddChild(CockpitNote("Start, goal, checkpoint, hidden switch, enemy spawn, defend/escort areas, and later condition/action sheets live here—not in family-specific shells."));
        return panel;
    }

    private Control BuildEffectsWorkspaceCore()
    {
        TabContainer tabs = new()
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        AddCockpitTab(tabs, "Projectiles & Visuals", BuildProjectilesPanel());
        AddCockpitTab(tabs, "Sound Cards", BuildSoundsPanel());
        return tabs;
    }

    private Control BuildAssetsWorkspaceCore()
    {
        TabContainer tabs = new()
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        AddCockpitTab(tabs, "Asset Library", BuildLegacyLibraryPanel());
        AddCockpitTab(tabs, "Sprite Studio", BuildCharacterWorkbenchPanel());
        return tabs;
    }

    private void RefreshActorOutliner()
    {
        if (_actorOutliner is null)
            return;
        foreach (Node child in _actorOutliner.GetChildren())
        {
            _actorOutliner.RemoveChild(child);
            child.QueueFree();
        }

        foreach (ActorView actor in _actors.Where(candidate => candidate.Visible || candidate.IsPlayable))
        {
            Button select = Button($"{(actor.IsPlayable ? "PLAYER" : "ACTOR")}  •  {actor.ActorName}");
            select.Alignment = HorizontalAlignment.Left;
            select.TooltipText = actor.EntityId;
            select.Disabled = ReferenceEquals(actor, _selectedActor);
            select.Pressed += () => SelectActor(actor);
            _actorOutliner.AddChild(select);
        }
    }

    private void RefreshWorkspaceContributions()
    {
        string familyId = _playsetMode switch
        {
            PlaysetMode.Brickbat => "brickbat",
            PlaysetMode.Pinball => "pinball",
            PlaysetMode.Overhead => "overhead",
            _ => "platformer"
        };

        foreach ((DackWorkspaceId workspace, VBoxContainer host) in _workspaceContributionHosts)
        {
            foreach (Node child in host.GetChildren())
            {
                host.RemoveChild(child);
                child.QueueFree();
            }
            IReadOnlyList<WorkspaceContributionDescriptor> descriptors = _workspaceRegistry.ContributionsFor(workspace, familyId);
            if (descriptors.Count == 0)
                continue;

            PanelContainer panel = new();
            panel.AddThemeStyleboxOverride("panel", DackUiTheme.Surface("#EAF4F2", "#8DB9B1", 6, 1));
            MarginContainer margin = Margins(10, 7, 10, 7);
            panel.AddChild(margin);
            VBoxContainer body = new();
            body.AddThemeConstantOverride("separation", 5);
            margin.AddChild(body);
            body.AddChild(CockpitHeading($"{PlaysetModeLabel(_playsetMode).ToUpperInvariant()} CONTRIBUTION"));
            body.AddChild(CockpitNote(string.Join("  •  ", descriptors.Select(item => item.SectionTitle))));

            if (workspace == DackWorkspaceId.World)
            {
                IEnumerable<CardDefinition> cards = _playsetMode switch
                {
                    PlaysetMode.Platformer => SideViewConstructionCardDefinitions(),
                    PlaysetMode.Pinball => PinballConstructionCardDefinitions().Where(item => item.Category == "Table Parts"),
                    _ => ObjectCardDefinitions()
                };
                body.AddChild(CreateCardShelf("Family World Cards", cards, definition => ActivateWorldObjectCard(definition.EffectiveId, null)));
            }
            else if (workspace == DackWorkspaceId.Logic && _playsetMode == PlaysetMode.Pinball)
            {
                body.AddChild(CreateCardShelf("Pinball Logic Cards", PinballConstructionCardDefinitions().Where(item => item.Category == "Logic"), definition => ActivateWorldObjectCard(definition.EffectiveId, null)));
            }
            host.AddChild(panel);
        }
        RefreshActorOutliner();
        RefreshWorldOutliner();
    }

    private void RefreshWorldOutliner()
    {
        if (_worldOutliner is null || _playfield is null)
            return;
        foreach (Node child in _worldOutliner.GetChildren())
        {
            _worldOutliner.RemoveChild(child);
            child.QueueFree();
        }

        WorldObject[] objects = _playfield.GetPlacedWorldObjects();
        if (objects.Length == 0)
        {
            _worldOutliner.AddChild(CockpitNote("No placed objects yet."));
            return;
        }

        Dictionary<WorldObjectKind, int> ordinal = [];
        foreach (WorldObject worldObject in objects)
        {
            ordinal.TryGetValue(worldObject.Kind, out int count);
            ordinal[worldObject.Kind] = ++count;
            string visibility = worldObject.IsEditorOnly ? "◇" : "◆";
            Button select = Button($"{visibility}  {worldObject.Kind} {count}");
            select.Alignment = HorizontalAlignment.Left;
            select.TooltipText = worldObject.InstanceId;
            select.Disabled = _session.Selection.Current is { Kind: SelectionKind.WorldObject } current && current.Id == worldObject.InstanceId;
            select.Pressed += () => _playfield.SelectWorldObject(worldObject.InstanceId);
            _worldOutliner.AddChild(select);
        }
    }

    private void BuildFloatingInspector()
    {
        PackedScene inspectorScene = GD.Load<PackedScene>("res://InspectorModal.tscn");
        InspectorModalView inspector = inspectorScene.Instantiate<InspectorModalView>();
        inspector.ApplyInspectorTheme(_editorTheme);
        inspector.CloseRequested += CloseFloatingInspector;
        _floatingInspector = inspector;
        _floatingInspectorHost = inspector.ContentHost;
        AddChild(inspector);
    }

    private bool IsTextEntryFocused()
    {
        Control? focusOwner = GetViewport().GuiGetFocusOwner();
        return focusOwner is LineEdit or TextEdit;
    }

    private void ShowFloatingInspector(string title, Vector2 requestedPosition, bool actorContext)
    {
        if (!_editorMode || _floatingInspector is null)
            return;

        ReparentInspector(_floatingInspectorHost);
        _actorInspectorSection.Visible = actorContext;
        Vector2 viewportSize = GetViewportRect().Size;
        if (_floatingInspector is InspectorModalView inspector)
            inspector.OpenAt(title, requestedPosition, viewportSize);
        RefreshActorInspector();
        UpdateAttributeControls(_playfield.GetSelectedWorldObject());
        UpdateCursorMode();
    }

    private void CloseFloatingInspector()
    {
        if (_floatingInspector is null)
            return;

        _actorInspectorSection.Visible = true;
        ReparentInspector(_dockedInspectorHost);
        _floatingInspector.Visible = false;
        UpdateCursorMode();
    }

    private void ReparentInspector(Node destination)
    {
        if (_inspectorPanel is null || destination is null || ReferenceEquals(_inspectorPanel.GetParent(), destination))
            return;

        _inspectorPanel.Reparent(destination, false);
    }

    private Control BuildMenuBar()
    {
        MenuBar menuBar = new()
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill
        };

        MenuButton fileMenu = new() { Text = "File" };
        PopupMenu filePopup = fileMenu.GetPopup();
        filePopup.AddItem("Open Level", FileOpenCommand);
        filePopup.AddItem("Save Level", FileSaveCommand);
        filePopup.AddItem("Save Snapshot", FileSnapshotCommand);
        filePopup.AddItem("Open Snapshot Workshop…", FileSnapshotWorkshopCommand);
        filePopup.AddItem("Refresh Live Source (Ctrl+Alt+R)", FileRefreshLiveSourceCommand);
        filePopup.AddItem("Reset Working Clone (R in Play)", FileResetCommand);
        filePopup.AddSeparator();
        filePopup.AddItem("Snapshot History", FileSnapshotHistoryCommand);
        filePopup.AddSeparator();
        filePopup.AddItem("Return to Desktop", FileDesktopCommand);
        filePopup.IdPressed += id => HandleFileMenuCommand((int)id);
        menuBar.AddChild(fileMenu);

        MenuButton editMenu = new() { Text = "Edit" };
        PopupMenu editPopup = editMenu.GetPopup();
        editPopup.AddItem("Undo (Ctrl+Z)", EditUndoCommand);
        editPopup.AddItem("Redo (Ctrl+Y)", EditRedoCommand);
        editPopup.IdPressed += id =>
        {
            if ((int)id == EditUndoCommand)
                UndoWorkspaceCommand();
            else if ((int)id == EditRedoCommand)
                RedoWorkspaceCommand();
        };
        menuBar.AddChild(editMenu);

        MenuButton transportMenu = new() { Text = "Transport" };
        PopupMenu transportPopup = transportMenu.GetPopup();
        transportPopup.AddItem("Play (P)", TransportPlayCommand);
        transportPopup.AddItem("Edit (E)", TransportEditCommand);
        transportPopup.AddSeparator();
        transportPopup.AddItem("Toggle Play / Edit (F6)", TransportRunCommand);
        transportPopup.AddItem("Freeze / Resume (F7)", TransportFreezeCommand);
        transportPopup.AddItem("Stop", TransportStopCommand);
        transportPopup.IdPressed += id => HandleTransportMenuCommand((int)id);
        menuBar.AddChild(transportMenu);

        MenuButton viewMenu = new() { Text = "View" };
        PopupMenu viewPopup = viewMenu.GetPopup();
        viewPopup.AddItem("Toggle Editor (Esc)", 1);
        viewPopup.AddItem("Toggle Sprite Pad", 2);
        viewPopup.AddItem("Toggle Playset Toolbar (F1)", 3);
        viewPopup.AddItem("Boss Key (Ctrl+Alt+B)", 4);
        viewPopup.AddItem("Desktop Toy Overlay (Ctrl+Alt+O)", 5);
        viewPopup.IdPressed += id =>
        {
            switch ((int)id)
            {
                case 1:
                    ToggleCockpit();
                    break;
                case 2:
                    ToggleSpritePanel();
                    break;
                case 3:
                    TogglePlaysetToolbar();
                    break;
                case 4:
                    ToggleBossMode();
                    break;
                case 5:
                    ToggleDesktopOverlay();
                    break;
            }
        };
        menuBar.AddChild(viewMenu);

        return menuBar;
    }

    private void UndoWorkspaceCommand()
    {
        string description = _session.History.UndoDescription;
        if (!_session.History.TryUndo())
        {
            _inspectorText.Text = "Nothing to undo.";
            return;
        }
        _session.Workspace.MarkDirty($"Undo: {description}");
        _inspectorText.Text = $"Undid: {description}";
        RefreshCockpitStatus();
    }

    private void RedoWorkspaceCommand()
    {
        string description = _session.History.RedoDescription;
        if (!_session.History.TryRedo())
        {
            _inspectorText.Text = "Nothing to redo.";
            return;
        }
        _session.Workspace.MarkDirty($"Redo: {description}");
        _inspectorText.Text = $"Redid: {description}";
        RefreshCockpitStatus();
    }

    private void HandleFileMenuCommand(int command)
    {
        switch (command)
        {
            case FileOpenCommand:
                ConfirmSessionAction("Open level", "Open the saved level and discard unsaved layout changes?", LoadLevel);
                break;
            case FileSaveCommand:
                SaveLevel();
                break;
            case FileSnapshotCommand:
                SaveSnapshot();
                break;
            case FileSnapshotWorkshopCommand:
                OpenSnapshotWorkshop();
                break;
            case FileRefreshLiveSourceCommand:
                RequestLiveSourceRefresh();
                break;
            case FileResetCommand:
                ConfirmSessionAction("Reset working clone", "Restore the captured Snapshot and reset the active game?", ResetSession);
                break;
            case FileSnapshotHistoryCommand:
                ShowSnapshotHistory();
                break;
            case FileDesktopCommand:
                ReturnToDesktop();
                break;
        }
    }

    private void HandleTransportMenuCommand(int command)
    {
        switch (command)
        {
            case TransportRunCommand:
                ToggleBuildPlayMode();
                break;
            case TransportFreezeCommand:
                ToggleSimulationFreeze();
                break;
            case TransportStopCommand:
                StopSimulation();
                break;
            case TransportPlayCommand:
                EnterPlayMode();
                break;
            case TransportEditCommand:
                EnterEditMode();
                break;
        }
    }

    private void ConfirmSessionAction(string title, string message, Action action)
    {
        if (!_session.Workspace.IsDirty)
        {
            action();
            return;
        }

        ConfirmationDialog dialog = new()
        {
            Title = title,
            DialogText = $"{message}\n\nUnsaved change: {_session.Workspace.DirtyReason}",
            OkButtonText = "Continue",
            CancelButtonText = "Cancel"
        };
        dialog.Confirmed += () =>
        {
            dialog.QueueFree();
            action();
        };
        dialog.Canceled += dialog.QueueFree;
        _workspace.AddChild(dialog);
        dialog.PopupCentered(new Vector2I(520, 220));
    }

    private void MarkSessionDirty(string reason)
    {
        _session.Workspace.MarkDirty(reason);
        RefreshCockpitStatus();
    }

    private void MarkSessionClean()
    {
        _session.Workspace.MarkClean();
        RefreshCockpitStatus();
    }

    private void ShowSnapshotHistory()
    {
        string directory = GetSnapshotDirectory();
        if (!Directory.Exists(directory))
        {
            _inspectorText.Text = "Snapshot history is empty. Save a Snapshot to create the first native-resolution clone.";
            return;
        }

        string[] snapshots = Directory.GetFiles(directory, "rad-snapshot-*.png")
            .OrderByDescending(path => File.GetLastWriteTimeUtc(path))
            .Take(12)
            .Select(path => Path.GetFileName(path))
            .ToArray();
        _inspectorText.Text = snapshots.Length == 0
            ? "Snapshot history is empty."
            : "SNAPSHOT HISTORY\n\n" + string.Join("\n", snapshots) + "\n\nThe latest Snapshot remains the active working clone; older entries are retained for comparison and future restore UI.";
    }

    private Control BuildTransportBar()
    {
        PanelContainer bar = new();
        bar.AddThemeStyleboxOverride("panel", DackUiTheme.Surface(DackUiTheme.ChromeRaised.ToHtml(), "#506271", 6, 1));

        MarginContainer margin = Margins(8, 6, 8, 6);
        bar.AddChild(margin);
        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 6);
        margin.AddChild(row);

        row.AddChild(Heading("FILE"));

        Button open = Button("Open");
        open.TooltipText = "Open the current RAD level manifest.";
        open.Pressed += () => ConfirmSessionAction("Open level", "Open the saved level and discard unsaved layout changes?", LoadLevel);
        row.AddChild(open);

        Button save = Button("Save");
        save.TooltipText = "Save the current level recipe.";
        save.Pressed += SaveLevel;
        row.AddChild(save);

        Button snapshot = Button("Snapshot");
        snapshot.TooltipText = "Freeze the current working clone as a native-resolution Snapshot.";
        snapshot.Pressed += SaveSnapshot;
        row.AddChild(snapshot);

        Button reset = Button("Reset (R)");
        reset.TooltipText = "Restore the working clone and reset the current game without changing families.";
        reset.Pressed += () => ConfirmSessionAction("Reset working clone", "Restore the captured Snapshot and reset the active game?", ResetSession);
        row.AddChild(reset);

        VSeparator separator = new();
        separator.CustomMinimumSize = new Vector2(10, 26);
        row.AddChild(separator);
        row.AddChild(Heading("TRANSPORT"));

        _transportModeButton = Button("Run (F6)");
        _transportModeButton.TooltipText = "Switch between Build and Play without changing the selected game type.";
        _transportModeButton.Pressed += ToggleBuildPlayMode;
        row.AddChild(_transportModeButton);

        _transportFreezeButton = Button("Resume (F7)");
        _transportFreezeButton.TooltipText = "Freeze or resume the active simulation.";
        _transportFreezeButton.Pressed += ToggleSimulationFreeze;
        row.AddChild(_transportFreezeButton);

        _transportStopButton = Button("Stop");
        _transportStopButton.TooltipText = "Stop the simulation and return to a safe Build state.";
        _transportStopButton.Pressed += StopSimulation;
        row.AddChild(_transportStopButton);

        Button desktop = Button("Desktop");
        desktop.TooltipText = "Park DACK and return input to the desktop without deleting the session.";
        desktop.Pressed += ReturnToDesktop;
        row.AddChild(desktop);

        return bar;
    }

    private void BuildPlatformerHud()
    {
        PackedScene hudScene = GD.Load<PackedScene>("res://PlatformerHud.tscn");
        _platformerHud = hudScene.Instantiate<PlatformerHudView>();
        _playfield.AddChild(_platformerHud);
        RefreshPlatformerHud("READY");
    }

    private static VBoxContainer FamilySectionBody()
    {
        VBoxContainer body = new()
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill
        };
        body.AddThemeConstantOverride("separation", 7);
        return body;
    }

    private Button FamilyTabButton(string text, string targetTab, string description)
    {
        Button button = Button(text);
        button.TooltipText = description;
        button.Pressed += () =>
        {
            SelectCockpitTab(targetTab);
            _inspectorText.Text = description;
        };
        return button;
    }

    private Control BuildShelfPanel()
    {
        PanelContainer panel = CockpitPanel(300);
        FamilyPageShell shell = new("Side View", "Platformer");
        panel.AddChild(shell);

        VBoxContainer overview = FamilySectionBody();
        AddGameTypeSessionBlock(overview, PlaysetMode.Platformer, "Use Platformer Preset");
        overview.AddChild(CockpitNote("Horizontal and vertical text-native platforming. The selected Snapshot, cards, and clone mutations survive family navigation."));
        shell.AddSection("Overview & Transport", "preset and session", overview, expanded: true);

        VBoxContainer player = FamilySectionBody();
        player.AddChild(FamilyTabButton("Open Player Cards", "Player", "Choose, place, scale, and edit the active player character."));
        player.AddChild(CockpitNote("Movement, spawn, scale, climb, crawl, gravity, inertia, and input bindings belong here."));
        shell.AddSection("Player", "character, controls, movement", player);

        VBoxContainer actors = FamilySectionBody();
        actors.AddChild(FamilyTabButton("Open Enemy Cards", "Enemies", "Choose enemies, configure contact/shooter behavior, and place repeated instances."));
        Button enemyAi = Button(_enemyAiEnabled ? "Enemy AI: On" : "Enemy AI: Off");
        enemyAi.Pressed += () =>
        {
            _enemyAiEnabled = !_enemyAiEnabled;
            enemyAi.Text = _enemyAiEnabled ? "Enemy AI: On" : "Enemy AI: Off";
            MarkSessionDirty("Enemy AI rule changed");
            _inspectorText.Text = _enemyAiEnabled
                ? "Enemy AI enabled. Enemies patrol/hover, collide, and can block the route."
                : "Enemy AI disabled. Enemies stay placed for editing.";
        };
        Button enemyTrack = Button(_enemyTracksPlayer ? "Enemy Track: On" : "Enemy Track: Off");
        enemyTrack.Pressed += () =>
        {
            _enemyTracksPlayer = !_enemyTracksPlayer;
            enemyTrack.Text = _enemyTracksPlayer ? "Enemy Track: On" : "Enemy Track: Off";
            MarkSessionDirty("Enemy tracking rule changed");
            _inspectorText.Text = _enemyTracksPlayer
                ? "Enemy tracking enabled. Enemies bias patrol/facing toward the player."
                : "Enemy tracking disabled. Enemies keep their patrol/guard behavior.";
        };
        Button enemyShots = Button(_enemyProjectilesEnabled ? "Enemy Shots: On" : "Enemy Shots: Off");
        enemyShots.Pressed += () =>
        {
            _enemyProjectilesEnabled = !_enemyProjectilesEnabled;
            enemyShots.Text = _enemyProjectilesEnabled ? "Enemy Shots: On" : "Enemy Shots: Off";
            ClearEnemyShots();
            MarkSessionDirty("Enemy projectile rule changed");
        };
        Button enemyRange = Button(EnemyRangeButtonText());
        enemyRange.Pressed += () =>
        {
            _enemyShotRangeUnits = _enemyShotRangeUnits < 28f ? 34f : _enemyShotRangeUnits < 45f ? 55f : 18f;
            enemyRange.Text = EnemyRangeButtonText();
            ClearEnemyShots();
            MarkSessionDirty("Enemy perception range changed");
            _inspectorText.Text = $"Enemy shot range set to {_enemyShotRangeUnits:0} text units.";
        };
        actors.AddChild(ButtonRow(enemyAi, enemyTrack));
        actors.AddChild(ButtonRow(enemyShots, enemyRange));
        shell.AddSection("Actors", "enemies, AI, perception", actors);

        VBoxContainer world = FamilySectionBody();
        world.AddChild(CreateCardShelf("Construction Cards", SideViewConstructionCardDefinitions(), definition => ActivateWorldObjectCard(definition.EffectiveId, null)));
        shell.AddSection("World", "terrain and moving surfaces", world, expanded: true);

        VBoxContainer effects = FamilySectionBody();
        Button gun = Button(_gunEnabled ? "Player Weapon: On" : "Player Weapon: Off");
        gun.Pressed += () =>
        {
            _gunEnabled = !_gunEnabled;
            gun.Text = _gunEnabled ? "Player Weapon: On" : "Player Weapon: Off";
            ClearPlayerShots();
            MarkSessionDirty("Player weapon rule changed");
            _inspectorText.Text = _gunEnabled
                ? "Weapon enabled. Run Shoot / Jump Shoot labels and assigned projectiles can fire."
                : "Weapon disabled. The preset becomes a jump/climb/dig style game.";
        };
        effects.AddChild(gun);
        effects.AddChild(ButtonRow(
            FamilyTabButton("Projectiles", "Projectiles", "Assign projectile and impact/explosion cards."),
            FamilyTabButton("Sounds", "Sounds", "Assign firing, impact, movement, and death sounds.")));
        shell.AddSection("Weapons & Effects", "shots, explosions, sound", effects);

        VBoxContainer logic = FamilySectionBody();
        logic.AddChild(CreateCardShelf("Marker / Logic Cards", MarkerCardDefinitions(), definition => ActivateWorldObjectCard(definition.EffectiveId, null)));
        shell.AddSection("Markers & Logic", "start, goal, triggers, spawns", logic);

        VBoxContainer text = FamilySectionBody();
        Button textTerrain = Button(_textTerrainEnabled ? "Text Terrain: On" : "Text Terrain: Off");
        textTerrain.Pressed += () =>
        {
            _textTerrainEnabled = !_textTerrainEnabled;
            textTerrain.Text = _textTerrainEnabled ? "Text Terrain: On" : "Text Terrain: Off";
            MarkSessionDirty("Text terrain rule changed");
            _inspectorText.Text = _textTerrainEnabled
                ? "Captured letters and words can support actors."
                : "Only explicit construction objects support actors.";
        };
        Button textCrawl = Button(_playfield.TextCrawlEnabled ? "Text Crawl: On" : "Text Crawl: Off");
        textCrawl.Pressed += () =>
        {
            _playfield.TextCrawlEnabled = !_playfield.TextCrawlEnabled;
            textCrawl.Text = _playfield.TextCrawlEnabled ? "Text Crawl: On" : "Text Crawl: Off";
            MarkSessionDirty("Text crawl rule changed");
        };
        Button textDestruction = Button(_textDestructionEnabled ? "Shot Text Damage: On" : "Shot Text Damage: Off");
        textDestruction.Pressed += () =>
        {
            _textDestructionEnabled = !_textDestructionEnabled;
            textDestruction.Text = _textDestructionEnabled ? "Shot Text Damage: On" : "Shot Text Damage: Off";
            MarkSessionDirty("Text destruction rule changed");
        };
        text.AddChild(ButtonRow(textTerrain, textCrawl));
        text.AddChild(textDestruction);
        Button officeFixture = Button("Load Office Platformer Test");
        officeFixture.TooltipText = "Load the tiered Office Game document without overwriting the Brickbat fixture.";
        officeFixture.Pressed += LoadOfficePlatformerFixture;
        text.AddChild(officeFixture);
        shell.AddSection("Text & Source", "terrain, crawl, destruction", text);

        VBoxContainer rules = FamilySectionBody();
        Button floor = Button(_platformerSafetyFloor ? "Safety Floor: On" : "Safety Floor: Off");
        floor.Pressed += () =>
        {
            _platformerSafetyFloor = !_platformerSafetyFloor;
            floor.Text = _platformerSafetyFloor ? "Safety Floor: On" : "Safety Floor: Off";
            SetPlaysetMode(PlaysetMode.Platformer);
            SnapPlayerToStart();
            MarkSessionDirty("Safety floor rule changed");
            _inspectorText.Text = _platformerSafetyFloor
                ? "Platformer safety floor enabled. Falling below the document catches the player."
                : "Platformer safety floor disabled. Gutter/plunge/death-pit levels can now work.";
        };
        Button damageModel = Button(_partialDamageEnabled ? "Damage: Hearts" : "Damage: Instant");
        damageModel.Pressed += () =>
        {
            _partialDamageEnabled = !_partialDamageEnabled;
            damageModel.Text = _partialDamageEnabled ? "Damage: Hearts" : "Damage: Instant";
            _playerHealth = _playerMaxHealth;
            RefreshPlatformerHud();
            MarkSessionDirty("Damage model changed");
            _inspectorText.Text = _partialDamageEnabled
                ? "Partial damage enabled. Enemy shots remove health before costing a life."
                : "Instant damage enabled. Enemy shots kill like old-school hazards.";
        };
        Button clear = Button("Clear Placed Parts");
        clear.Pressed += () =>
        {
            _playfield.ClearPlacedObjects();
            MarkSessionDirty("Placed world parts cleared");
            SyncEditorModeToScene();
            _inspectorText.Text = "Placed toolkit parts cleared. Captured document pixels and Brickbat mutations remain separate.";
        };
        rules.AddChild(ButtonRow(floor, damageModel));
        rules.AddChild(clear);
        shell.AddSection("Scoring & Rules", "damage, lives, fail states", rules);

        VBoxContainer understand = FamilySectionBody();
        understand.AddChild(FamilyTabButton("Open Understand Tools", "Understand", "Inspect detected text, whitespace, icons, regions, collision, and source interpretation."));
        understand.AddChild(CockpitNote("Use this section to validate text floors, gutters, climb bands, and collision before testing."));
        shell.AddSection("Understand & Test", "overlays and diagnostics", understand);

        return panel;
    }

    private void LoadOfficePlatformerFixture()
    {
        const string officeFixturePath = "res://../raw base assets/Test Screenshots and Text files/Office Game.png";
        if (!_playfield.TryLoadCapturedPage(officeFixturePath))
        {
            _inspectorText.Text = "The Office Game platformer fixture could not be loaded from the local test-vault path.";
            return;
        }

        _textTerrainEnabled = true;
        _playfield.TextCrawlEnabled = true;
        _brickbatOverlay.ResetGame();
        _pinballOverlay.ResetGame();
        SetPlatformerMode(PlatformerMode.Vertical);
        SetPlaysetMode(PlaysetMode.Platformer);
        RefreshPlayfieldProfile();
        SnapPlayerToStart();
        MarkSessionDirty("Platformer source changed to Office Game fixture");
        _inspectorText.Text = "Office Game loaded as the active vertical Platformer Snapshot.\n\n"
            + "Its separated word tiers are native text platforms. Add ladders between Entry Level, Work Horse, Money Maker, Upper Middle Management, and The Boardroom. Existing placed parts are retained; use Clear Placed Parts if you want a blank construction pass.";
    }

    private Control BuildBrickbatPanel()
    {
        PanelContainer panel = CockpitPanel(300);
        FamilyPageShell shell = new("Paddle / Clearing", "Brickbat");
        panel.AddChild(shell);

        VBoxContainer overview = FamilySectionBody();
        AddGameTypeSessionBlock(overview, PlaysetMode.Brickbat, "Use Brickbat Preset");
        overview.AddChild(CockpitNote("One ball in play, three-ball reserve rules, literary bonuses, and persistent document deformation."));
        shell.AddSection("Overview & Transport", "preset and session", overview, expanded: true);

        VBoxContainer player = FamilySectionBody();
        Button paddle = Button(_brickbatOverlay.SidePaddle ? "Paddle: Side" : "Paddle: Bottom");
        paddle.Pressed += () =>
        {
            _brickbatOverlay.SidePaddle = !_brickbatOverlay.SidePaddle;
            paddle.Text = _brickbatOverlay.SidePaddle ? "Paddle: Side" : "Paddle: Bottom";
            SetPlaysetMode(PlaysetMode.Brickbat);
            _brickbatOverlay.ResetGame();
            MarkSessionDirty("Brickbat paddle orientation changed");
            _inspectorText.Text = _brickbatOverlay.SidePaddle
                ? "Brickbat side-paddle mode. Useful for vertical/side-wall target clearing."
                : "Brickbat bottom-paddle mode. Standard document brick-clearing layout.";
        };
        player.AddChild(paddle);
        player.AddChild(CockpitNote("Paddle placement, input edge, size, speed, and rebound shaping live here."));
        shell.AddSection("Player", "paddle, input, rebound", player);

        VBoxContainer actors = FamilySectionBody();
        actors.AddChild(FamilyTabButton("Open Enemy Cards", "Enemies", "Add animated destructible enemies and moving targets to Brickbat."));
        shell.AddSection("Actors", "enemies and moving targets", actors);

        VBoxContainer world = FamilySectionBody();
        world.AddChild(CockpitNote("The captured document is the target wall. Object cards can add barricades, gates, icons, and shaped bonus zones."));
        world.AddChild(FamilyTabButton("Open Object Cards", "Objects", "Add reusable objects to the Brickbat field."));
        shell.AddSection("World", "target wall and objects", world);

        VBoxContainer effects = FamilySectionBody();
        effects.AddChild(ButtonRow(
            FamilyTabButton("Projectiles", "Projectiles", "Configure lasers, shots, impacts, and column-clearing effects."),
            FamilyTabButton("Sounds", "Sounds", "Assign paddle, bounce, target, power-up, and loss sounds.")));
        effects.AddChild(CockpitNote("Multiball, laser strength, word explosions, letter shrapnel, and psychedelic scoring effects belong here."));
        shell.AddSection("Weapons & Effects", "laser, multiball, bursts", effects);

        VBoxContainer logic = FamilySectionBody();
        logic.AddChild(CockpitNote("Conditional target zones, protected regions, bonus triggers, and enemy spawn rules will use shared Marker/Logic Cards."));
        shell.AddSection("Markers & Logic", "zones, triggers, protection", logic);

        VBoxContainer text = FamilySectionBody();
        text.AddChild(CockpitNote("Word targets are the Brickbat baseline. Experimental ink components are no longer exposed as single-letter targets until character reconstruction can meet the same collision/OCR/erasure accuracy standard."));

        Button textCollision = Button(_brickbatOverlay.TextCollisionMode == TextCollisionMode.Bounce ? "Text Physics: Bounce" : "Text Physics: Pierce");
        textCollision.Pressed += () =>
        {
            _brickbatOverlay.TextCollisionMode = _brickbatOverlay.TextCollisionMode == TextCollisionMode.Bounce
                ? TextCollisionMode.PassThrough
                : TextCollisionMode.Bounce;
            textCollision.Text = _brickbatOverlay.TextCollisionMode == TextCollisionMode.Bounce ? "Text Physics: Bounce" : "Text Physics: Pierce";
            SetPlaysetMode(PlaysetMode.Brickbat);
            MarkSessionDirty("Brickbat text collision rule changed");
            _inspectorText.Text = _brickbatOverlay.TextCollisionMode == TextCollisionMode.Bounce
                ? "Brickbat text collision set to Bounce. Accepted words act like solid targets and deflect the ball."
                : "Brickbat text collision set to Pierce. The ball erases and scores text but keeps traveling through it.";
        };
        text.AddChild(textCollision);
        text.AddChild(CockpitNote("OCR remains lazy and optional; accepted word geometry continues working without recognized text."));
        shell.AddSection("Text & Source", "targets, OCR, erasure", text, expanded: true);

        VBoxContainer rules = FamilySectionBody();
        Button resetHud = Button("Auto-Place Score");
        resetHud.Pressed += () =>
        {
            _brickbatOverlay.ResetHudPosition();
            _inspectorText.Text = "Brickbat score panel returned to auto whitespace placement. Open the Cockpit in Brickbat and drag the panel to pin it somewhere else.";
        };
        rules.AddChild(resetHud);
        rules.AddChild(CockpitNote("Lives, reserves, cooldowns, score multipliers, win/lose conditions, and found-word ticker policy live here."));
        shell.AddSection("Scoring & Rules", "lives, score, cooldowns", rules);

        VBoxContainer understand = FamilySectionBody();
        understand.AddChild(FamilyTabButton("Open Understand Tools", "Understand", "Inspect missed letters, connected ink, background regions, OCR targets, and collision masks."));
        shell.AddSection("Understand & Test", "target and erasure diagnostics", understand);

        return panel;
    }

    private Control BuildPinballPanel()
    {
        PanelContainer panel = CockpitPanel(300);
        FamilyPageShell shell = new("Ball / Table", "Pinball");
        panel.AddChild(shell);

        VBoxContainer overview = FamilySectionBody();
        AddGameTypeSessionBlock(overview, PlaysetMode.Pinball, "Use Pinball Preset");
        overview.AddChild(CockpitNote("Generated table shell, document-plowing ball, construction parts, ANSI underlay, and office-themed board rules."));
        shell.AddSection("Overview & Transport", "preset and session", overview, expanded: true);

        VBoxContainer player = FamilySectionBody();
        player.AddChild(CreateCardShelf("Ball / Launch Cards", PinballConstructionCardDefinitions().Where(definition => definition.Category == "Player"), definition => ActivateWorldObjectCard(definition.EffectiveId, null)));
        player.AddChild(CockpitNote("Ball card, plunger strength, launch direction, nudge, and input bindings belong here."));
        shell.AddSection("Player", "ball, plunger, nudge", player);

        VBoxContainer actors = FamilySectionBody();
        actors.AddChild(FamilyTabButton("Open Enemy Cards", "Enemies", "Add animated targets, roaming hazards, and character bumpers to the table."));
        shell.AddSection("Actors", "animated targets and hazards", actors);

        VBoxContainer world = FamilySectionBody();
        world.AddChild(CreateCardShelf("Table Part Cards", PinballConstructionCardDefinitions().Where(definition => definition.Category == "Table Parts"), definition => ActivateWorldObjectCard(definition.EffectiveId, null)));
        world.AddChild(FamilyTabButton("Open Object Cards", "Objects", "Add rails, barricades, gems, inserts, and table furniture."));
        shell.AddSection("World", "table shell and physical parts", world, expanded: true);

        VBoxContainer effects = FamilySectionBody();
        effects.AddChild(ButtonRow(
            FamilyTabButton("Projectiles", "Projectiles", "Assign ball trails, impacts, explosions, and special shots."),
            FamilyTabButton("Sounds", "Sounds", "Assign flipper, bumper, plunger, drain, rollover, and jackpot sounds.")));
        effects.AddChild(CockpitNote("Glow, analog text bursts, letter spirals, backglass effects, and multiball presentation live here."));
        shell.AddSection("Weapons & Effects", "impacts, lights, sound", effects);

        VBoxContainer logic = FamilySectionBody();
        logic.AddChild(CreateCardShelf("Table Logic Cards", PinballConstructionCardDefinitions().Where(definition => definition.Category == "Logic"), definition => ActivateWorldObjectCard(definition.EffectiveId, null)));
        logic.AddChild(CockpitNote("Switch banks, jackpots, locks, lanes, missions, and conditional areas will use shared logic cards."));
        shell.AddSection("Markers & Logic", "switches, lanes, jackpots", logic);

        VBoxContainer text = FamilySectionBody();
        text.AddChild(CockpitNote("Pinball defaults to plowing through detected text. Conditional bounce/pierce regions and ANSI/ASCII underlays remain explicit table rules."));
        shell.AddSection("Text & Source", "pierce, regions, ANSI underlay", text);

        VBoxContainer rules = FamilySectionBody();
        rules.AddChild(CockpitNote("Gravity, friction, elasticity, tilt, ball count, drains, scoring, and table completion rules live here."));
        shell.AddSection("Scoring & Rules", "physics, balls, score", rules);

        VBoxContainer understand = FamilySectionBody();
        understand.AddChild(FamilyTabButton("Open Understand Tools", "Understand", "Inspect table boundaries, whitespace, detected objects, text collision, and underlay alignment."));
        shell.AddSection("Understand & Test", "geometry and physics diagnostics", understand);
        return panel;
    }

    private Control BuildOverheadPanel()
    {
        PanelContainer panel = CockpitPanel(300);
        FamilyPageShell shell = new("Overhead", "Combat / Driving / RPG");
        panel.AddChild(shell);

        VBoxContainer overview = FamilySectionBody();
        AddGameTypeSessionBlock(overview, PlaysetMode.Overhead, "Use Overhead Preset");
        overview.AddChild(CockpitNote("Shared top-down foundation for Combat, driving, aircraft, spaceships, RPG actors, animals, insects, escort, and hordes."));
        shell.AddSection("Overview & Transport", "preset and session", overview, expanded: true);

        VBoxContainer player = FamilySectionBody();
        player.AddChild(FamilyTabButton("Open Player Cards", "Player", "Choose a tank, car, ship, character, animal, insect, or glyph-derived player."));
        player.AddChild(CockpitNote("Heading frames, inertia, thrust, steering, localized gravity, and input bindings live here."));
        shell.AddSection("Player", "vehicle/actor and movement", player);

        VBoxContainer actors = FamilySectionBody();
        actors.AddChild(FamilyTabButton("Open Enemy Cards", "Enemies", "Configure patrol, defend, pursue, flee, flock, horde, radar, and projectile behavior."));
        shell.AddSection("Actors", "AI, perception, groups", actors, expanded: true);

        VBoxContainer world = FamilySectionBody();
        world.AddChild(FamilyTabButton("Open Object Cards", "Objects", "Add cover, barricades, pickups, resource nodes, hazards, and route furniture."));
        world.AddChild(CockpitNote("Rectangular/hex grids, paths, regions, roads, space fields, and localized physics zones belong here."));
        shell.AddSection("World", "arena, routes, terrain", world);

        VBoxContainer effects = FamilySectionBody();
        effects.AddChild(ButtonRow(
            FamilyTabButton("Projectiles", "Projectiles", "Assign bullets, shells, missiles, beams, mines, impacts, and explosions."),
            FamilyTabButton("Sounds", "Sounds", "Assign engine, thrust, weapon, impact, pickup, and destruction sounds.")));
        shell.AddSection("Weapons & Effects", "weapons, impacts, audio", effects);

        VBoxContainer logic = FamilySectionBody();
        logic.AddChild(CockpitNote("Start, checkpoint, goal, defend area, escort route, spawn waves, safe zones, and capture points use shared Marker/Logic Cards."));
        shell.AddSection("Markers & Logic", "objectives, zones, waves", logic);

        VBoxContainer text = FamilySectionBody();
        text.AddChild(CockpitNote("Words can become resources, hazards, objectives, cover, mines, or protected targets. OCR remains an optional semantic layer."));
        shell.AddSection("Text & Source", "semantic targets and terrain", text);

        VBoxContainer rules = FamilySectionBody();
        rules.AddChild(CockpitNote("Health, lives, teams, friendly fire, inertia, gravity, score, victory, defeat, waves, and intensity belong here."));
        shell.AddSection("Scoring & Rules", "combat and mission rules", rules);

        VBoxContainer understand = FamilySectionBody();
        understand.AddChild(FamilyTabButton("Open Understand Tools", "Understand", "Inspect regions, text, icons, navigable areas, cover, paths, and source interpretation."));
        shell.AddSection("Understand & Test", "navigation and perception diagnostics", understand);
        return panel;
    }

    private Control BuildSoundsPanel()
    {
        PanelContainer panel = CockpitPanel(360);
        VBoxContainer sounds = PanelVBox(panel);
        sounds.AddChild(CockpitHeading("SOUND CARDS / AUDITION SHELF"));
        sounds.AddChild(CockpitNote(
            $"Kenney CC0 deck: {_soundCardPlayer.Cards.Count} approved cards • {_kenneyAuditionSourcesLoaded} sources loaded. "
            + "Choose a game family, then a semantic card. The same cards now drive live gameplay through editable event bindings."
        ));

        sounds.AddChild(CockpitHeading("PICKER"));
        OptionButton familyPicker = SoundPicker("Game family");
        OptionButton cardPicker = SoundPicker("Sound Card");
        sounds.AddChild(familyPicker);
        sounds.AddChild(cardPicker);

        Label details = CockpitNote("");
        details.CustomMinimumSize = new Vector2(0, 132);
        sounds.AddChild(details);

        Button audition = Button("Audition");
        Button nextVariant = Button("Next Variant");
        Button stop = Button("Stop");
        Button soundToggle = Button(_soundEnabled ? "Sound: On" : "Sound: Off");
        _onomatopoeiaToggleButton = Button(_onomatopoeiaEnabled ? "Onomatopoeia: On" : "Onomatopoeia: Off");
        sounds.AddChild(ButtonRow(audition, nextVariant, stop));
        sounds.AddChild(ButtonRow(soundToggle, _onomatopoeiaToggleButton));

        Label auditionStatus = CockpitNote("Ready. Auditions stop when the Cockpit closes or the Boss Key is used.");
        sounds.AddChild(auditionStatus);

        sounds.AddChild(CockpitHeading("CARD POLICY"));
        sounds.AddChild(CockpitNote(
            "Sound Cards own variants, shuffle/random policy, gain, pitch range, cooldown, voice cap, loop intent, semantic tags, and provenance. "
            + "Approved cards now drive live game events; closely matched source variants can be admitted without changing those event bindings."
        ));

        sounds.AddChild(CockpitHeading("LIVE BINDINGS"));
        sounds.AddChild(CockpitNote(
            "Platformer jump, player/enemy fire, contact, hurt, defeat and power-up; Brickbat paddle, text, word, laser and drain; "
            + "and pinball launch, flipper, bumper, rollover, text plow and drain now route through semantic Sound Card bindings."
        ));

        List<SoundCardDefinition> visibleCards = [];
        int auditionVariantIndex = 0;

        string[] familyOrder =
        [
            "All",
            "DACK UI",
            "Document / RPG",
            "Platformer",
            "Brickbat",
            "Pinball",
            "Space / Combat",
            "Racing"
        ];
        foreach (string family in familyOrder)
        {
            if (family == "All" || _soundCardPlayer.Cards.Any(card => card.Family == family))
                familyPicker.AddItem(family);
        }

        SoundCardDefinition? SelectedCard()
        {
            int selected = cardPicker.Selected;
            return selected >= 0 && selected < visibleCards.Count ? visibleCards[selected] : null;
        }

        void RefreshDetails()
        {
            SoundCardDefinition? selected = SelectedCard();
            if (selected is null)
            {
                details.Text = "No Sound Card is available for this family.";
                audition.Disabled = true;
                nextVariant.Disabled = true;
                return;
            }

            int available = _soundCardPlayer.AvailableVariantCount(selected.Id);
            string boundEvents = string.Join(", ", _soundCardBindings
                .Where(binding => binding.Value.Equals(selected.Id, StringComparison.OrdinalIgnoreCase))
                .Select(binding => binding.Key)
                .OrderBy(eventKey => eventKey));
            string sourceSummary = selected.Variants.Count <= 1
                ? selected.Variants[0].DisplayName
                : $"{selected.Variants[0].DisplayName} (+{selected.Variants.Count - 1} variants)";
            details.Text = $"{selected.DisplayName}  //  {selected.Family}\n"
                + $"{selected.Description}\n\n"
                + $"Variants {available}/{selected.Variants.Count}  •  gain {selected.VolumeDb:0.#} dB  •  voices {selected.MaxVoices}  •  "
                + $"{selected.SelectionMode}\n"
                + $"Tags: {string.Join(", ", selected.Tags)}\n"
                + $"Events: {(string.IsNullOrWhiteSpace(boundEvents) ? "audition only" : boundEvents)}\n"
                + $"Source: {sourceSummary}  •  Kenney CC0 1.0";
            audition.Disabled = available == 0;
            nextVariant.Disabled = available == 0;
        }

        void RefreshCards()
        {
            string family = familyPicker.Selected >= 0 ? familyPicker.GetItemText(familyPicker.Selected) : "All";
            visibleCards = _soundCardPlayer.Cards
                .Where(card => family == "All" || card.Family == family)
                .OrderBy(card => card.DisplayName)
                .ToList();
            cardPicker.Clear();
            foreach (SoundCardDefinition card in visibleCards)
                cardPicker.AddItem(card.DisplayName);
            if (visibleCards.Count > 0)
                cardPicker.Select(0);
            auditionVariantIndex = 0;
            RefreshDetails();
        }

        familyPicker.ItemSelected += _ => RefreshCards();
        cardPicker.ItemSelected += _ =>
        {
            auditionVariantIndex = 0;
            RefreshDetails();
        };

        audition.Pressed += () =>
        {
            SoundCardDefinition? selected = SelectedCard();
            if (selected is null)
                return;
            if (!_soundEnabled)
            {
                auditionStatus.Text = "Sound is off. Turn it on to audition this card.";
                return;
            }

            _soundCardPlayer.StopAll();
            bool played = _soundCardPlayer.TryPlayCard(selected.Id, out string variantName);
            auditionStatus.Text = played
                ? $"Playing {selected.DisplayName} — {variantName}."
                : $"Could not play {selected.DisplayName}: {variantName}.";
            _inspectorText.Text = $"Sound Card audition\n\n{selected.DisplayName}\n{selected.Description}\n\n{variantName}\nKenney / CC0 1.0.";
        };

        nextVariant.Pressed += () =>
        {
            SoundCardDefinition? selected = SelectedCard();
            if (selected is null)
                return;
            if (!_soundEnabled)
            {
                auditionStatus.Text = "Sound is off. Turn it on to audition variants.";
                return;
            }

            int available = _soundCardPlayer.AvailableVariantCount(selected.Id);
            if (available == 0)
                return;
            auditionVariantIndex = (auditionVariantIndex + 1) % available;
            _soundCardPlayer.StopAll();
            bool played = _soundCardPlayer.TryPlayCard(selected.Id, out string variantName, auditionVariantIndex);
            auditionStatus.Text = played
                ? $"Variant {auditionVariantIndex + 1}/{available}: {variantName}."
                : $"Could not play {selected.DisplayName}: {variantName}.";
        };

        stop.Pressed += () =>
        {
            _soundCardPlayer.StopAll();
            auditionStatus.Text = "Audition stopped.";
        };

        soundToggle.Pressed += () =>
        {
            _soundEnabled = !_soundEnabled;
            soundToggle.Text = _soundEnabled ? "Sound: On" : "Sound: Off";
            if (!_soundEnabled)
            {
                _soundCardPlayer.StopAll();
                foreach (AudioStreamPlayer player in _soundPlayers.Values)
                    player.Stop();
            }
            auditionStatus.Text = _soundEnabled ? "Sound enabled." : "All sound disabled.";
        };

        _onomatopoeiaToggleButton.Pressed += () =>
        {
            SetOnomatopoeiaEnabled(!_onomatopoeiaEnabled);
            _onomatopoeiaToggleButton.Text = _onomatopoeiaEnabled ? "Onomatopoeia: On" : "Onomatopoeia: Off";
            auditionStatus.Text = _onomatopoeiaEnabled
                ? "Comic captions enabled: POW, BANG, ZAP, PEW PEW, and more."
                : "Comic captions disabled. Impacts, scoring, sound, and mutations remain active.";
        };

        familyPicker.Select(0);
        RefreshCards();
        return panel;
    }

    private Control BuildLegacyLibraryPanel()
    {
        _legacyBundles = LoadLegacyBundles();

        PanelContainer panel = CockpitPanel(330);
        VBoxContainer library = PanelVBox(panel);
        library.AddChild(CockpitHeading("ASSET LIBRARY"));
        _legacyLibraryStatus = CockpitNote(LegacyLibraryStatusText());
        library.AddChild(_legacyLibraryStatus);

        Button refresh = Button("Refresh Legacy Catalog");
        refresh.TooltipText = "Reload the generated Legacy Collection bundle manifest from quarantine.";
        refresh.Pressed += () =>
        {
            _legacyBundles = LoadLegacyBundles();
            _legacyLibraryStatus.Text = LegacyLibraryStatusText();
            _inspectorText.Text = "Legacy asset catalog refreshed.\n\nThe visible shelf is built when the Cockpit opens; close/reopen the Cockpit after regenerating the catalog to rebuild the candidate buttons.";
        };
        library.AddChild(refresh);

        AddLegacyBundleGroup(
            library,
            "EFFECTS / PROJECTILES",
            bundle => bundle.primaryCategory is "effects" or "projectiles",
            "Reusable FX deck: assign to projectiles, impacts, deaths, Brickbat bursts, Pinball hits, and text shrapnel."
        );

        AddLegacyBundleGroup(
            library,
            "SIDE VIEW ACTORS",
            bundle => bundle.bundleRoot.StartsWith("Gothicvania/Characters", StringComparison.OrdinalIgnoreCase)
                || bundle.bundleRoot.StartsWith("Misc/Characters", StringComparison.OrdinalIgnoreCase),
            "Side-view shelf: platformer enemies, bosses, flyers, animated Brickbat/Pinball targets, and side-scroller player tests."
        );

        AddLegacyBundleGroup(
            library,
            "OVERHEAD / SPACE / TANK",
            bundle => bundle.bundleRoot.StartsWith("Warped/Characters", StringComparison.OrdinalIgnoreCase)
                || bundle.bundleRoot.Contains("asteroid-fighter", StringComparison.OrdinalIgnoreCase),
            "Overhead shelf: Combat, Robotron, tank/vehicle, flying, space, Lunar Lander, and invasion-style playsets."
        );

        AddLegacyBundleGroup(
            library,
            "RPG / MAZE / MONSTERS",
            bundle => bundle.bundleRoot.StartsWith("TinyRPG/Characters", StringComparison.OrdinalIgnoreCase),
            "RPG shelf: Rogue/Hack/Pac-like/Snake/maze/escort actors, dungeon robots, battle sprites, and monster tokens."
        );

        AddLegacyBundleGroup(
            library,
            "OBJECTS / TILES / WORLDS",
            bundle => bundle.primaryCategory is "objects_and_pickups" or "tiles_and_surfaces"
                || bundle.bundleRoot.Contains("/Environments/", StringComparison.OrdinalIgnoreCase),
            "Object shelf: pickups, office/game furniture, solids, decorative underlays, board/table parts, and future tile/world slices.",
            limit: 8
        );

        library.AddChild(CockpitNote("This panel reads quarantine metadata only. Promoting art into the playable runtime remains explicit, curated, and provenance-recorded."));
        return panel;
    }

    private void AddLegacyBundleGroup(VBoxContainer library, string heading, Func<LegacyAssetBundle, bool> predicate, string intent, int limit = 6)
    {
        List<LegacyAssetBundle> bundles = _legacyBundles
            .Where(predicate)
            .OrderBy(bundle => LegacyBundleQualityRank(bundle.quality))
            .ThenByDescending(bundle => bundle.imageFiles)
            .ThenBy(bundle => bundle.bundleRoot, StringComparer.OrdinalIgnoreCase)
            .Take(limit)
            .ToList();

        library.AddChild(CockpitHeading(heading));
        if (bundles.Count == 0)
        {
            library.AddChild(CockpitNote("No candidate bundles found yet. Regenerate the Legacy catalog if new assets were added."));
            return;
        }

        library.AddChild(CockpitNote(intent));
        for (int i = 0; i < bundles.Count; i += 2)
        {
            Button first = LegacyBundleButton(bundles[i], intent);
            if (i + 1 < bundles.Count)
                library.AddChild(ButtonRow(first, LegacyBundleButton(bundles[i + 1], intent)));
            else
                library.AddChild(first);
        }
    }

    private Button LegacyBundleButton(LegacyAssetBundle bundle, string intent)
    {
        Button button = Button(CompactLegacyBundleName(bundle.displayName));
        button.TooltipText = $"{bundle.bundleRoot}\n{bundle.primaryCategory}, {bundle.quality}, {bundle.imageFiles} images";
        button.Pressed += () => SelectLegacyBundle(bundle, intent);
        return button;
    }

    private void SelectLegacyBundle(LegacyAssetBundle bundle, string intent)
    {
        string dimensions = bundle.commonDimensions.Count > 0
            ? string.Join(", ", bundle.commonDimensions.Take(3).Select(pair => $"{pair.Key} ({pair.Value})"))
            : "mixed/unknown";
        string sheets = bundle.spriteSheets.Count > 0
            ? string.Join("\n", bundle.spriteSheets.Take(4).Select(path => "- " + path))
            : "- no obvious spritesheet; likely sequence/manual review";
        string previews = bundle.previews.Count > 0
            ? string.Join("\n", bundle.previews.Take(3).Select(path => "- " + path))
            : "- no preview GIF/preview file detected";
        string runtimeHint = LegacyRuntimeHint(bundle);

        _inspectorText.Text =
            $"Legacy bundle selected: {bundle.displayName}\n\n"
            + $"{bundle.bundleRoot}\n\n"
            + $"Shelf intent: {intent}\n\n"
            + $"Readiness: {bundle.quality}\n"
            + $"Category: {bundle.primaryCategory}\n"
            + $"Images: {bundle.imageFiles}\n"
            + $"Common sizes: {dimensions}\n\n"
            + $"Sheets:\n{sheets}\n\n"
            + $"Previews:\n{previews}\n\n"
            + runtimeHint;
    }

    private string LegacyRuntimeHint(LegacyAssetBundle bundle)
    {
        if (bundle.bundleRoot.Contains("sunny-dragon", StringComparison.OrdinalIgnoreCase))
            return "Already partly wired: use Enemies -> Sunny Dragon to place it now. Next step is to let this Library button promote/open it directly.";
        if (bundle.bundleRoot.Contains("top-down-shooter-ship", StringComparison.OrdinalIgnoreCase))
            return "Already partly wired: use Character Editor -> Battle Ship Player for the red ship test. This is our overhead/space heading-bin prototype.";
        if (bundle.primaryCategory is "effects" or "projectiles")
            return "Best next wiring: feed this into the Projectile/Explosion shelf as assignable projectile art, impact frames, blast radius, sound hooks, and text-shrapnel rules.";
        if (bundle.bundleRoot.StartsWith("Warped/Characters", StringComparison.OrdinalIgnoreCase))
            return "Best next wiring: import as an Overhead actor preset with movement physics chosen by role: ship inertia, tank drive, walker patrol, flyer hover, or boss pattern.";
        if (bundle.bundleRoot.StartsWith("TinyRPG/Characters", StringComparison.OrdinalIgnoreCase))
            return "Best next wiring: import as RPG/Maze actor tokens with simple direction/facing frames, contact rules, chase/avoid/defend AI, and text-goal behavior.";
        if (bundle.primaryCategory is "objects_and_pickups" or "tiles_and_surfaces")
            return "Best next wiring: slice as shelf objects, then tag each as pickup, solid, cover, hazard, decoration, underlay, or trigger.";
        return "Best next wiring: manual review, then promote as a curated DACK preset if it earns a shelf slot.";
    }

    private string LegacyLibraryStatusText()
    {
        if (_legacyBundles.Count == 0)
            return "Legacy catalog not found yet. Run the cataloger to populate the shelf.";

        int spritesheetReady = _legacyBundles.Count(bundle => bundle.quality == "spritesheet_ready");
        int sequenceReady = _legacyBundles.Count(bundle => bundle.quality == "sequence_ready");
        return $"{_legacyBundles.Count} bundles loaded from quarantine. {spritesheetReady} spritesheet-ready, {sequenceReady} sequence-ready.";
    }

    private static int LegacyBundleQualityRank(string quality)
    {
        return quality switch
        {
            "spritesheet_ready" => 0,
            "sequence_ready" => 1,
            "manual_review" => 2,
            _ => 3,
        };
    }

    private static string CompactLegacyBundleName(string name)
    {
        string cleaned = name
            .Replace("-Files", "", StringComparison.OrdinalIgnoreCase)
            .Replace(" Files", "", StringComparison.OrdinalIgnoreCase)
            .Replace("_", " ")
            .Replace("-", " ")
            .Trim();
        return cleaned.Length <= 22 ? cleaned : cleaned[..21] + "â€¦";
    }

    private List<LegacyAssetBundle> LoadLegacyBundles()
    {
        string projectRoot = ProjectSettings.GlobalizePath("res://");
        string manifestPath = Path.GetFullPath(Path.Combine(
            projectRoot,
            "assets",
            "quarantine",
            "legacy-collection-prep",
            "legacy-collection-bundles.json"
        ));

        if (!File.Exists(manifestPath))
            return [];

        try
        {
            string json = File.ReadAllText(manifestPath);
            LegacyBundleManifest? manifest = JsonSerializer.Deserialize<LegacyBundleManifest>(json);
            return manifest?.bundles ?? [];
        }
        catch (Exception ex)
        {
            GD.PushWarning($"Could not load Legacy Collection bundle catalog: {ex.Message}");
            return [];
        }
    }

    private Control BuildEnemiesPanel()
    {
        PanelContainer panel = CockpitPanel(270);
        VBoxContainer enemies = PanelVBox(panel);
        enemies.AddChild(CockpitHeading("ENEMIES"));
        enemies.AddChild(CockpitNote("Pick a role category, then Apply, Duplicate, Fork, favorite, or drag an Enemy Card onto the playfield. Repeated placements create independent actors."));

        CardShelf enemyShelf = CreateCardShelf("Enemy Cards", EnemyCardDefinitions(), definition => ActivateEnemyCard(definition.EffectiveId, null));
        enemies.AddChild(enemyShelf);

        enemies.AddChild(CockpitHeading("BEHAVIOR STARTERS"));
        Button enemyAi = Button(_enemyAiEnabled ? "AI: On" : "AI: Off");
        enemyAi.Pressed += () =>
        {
            _enemyAiEnabled = !_enemyAiEnabled;
            enemyAi.Text = _enemyAiEnabled ? "AI: On" : "AI: Off";
            _inspectorText.Text = _enemyAiEnabled
                ? "Enemy AI enabled. Enemies patrol/hover, collide, and can block routes."
                : "Enemy AI disabled. Enemies stay placed for editing.";
        };

        Button enemyTrack = Button(_enemyTracksPlayer ? "Track Player: On" : "Track Player: Off");
        enemyTrack.Pressed += () =>
        {
            _enemyTracksPlayer = !_enemyTracksPlayer;
            enemyTrack.Text = _enemyTracksPlayer ? "Track Player: On" : "Track Player: Off";
            _inspectorText.Text = _enemyTracksPlayer
                ? "Enemy tracking enabled. Enemies bias facing/firing toward the player."
                : "Enemy tracking disabled. Enemies keep patrol/guard facing.";
        };

        Button selectedShoots = Button("Selected Shoots: Toggle");
        selectedShoots.Pressed += ToggleSelectedEnemyProjectileAbility;

        Button toughness = Button("Toughness +");
        toughness.Pressed += () => AdjustSelectedEnemyToughness(1);

        Button radarNearer = Button("Radar -");
        radarNearer.Pressed += () => AdjustSelectedEnemyRadar(-6f);

        Button radarFarther = Button("Radar +");
        radarFarther.Pressed += () => AdjustSelectedEnemyRadar(6f);

        enemies.AddChild(ButtonRow(enemyAi, enemyTrack));
        enemies.AddChild(ButtonRow(selectedShoots, toughness));
        enemies.AddChild(ButtonRow(radarNearer, radarFarther));
        enemies.AddChild(CockpitNote("Behavior menu seeds: patrol, chase, defend, horde/flock, ground-only, flying, shooter, collision hazard, escort blocker. Radar is invisible during play: smarter enemies simply notice the player from farther away."));
        return panel;
    }

    private CardShelf CreateCardShelf(string title, IEnumerable<CardDefinition> definitions, Action<CardDefinition> activate)
    {
        CardShelf shelf = new(title, definitions);
        shelf.Activated += activate;
        shelf.Forked += fork =>
        {
            MarkSessionDirty($"Forked card {fork.Title}");
            _inspectorText.Text = $"{fork.Title} created as a project-local card. It still uses the source definition until its bindings are edited in the Builder.";
        };
        return shelf;
    }

    private static CardDefinition Card(
        string kind,
        string id,
        string title,
        string subtitle,
        string details,
        string category,
        string provenance,
        string license,
        string exportStatus,
        string action,
        params string[] tags)
    {
        return new CardDefinition(kind, id, title, subtitle, details, category, provenance, license, exportStatus, tags, PrimaryAction: action);
    }

    private static CardDefinition[] PlayerCardDefinitions() =>
    [
        Card("player-character", "stickman-v0.2", "Stickman 2.0", "Fuller action scout", "Idle, Run, Jump, Melee/Punch, and Death sheets.", "Stick Figures", "OctoPyte Stickman Pack", "Commercial use cleared", "Project-cleared", "Apply", "side-view", "melee", "animated"),
        Card("player-character", "stickman-v0.1", "Classic Stickman", "Original thin scout", "Classic compatibility baseline and live sprite-pad subject.", "Stick Figures", "OctoPyte Stickman Pack", "Commercial use cleared", "Project-cleared", "Apply", "side-view", "minimal", "animated"),
        Card("player-character", "tgc-player", "TGC Player", "Imported platformer body", "Human-scale platformer strip used to test editable animation labels.", "Platformer", "The Game Creator's Pack", "User-owned license", "Project-cleared", "Apply", "side-view", "shooter", "animated"),
        Card("player-character", "8-bit-dungeon-runner", "Dungeon Runner", "8-bit climber / rope scout", "Idle, Run, Fall, Rope, and two-frame Climb animation.", "Platformer", "Jamie Cross dungeon tiles", "CC0", "Hub-safe", "Apply", "climb", "8-bit", "animated"),
        Card("player-character", "knight-player", "Knight", "Melee / shield platformer", "Idle, Run, Jump/Fall, Roll, Attack, Shield, and Death strips.", "Platformer", "Knight asset pack", "License recorded", "Project-cleared", "Apply", "melee", "shield", "animated"),
        Card("player-character", "mattz-cat-free", "Desk Cat", "Ambient companion / laser chaser", "Idle, Walk, Run, Paw/Attack, Hurt, Jump, and pounce-ready Running Jump strips. Built-in playable actor; source art is not exportable as an asset.", "Ambient / Desk Pets", "Mattz Art — Cat 2D Pixel Art", "Game-project use; modification allowed; no redistribution as an asset; no NFT", "Built-in / compiled games; no asset export", "Apply", "ambient", "cat", "pet", "pounce", "laser-chase", "animated"),
        Card("player-character", "battle-fleet-red-ship-01", "Battle Ship Player", "Overhead / space pilot", "Heading-bin ship frames for Combat, space, and Lunar Lander experiments.", "Overhead", "Legacy Collection", "License recorded", "Review on export", "Apply", "space", "vehicle", "heading-frames")
    ];

    private static CardDefinition[] EnemyCardDefinitions() =>
    [
        Card("enemy-character", "tgc-red-runner", "Red Runner", "Fast ground contact", "Patrol/chase blocker with projectile ability off by default.", "Ground Contact", "The Game Creator's Pack", "User-owned license", "Project-cleared", "Place", "grounded", "contact", "fast"),
        Card("enemy-character", "tgc-green-crawler", "Green Crawler", "Low crawling hazard", "Slime/insect-style contact enemy with projectile ability off.", "Ground Contact", "The Game Creator's Pack", "User-owned license", "Project-cleared", "Place", "grounded", "crawl", "contact"),
        Card("enemy-character", "tgc-green-snake", "Green Snake", "Low snake hazard", "Crawling contact enemy and future Snake/Maze candidate.", "Ground Contact", "The Game Creator's Pack", "User-owned license", "Project-cleared", "Place", "grounded", "snake", "contact"),
        Card("enemy-character", "tgc-orange-worker", "Orange Shooter", "Ground shooter / guard", "Ground patrol with projectile ability on by default.", "Ground Shooters", "The Game Creator's Pack", "User-owned license", "Project-cleared", "Place", "grounded", "shooter", "guard"),
        Card("enemy-character", "tgc-blue-guard", "Blue Guard", "Ground guard / defender", "Ground defender with projectile ability and medium radar.", "Ground Shooters", "The Game Creator's Pack", "User-owned license", "Project-cleared", "Place", "grounded", "shooter", "defend"),
        Card("enemy-character", "sunny-dragon-fly", "Sunny Dragon", "Flying shooter", "Cross-family flyer for Side View, Paddle, Ball/Table, and Overhead.", "Flyers / Ships", "Legacy Collection", "License recorded", "Review on export", "Place", "flying", "shooter", "animated"),
        Card("enemy-character", "tgc-shooter-fleet", "Shooter Fleet", "Space / bullet-hell group", "Rough fleet atlas used for overhead and invasion tests.", "Flyers / Ships", "The Game Creator's Pack", "User-owned license", "Project-cleared", "Place", "flying", "space", "shooter"),
        Card("enemy-character", "tgc-shooter-boss", "Shooter Boss", "Large shooter / table target", "Boss hazard usable as a shooter or large Pinball/Brickbat target.", "Bosses", "The Game Creator's Pack", "User-owned license", "Project-cleared", "Place", "boss", "shooter", "large")
    ];

    private static CardDefinition[] ObjectCardDefinitions() =>
    [
        Card("world-object", "coin", "Coin", "Score pickup", "Reusable score pickup placeholder.", "Pickups", "DACK procedural object", "Project-owned", "Hub-safe", "Place", "pickup", "score"),
        Card("world-object", "gem", "Gem", "Rare pickup / resource", "Bonus, key, fuel, spell-word, or rare target placeholder.", "Pickups", "DACK procedural object", "Project-owned", "Hub-safe", "Place", "pickup", "resource"),
        Card("world-object", "barricade", "Barricade", "Solid cover", "Draggable/scalable obstacle and standable side-view surface.", "Solids / Cover", "DACK procedural object", "Project-owned", "Hub-safe", "Place", "solid", "cover"),
        Card("world-object", "dungeon-coin", "Dungeon Coin", "8-bit collection role", "Coin behavior prepared for Dungeon Runner levels.", "Dungeon", "Jamie Cross role mapping", "CC0 reference", "Hub-safe", "Place", "pickup", "8-bit"),
        Card("world-object", "dungeon-jewel", "Dungeon Jewel", "Treasure role", "Gem behavior prepared for Lode Runner-style collection loops.", "Dungeon", "Jamie Cross role mapping", "CC0 reference", "Hub-safe", "Place", "pickup", "treasure"),
        Card("world-object", "dungeon-door", "Dungeon Door", "Visible goal / exit", "Goal marker behavior prepared for dungeon exits.", "Dungeon", "Jamie Cross role mapping", "CC0 reference", "Hub-safe", "Place", "goal", "door"),
        Card("world-object", "dungeon-spike", "Dungeon Spike", "Solid hazard role", "Barricade behavior prepared for a later damage binding.", "Dungeon", "Jamie Cross role mapping", "CC0 reference", "Hub-safe", "Place", "hazard", "solid")
    ];

    private static CardDefinition[] SideViewConstructionCardDefinitions() =>
    [
        Card("world-object", "ladder", "Ladder", "Vertical climb volume", "Drag endpoints to set height; width stays near actor scale.", "Traversal", "DACK procedural object", "Project-owned", "Hub-safe", "Place", "climb", "vertical"),
        Card("world-object", "ramp", "Ramp", "Static angled platform", "Standable paragraph-slant surface for Donkey Kong-style layouts.", "Traversal", "DACK procedural object", "Project-owned", "Hub-safe", "Place", "platform", "angled"),
        Card("world-object", "slide", "Slide", "Downhill acceleration", "Pushes actors toward the lower endpoint.", "Motion", "DACK procedural object", "Project-owned", "Hub-safe", "Place", "downhill", "motion"),
        Card("world-object", "conveyor", "Conveyor", "Powered reversible surface", "Strong directional surface with editable speed and direction.", "Motion", "DACK procedural object", "Project-owned", "Hub-safe", "Place", "powered", "reversible"),
        Card("world-object", "elevator", "Elevator", "Moving platform", "Editable travel range, direction, phase, and speed.", "Motion", "DACK procedural object", "Project-owned", "Hub-safe", "Place", "moving-platform", "range"),
        Card("world-object", "rolling-barrel", "Rolling Barrel", "Gravity-driven rolling hazard", "Rolls under its own momentum, follows slopes, and falls through gaps.", "Hazards", "DACK procedural object", "Project-owned", "Hub-safe", "Place", "gravity", "rolling")
    ];

    private static CardDefinition[] MarkerCardDefinitions() =>
    [
        Card("marker", "start", "Start", "Player spawn marker", "Editor-visible and hidden during play.", "Route", "DACK logic primitive", "Project-owned", "Hub-safe", "Place", "spawn", "editor-only"),
        Card("marker", "checkpoint", "Checkpoint", "Mid-route marker", "Visible midpoint/checkpoint role with future respawn binding.", "Route", "DACK logic primitive", "Project-owned", "Hub-safe", "Place", "checkpoint", "visible"),
        Card("marker", "goal", "Goal", "Level objective", "Visible endpoint used by the current completion rule.", "Route", "DACK logic primitive", "Project-owned", "Hub-safe", "Place", "goal", "objective"),
        Card("marker", "hidden-switch", "Hidden Switch", "Invisible trigger", "Visible in Build and hidden from the player.", "Logic", "DACK logic primitive", "Project-owned", "Hub-safe", "Place", "trigger", "editor-only"),
        Card("marker", "enemy-spawn", "Enemy Spawn", "Configurable spawn flag", "Future binding includes enemy card, interval, burst, count, speed, and behavior.", "Logic", "DACK logic primitive", "Project-owned", "Hub-safe", "Place", "spawn", "enemy", "editor-only")
    ];

    private static CardDefinition[] PinballConstructionCardDefinitions() =>
    [
        Card("world-object", "pinball-plunger", "Plunger", "Ball launch lane", "Endpoints define lane and launch direction.", "Player", "DACK pinball primitive", "Project-owned", "Hub-safe", "Place", "launch", "pinball"),
        Card("world-object", "pinball-flipper", "Flipper", "Pivoting bat", "Endpoints define pivot, length, and resting angle.", "Table Parts", "DACK pinball primitive", "Project-owned", "Hub-safe", "Place", "flipper", "physics"),
        Card("world-object", "pinball-bumper", "Bumper", "Pop bumper", "Circular impulse/scoring part scaled from its endpoints.", "Table Parts", "DACK pinball primitive", "Project-owned", "Hub-safe", "Place", "bumper", "score"),
        Card("world-object", "pinball-drain", "Drain", "Ball loss region", "Endpoints define drain/outlane width.", "Table Parts", "DACK pinball primitive", "Project-owned", "Hub-safe", "Place", "drain", "loss"),
        Card("marker", "pinball-rollover", "Rollover", "Scoring insert", "Small lit scoring/logic strip.", "Logic", "DACK pinball primitive", "Project-owned", "Hub-safe", "Place", "switch", "score"),
        Card("marker", "pinball-gate", "Gate", "One-way table gate", "Endpoint direction indicates allowed travel.", "Logic", "DACK pinball primitive", "Project-owned", "Hub-safe", "Place", "gate", "one-way")
    ];

    private static CardDefinition[] ProjectileCardDefinitions() =>
    [
        Card("projectile", "player-basic-shot", "Player Basic Shot", "Reusable straight projectile", "Enables the player weapon and current Run Shoot / Jump Shoot hooks.", "Projectiles", "DACK runtime primitive", "Project-owned", "Hub-safe", "Apply", "player", "straight", "text-damage"),
        Card("projectile", "enemy-fireball", "Enemy Fireball", "Aimed enemy projectile", "Binds projectile ability to the selected enemy; global Enemy Shots must also be enabled.", "Projectiles", "DACK runtime + cleared explosion strip", "License recorded", "Project-cleared", "Apply", "enemy", "aimed", "explosive"),
        Card("effect", "explosion-pack-b", "Explosion B", "Projectile impact / blast", "Projectile frame plus impact/explosion frames and optional letter shrapnel.", "Effects", "Itch explosion pack", "User-cleared license", "Project-cleared", "Apply", "explosion", "impact", "letter-shrapnel"),
        Card("effect", "psychedelic-word-burst", "Word Burst", "Procedural literary FX", "Solid-color word/letter burst with rotation, vector/spline motion, and fading.", "Effects", "DACK procedural effect", "Project-owned", "Hub-safe", "Apply", "word", "procedural", "psychedelic")
    ];

    private void ActivateEnemyCard(string cardId, Vector2? dropPosition)
    {
        (string name, SpriteAnimationSet? animation, bool shoots, string role) = cardId switch
        {
            "tgc-red-runner" => ("Red Runner", SpriteAnimationSet.TryLoadTgcRedRunner(), false, "fast ground contact / patrol"),
            "tgc-green-crawler" => ("Green Crawler", SpriteAnimationSet.TryLoadTgcGreenCrawler(), false, "low crawling contact hazard"),
            "tgc-green-snake" => ("Green Snake", SpriteAnimationSet.TryLoadTgcGreenSnake(), false, "snake / crawling contact hazard"),
            "tgc-orange-worker" => ("Orange Shooter", SpriteAnimationSet.TryLoadTgcOrangeWorker(), true, "ground shooter / guard"),
            "tgc-blue-guard" => ("Blue Guard", SpriteAnimationSet.TryLoadTgcBlueGuard(), true, "defender / ground shooter"),
            "sunny-dragon-fly" => ("Sunny Dragon", SpriteAnimationSet.TryLoadSunnyDragon(), true, "flying shooter"),
            "tgc-shooter-fleet" => ("Shooter Fleet", SpriteAnimationSet.TryLoadTgcShooterFleet(), true, "space / bullet-hell shooter"),
            "tgc-shooter-boss" => ("Shooter Boss", SpriteAnimationSet.TryLoadTgcShooterBoss(), true, "large shooter / boss"),
            _ => ("", null, false, "")
        };

        if (string.IsNullOrWhiteSpace(name))
        {
            _inspectorText.Text = $"Unknown enemy card: {cardId}";
            return;
        }

        AddEnemyCharacter(
            name,
            animation,
            $"{name} placed from its reusable Enemy Card.",
            $"Starter role: {role}. Repeated Apply, Duplicate, or drag/drop creates another independent instance.",
            shoots,
            cardId,
            dropPosition
        );
        if (_selectedActor is not null && !_selectedActor.IsPlayable)
        {
            _selectedActor.AiMode = cardId switch
            {
                "tgc-red-runner" or "tgc-green-crawler" or "tgc-green-snake" => ActorAiMode.Patrol,
                "tgc-blue-guard" => ActorAiMode.Defend,
                "sunny-dragon-fly" or "tgc-shooter-fleet" => ActorAiMode.Flying,
                "tgc-shooter-boss" => ActorAiMode.Stationary,
                _ => ActorAiMode.TrackPlayer
            };
            _selectedActor.ProjectileCardId = shoots ? "enemy-fireball" : "";
            _selectedActor.EffectCardId = shoots ? "explosion-pack-b" : "";
            RefreshActorInspector();
        }
        MarkSessionDirty($"Placed enemy card {name}");
    }

    private void ActivateProjectileCard(string cardId)
    {
        switch (cardId)
        {
            case "player-basic-shot":
                _gunEnabled = true;
                if (_selectedActor is not null)
                    _selectedActor.ProjectileCardId = cardId;
                ClearPlayerShots();
                _inspectorText.Text = "Player Basic Shot applied. The player weapon and Run Shoot / Jump Shoot hooks are enabled.";
                break;
            case "enemy-fireball":
                if (_selectedActor is null || _selectedActor.IsPlayable)
                {
                    _inspectorText.Text = "Select an enemy before applying the Enemy Fireball card.";
                    return;
                }
                _selectedActor.CanFireProjectiles = true;
                _selectedActor.ProjectileCardId = cardId;
                _enemyProjectilesEnabled = true;
                _inspectorText.Text = $"Enemy Fireball applied to {_selectedActor.ActorName}. Global enemy shots are enabled.";
                break;
            case "explosion-pack-b":
                _explosionsDamageText = true;
                if (_selectedActor is not null)
                    _selectedActor.EffectCardId = cardId;
                _inspectorText.Text = "Explosion B applied as the current impact profile. Blast-letter shrapnel is enabled.";
                break;
            case "psychedelic-word-burst":
                if (_selectedActor is not null)
                    _selectedActor.EffectCardId = cardId;
                _inspectorText.Text = "Procedural Word Burst selected for the current effects vocabulary.";
                break;
            default:
                _inspectorText.Text = $"Unknown projectile/effect card: {cardId}";
                return;
        }

        MarkSessionDirty($"Applied projectile/effect card {cardId}");
        RefreshCharacterWorkbenchStatus();
        RefreshActorInspector();
    }

    private void ActivateWorldObjectCard(string cardId, Vector2? dropPosition)
    {
        WorldObjectKind? kind = cardId switch
        {
            "ladder" => WorldObjectKind.Ladder,
            "ramp" => WorldObjectKind.Ramp,
            "slide" => WorldObjectKind.Slide,
            "conveyor" => WorldObjectKind.Conveyor,
            "elevator" => WorldObjectKind.Elevator,
            "rolling-barrel" => WorldObjectKind.RollingBarrel,
            "start" => WorldObjectKind.StartPoint,
            "checkpoint" => WorldObjectKind.Checkpoint,
            "goal" => WorldObjectKind.GoalPoint,
            "hidden-switch" => WorldObjectKind.HiddenSwitch,
            "enemy-spawn" => WorldObjectKind.EnemySpawnPoint,
            "pinball-flipper" => WorldObjectKind.PinballFlipper,
            "pinball-bumper" => WorldObjectKind.PinballBumper,
            "pinball-plunger" => WorldObjectKind.PinballPlunger,
            "pinball-drain" => WorldObjectKind.PinballDrain,
            "pinball-rollover" => WorldObjectKind.PinballRollover,
            "pinball-gate" => WorldObjectKind.PinballGate,
            "coin" or "dungeon-coin" => WorldObjectKind.Coin,
            "gem" or "dungeon-jewel" => WorldObjectKind.Gem,
            "dungeon-door" => WorldObjectKind.GoalPoint,
            "barricade" or "dungeon-spike" => WorldObjectKind.Barricade,
            _ => null
        };

        if (!kind.HasValue)
        {
            _inspectorText.Text = $"Unknown world/logic card: {cardId}";
            return;
        }

        _playfield.AddPlacedObject(kind.Value, dropPosition);
        MarkSessionDirty($"Placed {cardId} card");
        SyncEditorModeToScene();
        _inspectorText.Text = $"{cardId} placed as an independent instance. Duplicate or drag the card again to place another.";
    }

    private Control BuildProjectilesPanel()
    {
        PanelContainer panel = CockpitPanel(260);
        VBoxContainer projectiles = PanelVBox(panel);
        projectiles.AddChild(CockpitHeading("PROJECTILES"));
        projectiles.AddChild(CockpitNote("Shared projectile and explosion rules for players, enemies, Brickbat-like modes, pinball toys, and future overhead/space games."));
        CardShelf projectileShelf = CreateCardShelf("Projectile / Effect Cards", ProjectileCardDefinitions(), definition => ActivateProjectileCard(definition.EffectiveId));
        projectiles.AddChild(projectileShelf);

        projectiles.AddChild(CockpitHeading("GLOBAL RULES"));
        Button playerGun = Button(_gunEnabled ? "Player Gun: On" : "Player Gun: Off");
        playerGun.Pressed += () =>
        {
            _gunEnabled = !_gunEnabled;
            playerGun.Text = _gunEnabled ? "Player Gun: On" : "Player Gun: Off";
            ClearPlayerShots();
            _inspectorText.Text = _gunEnabled
                ? "Player gun enabled. Characters can use Run Shoot / Jump Shoot labels and fire projectiles."
                : "Player gun disabled. This character/game now leans Mario/climber/digger instead of Contra.";
        };

        Button enemyShots = Button(_enemyProjectilesEnabled ? "Enemy Shots: On" : "Enemy Shots: Off");
        enemyShots.Pressed += () =>
        {
            _enemyProjectilesEnabled = !_enemyProjectilesEnabled;
            enemyShots.Text = _enemyProjectilesEnabled ? "Enemy Shots: On" : "Enemy Shots: Off";
            ClearEnemyShots();
            _inspectorText.Text = _enemyProjectilesEnabled
                ? "Enemy projectile system enabled. Individual enemies still need projectile ability."
                : "Enemy projectile system disabled. Contact danger can remain, but enemies will not fire.";
        };

        projectiles.AddChild(ButtonRow(playerGun, enemyShots));

        Button shotPower = Button(PlayerShotPowerButtonText());
        shotPower.Pressed += () =>
        {
            _playerShotPower = _playerShotPower >= 4 ? 1 : _playerShotPower + 1;
            shotPower.Text = PlayerShotPowerButtonText();
            _inspectorText.Text = $"Player gun power set to {_playerShotPower}x. Enemy toughness is reduced by that amount per hit.";
        };

        Button enemyDamage = Button(EnemyShotDamageButtonText());
        enemyDamage.Pressed += () =>
        {
            _enemyShotDamage = _enemyShotDamage >= 3 ? 1 : _enemyShotDamage + 1;
            enemyDamage.Text = EnemyShotDamageButtonText();
            _inspectorText.Text = $"Enemy shot damage set to {_enemyShotDamage}. Heart games can tune this separately from instant-death games.";
        };

        projectiles.AddChild(ButtonRow(shotPower, enemyDamage));

        Button enemyRange = Button(EnemyRangeButtonText());
        enemyRange.Pressed += () =>
        {
            _enemyShotRangeUnits = _enemyShotRangeUnits < 28f ? 34f : _enemyShotRangeUnits < 45f ? 55f : 18f;
            enemyRange.Text = EnemyRangeButtonText();
            ClearEnemyShots();
            _inspectorText.Text = $"Enemy shot range set to {_enemyShotRangeUnits:0} text units.";
        };

        Button blastText = Button(_explosionsDamageText ? "Blast Letters: On" : "Blast Letters: Off");
        blastText.Pressed += () =>
        {
            _explosionsDamageText = !_explosionsDamageText;
            blastText.Text = _explosionsDamageText ? "Blast Letters: On" : "Blast Letters: Off";
            _inspectorText.Text = _explosionsDamageText
                ? "Explosion blast radius can throw/remove letters in the cloned playfield."
                : "Explosion visuals stay cosmetic; text is not damaged by blast radius.";
        };

        projectiles.AddChild(ButtonRow(enemyRange, blastText));

        Button clearShots = Button("Clear All Shots");
        clearShots.Pressed += () =>
        {
            ClearPlayerShots();
            ClearEnemyShots();
            _impactEffects.Clear();
            PushImpactEffectsToPlayfield();
            _inspectorText.Text = "All active player shots, enemy shots, and explosion visuals cleared.";
        };
        projectiles.AddChild(clearShots);
        projectiles.AddChild(CockpitNote("Next workbench step: assign projectile sprite, impact frame, explosion strip, fire sound, hit sound, speed, range, damage, blast radius, and text rules per actor."));
        return panel;
    }

    private Control BuildObjectsPanel()
    {
        PanelContainer panel = CockpitPanel(260);
        VBoxContainer objects = PanelVBox(panel);
        objects.AddChild(CockpitHeading("OBJECTS"));
        objects.AddChild(CockpitNote("Level furniture and pickups: gems, coins, barricades, keys, doors, office junk, bonus icons, and future text-bound rewards."));

        CardShelf objectShelf = CreateCardShelf("Object Cards", ObjectCardDefinitions(), definition => ActivateWorldObjectCard(definition.EffectiveId, null));
        objects.AddChild(objectShelf);

        objects.AddChild(CockpitHeading("FUTURE OBJECT SET"));
        objects.AddChild(CockpitNote(
            "- keys / locks / doors\n"
            + "- health, ammo, shield, fuel\n"
            + "- office items: staple, paperclip, pushpin, folder, coffee, sticky note\n"
            + "- text-bound pickups: collect this word, protect that word\n"
            + "- visible / invisible triggers using the same object model"
        ));
        return panel;
    }

    private Control BuildPlayerPanel()
    {
        PanelContainer panel = CockpitPanel(340);
        VBoxContainer player = PanelVBox(panel);
        player.AddChild(CockpitHeading("PLAYER"));
        player.AddChild(CockpitNote("Choose the protagonist as a card. Press Use to apply it, or drag a card onto the playfield to apply and place it."));

        _characterPreview = new CharacterPreviewPanel();
        player.AddChild(_characterPreview);

        _characterWorkbenchStatus = CockpitNote("No actor selected yet.");
        player.AddChild(_characterWorkbenchStatus);

        CardShelf playerShelf = CreateCardShelf("Player Cards", PlayerCardDefinitions(), definition => ActivatePlayerCharacterCard(definition.EffectiveId, null));
        player.AddChild(playerShelf);

        player.AddChild(CockpitHeading("PLAYER TOOLS"));
        Button selectPlayer = Button("Select Player");
        selectPlayer.Pressed += () => SelectActor(_player);

        Button openSpritePad = Button("Open Sprite / Anim Editor");
        openSpritePad.Pressed += () =>
        {
            SelectActor(_player);
            if (!_sidebar.Visible)
                ToggleSpritePanel();
            _inspectorText.Text = "Player sprite/animation editor opened. Player remains its own top-level card tab; frame editing stays in the detailed sprite page.";
        };
        player.AddChild(ButtonRow(selectPlayer, openSpritePad));

        Button playerGun = Button(_gunEnabled ? "Gun: On" : "Gun: Off");
        playerGun.Pressed += () =>
        {
            _gunEnabled = !_gunEnabled;
            playerGun.Text = _gunEnabled ? "Gun: On" : "Gun: Off";
            ClearPlayerShots();
            RefreshMotionText();
            RefreshCharacterWorkbenchStatus();
            _inspectorText.Text = _gunEnabled
                ? "Player gun enabled. This is the Contra-ish branch of the player card."
                : "Player gun disabled. This is the Mario/Pitfall-ish branch of the player card.";
        };

        Button testPunch = Button("Test Melee");
        testPunch.Pressed += TriggerPunchPreview;

        Button halfSize = Button("Player 1/2x");
        halfSize.Pressed += () =>
        {
            SelectActor(_player);
            SetActorSizeMultiplier(0.5f);
        };
        Button normalSize = Button("Player 1x");
        normalSize.Pressed += () =>
        {
            SelectActor(_player);
            SetActorSizeMultiplier(1f);
        };
        Button doubleSize = Button("Player 2x");
        doubleSize.Pressed += () =>
        {
            SelectActor(_player);
            SetActorSizeMultiplier(2f);
        };
        player.AddChild(ButtonRow(playerGun, testPunch));
        player.AddChild(ButtonRow(halfSize, normalSize, doubleSize));

        player.AddChild(CockpitHeading("NEXT CARD SLOTS"));
        player.AddChild(CockpitNote(
            "- movement card: platformer, climber, overhead, thrust, lunar lander\n"
            + "- weapon/tool card: none, gun, melee/sword, dig, climb, harvest, shield\n"
            + "- text-rule card: stand, crawl, destroy, harvest, ignore\n"
            + "- sound/effect card: jump, fire, hurt, death, power-up"
        ));
        return panel;
    }

    private Control BuildCharacterWorkbenchPanel()
    {
        PanelContainer panel = CockpitPanel(340);
        VBoxContainer workbench = PanelVBox(panel);
        workbench.AddChild(CockpitHeading("BUILDER"));
        workbench.AddChild(CockpitNote("Composition workbench: wire the selected actor/object into projectiles, effects, AI, sounds, text rules, and future spawn/level cards. Player selection now has its own top-level tab."));

        workbench.AddChild(CockpitHeading("SELECTED ACTOR"));
        Button openSpritePad = Button("Open Sprite / Anim Editor");
        openSpritePad.Pressed += () =>
        {
            if (!_sidebar.Visible)
                ToggleSpritePanel();
            _inspectorText.Text = "Sprite/animation editor opened. This remains the detailed frame-label editor while the Workbench becomes the higher-level wiring surface.";
        };

        Button selectPlayer = Button("Select Player");
        selectPlayer.Pressed += () => SelectActor(_player);
        workbench.AddChild(ButtonRow(selectPlayer, openSpritePad));

        workbench.AddChild(CockpitHeading("SLOTS / SHELVES"));
        workbench.AddChild(CharacterSlotShelf(
            "Projectile",
            "Current: " + (_selectedActor is not null && !_selectedActor.IsPlayable && _selectedActor.CanFireProjectiles ? "Enemy fireball" : _gunEnabled ? "Player shot" : "None"),
            "Assign projectile art, speed, range, damage, muzzle point, fire sound, and text rules."
        ));
        workbench.AddChild(CharacterSlotShelf(
            "Explosion",
            "Current: Fireball impact profile",
            "Assign explosion strip, blast radius, letter shrapnel, impact sound, and screen/effects response."
        ));
        workbench.AddChild(CharacterSlotShelf(
            "AI / Behavior",
            "Current: " + (_selectedActor is not null && !_selectedActor.IsPlayable ? "Role default" : "Player input"),
            "Assign patrol, chase, defend, contact, shooter, flyer, tank, horde/flock, or boss logic."
        ));
        workbench.AddChild(CharacterSlotShelf(
            "Sounds",
            "Current: starter sound deck",
            "Assign jump, land, fire, hurt, defeat, pickup, alert, and ambient/idle sounds.",
            "Sounds"
        ));
        workbench.AddChild(CharacterSlotShelf(
            "Text Rules",
            "Current: game defaults",
            "Assign text-solid, text-crawl, text-destroy, text-harvest, protected-word, and word-target behavior."
        ));

        Button selectedShoots = Button("Toggle Selected Shots");
        selectedShoots.Pressed += ToggleSelectedEnemyProjectileAbility;

        Button reloadAnims = Button("Reload Default Anims");
        reloadAnims.Pressed += ReloadSelectedAnimationDefaults;
        workbench.AddChild(ButtonRow(selectedShoots, reloadAnims));

        Button saveAnims = Button("Save Anim Labels");
        saveAnims.Pressed += SaveTgcClipLabels;
        Button loadAnims = Button("Load Anim Labels");
        loadAnims.Pressed += LoadAnimationClipLabels;
        workbench.AddChild(ButtonRow(saveAnims, loadAnims));

        return panel;
    }

    private void OnPlayfieldCardDropped(Godot.Collections.Dictionary card, Vector2 position)
    {
        string kind = card.ContainsKey("dackCardKind") ? card["dackCardKind"].AsString() : "";
        string cardId = card.ContainsKey("dackCardSourceId")
            ? card["dackCardSourceId"].AsString()
            : card.ContainsKey("dackCardId") ? card["dackCardId"].AsString() : "";
        switch (kind)
        {
            case "player-character":
                ActivatePlayerCharacterCard(cardId, position);
                break;
            case "enemy-character":
                ActivateEnemyCard(cardId, position);
                break;
            case "world-object":
            case "marker":
                ActivateWorldObjectCard(cardId, position);
                break;
            case "projectile":
            case "effect":
                ActivateProjectileCard(cardId);
                break;
        }
    }

    private void ActivatePlayerCharacterCard(string cardId, Vector2? dropPosition)
    {
        switch (cardId)
        {
            case "stickman-v0.2":
                SetPlayerCharacter(
                    "Stickman 2.0",
                    SpriteAnimationSet.TryLoadStickmanV2(),
                    "Stickman 2.0 Player Card applied. Melee/Punch and Death are now available as imported sheets.",
                    "stickman-v0.2"
                );
                LoadStickmanV2EditorDefaults();
                break;
            case "stickman-v0.1":
                SetPlayerCharacter(
                    "Classic Stickman",
                    SpriteAnimationSet.TryLoadStickman(),
                    "Classic Stickman Player Card applied.",
                    "stickman-v0.1"
                );
                LoadStickmanEditorDefaults();
                break;
            case "tgc-player":
                SetPlayerCharacter(
                    "TGC Player",
                    SpriteAnimationSet.TryLoadGameCreatorPlayer(),
                    "TGC Player Card applied.",
                    "tgc-player"
                );
                LoadTgcEditorDefaults();
                break;
            case "8-bit-dungeon-runner":
                SetPlayerCharacter(
                    "Dungeon Runner",
                    SpriteAnimationSet.TryLoadDungeonRunner(),
                    "Dungeon Runner Player Card applied. This is our first climb-native 8-bit player: ideal for ladders, ropes, gutters, and Lode Runner-style text dungeons.",
                    "8-bit-dungeon-runner"
                );
                LoadDungeonRunnerEditorDefaults();
                break;
            case "knight-player":
                SetPlayerCharacter(
                    "Knight",
                    SpriteAnimationSet.TryLoadKnight(),
                    "Knight Player Card applied. Melee, roll/crawl, shield, jump/fall, and death strips are available in the animation editor.",
                    "knight-player"
                );
                LoadKnightEditorDefaults();
                break;
            case "mattz-cat-free":
                SetPlayerCharacter(
                    "Desk Cat",
                    SpriteAnimationSet.TryLoadMattzCat(),
                    "Mattz Art Desk Cat applied. The installed actor supports idle, walk/run, jump, paw/attack, hurt, and a pounce-ready Running Jump sequence. Gameplay settings are editable; bundled source frames and art export remain locked by the asset policy.",
                    "mattz-cat-free"
                );
                LoadMattzCatEditorDefaults();
                break;
            case "battle-fleet-red-ship-01":
                SetPlayerCharacter(
                    "Battle Ship 01",
                    SpriteAnimationSet.TryLoadBattleFleetRedShip01(),
                    "Battle Ship Player Card applied. Its frames are heading bins, not walk frames.",
                    "battle-fleet-red-ship-01"
                );
                break;
            default:
                if (_inspectorText is not null)
                    _inspectorText.Text = $"Unknown player card: {cardId}";
                return;
        }

        // Tiny desk-pet artwork needs a larger integer-friendly presentation
        // than human-sized platformer cards for its face and tail to read.
        _actorSizeMultiplier = cardId == "mattz-cat-free" ? 4f : 2f;
        ApplyActorScale();

        if (dropPosition.HasValue)
            PlacePlayerFromCardDrop(dropPosition.Value);

        MarkSessionDirty($"Player card changed to {_player.ActorName}");
    }

    private void PlacePlayerFromCardDrop(Vector2 playfieldPosition)
    {
        if (_playfield.HasStartMarker())
        {
            _inspectorText.Text += "\n\nCard drop selected this player. Existing Start Point still controls play-mode spawn; remove or move the Start Point to change the spawn.";
            return;
        }

        Rect2 bounds = _playfield.PlayBounds;
        Vector2 desired = playfieldPosition - _player.Size * 0.5f;
        desired = new Vector2(
            Mathf.Clamp(desired.X, bounds.Position.X, Mathf.Max(bounds.Position.X, bounds.End.X - _player.Size.X)),
            Mathf.Clamp(desired.Y, bounds.Position.Y, Mathf.Max(bounds.Position.Y, bounds.End.Y - _player.Size.Y))
        );

        _playerPosition = desired;
        _player.Position = desired;
        _player.HomePosition = desired;
        _player.ManualPlacement = true;
        _player.CanDragPlayableInEditor = _editorMode;
        SelectActor(_player);
        RefreshMotionText();
        _inspectorText.Text += "\n\nDropped onto the playfield: player card is now the active player and has been placed here.";
    }

    private void AddGameTypeSessionBlock(VBoxContainer page, PlaysetMode mode, string enterText)
    {
        page.AddChild(CockpitHeading("SESSION"));

        Button enter = Button(enterText);
        enter.Pressed += () =>
        {
            SetPlaysetMode(mode);
            PlaySound("ui-accept");
            _inspectorText.Text = $"{PlaysetModeLabel(mode)} toolkit selected.";
        };

        page.AddChild(enter);
        Label transportHint = new()
        {
            Text = "Use the shared File / Transport bar above for Open, Save, Snapshot, Reset, Run, Freeze, Stop, and Desktop.",
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        transportHint.AddThemeColorOverride("font_color", new Color("#5D6975"));
        transportHint.AddThemeFontSizeOverride("font_size", 11);
        page.AddChild(transportHint);
    }

    private void ResetCurrentPlayset(PlaysetMode requestedMode)
    {
        SetPlaysetMode(requestedMode);
        if (requestedMode == PlaysetMode.Brickbat)
        {
            _brickbatOverlay.ResetGame();
            _inspectorText.Text = "Brickbat reset. Clone damage returns to the captured/source image for this run.";
        }
        else if (requestedMode == PlaysetMode.Pinball)
        {
            _pinballOverlay.ResetGame();
            _inspectorText.Text = "Pinball reset. Fresh ball served for the current table.";
        }
        else
        {
            SnapPlayerToStart();
            _inspectorText.Text = $"{PlaysetModeLabel(requestedMode)} reset. Start marker/manual spawn is honored.";
        }
    }

    private Control BuildInspectorPanel()
    {
        PanelContainer panel = CockpitPanel(292);
        ScrollContainer scroll = new()
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto
        };
        panel.AddChild(scroll);
        MarginContainer margin = Margins(12, 12, 12, 12);
        scroll.AddChild(margin);
        VBoxContainer inspector = new();
        inspector.AddThemeConstantOverride("separation", 8);
        inspector.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        margin.AddChild(inspector);
        inspector.AddChild(CockpitHeading("INSPECTOR"));
        _inspectorText = CockpitNote(
            "Select or place a toolkit object.\n\n"
            + "First pass supports placement from the shelf. Next pass should add direct handles: drag endpoints, set origin, bind to words, toggle text/graphic/hybrid, and fork shared assets."
        );
        inspector.AddChild(_inspectorText);

        _actorInspectorSection = BuildActorInstanceInspector();
        inspector.AddChild(_actorInspectorSection);

        inspector.AddChild(CockpitHeading("ATTRIBUTES"));
        _attributeText = CockpitNote("Select a placed object to edit speed, direction, thickness, and slope behavior.");
        inspector.AddChild(_attributeText);

        _bindEnemySpawnButton = Button("Bind Selected Enemy");
        _bindEnemySpawnButton.Name = "BindEnemySpawn";
        _bindEnemySpawnButton.Visible = false;
        _bindEnemySpawnButton.Pressed += BindSelectedEnemyToSpawn;
        _clearEnemySpawnButton = Button("Clear Spawn Binding");
        _clearEnemySpawnButton.Name = "ClearEnemySpawnBinding";
        _clearEnemySpawnButton.Visible = false;
        _clearEnemySpawnButton.Pressed += ClearSelectedEnemySpawnBinding;
        inspector.AddChild(ButtonRow(_bindEnemySpawnButton, _clearEnemySpawnButton));

        _speedSlider = AttributeSlider(-180, 180, 0, 1);
        _speedSlider.Name = "SpawnIntervalOrSpeed";
        _speedSlider.ValueChanged += value =>
        {
            if (_updatingAttributeControls)
                return;

            _playfield.SetSelectedSpeed((float)value);
            UpdateAttributeControls(_playfield.GetSelectedWorldObject());
        };
        _speedAttributeLabel = CockpitNote("Speed / force");
        _speedAttributeLabel.Name = "SpeedAttributeLabel";
        inspector.AddChild(_speedAttributeLabel);
        inspector.AddChild(_speedSlider);

        _thicknessSlider = AttributeSlider(0.3, 3.0, 0.8, 0.1);
        _thicknessSlider.Name = "SpawnBurstOrThickness";
        _thicknessSlider.ValueChanged += value =>
        {
            if (_updatingAttributeControls)
                return;

            _playfield.SetSelectedThickness((float)value);
            UpdateAttributeControls(_playfield.GetSelectedWorldObject());
        };
        _thicknessAttributeLabel = CockpitNote("Thickness / collision pad");
        _thicknessAttributeLabel.Name = "ThicknessAttributeLabel";
        inspector.AddChild(_thicknessAttributeLabel);
        inspector.AddChild(_thicknessSlider);

        _rangeSlider = AttributeSlider(0, 80, 5, 0.5);
        _rangeSlider.Name = "SpawnMaxActiveOrRange";
        _rangeSlider.ValueChanged += value =>
        {
            if (_updatingAttributeControls)
                return;

            _playfield.SetSelectedRange((float)value);
            UpdateAttributeControls(_playfield.GetSelectedWorldObject());
        };
        _rangeAttributeLabel = CockpitNote("Range of motion");
        _rangeAttributeLabel.Name = "RangeAttributeLabel";
        inspector.AddChild(_rangeAttributeLabel);
        inspector.AddChild(_rangeSlider);

        _tintPicker = new ColorPickerButton
        {
            Color = new Color("#5CB8A7"),
            CustomMinimumSize = new Vector2(0, 34),
            FocusMode = FocusModeEnum.None,
            Text = "Object Color"
        };
        _tintPicker.ColorChanged += color =>
        {
            if (_updatingAttributeControls)
                return;

            _playfield.SetSelectedTint(color);
            UpdateAttributeControls(_playfield.GetSelectedWorldObject());
        };
        inspector.AddChild(CockpitNote("Color / tint"));
        inspector.AddChild(_tintPicker);

        _customTintCheck = new CheckBox
        {
            Text = "Use custom color",
            FocusMode = FocusModeEnum.None
        };
        _customTintCheck.Toggled += enabled =>
        {
            if (_updatingAttributeControls)
                return;

            if (enabled)
                _playfield.SetSelectedTint(_tintPicker.Color);
            else
                _playfield.ClearSelectedTint();

            UpdateAttributeControls(_playfield.GetSelectedWorldObject());
        };
        inspector.AddChild(_customTintCheck);

        _opacitySlider = AttributeSlider(0, 1, 1, 0.05);
        _opacitySlider.ValueChanged += value =>
        {
            if (_updatingAttributeControls)
                return;

            _playfield.SetSelectedOpacity((float)value);
            UpdateAttributeControls(_playfield.GetSelectedWorldObject());
        };
        inspector.AddChild(CockpitNote("Opacity"));
        inspector.AddChild(_opacitySlider);

        Button clearTint = Button("Default Color");
        clearTint.Pressed += () =>
        {
            _playfield.ClearSelectedTint();
            UpdateAttributeControls(_playfield.GetSelectedWorldObject());
        };
        inspector.AddChild(clearTint);

        Button reverse = Button("Reverse Direction");
        reverse.Pressed += () =>
        {
            _playfield.ReverseSelectedDirection();
            UpdateAttributeControls(_playfield.GetSelectedWorldObject());
        };
        inspector.AddChild(reverse);

        Button rotateLeft = Button("Rotate -15Â°");
        rotateLeft.Pressed += () =>
        {
            _playfield.RotateSelected(-15f);
            UpdateAttributeControls(_playfield.GetSelectedWorldObject());
        };
        Button rotateRight = Button("Rotate +15Â°");
        rotateRight.Pressed += () =>
        {
            _playfield.RotateSelected(15f);
            UpdateAttributeControls(_playfield.GetSelectedWorldObject());
        };
        inspector.AddChild(ButtonRow(rotateLeft, rotateRight));

        Button normalize = Button("Ramp Up / Slide Down");
        normalize.Pressed += () =>
        {
            _playfield.NormalizeSelectedSlope();
            UpdateAttributeControls(_playfield.GetSelectedWorldObject());
        };
        inspector.AddChild(normalize);

        inspector.AddChild(CockpitHeading("WORLD RULES"));
        _gravitySlider = AttributeSlider(0.25, 2.0, _gravityScale, 0.05);
        _gravitySlider.ValueChanged += value =>
        {
            if (_updatingAttributeControls)
                return;

            _gravityScale = (float)value;
            UpdateAttributeControls(_playfield.GetSelectedWorldObject());
        };
        inspector.AddChild(CockpitNote("Player gravity scale"));
        inspector.AddChild(_gravitySlider);

        Button spritePad = Button("Toggle Sprite Pad");
        spritePad.Pressed += ToggleSpritePanel;
        inspector.AddChild(spritePad);

        Button platformer = Button("Platformer Mode");
        platformer.Pressed += () => SetPlaysetMode(PlaysetMode.Platformer);
        inspector.AddChild(platformer);

        Button resetScout = Button("Reset Scout Start");
        resetScout.Pressed += SnapPlayerToStart;
        inspector.AddChild(resetScout);

        inspector.AddChild(CockpitHeading("PINBALL ASSET NOTE"));
        inspector.AddChild(CockpitNote(
            "VerzatileDev pinball source PNGs are huge (~3937Ã—3937 / ~118 MB each). "
            + "Do not shelf-import them raw. Next step is a curated pinball-parts sheet: flipper, ball, bumper, plunger, insert, gate, drain, ramp segment."
        ));
        return panel;
    }

    private Control BuildUnderstandingPanel()
    {
        PanelContainer panel = CockpitPanel(280);
        VBoxContainer understand = PanelVBox(panel);
        understand.AddChild(CockpitHeading("UNDERSTAND"));
        understand.AddChild(CockpitHeading("PLAYFIELD PROFILE"));
        understand.AddChild(CockpitNote("Provisional geometry-only recommendations. OCR may enrich their meaning later but is not required."));
        understand.AddChild(CockpitHeading("SNAPSHOT ANALYSIS"));
        understand.AddChild(CockpitNote(_playfield.AnalysisSummary));
        _playfieldProfileLabel = CockpitNote("Waiting for a captured Snapshot.");
        understand.AddChild(_playfieldProfileLabel);
        _playfieldRecommendationButtons = new VBoxContainer();
        _playfieldRecommendationButtons.AddThemeConstantOverride("separation", 5);
        understand.AddChild(_playfieldRecommendationButtons);
        Button refreshProfile = Button("Refresh Recommendations");
        refreshProfile.Pressed += RefreshPlayfieldProfile;
        understand.AddChild(refreshProfile);
        understand.AddChild(CockpitHeading("REGION OBJECTS"));
        understand.AddChild(CockpitNote("Promote detected clone content into a movable object. The immutable Snapshot remains untouched."));
        Button promoteParagraph = Button("Promote Largest Paragraph");
        promoteParagraph.Pressed += () => PromoteAnalyzedRegion(AnalysisRegionKind.Paragraph, "paragraph");
        Button promoteVisual = Button("Promote Largest Visual Element");
        promoteVisual.Pressed += () => PromoteAnalyzedRegion(AnalysisRegionKind.VisualElement, "visual element");
        understand.AddChild(ButtonRow(promoteParagraph, promoteVisual));
        Button clearRegionObjects = Button("Clear Region Objects");
        clearRegionObjects.Pressed += () =>
        {
            _playfield.ClearTransformableRegions();
            MarkSessionDirty("Cleared transformable region objects");
            _inspectorText.Text = "Transformable region objects cleared. The Snapshot and its Analysis remain unchanged.";
        };
        understand.AddChild(clearRegionObjects);
        understand.AddChild(CockpitHeading("IMPORT REVIEW"));
        understand.AddChild(CockpitNote("Open the full-screen Workshop to choose the playable application region. The native-pixel word map is registered automatically and stays out of the creator's way."));
        Button workshop = Button("Open Snapshot Workshop");
        workshop.Pressed += OpenSnapshotWorkshop;
        understand.AddChild(workshop);
        understand.AddChild(CockpitNote("Quick assessment remains available for detector research; the committed playfield boundary is authoritative for the level."));
        Button nextRegion = Button("Next Candidate");
        nextRegion.Pressed += () =>
        {
            if (!_playfield.SelectNextAssessmentCandidate())
                _inspectorText.Text = "No paragraph or major visual candidates are available for review.";
        };
        Button accurateRegion = Button("Accurate");
        accurateRegion.Pressed += () =>
        {
            if (_playfield.AssessCurrentCandidate(true))
                MarkSessionDirty("Accepted importer region assessment");
        };
        Button rejectRegion = Button("Reject");
        rejectRegion.Pressed += () =>
        {
            if (_playfield.AssessCurrentCandidate(false))
                MarkSessionDirty("Rejected importer region assessment");
        };
        understand.AddChild(ButtonRow(nextRegion, accurateRegion, rejectRegion));
        Button saveAssessment = Button("Save Assessment");
        saveAssessment.Pressed += SaveAnalysisAssessment;
        understand.AddChild(saveAssessment);
        understand.AddChild(CockpitHeading("WORD SENSE"));
        understand.AddChild(CockpitNote(_playfield.Ocr.StatusText));
        understand.AddChild(CockpitHeading("DISPLAY LAYOUT"));
        Button probeDisplays = Button("Probe Monitors");
        probeDisplays.Pressed += ProbeDisplayLayout;
        Button dualDisplay = Button(_dualMonitorLayout ? "Use One Monitor" : "Use Two Monitors");
        dualDisplay.Pressed += () =>
        {
            if (_dualMonitorLayout)
                DisableDualMonitorLayout("Single-monitor layout restored.");
            else
                EnableDualMonitorLayout();
            dualDisplay.Text = _dualMonitorLayout ? "Use One Monitor" : "Use Two Monitors";
        };
        understand.AddChild(ButtonRow(probeDisplays, dualDisplay));
        return panel;
    }

    private void BuildPlaysetToolbar()
    {
        _brickbatOverlay = new BrickbatOverlay
        {
            Playfield = _playfield,
            Visible = false
        };
        _brickbatOverlay.SoundRequested += PlaySound;
        _brickbatOverlay.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _playfield.AddChild(_brickbatOverlay);

        _pinballOverlay = new PinballOverlay
        {
            Playfield = _playfield,
            Visible = false
        };
        _pinballOverlay.SoundRequested += PlaySound;
        _pinballOverlay.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _playfield.AddChild(_pinballOverlay);

        _playsetToolbar = new PanelContainer
        {
            Position = new Vector2(16, 42),
            MouseFilter = MouseFilterEnum.Stop
        };
        _playsetToolbar.AddThemeStyleboxOverride("panel", DackUiTheme.Surface(DackUiTheme.Paper.ToHtml(), "#AEB8C0", 7, 1, 5));
        _playfield.AddChild(_playsetToolbar);

        MarginContainer margin = Margins(8, 8, 8, 8);
        _playsetToolbar.AddChild(margin);
        _playsetToolbarRow = new HBoxContainer();
        _playsetToolbarRow.AddThemeConstantOverride("separation", 6);
        margin.AddChild(_playsetToolbarRow);

        _playsetToolbarToggle = Button("-");
        _playsetToolbarToggle.CustomMinimumSize = new Vector2(34, 32);
        _playsetToolbarToggle.Pressed += TogglePlaysetToolbar;
        _playsetToolbarRow.AddChild(_playsetToolbarToggle);

        Button platformer = Button("Platformer");
        platformer.Pressed += () => SetPlaysetMode(PlaysetMode.Platformer);
        _playsetToolbarRow.AddChild(platformer);

        Button brickbat = Button("Brickbat");
        brickbat.Pressed += () => SetPlaysetMode(PlaysetMode.Brickbat);
        _playsetToolbarRow.AddChild(brickbat);

        Button pinball = Button("Pinball");
        pinball.Pressed += () => SetPlaysetMode(PlaysetMode.Pinball);
        _playsetToolbarRow.AddChild(pinball);

        Button overhead = Button("Overhead");
        overhead.Pressed += () => SetPlaysetMode(PlaysetMode.Overhead);
        _playsetToolbarRow.AddChild(overhead);

        Button reset = Button("Reset");
        reset.Pressed += () =>
        {
            if (_playsetMode == PlaysetMode.Brickbat)
                _brickbatOverlay.ResetGame();
            else if (_playsetMode == PlaysetMode.Pinball)
                _pinballOverlay.ResetGame();
            else
                SnapPlayerToStart();
        };
        _playsetToolbarRow.AddChild(reset);

        Button cockpit = Button("Cockpit");
        cockpit.Pressed += ToggleCockpit;
        _playsetToolbarRow.AddChild(cockpit);

        Button boss = Button("Boss");
        boss.Pressed += ToggleBossMode;
        _playsetToolbarRow.AddChild(boss);
    }

    private void BuildLaunchScreen()
    {
        _launchScreen = new Control
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ZIndex = 200
        };
        _launchScreen.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_launchScreen);

        CenterContainer center = new();
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _launchScreen.AddChild(center);

        VBoxContainer stack = new()
        {
            CustomMinimumSize = new Vector2(360, 0),
            Alignment = BoxContainer.AlignmentMode.Center
        };
        stack.AddThemeConstantOverride("separation", 16);
        center.AddChild(stack);

        _launchLogo = new TextureRect
        {
            Texture = GD.Load<Texture2D>("res://icon.svg"),
            CustomMinimumSize = new Vector2(168, 168),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            Modulate = new Color(1f, 1f, 1f, 0.42f),
            PivotOffset = new Vector2(84, 84),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        stack.AddChild(_launchLogo);

        _launchHint = new Label
        {
            Text = "CTRL+ALT+B  —  SHOW / HIDE DACK",
            HorizontalAlignment = HorizontalAlignment.Center,
            CustomMinimumSize = new Vector2(360, 30),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        _launchHint.AddThemeColorOverride("font_color", new Color(0.95f, 0.96f, 0.98f, 0.72f));
        _launchHint.AddThemeFontSizeOverride("font_size", 15);
        stack.AddChild(_launchHint);

        _playsetToolbar.Visible = false;
        _platformerHud.Visible = false;
    }

    private void UpdateLaunchScreen(float delta)
    {
        if (!_launchScreenActive || _launchScreen is null || !_launchScreen.Visible)
            return;

        _launchScreenClock += delta;
        float breathe = Mathf.Sin((float)_launchScreenClock * 1.35f) * 0.018f;
        _launchLogo.Scale = Vector2.One * (1f + breathe);
        _launchLogo.Rotation = Mathf.Sin((float)_launchScreenClock * 0.72f) * 0.012f;
        float alpha = 0.38f + Mathf.Sin((float)_launchScreenClock * 1.1f) * 0.05f;
        _launchLogo.Modulate = new Color(1f, 1f, 1f, alpha);
    }

    private void DismissLaunchScreen()
    {
        if (!_launchScreenActive)
            return;

        _launchScreenActive = false;
        if (_desktopParked)
        {
            _desktopParked = false;
            if (_workspace is not null)
                _workspace.Visible = true;
        }
        if (_launchScreen is not null)
            _launchScreen.Visible = false;
        if (_playsetToolbar is not null)
            _playsetToolbar.Visible = _editorMode;
        RefreshPlatformerHud();
        UpdateCursorMode();
    }

    private void BuildBossOverlay()
    {
        PackedScene bossScene = GD.Load<PackedScene>("res://BossOverlay.tscn");
        _bossOverlay = bossScene.Instantiate<BossOverlayView>();
        AddChild(_bossOverlay);
    }

    private void CreateActors()
    {
        _enemyPlacementRandom.Randomize();
        _initialModel = EditableSpriteModel.CreateInitial(out bool loadedThirdPartyAsset);

        for (int i = 0; i < 8; i++)
        {
            ActorView actor = new()
            {
                ActorName = $"Scout {i + 1}",
                Model = _initialModel
            };
            actor.SelectionRequested += SelectActor;
            actor.InspectionRequested += InspectActor;
            actor.PlacementChanged += changed => MarkSessionDirty($"{changed.ActorName} moved");
            _actors.Add(actor);
            _playfield.AddChild(actor);

            if (i > 0)
                actor.Visible = false;
        }

        _brickbatOverlay.Actors = _actors;

        _combatFxOverlay = new CombatFxOverlay
        {
            MouseFilter = MouseFilterEnum.Ignore
        };
        _combatFxOverlay.SetAnchorsPreset(LayoutPreset.FullRect);
        _playfield.AddChild(_combatFxOverlay);

        _player = _actors[0];
        _player.ActorName = "Stickman 2.0";
        _player.AnimationSourceId = "stickman-v0.2";
        _player.IsPlayable = true;
        _player.AnimationSet = SpriteAnimationSet.TryLoadStickmanV2() ?? SpriteAnimationSet.TryLoadStickman();
        ApplyActorScale();
        SetPlatformerMode(PlatformerMode.Horizontal);

        _toolLabel.Text = loadedThirdPartyAsset
            ? "OctoPyte CC BY 4.0 figure loaded"
            : "Procedural project figure loaded  â€¢  export-safe";
    }

    private void SelectActor(ActorView actor)
    {
        if (_actorInspectorSection is not null)
            _actorInspectorSection.Visible = true;
        _session.Selection.Select(new SelectionRef(SelectionKind.Actor, actor.EntityId, actor.ActorName));
        // Temporary adapter while visual surfaces resolve SelectionRef directly.
        _selectedActor = actor;
        foreach (ActorView candidate in _actors)
            candidate.Selected = candidate == actor;

        BindSpritePadToActor(actor);
        LoadAnimationEditorForActor(actor);
        RefreshBindingText();
        if (_characterPreview is not null)
            _characterPreview.Actor = actor;
        if (_spriteEditorPreview is not null)
            _spriteEditorPreview.Actor = actor;
        RefreshCharacterWorkbenchStatus();
        RefreshActorInspector();
        RefreshActorOutliner();
        UpdateAttributeControls(_playfield.GetSelectedWorldObject());
    }

    private void InspectActor(ActorView actor)
    {
        SelectActor(actor);
        if (IsDeskCat(actor))
        {
            ShowCatBehaviorPopup(actor, GetViewport().GetMousePosition());
            return;
        }
        ShowFloatingInspector($"{(actor.IsPlayable ? "Player" : "Enemy")} Card: {actor.ActorName}", GetViewport().GetMousePosition(), actorContext: true);
    }

    private static bool IsDeskCat(ActorView actor)
        => actor.AnimationSourceId.Equals("mattz-cat-free", StringComparison.OrdinalIgnoreCase);

    private void BuildCatBehaviorPopup()
    {
        _catBehaviorPopup = new PopupPanel
        {
            Size = new Vector2I(360, 585),
            TransparentBg = true,
            Unresizable = true
        };
        _catBehaviorPopup.AddThemeStyleboxOverride("panel", DackUiTheme.Surface("#F6C9A8", "#8C5A50", 12, 2, 8));
        AddChild(_catBehaviorPopup);

        MarginContainer margin = Margins(14, 12, 14, 14);
        _catBehaviorPopup.AddChild(margin);
        VBoxContainer root = new();
        root.AddThemeConstantOverride("separation", 8);
        margin.AddChild(root);

        HBoxContainer header = new();
        header.AddThemeConstantOverride("separation", 10);
        root.AddChild(header);
        Texture2D? atlas = GD.Load<Texture2D>("res://assets/third_party/toffeecraft-cat-ui/cat-ui-free.png");
        if (atlas is not null)
        {
            AtlasTexture face = new() { Atlas = atlas, Region = new Rect2(0, 32, 32, 32) };
            TextureRect icon = new()
            {
                Texture = face,
                CustomMinimumSize = new Vector2(48, 48),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest
            };
            header.AddChild(icon);
        }

        VBoxContainer heading = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        header.AddChild(heading);
        _catBehaviorName = new Label { Text = "DESK CAT", ThemeTypeVariation = "DackChromeHeading" };
        _catBehaviorName.AddThemeColorOverride("font_color", new Color("#533B3A"));
        _catBehaviorName.AddThemeFontSizeOverride("font_size", 18);
        heading.AddChild(_catBehaviorName);
        Label hint = new() { Text = "RIGHT-CLICK BEHAVIOR CARD", ThemeTypeVariation = "DackMutedLabel" };
        hint.AddThemeColorOverride("font_color", new Color("#765B56"));
        heading.AddChild(hint);

        root.AddChild(CatMenuLabel("Pointer behavior"));
        _catTargetPicker = new OptionButton { CustomMinimumSize = new Vector2(0, 36), FocusMode = FocusModeEnum.None };
        _catTargetPicker.AddItem("Observe", (int)AmbientTargetMode.Observe);
        _catTargetPicker.AddItem("Watch Pointer", (int)AmbientTargetMode.WatchPointer);
        _catTargetPicker.AddItem("Chase Pointer", (int)AmbientTargetMode.ChasePointer);
        _catTargetPicker.AddItem("Laser: Pointer Offset", (int)AmbientTargetMode.LaserPointer);
        _catTargetPicker.AddItem("Laser: Autonomous", (int)AmbientTargetMode.AutonomousLaser);
        _catTargetPicker.ItemSelected += index =>
        {
            if (_updatingCatBehavior || _selectedActor is null || !IsDeskCat(_selectedActor))
                return;
            _selectedActor.AmbientTarget = (AmbientTargetMode)_catTargetPicker.GetItemId((int)index);
            MarkSessionDirty($"{_selectedActor.ActorName} pointer behavior changed");
        };
        root.AddChild(_catTargetPicker);

        _catLaserDistance = new SpinBox
        {
            MinValue = 20,
            MaxValue = 600,
            Step = 10,
            Value = 140,
            Suffix = " px",
            CustomMinimumSize = new Vector2(105, 34)
        };
        _catLaserAngle = new SpinBox
        {
            MinValue = -180,
            MaxValue = 180,
            Step = 5,
            Value = -25,
            Suffix = "°",
            CustomMinimumSize = new Vector2(105, 34)
        };
        _catLaserDistance.ValueChanged += value => SetCatLaserValue("laser offset distance", actor => actor.LaserOffsetDistance = (float)value);
        _catLaserAngle.ValueChanged += value => SetCatLaserValue("laser offset direction", actor => actor.LaserOffsetAngleDegrees = (float)value);
        HBoxContainer laserControls = new();
        laserControls.AddThemeConstantOverride("separation", 8);
        laserControls.AddChild(CatMenuLabel("Offset"));
        laserControls.AddChild(_catLaserDistance);
        laserControls.AddChild(CatMenuLabel("Angle"));
        laserControls.AddChild(_catLaserAngle);
        root.AddChild(laserControls);

        _catBashTextCheck = CatMenuCheck("Bash letters and words");
        _catTextAwareCheck = CatMenuCheck("Use frozen text surfaces");
        _catWanderCheck = CatMenuCheck("Wander when idle");
        _catNapCheck = CatMenuCheck("Nap when idle");
        _catBashTextCheck.Toggled += enabled => SetCatBehaviorFlag("bash text", actor => actor.BashText = enabled);
        _catTextAwareCheck.Toggled += enabled => SetCatBehaviorFlag("text-aware locomotion", actor => actor.TextAware = enabled);
        _catWanderCheck.Toggled += enabled => SetCatBehaviorFlag("idle wandering", actor => actor.WanderWhenIdle = enabled);
        _catNapCheck.Toggled += enabled => SetCatBehaviorFlag("idle naps", actor => actor.NapWhenIdle = enabled);
        root.AddChild(_catBashTextCheck);
        root.AddChild(_catTextAwareCheck);
        root.AddChild(_catWanderCheck);
        root.AddChild(_catNapCheck);

        Label note = new()
        {
            Text = "These choices are stored on this cat instance. Offset angle uses screen direction: 0° right, 90° down. Text-aware jumping and climbing will bind to the frozen desktop semantic map.",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            ThemeTypeVariation = "DackMutedLabel"
        };
        note.AddThemeColorOverride("font_color", new Color("#765B56"));
        root.AddChild(note);

        Button pounce = Button("Preview Pounce!");
        pounce.Pressed += PreviewSelectedCatPounce;
        Button fullCard = Button("Open Full Card");
        fullCard.Pressed += () =>
        {
            _catBehaviorPopup.Hide();
            ShowFloatingInspector($"{(_selectedActor.IsPlayable ? "Player" : "Actor")} Card: {_selectedActor.ActorName}", GetViewport().GetMousePosition(), actorContext: true);
        };
        root.AddChild(ButtonRow(pounce, fullCard));
    }

    private static Label CatMenuLabel(string text)
    {
        Label label = new() { Text = text, ThemeTypeVariation = "DackMutedLabel" };
        label.AddThemeColorOverride("font_color", new Color("#765B56"));
        return label;
    }

    private static CheckBox CatMenuCheck(string text)
    {
        CheckBox check = new() { Text = text, FocusMode = FocusModeEnum.None };
        check.AddThemeColorOverride("font_color", new Color("#533B3A"));
        check.AddThemeColorOverride("font_hover_color", new Color("#2F2323"));
        return check;
    }

    private void ShowCatBehaviorPopup(ActorView actor, Vector2 requestedPosition)
    {
        if (!_editorMode && !_overlayInteractionMode)
            return;
        _updatingCatBehavior = true;
        _catBehaviorName.Text = actor.ActorName.ToUpperInvariant();
        _catTargetPicker.Select(Mathf.Clamp((int)actor.AmbientTarget, 0, _catTargetPicker.ItemCount - 1));
        _catLaserDistance.Value = actor.LaserOffsetDistance;
        _catLaserAngle.Value = actor.LaserOffsetAngleDegrees;
        _catBashTextCheck.ButtonPressed = actor.BashText;
        _catTextAwareCheck.ButtonPressed = actor.TextAware;
        _catWanderCheck.ButtonPressed = actor.WanderWhenIdle;
        _catNapCheck.ButtonPressed = actor.NapWhenIdle;
        _updatingCatBehavior = false;

        Vector2I size = _catBehaviorPopup.Size;
        Vector2 viewport = GetViewportRect().Size;
        int x = Mathf.RoundToInt(Mathf.Clamp(requestedPosition.X + 12f, 8f, Mathf.Max(8f, viewport.X - size.X - 8f)));
        int y = Mathf.RoundToInt(Mathf.Clamp(requestedPosition.Y + 8f, 8f, Mathf.Max(8f, viewport.Y - size.Y - 8f)));
        _catBehaviorPopup.Popup(new Rect2I(x, y, size.X, size.Y));
    }

    private void SetCatBehaviorFlag(string label, Action<ActorView> setter)
    {
        if (_updatingCatBehavior || _selectedActor is null || !IsDeskCat(_selectedActor))
            return;
        setter(_selectedActor);
        MarkSessionDirty($"{_selectedActor.ActorName} {label} changed");
    }

    private void SetCatLaserValue(string label, Action<ActorView> setter)
    {
        if (_updatingCatBehavior || _selectedActor is null || !IsDeskCat(_selectedActor))
            return;
        setter(_selectedActor);
        MarkSessionDirty($"{_selectedActor.ActorName} {label} changed");
    }

    private void PreviewSelectedCatPounce()
    {
        if (_selectedActor is null || !IsDeskCat(_selectedActor))
            return;
        _motionPreviewActor = _selectedActor;
        _motionPreviewReturnState = ActorMotionState.Idle;
        _motionPreviewSeconds = 0.55;
        _selectedActor.MotionState = ActorMotionState.Pounce;
        _catBehaviorPopup.Hide();
    }

    private void UpdateActorMotionPreview(double delta)
    {
        if (_motionPreviewActor is null || _motionPreviewSeconds <= 0)
            return;
        _motionPreviewSeconds -= delta;
        if (_motionPreviewSeconds > 0)
            return;
        _motionPreviewActor.MotionState = _motionPreviewReturnState;
        _motionPreviewActor = null;
    }

    private void RenameSelectedCharacter(string name)
    {
        if (_syncingCharacterName || _selectedActor is null)
            return;

        string trimmed = name.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
            return;

        ApplyActorName(_selectedActor, trimmed);
    }

    private void ApplyActorName(ActorView actor, string name)
    {
        actor.ActorName = name;
        if (ReferenceEquals(actor, _player))
        {
            _animationEditorName = name;
        }

        actor.TooltipText = $"Select {name}";
        if (!ReferenceEquals(actor, _selectedActor))
            return;
        _session.Selection.Select(new SelectionRef(SelectionKind.Actor, actor.EntityId, name, _session.Revision));

        RefreshBindingText();
        RefreshCharacterWorkbenchStatus();
        RefreshActorInspector();
        RefreshActorOutliner();
    }

    private void LoadAnimationEditorForActor(ActorView actor)
    {
        string sourceId = string.IsNullOrWhiteSpace(actor.AnimationSourceId)
            ? GuessAnimationSourceId(actor.ActorName, actor.IsPlayable)
            : actor.AnimationSourceId;

        switch (sourceId)
        {
            case "stickman-v0.2":
                LoadStickmanV2EditorDefaults();
                break;
            case "stickman-v0.1":
                LoadStickmanEditorDefaults();
                break;
            case "tgc-player":
                LoadTgcEditorDefaults();
                break;
            case "8-bit-dungeon-runner":
                LoadDungeonRunnerEditorDefaults();
                break;
            case "knight-player":
                LoadKnightEditorDefaults();
                break;
            case "mattz-cat-free":
                LoadMattzCatEditorDefaults();
                break;
            case "sunny-dragon-fly":
                LoadSunnyDragonEditorDefaults();
                break;
            case "tgc-orange-worker":
                LoadTgcOrangeWorkerEditorDefaults(actor.ActorName, sourceId);
                break;
            case "tgc-red-runner":
                LoadTgcRedRunnerEditorDefaults(actor.ActorName, sourceId);
                break;
            case "tgc-blue-guard":
                LoadTgcBlueGuardEditorDefaults(actor.ActorName, sourceId);
                break;
            case "tgc-green-crawler":
                LoadTgcGreenCrawlerEditorDefaults(actor.ActorName, sourceId);
                break;
            case "tgc-green-snake":
                LoadTgcGreenSnakeEditorDefaults(actor.ActorName, sourceId);
                break;
            case "tgc-shooter-boss":
                LoadShooterBossEditorDefaults();
                break;
            case "tgc-shooter-fleet":
                LoadShooterFleetEditorDefaults();
                break;
        }
    }

    private static string GuessAnimationSourceId(string actorName, bool playable)
    {
        string name = actorName.ToLowerInvariant();
        if (name.Contains("knight"))
            return "knight-player";
        if (name.Contains("desk cat") || name.Contains("mattz"))
            return "mattz-cat-free";
        if (name.Contains("sunny") || name.Contains("dragon"))
            return "sunny-dragon-fly";
        if (name.Contains("orange"))
            return "tgc-orange-worker";
        if (name.Contains("red"))
            return "tgc-red-runner";
        if (name.Contains("blue"))
            return "tgc-blue-guard";
        if (name.Contains("snake"))
            return "tgc-green-snake";
        if (name.Contains("green") || name.Contains("crawler"))
            return "tgc-green-crawler";
        if (name.Contains("boss"))
            return "tgc-shooter-boss";
        if (name.Contains("fleet") || name.Contains("ship"))
            return "tgc-shooter-fleet";
        if (name.Contains("battle"))
            return "battle-fleet-red-ship-01";
        if (name.Contains("dungeon") || name.Contains("runner"))
            return "8-bit-dungeon-runner";
        if (name.Contains("tgc"))
            return "tgc-player";
        return playable ? "stickman-v0.2" : "";
    }

    private void SetPlayerCharacter(string actorName, SpriteAnimationSet? animationSet, string note, string animationSourceId = "")
    {
        if (animationSet is null)
        {
            _inspectorText.Text = $"{actorName} could not be loaded. The raw/local source may be missing; keeping the current character.";
            return;
        }

        _player.ActorName = actorName;
        _player.AnimationSet = animationSet;
        _player.AnimationSourceId = string.IsNullOrWhiteSpace(animationSourceId) ? _animationEditorSourceId : animationSourceId;
        _player.NativeFacesRight = !_player.AnimationSourceId.Equals("mattz-cat-free", StringComparison.OrdinalIgnoreCase);
        SelectActor(_player);
        _inspectorText.Text = note + "\n\nThis is the seed of the Character Picker: choose a source, preview action labels, then edit/fine-tune clips.";
        RefreshMotionText();
    }

    private void SetEnemyCharacter(string actorName, SpriteAnimationSet? animationSet, string note)
    {
        AddEnemyCharacter(actorName, animationSet, note, "This is the first enemy/import test: one source strip, many possible game roles.", canFireProjectiles: true, animationSourceId: GuessAnimationSourceId(actorName, playable: false));
    }

    private void AddTgcEnemy(string actorName, SpriteAnimationSet? animationSet, string note)
    {
        bool canFire = actorName.Contains("Boss", StringComparison.OrdinalIgnoreCase)
            || actorName.Contains("Fleet", StringComparison.OrdinalIgnoreCase);
        AddEnemyCharacter(actorName, animationSet, note, "TGC shelf import: treated as an enemy for now. Drag, scale, save, and later assign behavior/projectiles.", canFire, GuessAnimationSourceId(actorName, playable: false));
    }

    private void AddEnemyCharacter(string actorName, SpriteAnimationSet? animationSet, string note, string footer, bool canFireProjectiles, string animationSourceId = "", Vector2? dropPosition = null)
    {
        if (animationSet is null)
        {
            _inspectorText.Text = $"{actorName} could not be loaded. The raw/local source may be missing.";
            return;
        }

        ActorView enemy = NextEnemySlot();
        enemy.ActorName = actorName;
        enemy.AnimationSourceId = string.IsNullOrWhiteSpace(animationSourceId) ? GuessAnimationSourceId(actorName, playable: false) : animationSourceId;
        enemy.AnimationSet = animationSet;
        enemy.MotionState = ActorMotionState.Idle;
        enemy.AnimationClock = 0;
        enemy.IsPlayable = false;
        enemy.Visible = true;
        enemy.FacingRight = false;
        enemy.CanFireProjectiles = canFireProjectiles;
        enemy.ShotToughness = DefaultEnemyShotToughness(actorName);
        enemy.RadarRangeUnits = DefaultEnemyRadarRange(actorName);
        enemy.ManualPlacement = true;
        int slotIndex = _actors.IndexOf(enemy);
        enemy.Size = EnemyDefaultSize();
        enemy.CustomMinimumSize = enemy.Size;
        enemy.Position = dropPosition.HasValue
            ? ClampActorToPlayfield(dropPosition.Value - enemy.Size * 0.5f, enemy.Size)
            : EnemySpawnPosition(slotIndex, enemy.Size);
        enemy.HomePosition = enemy.Position;
        enemy.TooltipText = $"Select {actorName}";
        SelectActor(enemy);
        _enemyHealth.Remove(enemy);
        _defeatedEnemies.Remove(enemy);
        _inspectorText.Text = note + "\n\n" + footer + $"\n\nProjectile capable: {(canFireProjectiles ? "yes" : "no")}.\nShot toughness: {enemy.ShotToughness}.\nRadar: {enemy.RadarRangeUnits:0} text units.";
    }

    private ActorView NextEnemySlot()
    {
        for (int i = 1; i < _actors.Count; i++)
        {
            if (!_actors[i].Visible && !_spawnedEnemies.ContainsKey(_actors[i]))
                return _actors[i];
        }

        return CreateEnemySlot();
    }

    private ActorView CreateEnemySlot()
    {
        ActorView enemy = new()
        {
            ActorName = $"Enemy {_actors.Count}",
            Model = _initialModel,
            Visible = false
        };
        enemy.SelectionRequested += SelectActor;
        enemy.InspectionRequested += InspectActor;
        enemy.PlacementChanged += changed => MarkSessionDirty($"{changed.ActorName} moved");
        _actors.Add(enemy);
        _playfield.AddChild(enemy);
        return enemy;
    }

    private Vector2 EnemyDefaultSize()
    {
        float height = Mathf.Max(_textUnitPixels * 7f, 52f);
        return new Vector2(height, height);
    }

    private Vector2 ClampActorToPlayfield(Vector2 position, Vector2 size)
    {
        Rect2 bounds = _playfield.PlayBounds;
        return new Vector2(
            Mathf.Clamp(position.X, bounds.Position.X, Mathf.Max(bounds.Position.X, bounds.End.X - size.X)),
            Mathf.Clamp(position.Y, bounds.Position.Y, Mathf.Max(bounds.Position.Y, bounds.End.Y - size.Y))
        );
    }

    private Vector2 EnemySpawnPosition(int slotIndex, Vector2 size)
    {
        Rect2 bounds = _playfield.PlayBounds;
        float horizontalMargin = Mathf.Min(bounds.Size.X * 0.12f, _textUnitPixels * 18f);
        float verticalMargin = Mathf.Min(bounds.Size.Y * 0.12f, _textUnitPixels * 12f);
        float minX = bounds.Position.X + horizontalMargin;
        float maxX = bounds.End.X - horizontalMargin - size.X;
        float minY = bounds.Position.Y + verticalMargin;
        float maxY = bounds.End.Y - verticalMargin - size.Y;

        if (maxX <= minX || maxY <= minY)
            return new Vector2(bounds.Position.X, bounds.Position.Y);

        for (int attempt = 0; attempt < 24; attempt++)
        {
            Vector2 candidate = new(
                _enemyPlacementRandom.RandfRange(minX, maxX),
                _enemyPlacementRandom.RandfRange(minY, maxY)
            );
            Rect2 candidateRect = new(candidate, size);
            bool overlaps = false;
            foreach (ActorView actor in _actors)
            {
                if (!actor.Visible || actor == _player || actor.Size == Vector2.Zero)
                    continue;

                if (candidateRect.Grow(_textUnitPixels * 1.5f).Intersects(new Rect2(actor.Position, actor.Size)))
                {
                    overlaps = true;
                    break;
                }
            }

            if (!overlaps)
                return candidate;
        }

        int index = Mathf.Max(1, slotIndex);
        int column = (index - 1) % 4;
        int row = (index - 1) / 4;
        Vector2 fallback = new(
            minX + (column * Mathf.Max(_textUnitPixels * 8f, (maxX - minX) / 4f)),
            minY + (row * Mathf.Max(_textUnitPixels * 7f, (maxY - minY) / 4f))
        );
        return new Vector2(Mathf.Clamp(fallback.X, minX, maxX), Mathf.Clamp(fallback.Y, minY, maxY));
    }

    private void LoadTgcEditorDefaults()
    {
        _animationEditorName = "TGC Player";
        _animationEditorSource = "raw base assets/The Game Creator's Pack/The Game Creator's Pack/Graphic Pack/Player_DarkOutline.png";
        _animationEditorSourceKind = "raw-local-evaluation";
        _animationEditorSourceId = "tgc-player";
        _animationEditorFolder = "game-creators-pack-graphics-prep";
        _animationEditorFileName = "tgc-player.dackanim.json";

        SpriteFrame[] frames = SpriteAnimationSet.TryLoadGameCreatorPlayerFrames(out SpriteFrame[] loaded) ? loaded : [];
        SetAnimationEditorFrames(frames);
        int maxFrame = Mathf.Max(0, _animationEditorFrameCount - 1);
        ClearTgcClipRows();
        AddTgcClipRow("Idle", 0, Mathf.Min(2, maxFrame), maxFrame);
        AddTgcClipRow("Run", Mathf.Min(3, maxFrame), Mathf.Min(14, maxFrame), maxFrame);
        AddTgcClipRow("Jump Up", Mathf.Min(15, maxFrame), Mathf.Min(15, maxFrame), maxFrame);
        AddTgcClipRow("Jump Down", Mathf.Min(16, maxFrame), Mathf.Min(16, maxFrame), maxFrame);
        AddTgcClipRow("Fall", Mathf.Min(16, maxFrame), Mathf.Min(16, maxFrame), maxFrame);
        AddTgcClipRow("Run Shoot", Mathf.Min(17, maxFrame), Mathf.Min(20, maxFrame), maxFrame);
        AddTgcClipRow("Jump Shoot", Mathf.Min(21, maxFrame), Mathf.Min(24, maxFrame), maxFrame);
        AddTgcClipRow("Death", Mathf.Min(16, maxFrame), Mathf.Min(17, maxFrame), maxFrame);
        TryLoadAnimationClipLabels(showFeedback: false);
        UpdateTgcStripPreview();
    }

    private void LoadStickmanV2EditorDefaults()
    {
        _animationEditorName = "Stickman 2.0";
        _animationEditorSource = "assets/third_party/stickman-pack-v0.2/*.png";
        _animationEditorSourceKind = "admitted-third-party";
        _animationEditorSourceId = "stickman-v0.2";
        _animationEditorFolder = "stickman-pack-v0.2";
        _animationEditorFileName = "stickman-2.dackanim.json";

        SpriteFrame[] frames = SpriteAnimationSet.TryLoadStickmanV2Frames(out SpriteFrame[] loaded) ? loaded : [];
        SetAnimationEditorFrames(frames);
        int maxFrame = Mathf.Max(0, _animationEditorFrameCount - 1);
        ClearTgcClipRows();
        AddTgcClipRow("Idle", 0, Mathf.Min(5, maxFrame), maxFrame);
        AddTgcClipRow("Run", Mathf.Min(6, maxFrame), Mathf.Min(14, maxFrame), maxFrame);
        AddTgcClipRow("Jump Up", Mathf.Min(15, maxFrame), Mathf.Min(15, maxFrame), maxFrame);
        AddTgcClipRow("Jump Down", Mathf.Min(16, maxFrame), Mathf.Min(16, maxFrame), maxFrame);
        AddTgcClipRow("Fall", Mathf.Min(16, maxFrame), Mathf.Min(16, maxFrame), maxFrame);
        AddTgcClipRow("Punch", Mathf.Min(17, maxFrame), Mathf.Min(28, maxFrame), maxFrame);
        AddTgcClipRow("Run Shoot", Mathf.Min(17, maxFrame), Mathf.Min(28, maxFrame), maxFrame);
        AddTgcClipRow("Jump Shoot", Mathf.Min(17, maxFrame), Mathf.Min(28, maxFrame), maxFrame);
        AddTgcClipRow("Death", Mathf.Min(29, maxFrame), maxFrame, maxFrame);
        TryLoadAnimationClipLabels(showFeedback: false);
        UpdateTgcStripPreview();
    }

    private void LoadDungeonRunnerEditorDefaults()
    {
        _animationEditorName = "Dungeon Runner";
        _animationEditorSource = "assets/third_party/8-bit-dungeon/player-*.png";
        _animationEditorSourceKind = "admitted-third-party";
        _animationEditorSourceId = "8-bit-dungeon-runner";
        _animationEditorFolder = "8-bit-dungeon";
        _animationEditorFileName = "dungeon-runner.dackanim.json";

        SpriteFrame[] frames = SpriteAnimationSet.TryLoadDungeonRunnerFrames(out SpriteFrame[] loaded) ? loaded : [];
        SetAnimationEditorFrames(frames);
        int maxFrame = Mathf.Max(0, _animationEditorFrameCount - 1);
        ClearTgcClipRows();
        AddTgcClipRow("Idle", 0, 0, maxFrame);
        AddTgcClipRow("Run", Mathf.Min(1, maxFrame), Mathf.Min(4, maxFrame), maxFrame);
        AddTgcClipRow("Crawl", Mathf.Min(5, maxFrame), Mathf.Min(6, maxFrame), maxFrame);
        AddTgcClipRow("Climb", Mathf.Min(5, maxFrame), Mathf.Min(6, maxFrame), maxFrame);
        AddTgcClipRow("Jump Up", Mathf.Min(7, maxFrame), Mathf.Min(7, maxFrame), maxFrame);
        AddTgcClipRow("Jump Down", Mathf.Min(7, maxFrame), Mathf.Min(7, maxFrame), maxFrame);
        AddTgcClipRow("Fall", Mathf.Min(7, maxFrame), Mathf.Min(7, maxFrame), maxFrame);
        AddTgcClipRow("Melee / Rope", Mathf.Min(8, maxFrame), Mathf.Min(10, maxFrame), maxFrame);
        AddTgcClipRow("Run Shoot", Mathf.Min(8, maxFrame), Mathf.Min(10, maxFrame), maxFrame);
        AddTgcClipRow("Jump Shoot", Mathf.Min(9, maxFrame), Mathf.Min(9, maxFrame), maxFrame);
        AddTgcClipRow("Death", Mathf.Min(7, maxFrame), Mathf.Min(7, maxFrame), maxFrame);
        TryLoadAnimationClipLabels(showFeedback: false);
        UpdateTgcStripPreview();
    }

    private void LoadKnightEditorDefaults()
    {
        _animationEditorName = "Knight";
        _animationEditorSource = "assets/project/knight/knight-*.png";
        _animationEditorSourceKind = "repo-dev-test";
        _animationEditorSourceId = "knight-player";
        _animationEditorFolder = "knight-player-prep";
        _animationEditorFileName = "knight-player.dackanim.json";

        SpriteFrame[] frames = SpriteAnimationSet.TryLoadKnightFrames(out SpriteFrame[] loaded) ? loaded : [];
        SetAnimationEditorFrames(frames);
        int maxFrame = Mathf.Max(0, _animationEditorFrameCount - 1);
        ClearTgcClipRows();
        AddTgcClipRow("Idle", 0, Mathf.Min(14, maxFrame), maxFrame);
        AddTgcClipRow("Run", Mathf.Min(15, maxFrame), Mathf.Min(22, maxFrame), maxFrame);
        AddTgcClipRow("Jump Anticipation", Mathf.Min(23, maxFrame), Mathf.Min(25, maxFrame), maxFrame);
        AddTgcClipRow("Jump Up", Mathf.Min(26, maxFrame), Mathf.Min(29, maxFrame), maxFrame);
        AddTgcClipRow("Jump Down", Mathf.Min(30, maxFrame), Mathf.Min(32, maxFrame), maxFrame);
        AddTgcClipRow("Fall", Mathf.Min(30, maxFrame), Mathf.Min(32, maxFrame), maxFrame);
        AddTgcClipRow("Land / Recovery", Mathf.Min(33, maxFrame), Mathf.Min(36, maxFrame), maxFrame);
        AddTgcClipRow("Roll / Crawl", Mathf.Min(37, maxFrame), Mathf.Min(51, maxFrame), maxFrame);
        AddTgcClipRow("Attack / Melee", Mathf.Min(52, maxFrame), Mathf.Min(73, maxFrame), maxFrame);
        AddTgcClipRow("Run Shoot", Mathf.Min(52, maxFrame), Mathf.Min(73, maxFrame), maxFrame);
        AddTgcClipRow("Jump Shoot", Mathf.Min(52, maxFrame), Mathf.Min(73, maxFrame), maxFrame);
        AddTgcClipRow("Shield", Mathf.Min(74, maxFrame), Mathf.Min(80, maxFrame), maxFrame);
        AddTgcClipRow("Death", Mathf.Min(81, maxFrame), Mathf.Min(95, maxFrame), maxFrame);
        TryLoadAnimationClipLabels(showFeedback: false);
        UpdateTgcStripPreview();
    }

    private void LoadMattzCatEditorDefaults()
    {
        _animationEditorName = "Desk Cat";
        _animationEditorSource = "assets/third_party/mattz-cat-free/*.png (animation metadata editable; pixels not exportable)";
        _animationEditorSourceKind = "admitted-third-party-animation-editable-no-art-export";
        _animationEditorSourceId = "mattz-cat-free";
        _animationEditorFolder = "mattz-cat-free";
        _animationEditorFileName = "mattz-cat-free.dackanim.json";

        SpriteFrame[] frames = SpriteAnimationSet.TryLoadMattzCatEditorFrames(out SpriteFrame[] loaded) ? loaded : [];
        SetAnimationEditorFrames(frames);
        int maxFrame = Mathf.Max(0, _animationEditorFrameCount - 1);
        ClearTgcClipRows();
        AddTgcClipRow("Idle", 0, Mathf.Min(7, maxFrame), maxFrame);
        AddTgcClipRow("Walk", Mathf.Min(8, maxFrame), Mathf.Min(19, maxFrame), maxFrame);
        AddTgcClipRow("Run", Mathf.Min(20, maxFrame), Mathf.Min(27, maxFrame), maxFrame);
        AddTgcClipRow("Paw / Attack", Mathf.Min(28, maxFrame), Mathf.Min(35, maxFrame), maxFrame);
        AddTgcClipRow("Hurt", Mathf.Min(36, maxFrame), Mathf.Min(39, maxFrame), maxFrame);
        AddTgcClipRow("Jump Up", Mathf.Min(40, maxFrame), Mathf.Min(42, maxFrame), maxFrame);
        AddTgcClipRow("Jump Down", Mathf.Min(40, maxFrame), Mathf.Min(42, maxFrame), maxFrame);
        AddTgcClipRow("Pounce", Mathf.Min(43, maxFrame), Mathf.Min(45, maxFrame), maxFrame);
        TryLoadAnimationClipLabels(showFeedback: false);
        UpdateTgcStripPreview();
        if (_inspectorText is not null)
        {
            _inspectorText.Text = "Desk Cat animation metadata is editable: tune labels, endpoints, exact sequences, timing behavior, ping-pong, and events, then save the DACK animation manifest. Pixel editing and loose-frame/art export remain disabled for the bundled copy.";
        }
    }

    private void LoadStickmanEditorDefaults()
    {
        _animationEditorName = "Playable Scout";
        _animationEditorSource = "assets/third_party/stickman-pack-v0.1/thin-*.png";
        _animationEditorSourceKind = "admitted-third-party";
        _animationEditorSourceId = "stickman-v0.1";
        _animationEditorFolder = "stickman-pack-v0.1";
        _animationEditorFileName = "stickman-thin.dackanim.json";

        SpriteFrame[] frames = SpriteAnimationSet.TryLoadStickmanFrames(out SpriteFrame[] loaded) ? loaded : [];
        SetAnimationEditorFrames(frames);
        int maxFrame = Mathf.Max(0, _animationEditorFrameCount - 1);
        ClearTgcClipRows();
        AddTgcClipRow("Idle", 0, Mathf.Min(5, maxFrame), maxFrame);
        AddTgcClipRow("Run", Mathf.Min(6, maxFrame), Mathf.Min(14, maxFrame), maxFrame);
        AddTgcClipRow("Jump Up", Mathf.Min(15, maxFrame), Mathf.Min(15, maxFrame), maxFrame);
        AddTgcClipRow("Jump Down", Mathf.Min(16, maxFrame), Mathf.Min(16, maxFrame), maxFrame);
        AddTgcClipRow("Fall", Mathf.Min(16, maxFrame), Mathf.Min(16, maxFrame), maxFrame);
        AddTgcClipRow("Run Shoot", Mathf.Min(6, maxFrame), Mathf.Min(14, maxFrame), maxFrame);
        AddTgcClipRow("Jump Shoot", Mathf.Min(15, maxFrame), Mathf.Min(15, maxFrame), maxFrame);
        AddTgcClipRow("Death", 0, Mathf.Min(5, maxFrame), maxFrame);
        TryLoadAnimationClipLabels(showFeedback: false);
        UpdateTgcStripPreview();
    }

    private void LoadSunnyDragonEditorDefaults()
    {
        _animationEditorName = "Sunny Dragon";
        _animationEditorSource = "raw base assets/Legacy Collection/Legacy Collection/Assets/Misc/Characters/sunny-dragon/spritesheets/sunny-dragon-fly.png";
        _animationEditorSourceKind = "raw-local-evaluation";
        _animationEditorSourceId = "sunny-dragon-fly";
        _animationEditorFolder = "legacy-collection-sunny-dragon-prep";
        _animationEditorFileName = "sunny-dragon-fly.dackanim.json";

        SpriteFrame[] frames = SpriteAnimationSet.TryLoadSunnyDragonFrames(out SpriteFrame[] loaded) ? loaded : [];
        SetAnimationEditorFrames(frames);
        int maxFrame = Mathf.Max(0, _animationEditorFrameCount - 1);
        ClearTgcClipRows();
        AddTgcClipRow("Idle", 0, maxFrame, maxFrame);
        AddTgcClipRow("Fly", 0, maxFrame, maxFrame);
        AddTgcClipRow("Run", 0, maxFrame, maxFrame);
        AddTgcClipRow("Jump Up", 0, maxFrame, maxFrame);
        AddTgcClipRow("Jump Down", 0, maxFrame, maxFrame);
        AddTgcClipRow("Fall", 0, maxFrame, maxFrame);
        AddTgcClipRow("Run Shoot", 0, maxFrame, maxFrame);
        AddTgcClipRow("Jump Shoot", 0, maxFrame, maxFrame);
        AddTgcClipRow("Death", 0, maxFrame, maxFrame);
        TryLoadAnimationClipLabels(showFeedback: false);
        UpdateTgcStripPreview();
    }

    private void LoadTgcPlatformerEnemyEditorDefaults(string actorName, string sourceId, AnimationFrameRange idle, AnimationFrameRange run, AnimationFrameRange crawl)
    {
        _animationEditorName = actorName;
        _animationEditorSource = "raw base assets/The Game Creator's Pack/The Game Creator's Pack/Graphic Pack/Platformer_SpriteSheet.png";
        _animationEditorSourceKind = "raw-local-evaluation";
        _animationEditorSourceId = sourceId;
        _animationEditorFolder = "game-creators-pack-graphics-prep";
        _animationEditorFileName = $"{sourceId}.dackanim.json";

        SpriteFrame[] frames = SpriteAnimationSet.TryLoadTgcPlatformerFrames(out SpriteFrame[] loaded) ? loaded : [];
        SetAnimationEditorFrames(frames);
        int maxFrame = Mathf.Max(0, _animationEditorFrameCount - 1);
        ClearTgcClipRows();
        AddTgcClipRow("Idle", Mathf.Min(idle.Start, maxFrame), Mathf.Min(idle.End, maxFrame), maxFrame);
        AddTgcClipRow("Run", Mathf.Min(run.Start, maxFrame), Mathf.Min(run.End, maxFrame), maxFrame);
        AddTgcClipRow("Crawl", Mathf.Min(crawl.Start, maxFrame), Mathf.Min(crawl.End, maxFrame), maxFrame);
        AddTgcClipRow("Jump Up", "-", "-", maxFrame);
        AddTgcClipRow("Jump Down", "-", "-", maxFrame);
        AddTgcClipRow("Fall", "-", "-", maxFrame);
        AddTgcClipRow("Run Shoot", "-", "-", maxFrame);
        AddTgcClipRow("Jump Shoot", "-", "-", maxFrame);
        AddTgcClipRow("Death", "-", "-", maxFrame);
        TryLoadAnimationClipLabels(showFeedback: false);
        UpdateTgcStripPreview();
    }

    private void LoadTgcOrangeWorkerEditorDefaults(string actorName, string sourceId)
    {
        _animationEditorName = actorName;
        _animationEditorSource = "raw base assets/The Game Creator's Pack/The Game Creator's Pack/Graphic Pack/Platformer_SpriteSheet.png";
        _animationEditorSourceKind = "raw-local-evaluation";
        _animationEditorSourceId = sourceId;
        _animationEditorFolder = "game-creators-pack-graphics-prep";
        _animationEditorFileName = $"{sourceId}.dackanim.json";

        SpriteFrame[] frames = SpriteAnimationSet.TryLoadTgcOrangeWorkerFrames(out SpriteFrame[] loaded) ? loaded : [];
        SetAnimationEditorFrames(frames);
        int maxFrame = Mathf.Max(0, _animationEditorFrameCount - 1);
        ClearTgcClipRows();
        AddTgcClipRow("Idle", 0, Mathf.Min(5, maxFrame), maxFrame);
        AddTgcClipRow("Run", Mathf.Min(7, maxFrame), Mathf.Min(12, maxFrame), maxFrame);
        AddTgcClipRow("Crawl", Mathf.Min(7, maxFrame), Mathf.Min(12, maxFrame), maxFrame);
        AddTgcClipRow("Jump Up", "-", "-", maxFrame);
        AddTgcClipRow("Jump Down", "-", "-", maxFrame);
        AddTgcClipRow("Fall", "-", "-", maxFrame);
        AddTgcClipRow("Run Shoot", "-", "-", maxFrame);
        AddTgcClipRow("Jump Shoot", "-", "-", maxFrame);
        AddTgcClipRow("Death", "-", "-", maxFrame);
        TryLoadAnimationClipLabels(showFeedback: false);
        UpdateTgcStripPreview();
    }

    private void LoadTgcRedRunnerEditorDefaults(string actorName, string sourceId)
    {
        _animationEditorName = actorName;
        _animationEditorSource = "raw base assets/The Game Creator's Pack/The Game Creator's Pack/Graphic Pack/Platformer_SpriteSheet.png";
        _animationEditorSourceKind = "raw-local-evaluation";
        _animationEditorSourceId = sourceId;
        _animationEditorFolder = "game-creators-pack-graphics-prep";
        _animationEditorFileName = $"{sourceId}.dackanim.json";

        SpriteFrame[] frames = SpriteAnimationSet.TryLoadTgcRedRunnerFrames(out SpriteFrame[] loaded) ? loaded : [];
        SetAnimationEditorFrames(frames);
        int maxFrame = Mathf.Max(0, _animationEditorFrameCount - 1);
        ClearTgcClipRows();
        AddTgcClipRow("Idle", 0, maxFrame, maxFrame);
        AddTgcClipRow("Run", 0, maxFrame, maxFrame);
        AddTgcClipRow("Crawl", 0, maxFrame, maxFrame);
        AddTgcClipRow("Jump Up", "-", "-", maxFrame);
        AddTgcClipRow("Jump Down", "-", "-", maxFrame);
        AddTgcClipRow("Fall", "-", "-", maxFrame);
        AddTgcClipRow("Run Shoot", "-", "-", maxFrame);
        AddTgcClipRow("Jump Shoot", "-", "-", maxFrame);
        AddTgcClipRow("Death", "-", "-", maxFrame);
        TryLoadAnimationClipLabels(showFeedback: false);
        UpdateTgcStripPreview();
    }

    private void LoadTgcBlueGuardEditorDefaults(string actorName, string sourceId)
    {
        _animationEditorName = actorName;
        _animationEditorSource = "raw base assets/The Game Creator's Pack/The Game Creator's Pack/Graphic Pack/Platformer_SpriteSheet.png";
        _animationEditorSourceKind = "raw-local-evaluation";
        _animationEditorSourceId = sourceId;
        _animationEditorFolder = "game-creators-pack-graphics-prep";
        _animationEditorFileName = $"{sourceId}.dackanim.json";

        SpriteFrame[] frames = SpriteAnimationSet.TryLoadTgcBlueGuardFrames(out SpriteFrame[] loaded) ? loaded : [];
        SetAnimationEditorFrames(frames);
        int maxFrame = Mathf.Max(0, _animationEditorFrameCount - 1);
        ClearTgcClipRows();
        AddTgcClipRow("Idle", 0, Mathf.Min(5, maxFrame), maxFrame);
        AddTgcClipRow("Run", Mathf.Min(6, maxFrame), Mathf.Min(11, maxFrame), maxFrame);
        AddTgcClipRow("Crawl", Mathf.Min(6, maxFrame), Mathf.Min(11, maxFrame), maxFrame);
        AddTgcClipRow("Jump Up", "-", "-", maxFrame);
        AddTgcClipRow("Jump Down", "-", "-", maxFrame);
        AddTgcClipRow("Fall", "-", "-", maxFrame);
        AddTgcClipRow("Run Shoot", "-", "-", maxFrame);
        AddTgcClipRow("Jump Shoot", "-", "-", maxFrame);
        AddTgcClipRow("Death", "-", "-", maxFrame);
        TryLoadAnimationClipLabels(showFeedback: false);
        UpdateTgcStripPreview();
    }

    private void LoadTgcGreenCrawlerEditorDefaults(string actorName, string sourceId)
    {
        _animationEditorName = actorName;
        _animationEditorSource = "raw base assets/The Game Creator's Pack/The Game Creator's Pack/Graphic Pack/Platformer_SpriteSheet.png";
        _animationEditorSourceKind = "raw-local-evaluation";
        _animationEditorSourceId = sourceId;
        _animationEditorFolder = "game-creators-pack-graphics-prep";
        _animationEditorFileName = $"{sourceId}.dackanim.json";

        SpriteFrame[] frames = SpriteAnimationSet.TryLoadTgcGreenCrawlerFrames(out SpriteFrame[] loaded) ? loaded : [];
        SetAnimationEditorFrames(frames);
        int maxFrame = Mathf.Max(0, _animationEditorFrameCount - 1);
        ClearTgcClipRows();
        AddTgcClipRow("Idle", 0, maxFrame, maxFrame);
        AddTgcClipRow("Run", 0, maxFrame, maxFrame);
        AddTgcClipRow("Crawl", 0, maxFrame, maxFrame);
        AddTgcClipRow("Jump Up", "-", "-", maxFrame);
        AddTgcClipRow("Jump Down", "-", "-", maxFrame);
        AddTgcClipRow("Fall", "-", "-", maxFrame);
        AddTgcClipRow("Run Shoot", "-", "-", maxFrame);
        AddTgcClipRow("Jump Shoot", "-", "-", maxFrame);
        AddTgcClipRow("Death", "-", "-", maxFrame);
        TryLoadAnimationClipLabels(showFeedback: false);
        UpdateTgcStripPreview();
    }

    private void LoadTgcGreenSnakeEditorDefaults(string actorName, string sourceId)
    {
        _animationEditorName = actorName;
        _animationEditorSource = "raw base assets/The Game Creator's Pack/The Game Creator's Pack/Graphic Pack/Platformer_SpriteSheet.png";
        _animationEditorSourceKind = "raw-local-evaluation";
        _animationEditorSourceId = sourceId;
        _animationEditorFolder = "game-creators-pack-graphics-prep";
        _animationEditorFileName = $"{sourceId}.dackanim.json";

        SpriteFrame[] frames = SpriteAnimationSet.TryLoadTgcGreenSnakeFrames(out SpriteFrame[] loaded) ? loaded : [];
        SetAnimationEditorFrames(frames);
        int maxFrame = Mathf.Max(0, _animationEditorFrameCount - 1);
        ClearTgcClipRows();
        AddTgcClipRow("Idle", 0, maxFrame, maxFrame);
        AddTgcClipRow("Run", 0, maxFrame, maxFrame);
        AddTgcClipRow("Crawl", 0, maxFrame, maxFrame);
        AddTgcClipRow("Jump Up", "-", "-", maxFrame);
        AddTgcClipRow("Jump Down", "-", "-", maxFrame);
        AddTgcClipRow("Fall", "-", "-", maxFrame);
        AddTgcClipRow("Run Shoot", "-", "-", maxFrame);
        AddTgcClipRow("Jump Shoot", "-", "-", maxFrame);
        AddTgcClipRow("Death", "-", "-", maxFrame);
        TryLoadAnimationClipLabels(showFeedback: false);
        UpdateTgcStripPreview();
    }

    private void LoadShooterBossEditorDefaults()
    {
        _animationEditorName = "Shooter Boss";
        _animationEditorSource = "raw base assets/The Game Creator's Pack/The Game Creator's Pack/Graphic Pack/Shooter_Boss_Sprite.png";
        _animationEditorSourceKind = "raw-local-evaluation";
        _animationEditorSourceId = "tgc-shooter-boss";
        _animationEditorFolder = "game-creators-pack-graphics-prep";
        _animationEditorFileName = "tgc-shooter-boss.dackanim.json";

        SpriteFrame[] frames = SpriteAnimationSet.TryLoadTgcShooterBossFrames(out SpriteFrame[] loaded) ? loaded : [];
        SetAnimationEditorFrames(frames);
        int maxFrame = Mathf.Max(0, _animationEditorFrameCount - 1);
        ClearTgcClipRows();
        AddTgcClipRow("Idle", 0, maxFrame, maxFrame);
        AddTgcClipRow("Run", 0, maxFrame, maxFrame);
        AddTgcClipRow("Death", 0, maxFrame, maxFrame);
        TryLoadAnimationClipLabels(showFeedback: false);
        UpdateTgcStripPreview();
    }

    private void LoadShooterFleetEditorDefaults()
    {
        _animationEditorName = "Shooter Fleet";
        _animationEditorSource = "raw base assets/The Game Creator's Pack/The Game Creator's Pack/Graphic Pack/Shooter_SpriteSheet.png";
        _animationEditorSourceKind = "raw-local-evaluation";
        _animationEditorSourceId = "tgc-shooter-fleet";
        _animationEditorFolder = "game-creators-pack-graphics-prep";
        _animationEditorFileName = "tgc-shooter-fleet.dackanim.json";

        SpriteFrame[] frames = SpriteAnimationSet.TryLoadTgcShooterFrames(out SpriteFrame[] loaded) ? loaded : [];
        SetAnimationEditorFrames(frames);
        int maxFrame = Mathf.Max(0, _animationEditorFrameCount - 1);
        ClearTgcClipRows();
        AddTgcClipRow("Idle", 0, Mathf.Min(5, maxFrame), maxFrame);
        AddTgcClipRow("Run", 0, Mathf.Min(5, maxFrame), maxFrame);
        AddTgcClipRow("Run Shoot", 0, Mathf.Min(5, maxFrame), maxFrame);
        AddTgcClipRow("Death", 0, 0, maxFrame);
        TryLoadAnimationClipLabels(showFeedback: false);
        UpdateTgcStripPreview();
    }

    private void SetAnimationEditorFrames(SpriteFrame[] frames)
    {
        SpriteStudio.BindTarget(_selectedActor?.EntityId ?? "", frames);
        _focusedClipRow = null;
        RefreshFocusedClipLabel();
        _tgcStripPreview?.SetFrames(frames);
        if (_tgcStripPreview is not null)
            _tgcStripPreview.FacingRight = _selectedActor?.FacingRight ?? true;
        if (_spriteEditorPreview is not null)
            _spriteEditorPreview.Actor = _selectedActor;
    }

    private void ClearTgcClipRows()
    {
        if (_tgcClipRows is not null)
        {
            foreach (TgcClipRow row in _tgcClipRowModels)
                row.Row.QueueFree();
        }

        _tgcClipRowModels.Clear();
    }

    private void ApplyTgcClipRanges()
    {
        AnimationFrameRange idle = FindTgcClipRange(new AnimationFrameRange(0, 2), "idle");
        AnimationFrameRange run = FindTgcClipRange(new AnimationFrameRange(3, 14), "run", "walk");
        AnimationFrameRange jumpUp = FindTgcClipRange(new AnimationFrameRange(15, 15), "jump up", "jump", "rise");
        AnimationFrameRange jumpDown = FindTgcClipRange(new AnimationFrameRange(16, 16), "jump down", "land");
        AnimationFrameRange fall = FindTgcClipRange(jumpDown, "fall", "falling");
        AnimationFrameRange runShoot = FindTgcClipRange(run, "run shoot", "run shooting", "attack / melee", "attack", "melee", "punch");
        AnimationFrameRange jumpShoot = FindTgcClipRange(jumpUp, "jump shoot", "air shoot", "jump shooting", "attack / melee", "attack", "melee", "punch");
        AnimationFrameRange death = FindTgcClipRange(new AnimationFrameRange(16, 17), "death", "die");
        AnimationFrameRange roll = FindTgcClipRange(run, "roll / crawl", "roll", "crawl", "dodge");
        AnimationFrameRange shield = FindTgcClipRange(idle, "shield", "block", "defend");
        bool idlePingPong = FindTgcClipPingPong("idle");
        bool runPingPong = FindTgcClipPingPong("run", "walk");
        bool jumpUpPingPong = FindTgcClipPingPong("jump up", "jump", "rise");
        bool jumpDownPingPong = FindTgcClipPingPong("jump down", "land");
        bool fallPingPong = FindTgcClipPingPong("fall", "falling");
        bool runShootPingPong = FindTgcClipPingPong("run shoot", "run shooting");
        bool jumpShootPingPong = FindTgcClipPingPong("jump shoot", "air shoot", "jump shooting");
        bool deathPingPong = FindTgcClipPingPong("death", "die");
        bool rollPingPong = FindTgcClipPingPong("roll / crawl", "roll", "crawl", "dodge");
        bool shieldPingPong = FindTgcClipPingPong("shield", "block", "defend");
        ApplyDeathStrobeSettings();
        UpdateTgcStripPreview();

        SpriteAnimationSet? animationSet;
        switch (_animationEditorSourceId)
        {
            case "stickman-v0.2":
                animationSet = SpriteAnimationSet.TryLoadStickmanV2();
                break;
            case "stickman-v0.1":
                animationSet = SpriteAnimationSet.TryLoadStickman(idle, run, jumpUp, jumpDown, fall, runShoot, jumpShoot, death, idlePingPong, runPingPong, jumpUpPingPong, jumpDownPingPong, fallPingPong, runShootPingPong, jumpShootPingPong, deathPingPong);
                break;
            case "8-bit-dungeon-runner":
                animationSet = SpriteAnimationSet.TryLoadDungeonRunner();
                break;
            case "knight-player":
                animationSet = SpriteAnimationSet.TryLoadKnight(
                    idle, run, jumpUp, jumpDown, fall, runShoot, jumpShoot, death, roll, shield,
                    idlePingPong, runPingPong, jumpUpPingPong, jumpDownPingPong, fallPingPong,
                    runShootPingPong, jumpShootPingPong, deathPingPong, rollPingPong, shieldPingPong
                );
                break;
            case "sunny-dragon-fly":
                animationSet = SpriteAnimationSet.TryLoadSunnyDragon(idle, run, jumpUp, jumpDown, fall, runShoot, jumpShoot, death, idlePingPong, runPingPong, jumpUpPingPong, jumpDownPingPong, fallPingPong, runShootPingPong, jumpShootPingPong, deathPingPong);
                break;
            case "tgc-orange-worker":
                animationSet = SpriteAnimationSet.TryLoadTgcOrangeWorker(idle, run, jumpUp, jumpDown, fall, runShoot, jumpShoot, death, idlePingPong, runPingPong, jumpUpPingPong, jumpDownPingPong, fallPingPong, runShootPingPong, jumpShootPingPong, deathPingPong);
                break;
            case "tgc-red-runner":
                animationSet = SpriteAnimationSet.TryLoadTgcRedRunner(idle, run, jumpUp, jumpDown, fall, runShoot, jumpShoot, death, idlePingPong, runPingPong, jumpUpPingPong, jumpDownPingPong, fallPingPong, runShootPingPong, jumpShootPingPong, deathPingPong);
                break;
            case "tgc-blue-guard":
                animationSet = SpriteAnimationSet.TryLoadTgcBlueGuard(idle, run, jumpUp, jumpDown, fall, runShoot, jumpShoot, death, idlePingPong, runPingPong, jumpUpPingPong, jumpDownPingPong, fallPingPong, runShootPingPong, jumpShootPingPong, deathPingPong);
                break;
            case "tgc-green-crawler":
                animationSet = SpriteAnimationSet.TryLoadTgcGreenCrawler(idle, run, jumpUp, jumpDown, fall, runShoot, jumpShoot, death, idlePingPong, runPingPong, jumpUpPingPong, jumpDownPingPong, fallPingPong, runShootPingPong, jumpShootPingPong, deathPingPong);
                break;
            case "tgc-green-snake":
                animationSet = SpriteAnimationSet.TryLoadTgcGreenSnake();
                break;
            case "tgc-shooter-fleet":
                animationSet = SpriteAnimationSet.TryLoadTgcShooterFleet(idle, run, jumpUp, jumpDown, fall, runShoot, jumpShoot, death, idlePingPong, runPingPong, jumpUpPingPong, jumpDownPingPong, fallPingPong, runShootPingPong, jumpShootPingPong, deathPingPong);
                break;
            case "tgc-shooter-boss":
                animationSet = SpriteAnimationSet.TryLoadTgcShooterBoss();
                break;
            default:
                animationSet = SpriteAnimationSet.TryLoadGameCreatorPlayer(idle, run, jumpUp, jumpDown, fall, runShoot, jumpShoot, death, idlePingPong, runPingPong, jumpUpPingPong, jumpDownPingPong, fallPingPong, runShootPingPong, jumpShootPingPong, deathPingPong);
                break;
        }

        if (animationSet is not null)
        {
            Dictionary<ActorMotionState, AnimationClipDefinition> overrides = BuildEditorClipOverrides();
            if (overrides.Count > 0)
                animationSet = animationSet.WithClipOverrides(_animationEditorFrames, overrides);
        }

        string note = $"{_animationEditorName} labels applied.\n\n"
            + $"Idle {idle.Start}-{idle.End}; Run {run.Start}-{run.End}; Jump-up {jumpUp.Start}-{jumpUp.End}; Jump-down {jumpDown.Start}-{jumpDown.End}; Fall {fall.Start}-{fall.End}; Run-shoot/attack {runShoot.Start}-{runShoot.End}; Jump-shoot/attack {jumpShoot.Start}-{jumpShoot.End}; Roll {roll.Start}-{roll.End}; Shield {shield.Start}-{shield.End}; Death {death.Start}-{death.End}.\n\n"
            + "Run Shoot and Jump Shoot now bind while firing. Death can be tested from the strip editor. PingPong turns short ranges into forward/back sequences.";

        if (_selectedActor is not null && !_selectedActor.IsPlayable)
            SetSelectedEnemyAnimation(_animationEditorName, animationSet, note, _animationEditorSourceId);
        else
            SetPlayerCharacter(_animationEditorName, animationSet, note, _animationEditorSourceId);
        SpriteStudio.CommitDraft("Animation draft applied");
        RefreshFocusedClipLabel();
    }

    private Dictionary<ActorMotionState, AnimationClipDefinition> BuildEditorClipOverrides()
    {
        Dictionary<ActorMotionState, AnimationClipDefinition> overrides = [];
        AddEditorClipOverride(overrides, ActorMotionState.Idle, "idle");
        AddEditorClipOverride(overrides, ActorMotionState.Run, "run", "walk");
        AddEditorClipOverride(overrides, ActorMotionState.JumpUp, "jump up", "jump", "rise");
        AddEditorClipOverride(overrides, ActorMotionState.JumpDown, "jump down", "land");
        AddEditorClipOverride(overrides, ActorMotionState.Fall, "fall", "falling");
        AddEditorClipOverride(overrides, ActorMotionState.RunShoot, "run shoot", "run shooting", "attack / melee", "paw / attack", "attack", "melee", "punch");
        AddEditorClipOverride(overrides, ActorMotionState.JumpShoot, "jump shoot", "air shoot", "jump shooting");
        AddEditorClipOverride(overrides, ActorMotionState.Pounce, "pounce", "pounce / running jump", "running jump");
        AddEditorClipOverride(overrides, ActorMotionState.Crawl, "walk", "ambient walk", "crawl");
        AddEditorClipOverride(overrides, ActorMotionState.Hurt, "hurt", "hit", "damage");
        AddEditorClipOverride(overrides, ActorMotionState.Roll, "roll / crawl", "roll", "crawl", "dodge");
        AddEditorClipOverride(overrides, ActorMotionState.Shield, "shield", "block", "defend");
        AddEditorClipOverride(overrides, ActorMotionState.Death, "death", "die");

        if (overrides.TryGetValue(ActorMotionState.RunShoot, out AnimationClipDefinition? attack))
            overrides[ActorMotionState.Punch] = attack;
        if (!overrides.ContainsKey(ActorMotionState.Crawl)
            && overrides.TryGetValue(ActorMotionState.Roll, out AnimationClipDefinition? crawl))
            overrides[ActorMotionState.Crawl] = crawl;
        return overrides;
    }

    private void AddEditorClipOverride(
        Dictionary<ActorMotionState, AnimationClipDefinition> overrides,
        ActorMotionState state,
        params string[] names)
    {
        TgcClipRow? row = FindTgcClipRow(names);
        if (row is null
            || IsUnavailableClipRow(row)
            || (string.IsNullOrWhiteSpace(row.Sequence.Text) && string.IsNullOrWhiteSpace(row.Events.Text)))
        {
            return;
        }

        if (TryBuildClipForRow(row, out AnimationClipDefinition clip, out _, out _))
            overrides[state] = clip;
    }

    private void SetSelectedEnemyAnimation(string actorName, SpriteAnimationSet? animationSet, string note, string animationSourceId)
    {
        if (_selectedActor is null || _selectedActor.IsPlayable)
            return;

        if (animationSet is null)
        {
            _inspectorText.Text = $"{actorName} could not be applied. The animation source may be missing.";
            return;
        }

        _selectedActor.ActorName = actorName;
        _selectedActor.AnimationSourceId = animationSourceId;
        _selectedActor.AnimationSet = animationSet;
        _selectedActor.AnimationClock = 0;
        _selectedActor.MotionState = ActorMotionState.Idle;
        _selectedActor.QueueRedraw();
        RefreshBindingText();
        _inspectorText.Text = note + "\n\nApplied to the selected enemy. Save labels to make this source's frame mapping reusable.";
    }

    private void ReloadSelectedAnimationDefaults()
    {
        if (_selectedActor is null)
            return;

        string sourceId = string.IsNullOrWhiteSpace(_selectedActor.AnimationSourceId)
            ? GuessAnimationSourceId(_selectedActor.ActorName, _selectedActor.IsPlayable)
            : _selectedActor.AnimationSourceId;

        SpriteAnimationSet? animationSet = LoadDefaultAnimationSet(sourceId);
        if (animationSet is null)
        {
            _inspectorText.Text = $"Could not reload defaults for {_selectedActor.ActorName}. The animation source may be missing.";
            return;
        }

        string actorName = _selectedActor.ActorName;
        LoadAnimationEditorForActor(_selectedActor);
        string note = $"{actorName} default animation reloaded.\n\nThis replaces the selected actor's in-memory animation with the current importer defaults. Use this after importer fixes, or when a placed actor is still holding an old frame cut.";

        if (_selectedActor.IsPlayable)
            SetPlayerCharacter(actorName, animationSet, note, sourceId);
        else
            SetSelectedEnemyAnimation(actorName, animationSet, note, sourceId);
    }

    private static SpriteAnimationSet? LoadDefaultAnimationSet(string sourceId)
    {
        return sourceId switch
        {
            "stickman-v0.2" => SpriteAnimationSet.TryLoadStickmanV2(),
            "stickman-v0.1" => SpriteAnimationSet.TryLoadStickman(),
            "8-bit-dungeon-runner" => SpriteAnimationSet.TryLoadDungeonRunner(),
            "knight-player" => SpriteAnimationSet.TryLoadKnight(),
            "mattz-cat-free" => SpriteAnimationSet.TryLoadMattzCat(),
            "sunny-dragon-fly" => SpriteAnimationSet.TryLoadSunnyDragon(),
            "tgc-player" => SpriteAnimationSet.TryLoadGameCreatorPlayer(),
            "tgc-orange-worker" => SpriteAnimationSet.TryLoadTgcOrangeWorker(),
            "tgc-red-runner" => SpriteAnimationSet.TryLoadTgcRedRunner(),
            "tgc-blue-guard" => SpriteAnimationSet.TryLoadTgcBlueGuard(),
            "tgc-green-crawler" => SpriteAnimationSet.TryLoadTgcGreenCrawler(),
            "tgc-green-snake" => SpriteAnimationSet.TryLoadTgcGreenSnake(),
            "tgc-shooter-boss" => SpriteAnimationSet.TryLoadTgcShooterBoss(),
            "tgc-shooter-fleet" => SpriteAnimationSet.TryLoadTgcShooterFleet(),
            "battle-fleet-red-ship-01" => SpriteAnimationSet.TryLoadBattleFleetRedShip01(),
            _ => null
        };
    }

    private void TriggerDeathAnimation()
    {
        _deathTestSeconds = 1.55;
        StartDeathVisual();
        _inspectorText.Text = "Death animation test started. Adjust the Death row, STR, and count, then Apply/Save again.";
    }

    private void TriggerPunchPreview()
    {
        SelectActor(_player);
        _punchPreviewSeconds = 1.25;
        _player.AnimationClock = 0;
        _player.MotionState = ActorMotionState.Punch;
        _player.QueueRedraw();
        _inspectorText.Text = "Melee preview started. Stickman 2.0 calls this source animation Punch, but the gameplay card can become punch, sword, bite, club, wand, or other close-action rules.";
    }

    private void UpdatePunchPreview(double delta)
    {
        if (_player is null || _punchPreviewSeconds <= 0)
            return;

        _punchPreviewSeconds -= delta;
        _player.MotionState = ActorMotionState.Punch;
        _player.QueueRedraw();
    }

    private void ApplyDeathStrobeSettings()
    {
        TgcClipRow? deathRow = FindTgcClipRow("death", "die");
        _player.StrobeEnabled = deathRow?.Strobe.ButtonPressed ?? false;
        _player.StrobeCount = Mathf.Clamp(Mathf.RoundToInt((float)(deathRow?.StrobeCount.Value ?? 0)), 0, 20);
    }

    private void SaveTgcClipLabels()
    {
        string outputPath = GetAnimationSavePath();

        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        int numberBase = Mathf.RoundToInt((float)(_tgcNumberBase?.Value ?? 0));
        int frameCount = Mathf.Max(0, _animationEditorFrameCount);

        List<object> labels = [];
        for (int i = 0; i < _tgcClipRowModels.Count; i++)
        {
            TgcClipRow row = _tgcClipRowModels[i];
            bool unavailable = IsUnavailableClipRow(row);
            AnimationClipDefinition? clip = null;
            if (!unavailable)
            {
                if (!TryBuildClipForRow(row, out AnimationClipDefinition builtClip, out _, out string validationError))
                {
                    _inspectorText.Text = $"Could not save {FocusedClipDisplayName(row)}.\n\n{validationError}";
                    return;
                }
                clip = builtClip;
            }
            AnimationFrameRange editorRange = unavailable
                ? new AnimationFrameRange(-1, -1)
                : EndpointRange(row.Start, row.End);
            AnimationFrameRange internalRange = unavailable
                ? new AnimationFrameRange(-1, -1)
                : DisplayToInternalRange(editorRange, numberBase, frameCount);
            int[] editorSequence = unavailable || string.IsNullOrWhiteSpace(row.Sequence.Text)
                ? []
                : row.Sequence.Text.Split([',', ' ', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(int.Parse)
                    .ToArray();
            labels.Add(new
            {
                name = string.IsNullOrWhiteSpace(row.Name.Text) ? $"Action {i + 1}" : row.Name.Text.Trim(),
                unavailable,
                editorStart = editorRange.Start,
                editorEnd = editorRange.End,
                internalStart = internalRange.Start,
                internalEnd = internalRange.End,
                pingPong = row.PingPong.ButtonPressed,
                strobe = row.Strobe.ButtonPressed,
                strobeCount = Mathf.Clamp(Mathf.RoundToInt((float)row.StrobeCount.Value), 0, 20),
                editorSequence,
                internalSequence = editorSequence.Select(value => value - numberBase).ToArray(),
                events = clip?.Events.Select(item => new
                {
                    sequenceIndex = item.SequenceIndex,
                    editorPosition = item.SequenceIndex + 1,
                    kind = item.Kind.ToString(),
                    payload = item.Payload
                }).ToArray() ?? [],
                color = ClipColor(i).ToHtml(false)
            });
        }

        object manifest = new
        {
            format = "dackanim",
            version = 2,
            sourceName = _animationEditorName,
            sourceId = _animationEditorSourceId,
            source = _animationEditorSource,
            sourceKind = _animationEditorSourceKind,
            frameNumberBase = numberBase,
            note = "Version 2 preserves old start/end labels and adds optional exact editor/internal sequences plus zero-based timeline event positions. A blank sequence compiles from Start/End and Ping.",
            frames = Enumerable.Range(0, frameCount).Select(index => new
            {
                index,
                displayed = index + numberBase
            }).ToArray(),
            labels
        };

        JsonSerializerOptions options = new() { WriteIndented = true };
        File.WriteAllText(outputPath, JsonSerializer.Serialize(manifest, options));
        SpriteStudio.CommitDraft("Animation manifest saved");
        RefreshFocusedClipLabel();
        _inspectorText.Text = $"{_animationEditorName} animation labels saved.\n\n{outputPath}\n\nThis version records exact optional sequences and timeline events while remaining compatible with old Start/End labels.";
    }

    private void LoadAnimationClipLabels()
    {
        TryLoadAnimationClipLabels(showFeedback: true);
    }

    private bool TryLoadAnimationClipLabels(bool showFeedback)
    {
        string inputPath = GetAnimationSavePath();
        if (!File.Exists(inputPath))
        {
            if (showFeedback)
                _inspectorText.Text = $"No saved {_animationEditorName} animation labels found yet.\n\nExpected:\n{inputPath}";
            return false;
        }

        DackAnimManifest? manifest;
        try
        {
            manifest = JsonSerializer.Deserialize<DackAnimManifest>(File.ReadAllText(inputPath));
        }
        catch (Exception ex)
        {
            if (showFeedback)
                _inspectorText.Text = $"Could not load animation labels.\n\n{ex.Message}";
            return false;
        }

        if (manifest?.labels is null || manifest.labels.Count == 0)
        {
            if (showFeedback)
                _inspectorText.Text = $"Animation label file loaded, but it had no labels.\n\n{inputPath}";
            return false;
        }

        _tgcNumberBase.Value = manifest.frameNumberBase;
        int maxFrame = Mathf.Max(0, _animationEditorFrameCount - 1);
        int numberBase = Mathf.RoundToInt((float)_tgcNumberBase.Value);
        bool incompatibleFrameNumbers = manifest.labels.Any(label =>
            !label.unavailable
            && (label.editorStart - numberBase > maxFrame
                || label.editorEnd - numberBase > maxFrame
                || label.editorSequence.Any(value => value - numberBase < 0 || value - numberBase > maxFrame))
        );
        if (incompatibleFrameNumbers)
        {
            if (showFeedback)
                _inspectorText.Text = $"{_animationEditorName} has saved labels, but they were made for a different frame cut.\n\nUsing the current importer defaults instead. Save labels again to update:\n{inputPath}";
            return false;
        }

        ClearTgcClipRows();
        foreach (DackAnimLabel label in manifest.labels)
        {
            TgcClipRow row = BuildEditableClipRow(
                string.IsNullOrWhiteSpace(label.name) ? $"Action {_tgcClipRowModels.Count + 1}" : label.name,
                Mathf.Clamp(label.editorStart, 0, maxFrame),
                Mathf.Clamp(label.editorEnd, 0, maxFrame),
                maxFrame
            );
            if (label.unavailable)
            {
                row.Start.Text = "-";
                row.End.Text = "-";
            }
            row.PingPong.ButtonPressed = label.pingPong;
            row.Strobe.ButtonPressed = label.strobe;
            row.StrobeCount.Value = Mathf.Clamp(label.strobeCount, 0, 20);
            if (label.editorSequence.Count > 0)
                row.Sequence.Text = string.Join(",", label.editorSequence);
            if (label.events.Count > 0)
            {
                List<AnimationTimelineEvent> loadedEvents = [];
                foreach (DackAnimEvent item in label.events)
                {
                    if (Enum.TryParse(item.kind, true, out AnimationTimelineEventKind kind))
                        loadedEvents.Add(new AnimationTimelineEvent(item.sequenceIndex, kind, item.payload));
                }
                row.Events.Text = FormatTimelineEvents(loadedEvents);
            }
            _tgcClipRowModels.Add(row);
            _tgcClipRows.AddChild(row.Row);
        }

        UpdateTgcStripPreview();
        SpriteStudio.CommitDraft("Animation manifest loaded");
        RefreshFocusedClipLabel();
        if (showFeedback)
            _inspectorText.Text = $"{_animationEditorName} animation labels loaded.\n\n{inputPath}\n\nPress APPLY ANIM LABELS to use them on the selected actor.";
        return true;
    }

    private string GetAnimationSavePath()
    {
        string projectRoot = ProjectSettings.GlobalizePath("res://");
        return Path.GetFullPath(Path.Combine(
            projectRoot,
            "assets",
            "quarantine",
            _animationEditorFolder,
            _animationEditorFileName
        ));
    }

    private void SaveLevel()
    {
        string outputPath = GetDefaultLevelPath();
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        string sourceSnapshotPath = SaveLevelSnapshotReference(outputPath);
        PruneEnemySpawnBindings();
        HashSet<string> boundTemplateIds = _enemySpawnBindings.Values.ToHashSet(StringComparer.Ordinal);

        DackLevelManifest manifest = new()
        {
            format = "dacklevel",
            version = 1,
            name = "RAD Test Level",
            sourceMode = string.IsNullOrWhiteSpace(sourceSnapshotPath)
                ? "current-prototype-snapshot-reference"
                : "frozen-working-clone",
            sourceSnapshotPath = sourceSnapshotPath,
            sourceSnapshotName = _playfield.CapturedPageSourceName,
            editorMode = _editorMode,
            playsetMode = _playsetMode.ToString(),
            platformerMode = _platformerMode.ToString(),
            safetyFloor = _platformerSafetyFloor,
            textTerrainEnabled = _textTerrainEnabled,
            textDestructionEnabled = _textDestructionEnabled,
            gunEnabled = _gunEnabled,
            enemyAiEnabled = _enemyAiEnabled,
            enemyTracksPlayer = _enemyTracksPlayer,
            enemyProjectilesEnabled = _enemyProjectilesEnabled,
            partialDamageEnabled = _partialDamageEnabled,
            enemyShotRangeUnits = _enemyShotRangeUnits,
            playerMaxHealth = _playerMaxHealth,
            enemyShotDamage = _enemyShotDamage,
            playerShotPower = _playerShotPower,
            explosionsDamageText = _explosionsDamageText,
            onomatopoeiaEnabled = _onomatopoeiaEnabled,
            platformerScore = _platformerScore,
            platformerLives = _platformerLives,
            playerHealth = _playerHealth,
            platformerDeaths = _platformerDeaths,
            hudX = _platformerHud?.Position.X ?? 18f,
            hudY = _platformerHud?.Position.Y ?? 78f,
            actorSizeMultiplier = _actorSizeMultiplier,
            textUnitPixels = _textUnitPixels,
            worldObjects = _playfield.GetPlacedWorldObjects().Select(LevelWorldObject.FromWorldObject).ToList(),
            actors = _actors
                .Where(actor => (actor.Visible || actor.IsPlayable || boundTemplateIds.Contains(actor.EntityId))
                    && !_spawnedEnemies.ContainsKey(actor))
                .Select((actor, index) => LevelActor.FromActor(
                    actor,
                    index,
                    string.IsNullOrWhiteSpace(actor.AnimationSourceId)
                        ? GuessAnimationSourceId(actor.ActorName, actor.IsPlayable)
                        : actor.AnimationSourceId))
                .ToList(),
            enemySpawnBindings = _enemySpawnBindings
                .Select(pair => LevelEnemySpawnBinding.FromBinding(new EnemySpawnBinding(pair.Key, pair.Value)))
                .ToList()
        };

        LevelDocument document = LevelDocument.FromManifest(manifest);
        LevelRepository.SaveAtomic(outputPath, document);
        _session.Level.Bind(document);
        MarkSessionClean();
        string snapshotNote = string.IsNullOrWhiteSpace(sourceSnapshotPath)
            ? "No captured-page clone was available, so this level retains its existing external-source behavior."
            : $"Frozen working clone: {sourceSnapshotPath}";
        _inspectorText.Text = $"Level saved.\n\n{outputPath}\n\n{snapshotNote}\n\nPlaced objects, route markers, actors, gameplay rules, and playset settings were stored. The original document was not edited.";
    }

    private void LoadLevel()
    {
        string inputPath = GetDefaultLevelPath();
        if (!File.Exists(inputPath))
        {
            _inspectorText.Text = $"No saved level found yet.\n\nExpected:\n{inputPath}";
            return;
        }

        if (!LevelRepository.TryLoad(inputPath, out LevelDocument? document, out string loadError)
            || document is null)
        {
            _inspectorText.Text = $"Could not load level.\n\n{loadError}";
            return;
        }
        DackLevelManifest manifest = document.ToManifest();
        _session.Level.Bind(document);

        SetEditorMode(true);
        ResetEnemySpawnLifecycle(releasePoolOwnership: true);
        _enemySpawnBindings.Clear();
        _platformerSafetyFloor = manifest.safetyFloor;
        _textTerrainEnabled = manifest.textTerrainEnabled;
        _textDestructionEnabled = manifest.textDestructionEnabled;
        _gunEnabled = manifest.gunEnabled;
        _enemyAiEnabled = manifest.enemyAiEnabled;
        _enemyTracksPlayer = manifest.enemyTracksPlayer;
        _enemyProjectilesEnabled = manifest.enemyProjectilesEnabled;
        _partialDamageEnabled = manifest.partialDamageEnabled;
        _enemyShotRangeUnits = manifest.enemyShotRangeUnits <= 0 ? _enemyShotRangeUnits : manifest.enemyShotRangeUnits;
        _playerMaxHealth = manifest.playerMaxHealth <= 0 ? _playerMaxHealth : manifest.playerMaxHealth;
        _enemyShotDamage = manifest.enemyShotDamage <= 0 ? _enemyShotDamage : manifest.enemyShotDamage;
        _playerShotPower = manifest.playerShotPower <= 0 ? _playerShotPower : manifest.playerShotPower;
        _explosionsDamageText = manifest.explosionsDamageText;
        SetOnomatopoeiaEnabled(manifest.onomatopoeiaEnabled, markDirty: false);
        if (_onomatopoeiaToggleButton is not null)
            _onomatopoeiaToggleButton.Text = _onomatopoeiaEnabled ? "Onomatopoeia: On" : "Onomatopoeia: Off";
        PlatformerRuntime.RestoreProgress(
            manifest.platformerScore,
            manifest.platformerLives <= 0 ? 3 : manifest.platformerLives,
            manifest.playerHealth <= 0 ? _playerMaxHealth : Mathf.Min(manifest.playerHealth, _playerMaxHealth),
            _playerMaxHealth,
            manifest.platformerDeaths,
            "EDITOR");
        ClearEnemyShots();
        if (_platformerHud is not null && (manifest.hudX > 0 || manifest.hudY > 0))
            _platformerHud.Position = new Vector2(manifest.hudX, manifest.hudY);
        _actorSizeMultiplier = manifest.actorSizeMultiplier <= 0 ? _actorSizeMultiplier : manifest.actorSizeMultiplier;
        if (manifest.textUnitPixels > 0)
            _textUnitPixels = manifest.textUnitPixels;
        _playfield.TextUnitPixels = _textUnitPixels;
        if (_scaleSlider is not null)
            _scaleSlider.Value = _textUnitPixels;

        if (Enum.TryParse(manifest.platformerMode, out PlatformerMode loadedPlatformerMode))
            _platformerMode = loadedPlatformerMode;

        if (Enum.TryParse(manifest.playsetMode, out PlaysetMode loadedPlaysetMode))
            SetPlaysetMode(loadedPlaysetMode);

        bool restoredSnapshot = !string.IsNullOrWhiteSpace(manifest.sourceSnapshotPath)
            && _playfield.TryLoadCapturedPage(manifest.sourceSnapshotPath);
        _playfield.SetPlacedWorldObjects(manifest.worldObjects.Select(worldObject => worldObject.ToWorldObject()));
        RestoreLevelActors(manifest.actors);
        RestoreEnemySpawnBindings(manifest.enemySpawnBindings);
        ApplyActorScale();
        if (_playfield.HasStartMarker())
            SnapPlayerToStart();
        else if (_player is not null)
            _playerPosition = _player.Position;

        SyncEditorModeToScene();
        RefreshMotionText();
        _session.History.Clear();
        MarkSessionClean();
        RefreshCockpitStatus();
        string snapshotStatus = string.IsNullOrWhiteSpace(manifest.sourceSnapshotPath)
            ? "Legacy level: no frozen Snapshot reference was stored."
            : restoredSnapshot
                ? $"Restored frozen working clone: {manifest.sourceSnapshotName}"
                : $"Snapshot reference could not be restored: {manifest.sourceSnapshotPath}";
        _inspectorText.Text = $"Level loaded.\n\n{inputPath}\n\nRestored {manifest.worldObjects.Count} placed objects and {manifest.actors.Count} actors.\n{snapshotStatus}";
    }

    private bool TrySaveLevelSnapshotReference(string levelPath, out string resourcePath)
    {
        resourcePath = "";
        if (!_playfield.HasCapturedPage)
            return false;

        string levelStem = Path.GetFileNameWithoutExtension(levelPath);
        string fileName = $"{levelStem}-{DateTime.Now:yyyyMMdd-HHmmss-fff}.png";
        resourcePath = $"res://snapshots/levels/{fileName}";
        string absolutePath = ProjectSettings.GlobalizePath(resourcePath);
        Directory.CreateDirectory(Path.GetDirectoryName(absolutePath)!);
        if (_playfield.TrySaveWorkingSnapshot(absolutePath))
            return true;

        resourcePath = "";
        return false;
    }

    private string SaveLevelSnapshotReference(string levelPath)
        => TrySaveLevelSnapshotReference(levelPath, out string resourcePath) ? resourcePath : "";

    private void RestoreLevelActors(List<LevelActor> actors)
    {
        foreach (ActorView actor in _actors)
        {
            actor.Visible = actor.IsPlayable;
            if (!actor.IsPlayable)
                actor.AnimationSet = null;
        }

        foreach (LevelActor saved in actors)
        {
            if (saved.index < 0)
                continue;

            while (saved.index >= _actors.Count)
                CreateEnemySlot();

            ActorView actor = _actors[saved.index];
            if (!string.IsNullOrWhiteSpace(saved.entityId))
                actor.EntityId = saved.entityId;
            actor.ActorName = string.IsNullOrWhiteSpace(saved.name) ? actor.ActorName : saved.name;
            actor.AnimationSourceId = string.IsNullOrWhiteSpace(saved.animationSourceId) ? saved.animationSource : saved.animationSourceId;
            actor.NativeFacesRight = !actor.AnimationSourceId.Equals("mattz-cat-free", StringComparison.OrdinalIgnoreCase);
            actor.Visible = saved.visible || actor.IsPlayable;
            actor.FacingRight = saved.facingRight;
            actor.ManualPlacement = saved.manualPlacement;
            actor.ShotToughness = saved.shotToughness <= 0 ? DefaultEnemyShotToughness(actor.ActorName) : Mathf.Clamp(saved.shotToughness, 1, 9);
            actor.RadarRangeUnits = saved.radarRangeUnits <= 0 ? DefaultEnemyRadarRange(actor.ActorName) : Mathf.Clamp(saved.radarRangeUnits, 6f, 90f);
            actor.AiMode = Enum.TryParse(saved.aiMode, out ActorAiMode aiMode) ? aiMode : ActorAiMode.Default;
            actor.TextAware = saved.textAware;
            actor.CanFireProjectiles = saved.canFireProjectiles ?? DefaultEnemyCanFire(actor.ActorName);
            actor.ProjectileCardId = saved.projectileCardId;
            actor.EffectCardId = saved.effectCardId;
            actor.ActorTint = string.IsNullOrWhiteSpace(saved.tint) ? Colors.White : new Color("#" + saved.tint);
            actor.ActorOpacity = saved.opacity <= 0 ? 1f : Mathf.Clamp(saved.opacity, 0.1f, 1f);
            actor.ShadowEnabled = saved.shadowEnabled;
            actor.AmbientTarget = Enum.TryParse(saved.ambientTarget, out AmbientTargetMode ambientTarget) ? ambientTarget : AmbientTargetMode.Observe;
            actor.LaserOffsetDistance = saved.laserOffsetDistance <= 0 ? 140f : Mathf.Clamp(saved.laserOffsetDistance, 20f, 600f);
            actor.LaserOffsetAngleDegrees = Mathf.Clamp(saved.laserOffsetAngleDegrees, -180f, 180f);
            actor.BashText = saved.bashText;
            actor.WanderWhenIdle = saved.wanderWhenIdle;
            actor.NapWhenIdle = saved.napWhenIdle;
            actor.MotionState = Enum.TryParse(saved.motionState, out ActorMotionState motionState) ? motionState : ActorMotionState.Idle;
            actor.Position = new Vector2(saved.x, saved.y);
            actor.Size = new Vector2(saved.width, saved.height);
            actor.CustomMinimumSize = actor.Size;
            actor.AnimationSet = actor.AnimationSourceId switch
            {
                "stickman-v0.1" => SpriteAnimationSet.TryLoadStickman(),
                "stickman-v0.2" => SpriteAnimationSet.TryLoadStickmanV2(),
                "8-bit-dungeon-runner" => SpriteAnimationSet.TryLoadDungeonRunner(),
                "knight-player" => SpriteAnimationSet.TryLoadKnight(),
                "mattz-cat-free" => SpriteAnimationSet.TryLoadMattzCat(),
                "sunny-dragon-fly" => SpriteAnimationSet.TryLoadSunnyDragon(),
                "tgc-player" => SpriteAnimationSet.TryLoadGameCreatorPlayer(),
                "tgc-orange-worker" => SpriteAnimationSet.TryLoadTgcOrangeWorker(),
                "tgc-red-runner" => SpriteAnimationSet.TryLoadTgcRedRunner(),
                "tgc-blue-guard" => SpriteAnimationSet.TryLoadTgcBlueGuard(),
                "tgc-green-crawler" => SpriteAnimationSet.TryLoadTgcGreenCrawler(),
                "tgc-green-snake" => SpriteAnimationSet.TryLoadTgcGreenSnake(),
                "tgc-shooter-boss" => SpriteAnimationSet.TryLoadTgcShooterBoss(),
                "tgc-shooter-fleet" => SpriteAnimationSet.TryLoadTgcShooterFleet(),
                "battle-fleet-red-ship-01" => SpriteAnimationSet.TryLoadBattleFleetRedShip01(),
                _ => actor.AnimationSet
            };
        }

        SelectActor(_player);
    }

    private static string GetDefaultLevelPath()
    {
        string projectRoot = ProjectSettings.GlobalizePath("res://");
        return Path.GetFullPath(Path.Combine(projectRoot, "levels", "rad-test.dacklevel.json"));
    }

    private static string GetDefaultSnapshotPath()
    {
        return Path.Combine(GetSnapshotDirectory(), "rad-snapshot-latest.png");
    }

    private static string GetSnapshotDirectory()
    {
        string projectRoot = ProjectSettings.GlobalizePath("res://");
        return Path.GetFullPath(Path.Combine(projectRoot, "snapshots"));
    }

    private AnimationFrameRange FindTgcClipRange(AnimationFrameRange fallback, params string[] names)
    {
        int numberBase = Mathf.RoundToInt((float)(_tgcNumberBase?.Value ?? 0));
        int frameCount = Mathf.Max(0, _animationEditorFrameCount);
        foreach (TgcClipRow row in _tgcClipRowModels)
        {
            string normalized = NormalizeClipName(row.Name.Text);
            if (IsUnavailableClipRow(row))
                continue;

            foreach (string name in names)
            {
                if (normalized == NormalizeClipName(name))
                    return DisplayToInternalRange(EndpointRange(row.Start, row.End), numberBase, frameCount);
            }
        }

        return fallback;
    }

    private bool FindTgcClipPingPong(params string[] names)
    {
        foreach (TgcClipRow row in _tgcClipRowModels)
        {
            string normalized = NormalizeClipName(row.Name.Text);
            if (IsUnavailableClipRow(row))
                continue;

            foreach (string name in names)
            {
                if (normalized == NormalizeClipName(name))
                    return row.PingPong.ButtonPressed;
            }
        }

        return false;
    }

    private TgcClipRow? FindTgcClipRow(params string[] names)
    {
        foreach (TgcClipRow row in _tgcClipRowModels)
        {
            string normalized = NormalizeClipName(row.Name.Text);
            foreach (string name in names)
            {
                if (normalized == NormalizeClipName(name))
                    return row;
            }
        }

        return null;
    }

    private void UpdateTgcStripPreview()
    {
        if (_tgcStripPreview is null
            || _tgcNumberBase is null
            || _tgcClipRows is null)
        {
            return;
        }

        _tgcStripPreview.NumberBase = Mathf.RoundToInt((float)_tgcNumberBase.Value);
        _tgcStripPreview.FacingRight = _selectedActor?.FacingRight ?? true;
        _tgcStripPreview.SetLabels(GetTgcClipLabels());
    }

    private static AnimationFrameRange EndpointRange(LineEdit start, LineEdit end)
    {
        return new AnimationFrameRange(
            ParseEndpoint(start.Text),
            ParseEndpoint(end.Text)
        );
    }

    private static int ParseEndpoint(string text)
    {
        return int.TryParse(text.Trim(), out int value) ? value : 0;
    }

    private static bool IsDashEndpoint(LineEdit endpoint)
    {
        string value = endpoint.Text.Trim();
        return value == "-" || value == "â€”" || value == "â€“";
    }

    private static bool IsUnavailableClipRow(TgcClipRow row)
    {
        return IsDashEndpoint(row.Start) || IsDashEndpoint(row.End);
    }

    private static AnimationFrameRange DisplayToInternalRange(AnimationFrameRange editorRange, int numberBase, int frameCount)
    {
        if (frameCount <= 0)
            return new AnimationFrameRange(0, 0);

        int start = Mathf.Clamp(editorRange.Start - numberBase, 0, frameCount - 1);
        int end = Mathf.Clamp(editorRange.End - numberBase, 0, frameCount - 1);
        return new AnimationFrameRange(start, end);
    }

    private IReadOnlyList<AnimationClipLabel> GetTgcClipLabels()
    {
        List<AnimationClipLabel> labels = [];
        int numberBase = Mathf.RoundToInt((float)(_tgcNumberBase?.Value ?? 0));
        int frameCount = Mathf.Max(0, _animationEditorFrameCount);
        for (int i = 0; i < _tgcClipRowModels.Count; i++)
        {
            TgcClipRow row = _tgcClipRowModels[i];
            string name = string.IsNullOrWhiteSpace(row.Name.Text) ? $"Action {i + 1}" : row.Name.Text.Trim();
            if (IsUnavailableClipRow(row))
                continue;

            AnimationFrameRange internalRange = DisplayToInternalRange(EndpointRange(row.Start, row.End), numberBase, frameCount);
            TryBuildClipForRow(row, out AnimationClipDefinition clip, out _, out _);
            labels.Add(new AnimationClipLabel(
                name,
                internalRange,
                ClipColor(i),
                row.PingPong.ButtonPressed,
                row.Strobe.ButtonPressed,
                Mathf.Clamp(Mathf.RoundToInt((float)row.StrobeCount.Value), 0, 20),
                clip?.FrameSequence,
                clip?.Events
            ));
        }

        return labels;
    }

    private void AddTgcClipRow(string name, int start, int end, int maxFrame)
    {
        TgcClipRow row = BuildEditableClipRow(name, start, end, maxFrame);
        _tgcClipRowModels.Add(row);
        _tgcClipRows.AddChild(row.Row);
    }

    private void AddTgcClipRow(string name, string start, string end, int maxFrame)
    {
        TgcClipRow row = BuildEditableClipRow(name, 0, 0, maxFrame);
        row.Start.Text = start;
        row.End.Text = end;
        _tgcClipRowModels.Add(row);
        _tgcClipRows.AddChild(row.Row);
    }

    private string NextMissingPresetLabel()
    {
        foreach (string label in _tgcPresetLabels)
        {
            bool exists = _tgcClipRowModels.Any(row => NormalizeClipName(row.Name.Text) == NormalizeClipName(label));
            if (!exists)
                return label;
        }

        return $"Action {_tgcClipRowModels.Count + 1}";
    }

    private TgcClipRow BuildEditableClipRow(string name, int defaultStart, int defaultEnd, int maxFrame)
    {
        VBoxContainer row = new();
        row.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddThemeConstantOverride("separation", 2);
        HBoxContainer primaryRow = new();
        primaryRow.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        primaryRow.AddThemeConstantOverride("separation", 6);
        row.AddChild(primaryRow);

        LineEdit nameEdit = new()
        {
            Text = name,
            CustomMinimumSize = new Vector2(118, 30),
            PlaceholderText = "Label"
        };
        nameEdit.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        nameEdit.AddThemeFontSizeOverride("font_size", 12);
        StyleLightEditorLineEdit(nameEdit);
        nameEdit.TextChanged += _ =>
        {
            MarkSpriteStudioDraftDirty("Animation label renamed");
            UpdateTgcStripPreview();
        };
        primaryRow.AddChild(nameEdit);

        LineEdit start = ClipEndpointEdit(defaultStart, maxFrame);
        LineEdit end = ClipEndpointEdit(defaultEnd, maxFrame);
        start.TextChanged += text => OnClipEndpointTextChanged(start, end, text, maxFrame);
        end.TextChanged += text => OnClipEndpointTextChanged(end, start, text, maxFrame);
        primaryRow.AddChild(start);
        primaryRow.AddChild(end);

        CheckBox pingPong = new()
        {
            Text = "Ping",
            TooltipText = "PingPong: play forward, then reverse the frames.",
            CustomMinimumSize = new Vector2(58, 30),
            FocusMode = FocusModeEnum.None
        };
        StyleLightEditorCheckBox(pingPong);
        pingPong.Pressed += () =>
        {
            MarkSpriteStudioDraftDirty("Ping-pong changed");
            UpdateTgcStripPreview();
        };
        primaryRow.AddChild(pingPong);

        CheckBox strobe = new()
        {
            Text = "Strobe",
            TooltipText = "Strobe this label during test/play effects.",
            CustomMinimumSize = new Vector2(70, 30),
            FocusMode = FocusModeEnum.None
        };
        StyleLightEditorCheckBox(strobe);
        strobe.Pressed += () =>
        {
            MarkSpriteStudioDraftDirty("Strobe changed");
            UpdateTgcStripPreview();
        };
        primaryRow.AddChild(strobe);

        SpinBox strobeCount = ClipEndpointSpin(0, 20);
        strobeCount.TooltipText = "Strobe pulse count/intensity, 0-20.";
        strobeCount.ValueChanged += _ =>
        {
            MarkSpriteStudioDraftDirty("Strobe count changed");
            UpdateTgcStripPreview();
        };
        primaryRow.AddChild(strobeCount);

        HBoxContainer detailRow = new();
        detailRow.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        detailRow.AddThemeConstantOverride("separation", 6);
        row.AddChild(detailRow);

        Label sequenceLabel = new() { Text = "Sequence", CustomMinimumSize = new Vector2(62, 26) };
        sequenceLabel.AddThemeFontSizeOverride("font_size", 11);
        sequenceLabel.AddThemeColorOverride("font_color", new Color("#384552"));
        detailRow.AddChild(sequenceLabel);

        LineEdit sequence = new()
        {
            PlaceholderText = "blank = Start→End; or 2,7,8,9,8",
            CustomMinimumSize = new Vector2(180, 28),
            TooltipText = "Optional exact displayed-frame order. Commas or spaces are accepted; repeated and skipped frames are allowed. Ping appends the reverse path."
        };
        sequence.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        sequence.AddThemeFontSizeOverride("font_size", 11);
        StyleLightEditorLineEdit(sequence);
        detailRow.AddChild(sequence);

        Label eventsLabel = new() { Text = "Events", CustomMinimumSize = new Vector2(42, 26) };
        eventsLabel.AddThemeFontSizeOverride("font_size", 11);
        eventsLabel.AddThemeColorOverride("font_color", new Color("#384552"));
        detailRow.AddChild(eventsLabel);

        LineEdit events = new()
        {
            PlaceholderText = "3:Projectile=default-shot; 5:Sound=pew",
            CustomMinimumSize = new Vector2(230, 28),
            TooltipText = "Optional one-based playback position: EventKind=payload. Separate events with semicolons. Kinds: Sound, Projectile, HitboxOn, HitboxOff, Impact, Effect, Custom."
        };
        events.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        events.AddThemeFontSizeOverride("font_size", 11);
        StyleLightEditorLineEdit(events);
        detailRow.AddChild(events);

        TgcClipRow clipRow = new(row, nameEdit, start, end, pingPong, strobe, strobeCount, sequence, events);
        row.GuiInput += inputEvent =>
        {
            if (inputEvent is InputEventMouseButton mouseButton
                && mouseButton.ButtonIndex == MouseButton.Left
                && mouseButton.Pressed)
            {
                PreviewTgcClipRow(clipRow);
            }
        };
        nameEdit.FocusEntered += () => PreviewTgcClipRow(clipRow);
        start.FocusEntered += () => PreviewTgcClipRow(clipRow);
        end.FocusEntered += () => PreviewTgcClipRow(clipRow);
        sequence.TextChanged += _ => OnClipSequenceChanged(clipRow);
        events.TextChanged += _ => OnClipSequenceChanged(clipRow);
        sequence.FocusEntered += () => PreviewTgcClipRow(clipRow);
        events.FocusEntered += () => PreviewTgcClipRow(clipRow);
        return clipRow;
    }

    private void PreviewTgcClipRow(TgcClipRow row)
    {
        if (_spriteEditorPreview is null)
            return;

        if (IsUnavailableClipRow(row) || _animationEditorFrames.Length == 0)
        {
            _focusedClipRow = row;
            SpriteStudio.ClearFocus(FocusedClipDisplayName(row));
            RefreshFocusedClipLabel();
            _spriteEditorPreview.Actor = _selectedActor;
            _inspectorText.Text = $"{row.Name.Text} is unavailable for this character. Preview falls back to the selected actor's default idle animation.";
            return;
        }

        if (!TryBuildClipForRow(row, out AnimationClipDefinition clip, out SpriteFrame[] frames, out string error))
        {
            _focusedClipRow = row;
            SpriteStudio.ClearFocus(FocusedClipDisplayName(row));
            RefreshFocusedClipLabel();
            _inspectorText.Text = $"{FocusedClipDisplayName(row)} needs attention.\n\n{error}";
            return;
        }

        string label = FocusedClipDisplayName(row);
        _focusedClipRow = row;
        SpriteStudio.FocusClip(label, frames);
        RefreshFocusedClipLabel();
        _spriteEditorPreview.ShowFrames(frames, label);
        string eventSummary = clip.Events.Count == 0 ? "no timeline events" : $"{clip.Events.Count} timeline event(s)";
        _inspectorText.Text = $"Focused clip: {label}, {frames.Length} playback positions, {eventSummary}.\n\nUse Prev/Next Frame to inspect the exact sequence, or Play Clip to loop it.";
    }

    private SpriteFrame[] BuildFramesForClipRow(TgcClipRow row)
    {
        return TryBuildClipForRow(row, out _, out SpriteFrame[] frames, out _) ? frames : [];
    }

    private bool TryBuildClipForRow(
        TgcClipRow row,
        out AnimationClipDefinition clip,
        out SpriteFrame[] frames,
        out string error)
    {
        clip = null!;
        frames = [];
        error = "";
        if (_animationEditorFrames.Length == 0)
        {
            error = "This source has no imported frames.";
            return false;
        }
        if (IsUnavailableClipRow(row))
        {
            error = "This action is marked unavailable with a dash.";
            return false;
        }

        if (!TryGetInternalClipSequence(row, out int[] sequence, out error))
            return false;
        if (!TryParseTimelineEvents(row.Events.Text, sequence.Length, out List<AnimationTimelineEvent> events, out error))
            return false;

        clip = new AnimationClipDefinition(FocusedClipDisplayName(row), sequence, 10f, true, events);
        frames = clip.Resolve(_animationEditorFrames);
        return true;
    }

    private bool TryGetInternalClipSequence(TgcClipRow row, out int[] sequence, out string error)
    {
        sequence = [];
        error = "";
        int frameCount = _animationEditorFrames.Length;
        int numberBase = Mathf.RoundToInt((float)(_tgcNumberBase?.Value ?? 0));
        string text = row.Sequence.Text.Trim();
        IReadOnlyList<int> baseSequence;

        if (text.Length == 0)
        {
            AnimationFrameRange range = DisplayToInternalRange(EndpointRange(row.Start, row.End), numberBase, frameCount);
            int start = Mathf.Clamp(Mathf.Min(range.Start, range.End), 0, frameCount - 1);
            int end = Mathf.Clamp(Mathf.Max(range.Start, range.End), 0, frameCount - 1);
            baseSequence = AnimationClipDefinition.ExpandRange(start, end, false);
        }
        else
        {
            string[] tokens = text.Split([',', ' ', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (tokens.Length == 0)
            {
                error = "Sequence is empty. Clear the field to use Start→End, or enter displayed frame numbers.";
                return false;
            }

            List<int> parsed = new(tokens.Length);
            foreach (string token in tokens)
            {
                if (!int.TryParse(token, out int displayed))
                {
                    error = $"Sequence item “{token}” is not a frame number.";
                    return false;
                }

                int internalIndex = displayed - numberBase;
                if (internalIndex < 0 || internalIndex >= frameCount)
                {
                    error = $"Displayed frame {displayed} is outside {numberBase}–{numberBase + frameCount - 1}.";
                    return false;
                }
                parsed.Add(internalIndex);
            }
            baseSequence = parsed;
        }

        sequence = (row.PingPong.ButtonPressed
            ? AnimationClipDefinition.ExpandPingPong(baseSequence)
            : baseSequence).ToArray();
        return true;
    }

    private static bool TryParseTimelineEvents(
        string text,
        int sequenceLength,
        out List<AnimationTimelineEvent> events,
        out string error)
    {
        events = [];
        error = "";
        if (string.IsNullOrWhiteSpace(text))
            return true;

        foreach (string rawEntry in text.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            int colon = rawEntry.IndexOf(':');
            if (colon <= 0 || !int.TryParse(rawEntry[..colon].Trim(), out int editorPosition))
            {
                error = $"Event “{rawEntry}” needs a one-based playback position, such as 3:Projectile=default-shot.";
                return false;
            }
            if (editorPosition < 1 || editorPosition > sequenceLength)
            {
                error = $"Event position {editorPosition} is outside this clip’s 1–{sequenceLength} playback positions.";
                return false;
            }

            string eventText = rawEntry[(colon + 1)..].Trim();
            int equals = eventText.IndexOf('=');
            string kindText = (equals >= 0 ? eventText[..equals] : eventText)
                .Trim()
                .Replace("-", "", StringComparison.Ordinal)
                .Replace(" ", "", StringComparison.Ordinal);
            string payload = equals >= 0 ? eventText[(equals + 1)..].Trim() : "";
            if (!Enum.TryParse(kindText, true, out AnimationTimelineEventKind kind))
            {
                error = $"Unknown event kind “{kindText}”. Use Sound, Projectile, HitboxOn, HitboxOff, Impact, Effect, or Custom.";
                return false;
            }

            events.Add(new AnimationTimelineEvent(editorPosition - 1, kind, payload));
        }

        return true;
    }

    private static string FormatTimelineEvents(IEnumerable<AnimationTimelineEvent> events)
        => string.Join("; ", events.Select(item =>
            $"{item.SequenceIndex + 1}:{item.Kind}{(string.IsNullOrWhiteSpace(item.Payload) ? "" : "=" + item.Payload)}"));

    private void OnClipSequenceChanged(TgcClipRow row)
    {
        MarkSpriteStudioDraftDirty("Animation sequence or events changed");
        UpdateTgcStripPreview();
        if (ReferenceEquals(_focusedClipRow, row))
            PreviewTgcClipRow(row);
    }

    private void StepFocusedClipFrame(int delta)
    {
        if (_focusedClipRow is null)
        {
            _inspectorText.Text = "Click an animation label row first, then use Prev/Next Frame to inspect that sequence.";
            return;
        }

        _focusedClipFrames = BuildFramesForClipRow(_focusedClipRow);
        if (_focusedClipFrames.Length == 0)
        {
            RefreshFocusedClipLabel();
            _inspectorText.Text = $"{FocusedClipDisplayName(_focusedClipRow)} has no editable frames for this character.";
            return;
        }

        SpriteStudio.StepFocusedFrame(delta);

        string label = FocusedClipDisplayName(_focusedClipRow);
        _spriteEditorPreview.ShowFrames(_focusedClipFrames, label, _focusedClipFrameIndex);
        RefreshFocusedClipLabel();
        _inspectorText.Text = $"{label}: showing frame {_focusedClipFrameIndex + 1} of {_focusedClipFrames.Length}.\n\nThis is the focused animation sequence; edits should stay scoped to this clip.";
    }

    private void PlayFocusedClipSequence()
    {
        if (_focusedClipRow is null)
        {
            _inspectorText.Text = "Click an animation label row first, then Play Clip will loop only that sequence.";
            return;
        }

        string label = FocusedClipDisplayName(_focusedClipRow);
        SpriteStudio.FocusClip(label, BuildFramesForClipRow(_focusedClipRow));
        _spriteEditorPreview.ShowFrames(_focusedClipFrames, label);
        RefreshFocusedClipLabel();
        _inspectorText.Text = $"{label} is looping as the focused clip.";
    }

    private void RefreshFocusedClipLabel()
    {
        if (_focusedClipLabel is null)
            return;

        if (_focusedClipRow is null)
        {
            _focusedClipLabel.Text = "Focused clip: click an animation row";
            return;
        }

        string label = FocusedClipDisplayName(_focusedClipRow);
        string frame = _focusedClipFrameIndex >= 0 && _focusedClipFrames.Length > 0
            ? $"frame {_focusedClipFrameIndex + 1}/{_focusedClipFrames.Length}"
            : $"{_focusedClipFrames.Length} frame sequence";
        string draft = SpriteStudio.IsDirty ? "  •  UNSAVED DRAFT" : "";
        _focusedClipLabel.Text = $"Focused clip: {label}{draft}\n{frame}";
    }

    private static string FocusedClipDisplayName(TgcClipRow row)
    {
        return string.IsNullOrWhiteSpace(row.Name.Text) ? "Animation" : row.Name.Text.Trim();
    }

    private void OnClipEndpointTextChanged(LineEdit changed, LineEdit partner, string text, int maxFrame)
    {
        if (_syncingClipUnavailable)
            return;

        string value = text.Trim();
        if (value == "-" || value == "â€”" || value == "â€“")
        {
            _syncingClipUnavailable = true;
            changed.Text = "-";
            partner.Text = "-";
            _syncingClipUnavailable = false;
            MarkSpriteStudioDraftDirty("Animation availability changed");
            UpdateTgcStripPreview();
            return;
        }

        if (!int.TryParse(value, out int parsed))
        {
            UpdateTgcStripPreview();
            return;
        }

        int clamped = Mathf.Clamp(parsed, 0, Mathf.Max(0, maxFrame));
        if (clamped != parsed)
        {
            _syncingClipUnavailable = true;
            changed.Text = clamped.ToString();
            changed.CaretColumn = changed.Text.Length;
            _syncingClipUnavailable = false;
        }

        if (IsDashEndpoint(partner))
        {
            _syncingClipUnavailable = true;
            partner.Text = clamped.ToString();
            partner.CaretColumn = partner.Text.Length;
            _syncingClipUnavailable = false;
        }

        MarkSpriteStudioDraftDirty("Animation endpoints changed");
        UpdateTgcStripPreview();
    }

    private void MarkSpriteStudioDraftDirty(string reason)
    {
        SpriteStudio.MarkDirty(reason);
        RefreshFocusedClipLabel();
        RefreshCharacterWorkbenchStatus();
    }

    private static string NormalizeClipName(string value)
    {
        return value.Trim().ToLowerInvariant().Replace("_", " ").Replace("-", " ");
    }

    private static Color ClipColor(int index)
    {
        Color[] colors =
        [
            new Color("#5CB8A7"),
            new Color("#F4C95D"),
            new Color("#B56CFF"),
            new Color("#5CB8FF"),
            new Color("#FF5C35"),
            new Color("#FF2BD6"),
            new Color("#8A5A37"),
            new Color("#7EE787")
        ];

        return colors[index % colors.Length];
    }

    private void ForkSelected()
    {
        if (SpriteStudio.PixelPad.IsDirty)
        {
            _inspectorText.Text = "Apply or Cancel the live pixel draft before forking a sprite card.";
            RefreshSpritePadDraftStatus();
            return;
        }

        _selectedActor.Model = _selectedActor.Model.Fork();
        BindSpritePadToActor(_selectedActor);
        RefreshBindingText();
    }

    private bool BindSpritePadToActor(ActorView actor)
    {
        SpritePadDraftSession draft = SpriteStudio.PixelPad;
        if (!draft.TryBind(actor.EntityId, actor.Model))
        {
            _inspectorText.Text = $"The live pixel pad still has unapplied changes for {draft.TargetActorId}. Apply or Cancel them before editing another sprite.";
            RefreshSpritePadDraftStatus();
            return false;
        }

        _spritePad.Model = actor.Model;
        RefreshSpritePadDraftStatus();
        return true;
    }

    private void ApplySpritePadDraft()
    {
        IWorkspaceCommand? command = SpriteStudio.PixelPad.CreateApplyCommand();
        if (command is null)
        {
            _inspectorText.Text = "The live pixel draft is already clean.";
            RefreshSpritePadDraftStatus();
            return;
        }

        _session.Execute(command);
        _inspectorText.Text = "Live sprite pixels applied as one undoable workspace change. The source artwork remains untouched.";
        RefreshSpritePadDraftStatus();
    }

    private void CancelSpritePadDraft()
    {
        bool restored = SpriteStudio.PixelPad.Cancel();
        _inspectorText.Text = restored
            ? "Live pixel changes cancelled; the sprite was restored to its previous working pixels."
            : "The live pixel draft is already clean.";
        RefreshSpritePadDraftStatus();
    }

    private void ResetSelectedFigure()
    {
        SpritePadDraftSession draft = SpriteStudio.PixelPad;
        if (!draft.TryBind(_selectedActor.EntityId, _selectedActor.Model))
        {
            _inspectorText.Text = "Apply or Cancel the current live pixel draft before resetting another sprite.";
            RefreshSpritePadDraftStatus();
            return;
        }

        _selectedActor.Model.ResetToProcedural();
        _inspectorText.Text = "Procedural figure loaded into the live pixel draft. Apply or Cancel this change.";
        RefreshSpritePadDraftStatus();
    }

    private void RefreshSpritePadDraftStatus()
    {
        if (_spritePadDraftStatus is null)
            return;

        SpritePadDraftSession draft = SpriteStudio.PixelPad;
        _spritePadDraftStatus.Text = draft.IsDirty
            ? $"UNAPPLIED PIXELS  •  {draft.TargetActorId}"
            : "PIXEL DRAFT CLEAN";
        _spritePadDraftStatus.AddThemeColorOverride(
            "font_color",
            draft.IsDirty ? new Color("#B54835") : new Color("#52606D"));
    }

    private void RefreshBindingText()
    {
        int linkedActors = _actors.Count(actor => ReferenceEquals(actor.Model, _selectedActor.Model));
        _selectionLabel.Text = _selectedActor.ActorName;
        if (_characterNameEdit is not null && _characterNameEdit.Text != _selectedActor.ActorName)
        {
            _syncingCharacterName = true;
            _characterNameEdit.Text = _selectedActor.ActorName;
            _syncingCharacterName = false;
        }

        _bindingLabel.Text = linkedActors > 1
            ? $"LIVE LINK ACTIVE â€” edits update {linkedActors} actors instantly. Fork to make this actor independent."
            : "INDEPENDENT SPRITE â€” edits affect only this actor.";
    }

    private void InitializeGlobalHotkeys()
    {
        if (string.Equals(DisplayServer.GetName(), "headless", StringComparison.OrdinalIgnoreCase))
            return;

        _globalHotkeys = new WindowsGlobalHotkeyService();
        bool active = _globalHotkeys.Start(TimeSpan.FromSeconds(2));
        GD.Print($"DACK LO-0 | {_globalHotkeys.StatusText}");
        if (!active)
            GD.PushWarning("DACK LO-0 remains disabled because its global safety shortcuts are unavailable.");
    }

    private void ProcessGlobalHotkeys()
    {
        if (_globalHotkeys is null)
            return;

        if (_desktopOverlayActive && !_globalHotkeys.IsActive)
        {
            DisableDesktopOverlay("Live Overlay 0 closed automatically because its global safety shortcuts stopped.");
            return;
        }

        while (_globalHotkeys.TryDequeue(out DackGlobalHotkeyCommand command))
        {
            if (command == DackGlobalHotkeyCommand.Boss)
                ToggleBossMode();
            else if (command == DackGlobalHotkeyCommand.ToggleDesktopOverlay)
                ToggleDesktopOverlay();
            else if (command == DackGlobalHotkeyCommand.ToggleOverlayInteraction)
                ToggleOverlayInteraction();
            else if (command == DackGlobalHotkeyCommand.RefreshLiveSource)
                RequestLiveSourceRefresh();
        }
    }

    private void ToggleDesktopOverlay()
    {
        if (_desktopOverlayActive)
            DisableDesktopOverlay("Live Overlay 0 closed. DACK window state and pointer ownership were restored.");
        else
            EnableDesktopOverlay();
    }

    private void EnableDesktopOverlay()
    {
        if (_desktopOverlayActive)
            return;
        if (_globalHotkeys?.IsActive != true)
        {
            _inspectorText.Text = "Live Overlay 0 was not started: the global Boss/return shortcuts are unavailable. This is a deliberate fail-safe.";
            return;
        }

        Window root = GetWindow();
        if (!_desktopOverlayHost.TryEnter(root, 0, out string error))
        {
            _inspectorText.Text = $"Live Overlay 0 was not started. {error}";
            return;
        }

        _overlayWorkspaceWasVisible = _workspace.Visible;
        _overlayBossWasVisible = _bossOverlay.Visible;
        _overlayBossModeWasActive = _bossMode;
        _overlayLaunchWasVisible = _launchScreen.Visible;
        _overlayLaunchWasActive = _launchScreenActive;
        _overlayCockpitWindowWasVisible = _cockpitWindow?.Visible == true;
        _overlayWorkshopWasVisible = _snapshotWorkshop?.Visible == true;

        _desktopOverlaySurface ??= CreateDesktopOverlaySurface();
        _desktopOverlaySurface.ConfigureDesktop(
            _desktopOverlayHost.ScreenPosition,
            _desktopOverlayHost.ScreenSize,
            _desktopOverlayHost.UsableScreenRect);
        if (_playfield.TryCreateLiveTextSurfaceMap(out LiveTextSurfaceMap? liveTextMap))
            _desktopOverlaySurface.BindTextSurfaceMap(liveTextMap);
        else
            _desktopOverlaySurface.BindTextSurfaceMap(null);
        _desktopOverlaySurface.Suspended = false;
        _desktopOverlaySurface.InteractionMode = false;
        _desktopOverlaySurface.Visible = true;

        ActorView? configuredCat = _actors.FirstOrDefault(IsDeskCat);
        if (configuredCat is not null)
        {
            _desktopOverlaySurface.Cat.AmbientTarget = configuredCat.AmbientTarget;
            _desktopOverlaySurface.Cat.LaserOffsetDistance = configuredCat.LaserOffsetDistance;
            _desktopOverlaySurface.Cat.LaserOffsetAngleDegrees = configuredCat.LaserOffsetAngleDegrees;
            _desktopOverlaySurface.Cat.BashText = configuredCat.BashText;
            _desktopOverlaySurface.Cat.WanderWhenIdle = configuredCat.WanderWhenIdle;
            _desktopOverlaySurface.Cat.NapWhenIdle = configuredCat.NapWhenIdle;
            _desktopOverlaySurface.Cat.TextAware = configuredCat.TextAware;
        }

        PresentationSafety.EnterOverlay();
        _desktopParked = false;
        _launchScreenActive = false;
        _workspace.Visible = false;
        _bossOverlay.Visible = false;
        _launchScreen.Visible = false;
        if (_snapshotWorkshop is not null)
            _snapshotWorkshop.Visible = false;
        _catBehaviorPopup?.Hide();
        if (_cockpitWindow is not null)
            _cockpitWindow.Visible = _dualMonitorLayout && _overlayCockpitWindowWasVisible;

        _inspectorText.Text = "Live Overlay active on desktop 0. The cat and pointer diagnostic are rendered without a screenshot. "
            + _desktopOverlaySurface.TextMapStatus
            + ". Ctrl+Alt+B hides everything; Ctrl+Alt+O returns to DACK.";
        RefreshCockpitStatus();
        UpdateCursorMode();
    }

    private DesktopOverlaySurface CreateDesktopOverlaySurface()
    {
        DesktopOverlaySurface surface = new()
        {
            Visible = false,
            MouseFilter = MouseFilterEnum.Ignore
        };
        surface.CatInspectionRequested += InspectOverlayCat;
        surface.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(surface);
        return surface;
    }

    private void DisableDesktopOverlay(string status)
    {
        if (!_desktopOverlayActive && !_desktopOverlayHost.IsActive)
            return;

        CancelLiveSourceRefresh();
        EndOverlayInteraction("Live Overlay interaction closed.", restoreSelection: true);

        // Visuals disappear before the native window is made interactive.
        if (_desktopOverlaySurface is not null)
        {
            _desktopOverlaySurface.Suspended = true;
            _desktopOverlaySurface.Visible = false;
        }

        _desktopOverlayHost.Restore(GetWindow());
        PresentationSafety.ExitOverlay(_overlayBossModeWasActive);
        _launchScreenActive = _overlayLaunchWasActive;
        _workspace.Visible = _overlayWorkspaceWasVisible;
        _bossOverlay.Visible = _overlayBossWasVisible;
        _launchScreen.Visible = _overlayLaunchWasVisible;
        if (_snapshotWorkshop is not null)
            _snapshotWorkshop.Visible = _overlayWorkshopWasVisible;
        if (_cockpitWindow is not null)
            _cockpitWindow.Visible = _overlayCockpitWindowWasVisible;
        _inspectorText.Text = status;
        SyncEditorModeToScene();
        RefreshCockpitStatus();
        UpdateCursorMode();
    }

    private void RequestLiveSourceRefresh()
    {
        if (!_desktopOverlayActive || _desktopOverlaySurface is null)
        {
            _inspectorText.Text = "Live Source refresh requires the monitor-0 overlay. Start it with Ctrl+Alt+O, arrange the source, then press Ctrl+Alt+R.";
            return;
        }
        if (_bossMode)
        {
            _inspectorText.Text = "Restore DACK from Boss mode before requesting a Live Source refresh.";
            return;
        }
        if (_globalHotkeys?.RefreshAvailable != true)
        {
            _inspectorText.Text = "Live Source refresh is unavailable because Ctrl+Alt+R could not be registered.";
            return;
        }
        if (_liveRefreshInProgress || _liveRefreshCandidate is not null)
            return;

        if (_overlayInteractionMode)
            EndOverlayInteraction("Preparing a clean monitor capture.");
        _desktopOverlaySurface.Suspended = true;
        if (!PresentationSafety.TryBeginRefresh(2))
            return;
        _inspectorText.Text = "Live Source refresh requested. DACK visuals are temporarily hidden; capturing monitor 0 once, then analyzing a candidate Snapshot.";
        RefreshCockpitStatus();
    }

    private void ProcessLiveSourceRefresh()
    {
        if (!_liveRefreshInProgress)
            return;
        if (!PresentationSafety.AdvanceRefreshCaptureDelay())
            return;
        try
        {
            Image? capture = DisplayServer.ScreenGetImage(0);
            if (_desktopOverlaySurface is not null)
            {
                _desktopOverlaySurface.Suspended = false;
                _desktopOverlaySurface.Visible = true;
            }
            if (capture is null || capture.IsEmpty())
            {
                _inspectorText.Text = "Monitor 0 capture failed. The previous Snapshot and text map remain active.";
                return;
            }

            string sourceName = $"Live Monitor 0 — {DateTime.Now:yyyy-MM-dd HH-mm-ss}";
            CapturedPageFrame? candidate = CapturedPageImportModule.CreateFromImage(capture, sourceName);
            if (candidate is null)
            {
                _inspectorText.Text = "The captured frame could not be admitted. The previous Snapshot and text map remain active.";
                return;
            }

            PresentationSafety.PresentCandidate(candidate);
            ShowLiveRefreshReview(candidate);
        }
        catch (Exception exception)
        {
            if (_desktopOverlaySurface is not null)
                _desktopOverlaySurface.Suspended = false;
            PresentationSafety.CancelRefresh("Snapshot refresh failed");
            GD.PushError($"Live Source refresh failed: {exception}");
            _inspectorText.Text = $"Live Source refresh failed safely: {exception.Message}. The previous Snapshot remains active.";
        }
    }

    private void ShowLiveRefreshReview(CapturedPageFrame candidate)
    {
        BeginOverlayInteraction();
        if (!_overlayInteractionMode)
        {
            PresentationSafety.CancelRefresh("Snapshot candidate review unavailable");
            _inspectorText.Text = "The candidate was analyzed but could not be reviewed because Interaction Mode is unavailable. The previous Snapshot remains active.";
            return;
        }

        PresentationSafety.ExtendInteraction(45.0);
        AnalysisRevision analysis = candidate.Analysis;
        _liveRefreshDialog = new ConfirmationDialog
        {
            Title = "Review Live Source Refresh",
            DialogText = $"A new immutable monitor-0 Snapshot candidate is ready.\n\n"
                + $"Native size: {candidate.PixelSize.X} × {candidate.PixelSize.Y}\n"
                + $"Words: {analysis.OfKind(AnalysisRegionKind.Word).Count}\n"
                + $"Text lines: {analysis.OfKind(AnalysisRegionKind.Line).Count}\n"
                + $"Paragraphs: {analysis.OfKind(AnalysisRegionKind.Paragraph).Count}\n"
                + $"Visual/UI regions: {analysis.OfKind(AnalysisRegionKind.VisualElement).Count + analysis.OfKind(AnalysisRegionKind.UiObject).Count}\n\n"
                + "Apply replaces the active working Snapshot and atomically rebinds the live cat map. Keep Current discards this candidate. The external desktop is never edited.",
            OkButtonText = "Apply New Snapshot",
            CancelButtonText = "Keep Current",
            Exclusive = true,
            Transient = true
        };
        _liveRefreshDialog.Confirmed += ApplyLiveRefreshCandidate;
        _liveRefreshDialog.Canceled += DiscardLiveRefreshCandidate;
        AddChild(_liveRefreshDialog);
        _liveRefreshDialog.PopupCentered(new Vector2I(680, 390));
        _inspectorText.Text = "Live Source candidate ready for review. Nothing has changed yet.";
    }

    private void ApplyLiveRefreshCandidate()
    {
        CapturedPageFrame? candidate = PresentationSafety.TakeCandidate();
        if (candidate is null)
            return;

        CloseLiveRefreshDialog(discardCandidate: false);
        _playfield.CommitCapturedPage(candidate);
        if (_playfield.TryCreateLiveTextSurfaceMap(out LiveTextSurfaceMap? map))
            _desktopOverlaySurface?.BindTextSurfaceMap(map);

        try
        {
            string directory = GetSnapshotDirectory();
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, $"live-monitor0-{DateTime.Now:yyyyMMdd-HHmmss-fff}.png");
            candidate.OriginalImage.SavePng(path);
        }
        catch (Exception exception)
        {
            GD.PushWarning($"Live Snapshot history copy could not be written: {exception.Message}");
        }

        RefreshPlayfieldProfile();
        MarkSessionDirty("Applied a new explicit Live Source Snapshot");
        string mapStatus = _desktopOverlaySurface?.TextMapStatus ?? "No overlay text map";
        EndOverlayInteraction($"Live Source Snapshot applied. {mapStatus}. Continuous capture remains off.");
    }

    private void DiscardLiveRefreshCandidate()
    {
        CloseLiveRefreshDialog(discardCandidate: true);
        EndOverlayInteraction("Live Source candidate discarded. The prior Snapshot, clone, and text map remain active.");
    }

    private void CloseLiveRefreshDialog(bool discardCandidate)
    {
        ConfirmationDialog? dialog = _liveRefreshDialog;
        _liveRefreshDialog = null;
        if (dialog is not null)
        {
            dialog.Hide();
            dialog.QueueFree();
        }
        if (discardCandidate)
            PresentationSafety.CancelRefresh("Snapshot candidate discarded");
    }

    private void CancelLiveSourceRefresh()
    {
        PresentationSafety.CancelRefresh();
        CloseLiveRefreshDialog(discardCandidate: true);
        if (_desktopOverlaySurface is not null && !_bossMode)
            _desktopOverlaySurface.Suspended = false;
    }

    private void ToggleOverlayInteraction()
    {
        if (!_desktopOverlayActive)
        {
            _inspectorText.Text = "Start Live Overlay 0 with Ctrl+Alt+O before arming interaction.";
            return;
        }

        if (_overlayInteractionMode)
            EndOverlayInteraction("Interaction released; the live desktop is click-through again.");
        else
            BeginOverlayInteraction();
    }

    private void BeginOverlayInteraction()
    {
        if (_globalHotkeys?.InteractionAvailable != true)
        {
            _inspectorText.Text = "Live interaction is unavailable because Ctrl+Alt+I could not be registered. Passive overlay remains safe.";
            return;
        }
        if (_desktopOverlaySurface is null || !PresentationSafety.TryArmInteraction(OverlayInteractionTimeoutSeconds))
            return;
        if (!_desktopOverlayHost.SetInteractionMode(GetWindow(), true))
        {
            PresentationSafety.ReleaseInteraction("Native desktop interaction could not be armed");
            return;
        }
        _overlayPreviousSelectedActor = _selectedActor;
        _desktopOverlaySurface.InteractionMode = true;
        _inspectorText.Text = "Live interaction armed for 20 seconds. Right-click or drag the cat. Esc or Ctrl+Alt+I immediately restores desktop passthrough.";
        RefreshCockpitStatus();
        UpdateCursorMode();
    }

    private void EndOverlayInteraction(string status, bool restoreSelection = true)
    {
        if (!_overlayInteractionMode)
            return;

        if (_liveRefreshDialog is not null)
            CloseLiveRefreshDialog(discardCandidate: true);
        _catBehaviorPopup?.Hide();
        if (_desktopOverlaySurface is not null)
        {
            ActorView? persistentCat = _actors.FirstOrDefault(IsDeskCat);
            if (persistentCat is not null)
            {
                persistentCat.AmbientTarget = _desktopOverlaySurface.Cat.AmbientTarget;
                persistentCat.LaserOffsetDistance = _desktopOverlaySurface.Cat.LaserOffsetDistance;
                persistentCat.LaserOffsetAngleDegrees = _desktopOverlaySurface.Cat.LaserOffsetAngleDegrees;
                persistentCat.BashText = _desktopOverlaySurface.Cat.BashText;
                persistentCat.WanderWhenIdle = _desktopOverlaySurface.Cat.WanderWhenIdle;
                persistentCat.NapWhenIdle = _desktopOverlaySurface.Cat.NapWhenIdle;
                persistentCat.TextAware = _desktopOverlaySurface.Cat.TextAware;
            }
        }
        if (_desktopOverlaySurface is not null)
            _desktopOverlaySurface.InteractionMode = false;
        _desktopOverlayHost.SetInteractionMode(GetWindow(), false);
        PresentationSafety.ReleaseInteraction(status);
        if (restoreSelection && _overlayPreviousSelectedActor is not null && _actors.Contains(_overlayPreviousSelectedActor))
            SelectActor(_overlayPreviousSelectedActor);
        _overlayPreviousSelectedActor = null;
        _inspectorText.Text = status;
        RefreshCockpitStatus();
        UpdateCursorMode();
    }

    private void InspectOverlayCat(ActorView cat)
    {
        if (!_overlayInteractionMode)
            return;

        PresentationSafety.ExtendInteraction(OverlayInteractionTimeoutSeconds);
        InspectActor(cat);
    }

    private void ToggleBossMode()
    {
        if (_desktopOverlayActive)
        {
            if (_liveRefreshInProgress || _liveRefreshCandidate is not null)
                CancelLiveSourceRefresh();
            if (_overlayInteractionMode)
                EndOverlayInteraction("Interaction released by Boss.");
            PresentationSafety.SetBoss(!_bossMode);
            if (_bossMode)
                StopAllAudio();
            if (_desktopOverlaySurface is not null)
                _desktopOverlaySurface.Suspended = _bossMode;
            if (_cockpitWindow is not null)
                _cockpitWindow.Visible = !_bossMode && _overlayCockpitWindowWasVisible;
            RefreshUiState();
            UpdateCursorMode();
            return;
        }

        DismissLaunchScreen();
        PresentationSafety.SetBoss(!_bossMode);
        if (_bossMode)
            StopAllAudio();
        _workspace.Visible = !_bossMode;
        _bossOverlay.Visible = _bossMode;
        RefreshUiState();
        UpdateCursorMode();
    }

    private void ToggleSpritePanel()
    {
        DismissLaunchScreen();
        bool opening = !_sidebar.Visible;
        _sidebar.Visible = opening;
        if (_playfieldFrame is not null)
            _playfieldFrame.Visible = !opening;
        _spritePanelButton.Text = _sidebar.Visible ? "Hide Sprite Pad" : "Show Sprite Pad";

        if (opening && _cockpit is not null && _cockpit.Visible)
        {
            _soundCardPlayer.StopAll();
            _cockpit.Visible = false;
            _brickbatOverlay.HudEditable = false;
            SyncEditorModeToScene();
            _playfield.QueueRedraw();
        }

        UpdateCursorMode();
    }

    private void CloseSpritePanel()
    {
        if (_sidebar is null)
            return;

        _sidebar.Visible = false;
        if (_playfieldFrame is not null)
            _playfieldFrame.Visible = true;
        if (_spritePanelButton is not null)
            _spritePanelButton.Text = "Show Sprite Pad";
        RefreshUiState();
        UpdateCursorMode();
    }

    private void ToggleCockpit()
    {
        DismissLaunchScreen();
        bool anyEditorSurfaceVisible = _cockpit.Visible
            || _floatingInspector is { Visible: true }
            || _sidebar is { Visible: true }
            || _snapshotWorkshop is { Visible: true };
        if (anyEditorSurfaceVisible)
        {
            _soundCardPlayer.StopAll();
            if (_snapshotWorkshop is { Visible: true })
                CloseSnapshotWorkshop();
            if (_floatingInspector is { Visible: true })
                CloseFloatingInspector();
            if (_sidebar is { Visible: true })
                CloseSpritePanel();
            _cockpit.Visible = false;
        }
        else
        {
            _cockpit.Visible = true;
            FitCockpitToViewport();
            PlaySound("document-book-open");
        }

        SyncEditorModeToScene();
        _playfield.QueueRedraw();
        RefreshCockpitStatus();
        RefreshUiState();
        UpdateCursorMode();
    }

    private void ToggleBuildPlayMode()
    {
        if (_editorMode)
        {
            _simulationStopped = false;
            SetEditorMode(false);
            return;
        }

        SetEditorMode(true);
        _cockpit.Visible = true;
        FitCockpitToViewport();
        _brickbatOverlay.HudEditable = true;
        PlaySound("document-book-open");
        SyncEditorModeToScene();
        RefreshCockpitStatus();
        UpdateCursorMode();
    }

    private void EnterPlayMode()
    {
        DismissLaunchScreen();
        _simulationStopped = false;
        if (!_editorMode && !_simulationFrozen)
        {
            _cockpit.Visible = false;
            SyncEditorModeToScene();
            RefreshCockpitStatus();
            UpdateCursorMode();
            return;
        }

        SetEditorMode(false);
    }

    private void EnterEditMode()
    {
        DismissLaunchScreen();
        if (!_editorMode)
            SetEditorMode(true);

        _cockpit.Visible = true;
        FitCockpitToViewport();
        SyncEditorModeToScene();
        RefreshCockpitStatus();
        RefreshUiState();
        UpdateCursorMode();
    }

    private void ToggleSimulationFreeze()
    {
        if (_simulationStopped)
        {
            _inspectorText.Text = "Simulation is stopped. Press F6 to return to Play mode.";
            RefreshCockpitStatus();
            return;
        }

        if (_editorMode)
        {
            _simulationFrozen = true;
            _inspectorText.Text = "Simulation is already frozen in Build mode.";
        }
        else
        {
            _simulationFrozen = !_simulationFrozen;
            _inspectorText.Text = _simulationFrozen
                ? "Simulation frozen. Press F7 to resume."
                : "Simulation resumed.";
        }

        SyncEditorModeToScene();
        RefreshCockpitStatus();
        RefreshPlatformerHud();
        UpdateCursorMode();
    }

    private void StopSimulation()
    {
        SetEditorMode(true);
        _simulationStopped = true;
        _cockpit.Visible = true;
        FitCockpitToViewport();
        _brickbatOverlay.HudEditable = true;
        _inspectorText.Text = "Simulation stopped. Build mode is active and the current level remains intact. Press F6 to run it again.";
        SyncEditorModeToScene();
        RefreshCockpitStatus();
        UpdateCursorMode();
    }

    private void ReturnToDesktop()
    {
        DismissLaunchScreen();
        StopAllAudio();
        _simulationFrozen = true;
        _desktopParked = true;
        _cockpit.Visible = false;
        _sidebar.Visible = false;
        _playfieldFrame.Visible = true;
        _brickbatOverlay.HudEditable = false;
        _workspace.Visible = false;
        _launchScreenActive = true;
        _launchScreen.Visible = true;
        _launchHint.Text = "DACK parked — press Esc, F6, or F7 to return to your desktop game session";
        SyncEditorModeToScene();
        UpdateCursorMode();
    }

    private void ResetSession()
    {
        SetEditorMode(true);
        _simulationStopped = false;
        _playfield.ResetDocumentImage();
        ClearPlayerShots();
        ClearEnemyShots();
        _impactEffects.Clear();
        ResetCurrentPlayset(_playsetMode);
        _inspectorText.Text = $"{PlaysetModeLabel(_playsetMode)} reset. The working clone returned to its captured Snapshot; placed cards and level structure remain.";
        SyncEditorModeToScene();
        RefreshCockpitStatus();
        RefreshPlatformerHud();
    }

    private void ResetGameplayFromHotkey()
    {
        _simulationStopped = false;
        _simulationFrozen = false;
        _desktopParked = false;
        _playfield.ResetDocumentImage();
        ClearPlayerShots();
        ClearEnemyShots();
        _impactEffects.Clear();
        _enemyVelocities.Clear();
        _enemyPatrolDirections.Clear();
        foreach (ActorView enemy in _actors.Where(actor => !actor.IsPlayable))
        {
            enemy.Visible = true;
            if (enemy.HomePosition != Vector2.Zero)
                enemy.Position = enemy.HomePosition;
        }
        ResetEnemySpawnLifecycle();
        _defeatedEnemies.Clear();
        _enemyHealth.Clear();
        PlatformerRuntime.ResetForNewRun();
        ResetCurrentPlayset(_playsetMode);
        SyncEditorModeToScene();
        RefreshCockpitStatus();
        RefreshPlatformerHud("RESET");
        UpdateCursorMode();
    }

    private void SaveSnapshot()
    {
        string directory = GetSnapshotDirectory();
        Directory.CreateDirectory(directory);
        string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        string outputPath = Path.Combine(directory, $"rad-snapshot-{stamp}.png");
        int collision = 2;
        while (File.Exists(outputPath))
            outputPath = Path.Combine(directory, $"rad-snapshot-{stamp}-{collision++}.png");

        if (!_playfield.TrySaveWorkingSnapshot(outputPath))
        {
            _inspectorText.Text = "Snapshot could not be saved because no captured playfield is available.";
            return;
        }

        DackSnapshotManifest manifest = new()
        {
            format = "dacksnapshot",
            version = 1,
            imagePath = Path.GetRelativePath(ProjectSettings.GlobalizePath("res://"), outputPath).Replace('\\', '/'),
            sourceName = _playfield.CapturedPageSourceName,
            playsetMode = _playsetMode.ToString(),
            nativeWidth = _playfield.CapturedPageSize.X,
            nativeHeight = _playfield.CapturedPageSize.Y,
            snapshotId = _playfield.SnapshotId,
            analysisRevisionId = _playfield.AnalysisRevisionId,
            analysisAlgorithmVersion = _playfield.AnalysisAlgorithmVersion
        };
        string metadataPath = Path.ChangeExtension(outputPath, ".json");
        File.WriteAllText(metadataPath, JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));
        string latestPath = GetDefaultSnapshotPath();
        File.Copy(outputPath, latestPath, true);
        File.Copy(metadataPath, Path.ChangeExtension(latestPath, ".json"), true);
        _session.Workspace.BindSnapshot(new WorkspaceSnapshotIdentity(
            manifest.snapshotId,
            manifest.analysisRevisionId,
            manifest.sourceName));
        _simulationFrozen = true;
        SyncEditorModeToScene();
        _inspectorText.Text = $"Snapshot saved.\n\n{outputPath}\n\nThe original source remains untouched; this native-resolution working clone is now the level's reusable Snapshot.";
        RefreshCockpitStatus();
    }

    private void FitCockpitToViewport()
    {
        if (_cockpit is null || _playfield is null)
            return;

        Vector2 available = _dualMonitorLayout && _cockpitWindow is not null
            ? _cockpitWindow.Size
            : _playfield.Size;
        if (available.X <= 0 || available.Y <= 0)
            available = GetViewportRect().Size;

        if (_dualMonitorLayout)
        {
            _cockpit.Position = Vector2.Zero;
            _cockpit.Size = available;
            _cockpit.CustomMinimumSize = Vector2.Zero;
            return;
        }

        const float edge = 8f;
        Vector2 desired = new(
            Mathf.Max(620f, available.X - edge * 2f),
            Mathf.Max(360f, available.Y - edge * 2f)
        );
        _cockpit.Size = desired;
        _cockpit.CustomMinimumSize = Vector2.Zero;
        _cockpit.Position = new Vector2(edge, edge);
    }

    private void SetEditorMode(bool enabled)
    {
        if (enabled)
            _session.Play.EnterEdit();
        else
            _session.Play.EnterPlay();
        SyncEditorModeToScene();
        if (_editorMode)
        {
            ClearEnemyShots();
            _enemyVelocities.Clear();
            _enemyPatrolDirections.Clear();
            foreach (ActorView enemy in _defeatedEnemies)
                enemy.Visible = true;
            _defeatedEnemies.Clear();
            ResetEnemySpawnLifecycle();
            _enemyHealth.Clear();
            PlatformerRuntime.EnterEditor();
            _inspectorText.Text = "Editor mode enabled.\n\nMarkers, enemies, and toolkit objects are draggable/scalable. Enemy AI and shots are paused for safe layout.";
        }
        else
        {
            ResetEnemySpawnLifecycle();
            _soundCardPlayer.StopAll();
            _cockpit.Visible = false;
            CloseFloatingInspector();
            CloseSpritePanel();
            PlatformerRuntime.EnterPlay();
            ClearPlayerShots();
            ClearEnemyShots();
            _enemyVelocities.Clear();
            _enemyPatrolDirections.Clear();
            _defeatedEnemies.Clear();
            _enemyHealth.Clear();
            SnapPlayerToStart();
            _inspectorText.Text = "Play mode enabled.\n\nStart Point is honored, editor-only markers are hidden, enemy AI/projectiles can run, and collisions count.";
        }

        SyncEditorModeToScene();
        RefreshSessionModeUi();
        RefreshPlatformerHud();
        UpdateCursorMode();
    }

    private void SyncEditorModeToScene()
    {
        // The captured screen owns every pixel during play. Authoring chrome
        // returns only in Build mode; playsets that genuinely use pointing can
        // opt into the cursor separately without restoring the menu strip.
        if (_playsetToolbar is not null)
            _playsetToolbar.Visible = _editorMode && _cockpit.Visible && !_launchScreenActive && !_bossMode;

        _playfield.EditorMode = _editorMode;
        _playfield.ShowEditorOnlyObjects = _editorMode;
        _playfield.SimulationPaused = _simulationFrozen;
        bool hudEditing = _editorMode && _cockpit.Visible && !_sidebar.Visible;
        if (_platformerHud is not null)
            _platformerHud.HudEditable = hudEditing;
        _brickbatOverlay.HudEditable = hudEditing;
        _brickbatOverlay.Paused = _editorMode || _simulationFrozen || _playsetMode != PlaysetMode.Brickbat;
        if (_pinballOverlay is not null)
        {
            _pinballOverlay.HudEditable = hudEditing;
            _pinballOverlay.Paused = _editorMode || _simulationFrozen || _playsetMode != PlaysetMode.Pinball;
        }

        foreach (ActorView actor in _actors)
        {
            actor.EditorMode = _editorMode;
            actor.AnimationPaused = _simulationFrozen && !_editorMode;
        }

        if (_player is not null)
            _player.CanDragPlayableInEditor = _editorMode && !_playfield.HasStartMarker();

        if (_cockpitWindow is not null)
            _cockpitWindow.Visible = _dualMonitorLayout
                && (_cockpit.Visible || _snapshotWorkshop is { Visible: true })
                && !_bossMode
                && !_desktopParked
                && !_launchScreenActive
                && (!_desktopOverlayActive || _overlayCockpitWindowWasVisible);

        RefreshUiState();
    }

    private void RefreshUiState()
    {
        if (_workspace is null)
            return;

        DackOwnedSurface surface = _sidebar is not null && _sidebar.Visible
            ? DackOwnedSurface.SpriteStudio
            : _cockpit is not null && _cockpit.Visible
                ? DackOwnedSurface.Cockpit
                : DackOwnedSurface.Canvas;

        DackSimulationState simulation = _simulationStopped
            ? DackSimulationState.Stopped
            : _simulationFrozen
                ? DackSimulationState.Frozen
                : DackSimulationState.Running;

        _uiState.Set(
            simulation,
            _editorMode ? DackAuthoringMode.Build : DackAuthoringMode.Play,
            surface,
            _bossMode ? DackSafetyState.Boss : DackSafetyState.Normal);
    }

    private void TogglePlaysetToolbar()
    {
        bool launchWasActive = _launchScreenActive;
        DismissLaunchScreen();
        if (!_editorMode)
        {
            UpdateCursorMode();
            return;
        }

        _playsetToolbar.Visible = true;
        if (launchWasActive)
        {
            for (int i = 1; i < _playsetToolbarRow.GetChildCount(); i++)
                _playsetToolbarRow.GetChild<Control>(i).Visible = true;

            _playsetToolbarToggle.Text = "-";
            UpdateCursorMode();
            return;
        }

        bool collapsed = _playsetToolbarRow.GetChildCount() > 1 && _playsetToolbarRow.GetChild<Button>(1).Visible;

        for (int i = 1; i < _playsetToolbarRow.GetChildCount(); i++)
            _playsetToolbarRow.GetChild<Control>(i).Visible = !collapsed;

        _playsetToolbarToggle.Text = collapsed ? "+" : "-";
        UpdateCursorMode();
    }

    private void SetOnomatopoeiaEnabled(bool enabled, bool markDirty = true)
    {
        _onomatopoeiaEnabled = enabled;
        if (_playfield is not null)
            _playfield.OnomatopoeiaEnabled = enabled;
        if (_brickbatOverlay is not null)
            _brickbatOverlay.OnomatopoeiaEnabled = enabled;

        if (markDirty)
            MarkSessionDirty("Onomatopoeia presentation rule changed");
    }

    private void RefreshCockpitStatus()
    {
        if (_cockpitStatus is null)
            return;

        string mode = PlaysetModeLabel(_playsetMode);
        string authority = _editorMode ? "BUILD" : "PLAY";
        string simulation = _simulationStopped ? "STOPPED" : _editorMode || _simulationFrozen ? "FROZEN" : "RUNNING";
        string dirty = _session.Workspace.IsDirty ? "DIRTY" : "SAVED";
        string overlay = _desktopOverlayActive
            ? _overlayInteractionMode ? "  â€¢  LIVE OVERLAY INTERACTION" : "  â€¢  LIVE OVERLAY 0"
            : "";
        _cockpitStatus.Text = $"{authority}  •  {simulation}  •  {mode}  •  {dirty}{overlay}  •  {_playfield.Ocr.StatusText}  •  P play  •  E edit  •  R reset  •  F7 freeze  •  Esc editor";

        if (_transportModeButton is not null)
            _transportModeButton.Text = _editorMode ? "Run (F6)" : "Build (F6)";
        if (_transportFreezeButton is not null)
        {
            _transportFreezeButton.Text = _simulationFrozen ? "Resume (F7)" : "Freeze (F7)";
            _transportFreezeButton.Disabled = _editorMode || _simulationStopped;
        }
        if (_transportStopButton is not null)
            _transportStopButton.Disabled = _editorMode && _simulationStopped;
    }

    private void RefreshSessionModeUi()
    {
        string label = _editorMode ? "Enter Play Mode" : "Return to Editor";
        foreach (Button button in _editorPlayButtons)
            button.Text = label;

        RefreshCockpitStatus();
    }

    private void UpdateCockpitToolkitPanels()
    {
        if (_cockpitTabs is null)
            return;
        if (_familyPresetPicker is not null)
            _familyPresetPicker.Select((int)_playsetMode);
        RefreshWorkspaceContributions();
    }

    private void SelectCockpitTab(string target)
    {
        if (_cockpitTabs is null)
            return;

        target = target switch
        {
            "Enemies" => "Actors",
            "Objects" or "Side View" or "Paddle" or "Ball / Table" or "Overhead" => "World",
            "Projectiles" or "Sounds" => "Effects",
            "Builder" => "Assets",
            _ => target
        };

        for (int i = 0; i < _cockpitTabs.GetTabCount(); i++)
        {
            if (_cockpitTabs.GetTabTitle(i) == target || _cockpitTabs.GetChild(i).Name == target)
            {
                _cockpitTabs.CurrentTab = i;
                return;
            }
        }
    }

    private void ProbeDisplayLayout()
    {
        int screenCount = DisplayServer.GetScreenCount();
        int primary = DisplayServer.GetPrimaryScreen();
        int current = DisplayServer.WindowGetCurrentScreen();
        List<string> lines = [$"Detected {screenCount} monitor(s). Primary: {primary}. DACK: {current}."];

        for (int i = 0; i < screenCount; i++)
        {
            Vector2I position = DisplayServer.ScreenGetPosition(i);
            Vector2I size = DisplayServer.ScreenGetSize(i);
            Rect2I usable = DisplayServer.ScreenGetUsableRect(i);
            lines.Add($"#{i}: pos {position.X},{position.Y}  size {size.X}Ã—{size.Y}  usable {usable.Size.X}Ã—{usable.Size.Y}");
        }

        _inspectorText.Text = string.Join("\n", lines)
            + "\n\nStarter path: first move this single DACK window between screens; later split Cockpit/Edit and Playfield/Preview into separate windows.";
    }

    private void EnableDualMonitorLayout()
    {
        int screenCount = DisplayServer.GetScreenCount();
        if (screenCount <= 1)
        {
            _inspectorText.Text = "Only one monitor is currently available. DACK will use automatic playfield reveal while dragging.";
            return;
        }

        _singleMonitorScreen = Math.Max(0, DisplayServer.WindowGetCurrentScreen());
        // Product contract: desktop 0 is always the source/playfield display.
        // The editor belongs on the first available nonzero display, regardless
        // of which monitor happened to contain DACK when the layout was enabled.
        _playfieldMonitorScreen = 0;
        _editorMonitorScreen = Enumerable.Range(1, screenCount - 1).First();

        // The Cockpit must be an operating-system window. An embedded Window
        // cannot occupy another monitor and can silently render outside the
        // root viewport when given desktop coordinates.
        GetTree().Root.GuiEmbedSubwindows = false;
        Rect2I editorUsable = DisplayServer.ScreenGetUsableRect(_editorMonitorScreen);
        _cockpitWindow = new Window
        {
            Title = "DACK Cockpit",
            Position = editorUsable.Position,
            Size = editorUsable.Size,
            MinSize = new Vector2I(800, 560),
            Borderless = false,
            Unresizable = false,
            Transient = false,
            Exclusive = false,
            ForceNative = true,
            InitialPosition = Window.WindowInitialPosition.Absolute,
            CurrentScreen = _editorMonitorScreen,
            Visible = false
        };
        _cockpitWindow.CloseRequested += () => DisableDualMonitorLayout("Cockpit window closed; returned to one monitor.");
        AddChild(_cockpitWindow);

        _cockpit.Reparent(_cockpitWindow, false);
        if (_snapshotWorkshop is not null)
            _snapshotWorkshop.Reparent(_cockpitWindow, false);
        _dualMonitorLayout = true;
        DisplayServer.WindowSetCurrentScreen(_playfieldMonitorScreen);
        _cockpit.Visible = true;
        _cockpitWindow.CurrentScreen = _editorMonitorScreen;
        _cockpitWindow.Size = editorUsable.Size;
        _cockpitWindow.Position = editorUsable.Position;
        FitCockpitToViewport();
        SyncEditorModeToScene();
        if (!_bossMode && !_desktopParked)
        {
            _cockpitWindow.Show();
            int cockpitWindowId = _cockpitWindow.GetWindowId();
            DisplayServer.WindowSetCurrentScreen(_editorMonitorScreen, cockpitWindowId);
            DisplayServer.WindowSetPosition(editorUsable.Position, cockpitWindowId);
            DisplayServer.WindowSetSize(editorUsable.Size, cockpitWindowId);
            _cockpitWindow.GrabFocus();
            GD.Print(
                $"DACK DUAL | screens={screenCount} | main={DisplayServer.WindowGetCurrentScreen()} "
                + $"| cockpitId={cockpitWindowId} cockpit={DisplayServer.WindowGetCurrentScreen(cockpitWindowId)} "
                + $"| embedded={_cockpitWindow.IsEmbedded()} | cockpitRect={DisplayServer.WindowGetPosition(cockpitWindowId)} {DisplayServer.WindowGetSize(cockpitWindowId)}"
            );
        }
        _inspectorText.Text = $"Two-monitor layout active.\n\nCockpit: monitor #{_editorMonitorScreen}.\nPlayfield: monitor #{_playfieldMonitorScreen}.\n\nBoth windows share one level, selection, simulation, and working clone.";
    }

    private void DisableDualMonitorLayout(string status)
    {
        if (!_dualMonitorLayout)
            return;

        bool cockpitWasVisible = _cockpit.Visible;
        _dualMonitorLayout = false;
        _cockpit.Reparent(_playfield, false);
        if (_snapshotWorkshop is not null)
            _snapshotWorkshop.Reparent(this, false);
        if (_cockpitWindow is not null)
        {
            _cockpitWindow.Visible = false;
            _cockpitWindow.QueueFree();
            _cockpitWindow = null;
        }

        DisplayServer.WindowSetCurrentScreen(Math.Clamp(_singleMonitorScreen, 0, Math.Max(0, DisplayServer.GetScreenCount() - 1)));
        _cockpit.Visible = cockpitWasVisible;
        FitCockpitToViewport();
        SyncEditorModeToScene();
        _inspectorText.Text = status;
    }

    private void SetPlaysetMode(PlaysetMode mode)
    {
        _playsetMode = mode;
        bool brickbat = mode == PlaysetMode.Brickbat;
        bool pinball = mode == PlaysetMode.Pinball;
        bool showScout = mode is PlaysetMode.Platformer or PlaysetMode.Overhead;
        _player.Visible = showScout;
        _brickbatOverlay.Visible = brickbat;
        _pinballOverlay.Visible = pinball;
        if (mode != PlaysetMode.Overhead)
            _player.DirectionFrameIndex = null;
        ClearPlayerShots();
        ClearEnemyShots();

        if (showScout && ShouldSnapPlayerForModeChange())
            SnapPlayerToStart();

        RefreshCockpitStatus();
        UpdateCockpitToolkitPanels();
        RefreshPlatformerHud();
        UpdateCursorMode();
        SyncEditorModeToScene();
    }

    private bool ShouldSnapPlayerForModeChange()
    {
        if (!_editorMode)
            return true;

        return _playfield.HasStartMarker() || !_player.ManualPlacement;
    }

    private static string PlaysetModeLabel(PlaysetMode mode)
    {
        return mode switch
        {
            PlaysetMode.Brickbat => "Brickbat",
            PlaysetMode.Pinball => "Pinball",
            PlaysetMode.Overhead => "Overhead",
            _ => "Platformer"
        };
    }

    private void UpdateActorPresentation(float dt)
    {
        if (_player is not null && _editorMode && _player.CanDragPlayableInEditor)
        {
            _playerPosition = _player.Position;
            _player.HomePosition = _player.Position;
        }

        for (int i = 1; i < _actors.Count; i++)
        {
            ActorView actor = _actors[i];
            if (!actor.Visible || actor.AnimationSet is null)
                continue;

            if (!_editorMode && _playsetMode == PlaysetMode.Platformer)
                continue;

            if (!_editorMode && _enemyAiEnabled)
            {
                UpdateAmbientEnemyPresentation(actor, dt, i);
                continue;
            }

            actor.MotionState = IsFlyingEnemy(actor) ? ActorMotionState.Idle : ActorMotionState.Run;
            actor.AnimationClock += dt * 0.65f;
            actor.QueueRedraw();
        }
    }

    private void UpdateAmbientEnemyPresentation(ActorView actor, float dt, int index)
    {
        if (actor.HomePosition == Vector2.Zero)
            actor.HomePosition = actor.Position;

        float unit = Mathf.Max(_textUnitPixels, 10f);
        Rect2 bounds = _playfield.PlayBounds;
        bool flying = IsFlyingEnemy(actor) || _playsetMode is PlaysetMode.Overhead or PlaysetMode.Pinball or PlaysetMode.Brickbat;
        if (flying)
        {
            float phase = (float)_elapsed * (0.9f + index * 0.04f) + index * 1.7f;
            Vector2 drift = new(
                Mathf.Sin(phase) * unit * 5.2f,
                Mathf.Sin(phase * 1.37f) * unit * 2.4f
            );
            Vector2 next = actor.HomePosition + drift;
            actor.Position = new Vector2(
                Mathf.Clamp(next.X, bounds.Position.X, Mathf.Max(bounds.Position.X, bounds.End.X - actor.Size.X)),
                Mathf.Clamp(next.Y, bounds.Position.Y, Mathf.Max(bounds.Position.Y, bounds.End.Y - actor.Size.Y))
            );
            actor.FacingRight = Mathf.Cos(phase) >= 0f;
            actor.MotionState = ActorMotionState.Idle;
        }
        else
        {
            float direction = _enemyPatrolDirections.TryGetValue(actor, out float existingDirection) && !Mathf.IsZeroApprox(existingDirection)
                ? Mathf.Sign(existingDirection)
                : (actor.FacingRight ? 1f : -1f);
            float patrolRange = unit * 10f;
            float speed = unit * 3.2f;
            Vector2 next = actor.Position + new Vector2(direction * speed * dt, 0f);
            if (next.X < actor.HomePosition.X - patrolRange || next.X > actor.HomePosition.X + patrolRange)
            {
                direction *= -1f;
                next = actor.Position + new Vector2(direction * speed * dt, 0f);
            }

            actor.Position = new Vector2(
                Mathf.Clamp(next.X, bounds.Position.X, Mathf.Max(bounds.Position.X, bounds.End.X - actor.Size.X)),
                Mathf.Clamp(next.Y, bounds.Position.Y, Mathf.Max(bounds.Position.Y, bounds.End.Y - actor.Size.Y))
            );
            actor.FacingRight = direction > 0f;
            actor.MotionState = ActorMotionState.Run;
            _enemyPatrolDirections[actor] = direction;
        }

        actor.AnimationClock += dt;
        actor.QueueRedraw();
    }

    private void UpdateOverheadPlayer(double delta)
    {
        if (_player is null || _bossMode || _editorMode || _playsetMode != PlaysetMode.Overhead)
            return;

        float dt = (float)delta;
        float motionUnit = Mathf.Max(_textUnitPixels, 10f);
        Vector2 input = new(
            Input.GetAxis("dack_left", "dack_right"),
            Input.GetAxis("dack_up", "dack_down")
        );

        if (input.LengthSquared() > 1f)
            input = input.Normalized();

        float maxSpeed = motionUnit * 23f;
        float acceleration = motionUnit * 88f;
        float drag = motionUnit * 62f;

        if (input.LengthSquared() > 0.001f)
            _playerVelocity = _playerVelocity.MoveToward(input * maxSpeed, acceleration * dt);
        else
            _playerVelocity = _playerVelocity.MoveToward(Vector2.Zero, drag * dt);

        _playerPosition += _playerVelocity * dt;
        Rect2 bounds = _playfield.PlayBounds;
        _playerPosition = new Vector2(
            Mathf.Clamp(_playerPosition.X, bounds.Position.X, Mathf.Max(bounds.Position.X, bounds.End.X - _player.Size.X)),
            Mathf.Clamp(_playerPosition.Y, bounds.Position.Y, Mathf.Max(bounds.Position.Y, bounds.End.Y - _player.Size.Y))
        );

        _player.Position = _playerPosition;
        _player.MotionState = _playerVelocity.LengthSquared() > motionUnit * motionUnit ? ActorMotionState.Run : ActorMotionState.Idle;
        _player.DirectionFrameIndex = HeadingFrameForVector(_playerVelocity);
        _player.FacingRight = _playerVelocity.X >= -0.01f;
        _player.QueueRedraw();
        RefreshMotionText();
    }

    private static int? HeadingFrameForVector(Vector2 velocity)
    {
        if (velocity.LengthSquared() < 4f)
            return null;

        float angle = velocity.Angle();
        float normalized = Mathf.PosMod(angle + Mathf.Pi, Mathf.Tau) / Mathf.Tau;
        return Mathf.Clamp(Mathf.RoundToInt(normalized * 4f), 0, 4);
    }

    private void SetPlatformerMode(PlatformerMode mode)
    {
        _platformerMode = mode;
        _playfield.Mode = mode;
        _playerVelocity = Vector2.Zero;
        SnapPlayerToStart();
        _playfield.QueueRedraw();
        RefreshMotionText();
    }

    private void UpdatePlayer(double delta, PlatformerWorldQuery? capturedWorld)
    {
        if (_player is null || _bossMode || _editorMode || _playsetMode != PlaysetMode.Platformer)
            return;

        float dt = (float)delta;
        PlatformerDeathPreviewResult deathPreview = PlatformerRuntime.AdvanceDeathPreview(delta);
        if (deathPreview != PlatformerDeathPreviewResult.None)
        {
            _player.MotionState = ActorMotionState.Death;
            _player.QueueRedraw();
            if (deathPreview == PlatformerDeathPreviewResult.RespawnReady)
            {
                _player.StrobeEnabled = false;
                SnapPlayerToStart();
            }

            return;
        }

        _shootAnimSeconds = Mathf.Max(0, (float)_shootAnimSeconds - dt);
        _hazardArmDelaySeconds = Mathf.Max(0, (float)_hazardArmDelaySeconds - dt);
        float unit = _textUnitPixels;
        float motionUnit = Mathf.Max(unit, 10f);
        PlatformerIntent intent = _platformerIntentSource.ReadIntent();
        Rect2 actorBounds = new(_playerPosition, _player.Size);
        bool onPlacedLadder = _playfield.TryGetLadderClimbCenter(actorBounds, out float ladderCenterX);
        bool onTextClimbSurface = _playfield.IsTouchingTextClimbSurface(actorBounds);
        bool onLadder = onPlacedLadder || onTextClimbSurface;
        Vector2 slideVelocity = _playfield.GetSlideVelocity(actorBounds);
        Vector2 conveyorVelocity = _playfield.GetConveyorVelocity(actorBounds);
        Rect2 playBounds = _playfield.PlayBounds;
        PlatformerLocomotionResult locomotion = PlatformerLocomotion.Step(
            intent,
            new PlatformerLocomotionContext(
                _playerPosition,
                _playerVelocity,
                _player.Size,
                playBounds,
                motionUnit,
                _gravityScale,
                _playerOnGround,
                onLadder,
                onPlacedLadder,
                ladderCenterX,
                onTextClimbSurface,
                slideVelocity,
                conveyorVelocity,
                _player.FacingRight,
                PlatformerLocomotionTuning.PlayerDefault),
            dt);
        Vector2 next = locomotion.ProposedPosition;
        _playerVelocity = locomotion.Velocity;
        _player.FacingRight = locomotion.FacingRight;
        if (locomotion.IsClimbing)
            _playerOnGround = false;
        if (locomotion.JumpStarted)
            PlaySound("platformer-jump");
        PlatformerWorldQuery world = capturedWorld ?? CapturePlatformerWorldQuery();
        ResolveVerticalCollisions(world, ref next);

        if (!_platformerSafetyFloor && next.Y > playBounds.End.Y + _fallDeathHeightUnits * _textUnitPixels)
        {
            KillPlayer("FALL DEATH");
            ClearPlayerShots();
            RefreshMotionText();
            return;
        }

        if (next.Y > playBounds.End.Y + _player.Size.Y)
        {
            KillPlayer("FALL DEATH");
            ClearPlayerShots();
            RefreshMotionText();
            return;
        }

        _playerPosition = next;
        _player.Position = _playerPosition;
        _contactInvulnerabilitySeconds = Mathf.Max(0, (float)_contactInvulnerabilitySeconds - dt);
        if (TryReachGoal(world))
            return;

        PlatformerActorContact? hostileContact = _enemyAiEnabled
            && _hazardArmDelaySeconds <= 0
            && _contactInvulnerabilitySeconds <= 0
            && _deathTestSeconds <= 0
                ? world.FindHostileContact(PlayerHitBounds())
                : null;
        if (hostileContact is PlatformerActorContact contact)
        {
            PlaySound("enemy-contact");
            KillPlayer($"{contact.ActorName.ToUpperInvariant()} CONTACT");
            return;
        }

        if (intent.FirePressed && _gunEnabled)
            FirePlayerShot();

        UpdatePlayerShots(dt);
        UpdatePlayerAnimation(intent.Horizontal, locomotion.IsClimbing);
        _player.QueueRedraw();
        RefreshMotionText();
    }

    private bool TryReachGoal(PlatformerWorldQuery world)
    {
        if (_goalReached || _player is null)
            return false;

        Rect2 playerBounds = PlayerHitBounds();
        if (!world.ReachedGoal(playerBounds) || world.GoalBounds is not Rect2 goalBounds)
            return false;

        if (!PlatformerRuntime.TryCompleteGoal())
            return false;
        _contactInvulnerabilitySeconds = 1.0;
        ClearEnemyShots();
        _playfield.ThrowComicImpact(goalBounds.GetCenter(), "GOAL", 1.9f);
        PlaySound("power-up");
        RefreshPlatformerHud("GOAL! +1000");
        return true;
    }

    private void FirePlayerShot()
    {
        const int maxPlayerShots = 4;
        if (_playerShots.Count >= maxPlayerShots)
            return;

        Vector2 direction = _player.FacingRight ? Vector2.Right : Vector2.Left;
        Vector2 origin = _playerPosition + new Vector2(
            _player.FacingRight ? _player.Size.X + 2f : -2f,
            _player.Size.Y * 0.42f
        );
        float shotSpeed = Mathf.Max(_textUnitPixels * 44f, 300f);

        _playerShots.Add(new PlayerShot(origin, direction * shotSpeed, 1.35f));
        _shootAnimSeconds = 0.18;
        PlaySound("player-shot");
        PushShotPositionsToPlayfield();
    }

    private void UpdatePlayerShots(float dt)
    {
        if (_playerShots.Count == 0)
            return;

        Rect2 playBounds = _playfield.PlayBounds.Grow(12f);
        for (int i = _playerShots.Count - 1; i >= 0; i--)
        {
            PlayerShot shot = _playerShots[i];
            shot.Position += shot.Velocity * dt;
            shot.Life -= dt;
            QueueProjectileOcrTarget(shot);

            Rect2 shotBounds = new(shot.Position - new Vector2(4f, 4f), new Vector2(8f, 8f));
            if (shot.Life <= 0f || !playBounds.HasPoint(shot.Position))
            {
                _playerShots.RemoveAt(i);
            }
            else if (TryHitEnemy(shotBounds, out Vector2 enemyImpact, out bool defeatedEnemy))
            {
                if (!defeatedEnemy)
                    AddImpactEffect(enemyImpact);
                _playerShots.RemoveAt(i);
            }
            else if (TryHitTextObject(shotBounds, out Vector2 textImpact))
            {
                AddImpactEffect(textImpact);
                PlaySound("combat-explosion");
                _playerShots.RemoveAt(i);
            }
            else
            {
                _playerShots[i] = shot;
            }
        }

        PushShotPositionsToPlayfield();
    }

    private void UpdateRollingBarrels(float dt)
    {
        if (_player is null || _bossMode || _playsetMode != PlaysetMode.Platformer)
            return;

        WorldObject[] barrels = _playfield.GetRollingBarrels();
        HashSet<WorldObject> active = new(barrels);
        foreach (WorldObject stale in _rollingBarrelStates.Keys.Where(key => !active.Contains(key)).ToArray())
            _rollingBarrelStates.Remove(stale);

        Rect2 playBounds = _playfield.PlayBounds;
        float gravity = Mathf.Max(_textUnitPixels, 10f) * 58f * _gravityScale;
        foreach (WorldObject barrel in barrels)
        {
            float radius = Mathf.Clamp(barrel.Start.DistanceTo(barrel.End), _textUnitPixels * 1.5f, _textUnitPixels * 4f);
            if (!_rollingBarrelStates.TryGetValue(barrel, out RollingBarrelState? state))
            {
                float direction = Mathf.IsZeroApprox(barrel.SpeedUnits) || barrel.SpeedUnits > 0f ? 1f : -1f;
                float speed = Mathf.Max(Mathf.Abs(barrel.SpeedUnits), 8f) * Mathf.Max(_textUnitPixels, 10f);
                state = new RollingBarrelState(barrel.Center, new Vector2(direction * speed, 0f));
                _rollingBarrelStates[barrel] = state;
            }

            Vector2 previous = state.Position;
            Vector2 velocity = state.Velocity;
            velocity.Y += gravity * dt;
            Vector2 next = previous + velocity * dt;

            float previousBottom = previous.Y + radius;
            float nextBottom = next.Y + radius;
            float? supportY = null;
            float supportSlope = 0f;

            foreach (WorldObject surface in GetLineSurfaces())
            {
                float y = surface.SurfaceYAt(next.X, _textUnitPixels, _playfield.ElapsedSeconds);
                if (velocity.Y < 0f
                    || previousBottom > y + _textUnitPixels * 0.5f
                    || nextBottom < y
                    || !surface.ContainsXRange(next.X - radius * 0.45f, next.X + radius * 0.45f, _textUnitPixels, _playfield.ElapsedSeconds))
                    continue;

                if (supportY is null || y < supportY.Value)
                {
                    supportY = y;
                    Vector2 start = surface.ResolvePoint(surface.Start, _textUnitPixels, _playfield.ElapsedSeconds);
                    Vector2 end = surface.ResolvePoint(surface.End, _textUnitPixels, _playfield.ElapsedSeconds);
                    supportSlope = Mathf.Abs(end.X - start.X) < 0.001f ? 0f : (end.Y - start.Y) / (end.X - start.X);
                }
            }

            foreach (Rect2 surface in GetSolidSurfaces())
            {
                if (velocity.Y < 0f
                    || previousBottom > surface.Position.Y + 2f
                    || nextBottom < surface.Position.Y
                    || next.X + radius * 0.45f <= surface.Position.X
                    || next.X - radius * 0.45f >= surface.End.X)
                    continue;

                if (supportY is null || surface.Position.Y < supportY.Value)
                {
                    supportY = surface.Position.Y;
                    supportSlope = 0f;
                }
            }

            if (supportY is not null)
            {
                next.Y = supportY.Value - radius;
                velocity.Y = 0f;
                velocity.X += gravity * supportSlope * 0.22f * dt;
                float minimumRoll = Mathf.Max(Mathf.Abs(barrel.SpeedUnits), 8f) * Mathf.Max(_textUnitPixels, 10f);
                if (Mathf.Abs(velocity.X) < minimumRoll)
                    velocity.X = Mathf.Sign(Mathf.IsZeroApprox(velocity.X) ? barrel.SpeedUnits : velocity.X) * minimumRoll;
            }

            if (next.X - radius < playBounds.Position.X)
            {
                next.X = playBounds.Position.X + radius;
                velocity.X = Mathf.Abs(velocity.X);
            }
            else if (next.X + radius > playBounds.End.X)
            {
                next.X = playBounds.End.X - radius;
                velocity.X = -Mathf.Abs(velocity.X);
            }

            if (next.Y - radius > playBounds.End.Y + _fallDeathHeightUnits * _textUnitPixels)
            {
                next = barrel.Center;
                float direction = barrel.SpeedUnits < 0f ? -1f : 1f;
                velocity = new Vector2(direction * Mathf.Max(Mathf.Abs(barrel.SpeedUnits), 8f) * Mathf.Max(_textUnitPixels, 10f), 0f);
            }

            state.Position = next;
            state.Velocity = velocity;
            _playfield.SetRollingBarrelRuntimeCenter(barrel, next);

            Rect2 barrelBounds = new(next - new Vector2(radius, radius), new Vector2(radius * 2f, radius * 2f));
            if (_deathTestSeconds <= 0 && barrelBounds.Intersects(new Rect2(_playerPosition, _player.Size), true))
            {
                KillPlayer("BARREL CONTACT");
                break;
            }
        }
    }

    private void UpdateEnemies(float dt, PlatformerWorldQuery? capturedWorld)
    {
        if (_player is null || _bossMode || _playsetMode != PlaysetMode.Platformer || !_enemyAiEnabled)
            return;

        PlatformerWorldQuery world = capturedWorld ?? CapturePlatformerWorldQuery();
        for (int i = 1; i < _actors.Count; i++)
        {
            ActorView enemy = _actors[i];
            if (!enemy.Visible || enemy.AnimationSet is null)
                continue;

            if (enemy.HomePosition == Vector2.Zero)
                enemy.HomePosition = enemy.Position;

            if (enemy.AiMode == ActorAiMode.Stationary)
            {
                enemy.MotionState = ActorMotionState.Idle;
                enemy.AnimationClock += dt;
            }
            else if (IsFlyingEnemy(enemy))
                UpdateFlyingEnemy(enemy, dt, i);
            else
                UpdateGroundEnemy(enemy, dt, world);

            bool playerInRadar = IsPlayerInsideEnemyRadar(enemy);
            if (_enemyProjectilesEnabled && enemy.CanFireProjectiles && playerInRadar && _hazardArmDelaySeconds <= 0)
            {
                float timer = _enemyShotTimers.TryGetValue(enemy, out float existing) ? existing : 0.8f + i * 0.45f;
                timer -= dt;
                if (timer <= 0f)
                {
                    FireEnemyShot(enemy);
                    timer = 1.7f + i * 0.35f;
                }

                _enemyShotTimers[enemy] = timer;
            }
        }
    }

    private void UpdateEnemySpawns(double delta, PlatformerWorldQuery? capturedWorld)
    {
        if (_editorMode || _bossMode || _playsetMode != PlaysetMode.Platformer || !_enemyAiEnabled)
            return;

        PlatformerWorldQuery world = capturedWorld ?? CapturePlatformerWorldQuery();
        Dictionary<string, int> activeByMarker = _spawnedEnemies
            .Where(pair => pair.Key.Visible)
            .GroupBy(pair => pair.Value.MarkerId, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
        IReadOnlyList<EnemySpawnRequest> requests = _enemySpawnScheduler.Advance(
            delta,
            world.SpawnRules,
            _enemySpawnBindings,
            activeByMarker);
        foreach (EnemySpawnRequest request in requests)
            SpawnEnemyFromTemplate(request);
    }

    private void SpawnEnemyFromTemplate(EnemySpawnRequest request)
    {
        ActorView? template = _actors.FirstOrDefault(actor =>
            actor.EntityId == request.EnemyTemplateId
            && !actor.IsPlayable
            && !_spawnedEnemies.ContainsKey(actor)
            && actor.AnimationSet is not null);
        if (template is null)
            return;

        ActorView spawned = _spawnedEnemies.Keys.FirstOrDefault(actor => !actor.Visible) ?? CreateEnemySlot();
        _spawnedEnemies[spawned] = new SpawnedEnemyRuntime(request.MarkerId, request.EnemyTemplateId);
        spawned.ActorName = template.ActorName;
        spawned.AnimationSourceId = template.AnimationSourceId;
        spawned.AnimationSet = template.AnimationSet;
        spawned.Model = template.Model;
        spawned.MotionState = ActorMotionState.Idle;
        spawned.AnimationClock = 0;
        spawned.IsPlayable = false;
        spawned.FacingRight = template.FacingRight;
        spawned.NativeFacesRight = template.NativeFacesRight;
        spawned.ManualPlacement = false;
        spawned.CanFireProjectiles = template.CanFireProjectiles;
        spawned.ShotToughness = template.ShotToughness;
        spawned.RadarRangeUnits = template.RadarRangeUnits;
        spawned.AiMode = template.AiMode;
        spawned.TextAware = template.TextAware;
        spawned.ProjectileCardId = template.ProjectileCardId;
        spawned.EffectCardId = template.EffectCardId;
        spawned.ActorTint = template.ActorTint;
        spawned.ActorOpacity = template.ActorOpacity;
        spawned.ShadowEnabled = template.ShadowEnabled;
        spawned.NativeFacesRight = template.NativeFacesRight;
        spawned.Size = template.Size;
        spawned.CustomMinimumSize = template.Size;
        float laneOffset = ((request.Ordinal - 1) % 3 - 1) * Mathf.Max(_textUnitPixels * 1.5f, spawned.Size.X * 0.45f);
        Vector2 desired = request.Position
            - new Vector2(spawned.Size.X * 0.5f, spawned.Size.Y)
            + new Vector2(laneOffset, 0);
        spawned.Position = ClampActorToPlayfield(desired, spawned.Size);
        spawned.HomePosition = spawned.Position;
        spawned.EditorMode = false;
        spawned.AnimationPaused = false;
        spawned.StrobeEnabled = false;
        spawned.Visible = true;
        spawned.TooltipText = $"Runtime spawn: {template.ActorName}";
        _enemyHealth.Remove(spawned);
        _defeatedEnemies.Remove(spawned);
        _enemyVelocities.Remove(spawned);
        _enemyPatrolDirections.Remove(spawned);
        _enemyShotTimers.Remove(spawned);
        spawned.QueueRedraw();
    }

    private void ResetEnemySpawnLifecycle(bool releasePoolOwnership = false)
    {
        bool selectedRuntimeActor = _selectedActor is not null && _spawnedEnemies.ContainsKey(_selectedActor);
        _enemySpawnScheduler.Reset();
        foreach (ActorView actor in _spawnedEnemies.Keys)
        {
            actor.Visible = false;
            actor.Selected = false;
            actor.AnimationClock = 0;
            actor.MotionState = ActorMotionState.Idle;
            actor.StrobeEnabled = false;
            _enemyHealth.Remove(actor);
            _defeatedEnemies.Remove(actor);
            _enemyVelocities.Remove(actor);
            _enemyPatrolDirections.Remove(actor);
            _enemyShotTimers.Remove(actor);
        }

        if (releasePoolOwnership)
            _spawnedEnemies.Clear();
        if (selectedRuntimeActor && _editorMode && _player is not null)
            SelectActor(_player);
    }

    private void PruneEnemySpawnBindings()
    {
        HashSet<string> markerIds = _playfield.GetPlacedWorldObjects()
            .Where(worldObject => worldObject.Kind == WorldObjectKind.EnemySpawnPoint
                || worldObject.MarkerRole == MarkerRole.EnemySpawn)
            .Select(worldObject => worldObject.InstanceId)
            .ToHashSet(StringComparer.Ordinal);
        HashSet<string> templateIds = _actors
            .Where(actor => !actor.IsPlayable && !_spawnedEnemies.ContainsKey(actor))
            .Select(actor => actor.EntityId)
            .ToHashSet(StringComparer.Ordinal);
        bool removed = false;
        foreach (string markerId in _enemySpawnBindings
            .Where(pair => !markerIds.Contains(pair.Key) || !templateIds.Contains(pair.Value))
            .Select(pair => pair.Key)
            .ToArray())
        {
            removed |= _enemySpawnBindings.Remove(markerId);
        }
        if (removed)
            _enemySpawnScheduler.Reset();
    }

    private void RestoreEnemySpawnBindings(IEnumerable<LevelEnemySpawnBinding> savedBindings)
    {
        HashSet<string> markerIds = _playfield.GetPlacedWorldObjects()
            .Where(worldObject => worldObject.Kind == WorldObjectKind.EnemySpawnPoint
                || worldObject.MarkerRole == MarkerRole.EnemySpawn)
            .Select(worldObject => worldObject.InstanceId)
            .ToHashSet(StringComparer.Ordinal);
        HashSet<string> templateIds = _actors
            .Where(actor => !actor.IsPlayable && actor.AnimationSet is not null && !_spawnedEnemies.ContainsKey(actor))
            .Select(actor => actor.EntityId)
            .ToHashSet(StringComparer.Ordinal);
        foreach (LevelEnemySpawnBinding saved in savedBindings ?? [])
        {
            if (markerIds.Contains(saved.markerId) && templateIds.Contains(saved.enemyTemplateId))
                _enemySpawnBindings[saved.markerId] = saved.enemyTemplateId;
        }
        _enemySpawnScheduler.Reset();
    }

    private void UpdateFlyingEnemy(ActorView enemy, float dt, int index)
    {
        bool playerInRadar = IsPlayerInsideEnemyRadar(enemy);
        float phase = (float)_elapsed * 1.4f + index * 2.1f;
        Vector2 patrol = new(
            Mathf.Sin(phase) * _textUnitPixels * 5.5f,
            Mathf.Sin(phase * 1.7f) * _textUnitPixels * 1.8f
        );
        bool tracksPlayer = EnemyTracksPlayer(enemy);
        if (tracksPlayer && playerInRadar)
        {
            float chaseBias = Mathf.Clamp((_player.Position.X - enemy.HomePosition.X) * 0.18f, -_textUnitPixels * 7f, _textUnitPixels * 7f);
            patrol.X += chaseBias;
        }
        else if (enemy.AiMode == ActorAiMode.Flee && playerInRadar)
        {
            float fleeBias = Mathf.Clamp((enemy.HomePosition.X - _player.Position.X) * 0.18f, -_textUnitPixels * 7f, _textUnitPixels * 7f);
            patrol.X += fleeBias;
        }

        enemy.Position = enemy.HomePosition + patrol;
        if (tracksPlayer && playerInRadar)
            enemy.FacingRight = _player.Position.X > enemy.Position.X;
        enemy.MotionState = ActorMotionState.Idle;
        enemy.AnimationClock += dt;
    }

    private void UpdateGroundEnemy(ActorView enemy, float dt, PlatformerWorldQuery world)
    {
        float motionUnit = Mathf.Max(_textUnitPixels, 10f);
        Vector2 velocity = _enemyVelocities.TryGetValue(enemy, out Vector2 existingVelocity) ? existingVelocity : Vector2.Zero;
        float previousDirection = _enemyPatrolDirections.TryGetValue(enemy, out float existingDirection)
            ? existingDirection
            : 0f;
        bool playerInRadar = IsPlayerInsideEnemyRadar(enemy);

        Rect2 actorBounds = new(enemy.Position, enemy.Size);
        Vector2 slideVelocity = _playfield.GetSlideVelocity(actorBounds);
        Vector2 conveyorVelocity = _playfield.GetConveyorVelocity(actorBounds);
        bool onPlacedLadder = _playfield.TryGetLadderClimbCenter(actorBounds, out float ladderCenterX);
        bool onTextClimbSurface = enemy.TextAware && _playfield.IsTouchingTextClimbSurface(actorBounds);
        bool onLadder = onPlacedLadder || onTextClimbSurface;
        GroundEnemyIntentDecision decision = GroundEnemyIntentPlanner.Plan(new GroundEnemyIntentContext(
            enemy.AiMode,
            enemy.Position,
            enemy.Size,
            enemy.HomePosition,
            _player.Position,
            _player.Size,
            enemy.FacingRight,
            previousDirection,
            playerInRadar,
            _enemyTracksPlayer,
            onLadder,
            motionUnit));
        float direction = decision.Direction;
        float patrolSpeed = motionUnit * decision.PatrolSpeedUnits;

        Rect2 playBounds = _playfield.PlayBounds;
        PlatformerLocomotionResult locomotion = PlatformerLocomotion.Step(
            decision.Intent,
            new PlatformerLocomotionContext(
                enemy.Position,
                velocity,
                enemy.Size,
                playBounds,
                motionUnit,
                _gravityScale,
                Mathf.Abs(velocity.Y) < 0.01f,
                onLadder,
                onPlacedLadder,
                ladderCenterX,
                onTextClimbSurface,
                slideVelocity,
                conveyorVelocity,
                enemy.FacingRight,
                PlatformerLocomotionTuning.GroundEnemy(patrolSpeed / motionUnit)),
            dt);
        Vector2 next = locomotion.ProposedPosition;
        velocity = locomotion.Velocity;
        bool grounded = ResolveEnemyVerticalCollisions(world, enemy, ref next, ref velocity);
        if (!locomotion.IsClimbing && grounded && enemy.TextAware && ShouldGroundEnemyReverseAtEdge(world, enemy, next, direction))
        {
            direction *= -1f;
            velocity.X = direction * patrolSpeed;
            next.X = Mathf.Clamp(enemy.Position.X + velocity.X * dt, playBounds.Position.X, Mathf.Max(playBounds.Position.X, playBounds.End.X - enemy.Size.X));
            ResolveEnemyVerticalCollisions(world, enemy, ref next, ref velocity);
        }

        if (!_platformerSafetyFloor && next.Y > playBounds.End.Y + enemy.Size.Y)
        {
            next = enemy.HomePosition;
            velocity = Vector2.Zero;
        }

        enemy.Position = next;
        // Geometry may reverse the planner's direction at an unsupported edge
        // after locomotion proposed the frame, so facing follows final intent.
        enemy.FacingRight = direction > 0;
        enemy.MotionState = locomotion.IsClimbing
            ? ActorMotionState.Crawl
            : grounded && Mathf.Abs(velocity.X) > motionUnit * 0.25f ? ActorMotionState.Run : ActorMotionState.Idle;
        enemy.AnimationClock += dt;
        _enemyVelocities[enemy] = velocity;
        _enemyPatrolDirections[enemy] = direction;
    }

    private bool ShouldGroundEnemyReverseAtEdge(PlatformerWorldQuery world, ActorView enemy, Vector2 next, float direction)
    {
        Rect2 playBounds = _playfield.PlayBounds;
        if (direction < 0 && next.X <= playBounds.Position.X + 1f)
            return true;

        if (direction > 0 && next.X + enemy.Size.X >= playBounds.End.X - 1f)
            return true;

        return !world.HasGroundSupportAhead(new Rect2(next, enemy.Size), direction);
    }

    private void FireEnemyShot(ActorView enemy)
    {
        const int maxEnemyShots = 6;
        if (_enemyShots.Count >= maxEnemyShots)
            return;

        Vector2 origin = enemy.Position + enemy.Size * 0.5f;
        Vector2 target = _player.Position + _player.Size * 0.5f;
        float rangeUnits = Mathf.Max(_enemyShotRangeUnits, enemy.RadarRangeUnits);
        float maxRange = Mathf.Max(_textUnitPixels * rangeUnits, 80f);
        if (origin.DistanceTo(target) > maxRange)
            return;

        bool tracksPlayer = EnemyTracksPlayer(enemy);
        if (tracksPlayer && IsPlayerInsideEnemyRadar(enemy))
            enemy.FacingRight = target.X > origin.X;

        Vector2 direction = target - origin;
        if (direction.LengthSquared() <= 0.01f)
            direction = enemy.FacingRight ? Vector2.Right : Vector2.Left;
        else if (!tracksPlayer)
            direction = enemy.FacingRight ? Vector2.Right : Vector2.Left;
        else
            direction = direction.Normalized();

        float shotSpeed = Mathf.Max(_textUnitPixels * 28f, 190f);
        float shotLife = Mathf.Clamp(maxRange / shotSpeed, 0.45f, 2.8f);
        _enemyShots.Add(new EnemyShot(origin, direction * shotSpeed, shotLife, 0f, enemy.ActorName));
        PlaySound("enemy-shot");
        _platformerStatus = $"{enemy.ActorName.ToUpperInvariant()} FIRED";
        RefreshPlatformerHud();
        PushEnemyShotPositionsToPlayfield();
    }

    private bool IsPlayerInsideEnemyRadar(ActorView enemy)
    {
        if (_player is null)
            return false;

        Vector2 origin = enemy.Position + enemy.Size * 0.5f;
        Vector2 target = _player.Position + _player.Size * 0.5f;
        float rangeUnits = enemy.RadarRangeUnits > 0 ? enemy.RadarRangeUnits : DefaultEnemyRadarRange(enemy.ActorName);
        float maxRange = Mathf.Max(_textUnitPixels * rangeUnits, 80f);
        return origin.DistanceTo(target) <= maxRange;
    }

    private string EnemyRangeButtonText()
    {
        string label = _enemyShotRangeUnits < 28f ? "Near" : _enemyShotRangeUnits < 45f ? "Mid" : "Far";
        return $"Range: {label}";
    }

    private string PlayerShotPowerButtonText() => $"Gun Power: {_playerShotPower}x";
    private string EnemyShotDamageButtonText() => $"Enemy Damage: {_enemyShotDamage}";

    private void ToggleSelectedEnemyProjectileAbility()
    {
        if (_selectedActor is null)
        {
            _inspectorText.Text = "Select an enemy first, then toggle its projectile ability.";
            return;
        }

        if (_selectedActor.IsPlayable)
        {
            _inspectorText.Text = "The selected actor is the player. Use Projectiles -> Player Gun for the player-wide gun toggle.";
            return;
        }

        _selectedActor.CanFireProjectiles = !_selectedActor.CanFireProjectiles;
        ClearEnemyShots();
        _inspectorText.Text = $"{_selectedActor.ActorName} projectile ability: {(_selectedActor.CanFireProjectiles ? "ON" : "OFF")}.\n\nGlobal Enemy Shots must also be on for this enemy to fire during play.";
        RefreshCharacterWorkbenchStatus();
    }

    private void RefreshCharacterWorkbenchStatus()
    {
        if (_characterWorkbenchStatus is null)
            return;

        if (_selectedActor is null)
        {
            _characterWorkbenchStatus.Text = "No actor selected yet.";
            return;
        }

        string role = _selectedActor.IsPlayable ? "Player" : "Enemy / object actor";
        string source = string.IsNullOrWhiteSpace(_selectedActor.AnimationSourceId) ? "unlabeled source" : _selectedActor.AnimationSourceId;
        string projectile = _selectedActor.IsPlayable
            ? (_gunEnabled ? "player gun on" : "player gun off")
            : (_selectedActor.CanFireProjectiles ? "can fire" : "no shots");
        string toughness = _selectedActor.IsPlayable ? $"HP {_playerHealth}/{_playerMaxHealth}" : $"toughness {_selectedActor.ShotToughness}";
        string radar = _selectedActor.IsPlayable ? "player senses" : $"radar {_selectedActor.RadarRangeUnits:0}u";
        _characterWorkbenchStatus.Text =
            $"Selected: {_selectedActor.ActorName}\n"
            + $"Role: {role}\n"
            + $"Animation: {source}\n"
            + $"Combat: {projectile}, {toughness}, {radar}\n"
            + $"Size: {_selectedActor.Size.X:0} Ã— {_selectedActor.Size.Y:0}\n"
            + $"Studio draft: {(SpriteStudio.IsDirty ? "unsaved — " + SpriteStudio.DirtyReason : "clean")}";
    }

    private void AdjustSelectedEnemyToughness(int delta)
    {
        if (_selectedActor is null || _selectedActor.IsPlayable)
        {
            _inspectorText.Text = "Select an enemy first, then adjust shot toughness.";
            return;
        }

        _selectedActor.ShotToughness = Mathf.Clamp(_selectedActor.ShotToughness + delta, 1, 9);
        _enemyHealth.Remove(_selectedActor);
        _inspectorText.Text = $"{_selectedActor.ActorName} shot toughness set to {_selectedActor.ShotToughness}.\n\nThis means {_selectedActor.ShotToughness} regular 1x shot(s), or fewer with stronger guns.";
        RefreshCharacterWorkbenchStatus();
        RefreshPlatformerHud();
    }

    private void AdjustSelectedEnemyRadar(float delta)
    {
        if (_selectedActor is null || _selectedActor.IsPlayable)
        {
            _inspectorText.Text = "Select an enemy first, then adjust its invisible radar range.";
            return;
        }

        _selectedActor.RadarRangeUnits = Mathf.Clamp(_selectedActor.RadarRangeUnits + delta, 6f, 90f);
        ClearEnemyShots();
        _inspectorText.Text = $"{_selectedActor.ActorName} radar set to {_selectedActor.RadarRangeUnits:0} text units.\n\nTracking and firing now wait until the player enters this invisible awareness bubble. Bigger numbers make the enemy feel smarter or more alert.";
        RefreshCharacterWorkbenchStatus();
        RefreshPlatformerHud();
    }

    private void PushImpactEffectsToPlayfield()
    {
        EffectVisual[] visuals = new EffectVisual[_impactEffects.Count];
        for (int i = 0; i < _impactEffects.Count; i++)
        {
            int frame = _impactEffects[i].Kind == EffectVisualKind.LegacyEnemyDeath
                ? Mathf.Clamp(1 + Mathf.FloorToInt(_impactEffects[i].Age / 0.075f), 1, 6)
                : Mathf.Clamp(1 + Mathf.FloorToInt(_impactEffects[i].Age / 0.052f), 1, 12);
            visuals[i] = new EffectVisual(_impactEffects[i].Position, frame, _impactEffects[i].Kind);
        }

        _playfield.SetImpactEffects(visuals);
        _combatFxOverlay?.SetImpactEffects(visuals);
    }

    private void UpdateEnemyShots(float dt)
    {
        if (_enemyShots.Count == 0)
            return;

        Rect2 playBounds = _playfield.PlayBounds.Grow(20f);
        Rect2 playerBounds = PlayerHitBounds();
        for (int i = _enemyShots.Count - 1; i >= 0; i--)
        {
            EnemyShot shot = _enemyShots[i];
            shot.Position += shot.Velocity * dt;
            shot.Life -= dt;
            shot.Age += dt;
            Rect2 shotBounds = new(shot.Position - new Vector2(4f, 4f), new Vector2(8f, 8f));
            if (shot.Life <= 0f || !playBounds.HasPoint(shot.Position))
            {
                _enemyShots.RemoveAt(i);
            }
            else if (shot.Age > 0.32f && shotBounds.Intersects(playerBounds))
            {
                AddImpactEffect(playerBounds.GetCenter());
                PlaySound("combat-explosion");
                _enemyShots.RemoveAt(i);
                DamagePlayer($"{shot.OwnerName.ToUpperInvariant()} SHOT", _enemyShotDamage);
            }
            else
            {
                _enemyShots[i] = shot;
            }
        }

        PushEnemyShotPositionsToPlayfield();
    }

    private void AddImpactEffect(Vector2 position, EffectVisualKind kind = EffectVisualKind.FireballImpact)
    {
        _impactEffects.Add(new ImpactEffect(position, 0f, kind));
        ApplyExplosionTextBlast(position);
        PushImpactEffectsToPlayfield();
    }

    private void ApplyExplosionTextBlast(Vector2 position)
    {
        if (!_explosionsDamageText || !_textDestructionEnabled || !_playfield.HasCapturedPage)
            return;

        float radius = Mathf.Max(_textUnitPixels * 4.8f, 34f);
        Rect2 blastBounds = new(position - new Vector2(radius, radius), new Vector2(radius * 2f, radius * 2f));
        int removed = 0;
        foreach (Rect2 letter in _playfield.GetTextObjectRegions(TextObjectGranularity.Letter))
        {
            if (removed >= 9)
                break;

            if (!blastBounds.Intersects(letter))
                continue;

            Vector2 offset = letter.GetCenter() - position;
            if (offset.LengthSquared() > radius * radius)
                continue;

            float chance = 0.82f - offset.Length() / radius * 0.45f;
            float hash = Mathf.Abs(Mathf.Sin(letter.Position.X * 12.9898f + letter.Position.Y * 78.233f + (float)_elapsed * 4.113f));
            if (hash > chance)
                continue;

            _playfield.EraseDocumentText(letter.Grow(2.2f));
            removed++;
        }

        if (removed > 0)
        {
            _playfield.ThrowRandomLetters(position, removed);
            PlatformerRuntime.AwardScore(removed * 5, $"BLAST -{removed} LETTERS");
            RefreshPlatformerHud();
        }
    }

    private void UpdateImpactEffects(float dt)
    {
        if (_impactEffects.Count == 0)
            return;

        for (int i = _impactEffects.Count - 1; i >= 0; i--)
        {
            ImpactEffect effect = _impactEffects[i];
            effect.Age += dt;
            if (effect.Age > 0.62f)
                _impactEffects.RemoveAt(i);
            else
                _impactEffects[i] = effect;
        }

        PushImpactEffectsToPlayfield();
    }

    private bool TryHitEnemy(Rect2 shotBounds, out Vector2 impactPosition, out bool defeated)
    {
        impactPosition = shotBounds.GetCenter();
        defeated = false;
        for (int i = 1; i < _actors.Count; i++)
        {
            ActorView enemy = _actors[i];
            if (!enemy.Visible || enemy.AnimationSet is null)
                continue;

            Rect2 enemyBounds = EnemyHitBounds(enemy);
            if (!shotBounds.Intersects(enemyBounds))
                continue;

            impactPosition = enemyBounds.GetCenter();
            defeated = DamageEnemy(enemy, _playerShotPower);
            return true;
        }

        return false;
    }

    private bool DamageEnemy(ActorView enemy, int amount)
    {
        int currentHealth = _enemyHealth.TryGetValue(enemy, out int existing) ? existing : Mathf.Clamp(enemy.ShotToughness, 1, 9);
        int shotPower = Mathf.Max(1, amount);
        currentHealth -= shotPower;
        Vector2 impact = enemy.Position + enemy.Size * 0.5f;

        if (currentHealth <= 0)
        {
            _enemyHealth.Remove(enemy);
            _defeatedEnemies.Add(enemy);
            enemy.Visible = false;
            _enemyVelocities.Remove(enemy);
            _enemyPatrolDirections.Remove(enemy);
            _enemyShotTimers.Remove(enemy);
            PlatformerRuntime.AwardScore(250, $"DEFEATED {enemy.ActorName.ToUpperInvariant()}");
            AddImpactEffect(impact, EffectVisualKind.LegacyEnemyDeath);
            _playfield.ThrowComicImpact(impact + new Vector2(0f, -enemy.Size.Y * 0.35f), RandomComicWord("defeat"), 1.05f);
            PlaySound("enemy-defeat");
            RefreshPlatformerHud();
            return true;
        }
        else
        {
            _enemyHealth[enemy] = currentHealth;
            PlatformerRuntime.AwardScore(50, $"{enemy.ActorName.ToUpperInvariant()} {currentHealth}/{enemy.ShotToughness}");
            _playfield.ThrowComicImpact(impact, RandomComicWord("hit"), 1.15f);
            PlaySound("enemy-hit");
        }

        RefreshPlatformerHud();
        return false;
    }

    private static int DefaultEnemyShotToughness(string actorName)
    {
        if (actorName.Contains("Boss", StringComparison.OrdinalIgnoreCase))
            return 4;
        if (actorName.Contains("Dragon", StringComparison.OrdinalIgnoreCase))
            return 2;
        if (actorName.Contains("Fleet", StringComparison.OrdinalIgnoreCase))
            return 2;

        return 1;
    }

    private static bool DefaultEnemyCanFire(string actorName)
    {
        return actorName.Contains("Shooter", StringComparison.OrdinalIgnoreCase)
            || actorName.Contains("Guard", StringComparison.OrdinalIgnoreCase)
            || actorName.Contains("Dragon", StringComparison.OrdinalIgnoreCase)
            || actorName.Contains("Fleet", StringComparison.OrdinalIgnoreCase)
            || actorName.Contains("Boss", StringComparison.OrdinalIgnoreCase);
    }

    private static float DefaultEnemyRadarRange(string actorName)
    {
        if (actorName.Contains("Boss", StringComparison.OrdinalIgnoreCase))
            return 55f;
        if (actorName.Contains("Dragon", StringComparison.OrdinalIgnoreCase)
            || actorName.Contains("Ship", StringComparison.OrdinalIgnoreCase)
            || actorName.Contains("Fleet", StringComparison.OrdinalIgnoreCase)
            || actorName.Contains("Guard", StringComparison.OrdinalIgnoreCase))
            return 42f;
        if (actorName.Contains("Shooter", StringComparison.OrdinalIgnoreCase)
            || actorName.Contains("Orange", StringComparison.OrdinalIgnoreCase))
            return 34f;

        return 24f;
    }

    private void DamagePlayer(string reason, int amount)
    {
        if (_editorMode || _playsetMode != PlaysetMode.Platformer)
            return;

        PlatformerDamageResult damage = PlatformerRuntime.TryApplyDamage(reason, amount, _partialDamageEnabled);
        if (damage.Outcome == PlatformerDamageOutcome.Ignored)
            return;

        if (_partialDamageEnabled)
            _playfield.ThrowComicImpact(_player.Position + _player.Size * 0.5f, RandomComicWord("hurt"), 1.25f);
        if (damage.Outcome == PlatformerDamageOutcome.Hurt)
        {
            PlaySound("player-hurt");
            RefreshPlatformerHud();
            return;
        }

        ReactToPlayerLifeLost(reason);
    }

    private void KillPlayer(string reason)
    {
        if (_editorMode || _playsetMode != PlaysetMode.Platformer)
            return;

        PlatformerDamageResult damage = PlatformerRuntime.TryApplyDamage(reason, 1, partialDamage: false);
        if (damage.Outcome != PlatformerDamageOutcome.LifeLost)
            return;

        ReactToPlayerLifeLost(reason);
    }

    private void ReactToPlayerLifeLost(string reason)
    {
        ClearPlayerShots();
        ClearEnemyShots();
        _playfield.ThrowComicImpact(_player.Position + _player.Size * 0.5f, ComicWordForPlayerLoss(reason), 1.65f);
        PlaySound("player-hurt");
        StartDeathVisual();
        RefreshPlatformerHud(reason);
    }

    private void StartDeathVisual()
    {
        ApplyDeathStrobeSettings();
        _playerVelocity = Vector2.Zero;
        _player.MotionState = ActorMotionState.Death;
        _player.AnimationClock = 0;
    }

    private string RandomComicWord(string kind)
    {
        int seed = Mathf.Abs(Mathf.RoundToInt((float)(_elapsed * 97.0))) + _platformerScore * 7 + _platformerDeaths * 19;
        return OnomatopoeiaVocabulary.Pick(kind, seed);
    }

    private static string ComicWordForPlayerLoss(string reason)
    {
        string upper = reason.ToUpperInvariant();
        if (upper.Contains("FALL") || upper.Contains("GUTTER") || upper.Contains("PIT") || upper.Contains("OUT"))
            return "OUCH";
        if (upper.Contains("SHOT") || upper.Contains("LASER"))
            return "ZAP";
        if (upper.Contains("CONTACT") || upper.Contains("GUARD") || upper.Contains("DRAGON"))
            return "BONK";

        return "OUCH";
    }

    private Rect2 PlayerHitBounds()
    {
        return PlatformerWorldQuery.InsetActorBounds(_player.Position, _player.Size);
    }

    private static Rect2 EnemyHitBounds(ActorView enemy)
    {
        return PlatformerWorldQuery.InsetActorBounds(enemy.Position, enemy.Size);
    }

    private void QueueProjectileOcrTarget(PlayerShot shot)
    {
        if (!_playfield.HasCapturedPage || shot.Velocity.LengthSquared() <= 0.01f)
            return;

        Vector2 direction = shot.Velocity.Normalized();
        Rect2? bestWord = null;
        float bestScore = float.PositiveInfinity;

        foreach (Rect2 word in _playfield.GetTextObjectRegions(TextObjectGranularity.Word))
        {
            if (_playfield.Ocr.TryGetLabel(word, out _))
                continue;

            Vector2 offset = word.GetCenter() - shot.Position;
            float ahead = offset.Dot(direction);
            if (ahead < 0f || ahead > _textUnitPixels * 42f)
                continue;

            float lateral = Mathf.Abs(direction.Cross(offset));
            float allowedLateral = Mathf.Max(word.Size.Y * 1.8f, _textUnitPixels * 3f);
            if (lateral > allowedLateral)
                continue;

            float score = ahead + lateral * 4f;
            if (score < bestScore)
            {
                bestScore = score;
                bestWord = word;
            }
        }

        if (bestWord is Rect2 target && _playfield.TryCreateOcrSample(target, out Image? sample) && sample is not null)
            _playfield.Ocr.QueueRegion(target, sample);
    }

    private bool TryHitTextObject(Rect2 shotBounds, out Vector2 impactPosition)
    {
        impactPosition = shotBounds.GetCenter();
        if (!_textDestructionEnabled || !_playfield.HasCapturedPage)
            return false;

        foreach (Rect2 letter in _playfield.GetTextObjectRegions(TextObjectGranularity.Letter))
        {
            if (!shotBounds.Intersects(letter))
                continue;

            impactPosition = letter.GetCenter();
            _playfield.EraseDocumentText(letter.Grow(1.5f));
            return true;
        }

        return false;
    }

    private void ClearPlayerShots()
    {
        if (_playerShots.Count == 0)
            return;

        _playerShots.Clear();
        PushShotPositionsToPlayfield();
    }

    private void PushShotPositionsToPlayfield()
    {
        Vector2[] positions = new Vector2[_playerShots.Count];
        for (int i = 0; i < _playerShots.Count; i++)
            positions[i] = _playerShots[i].Position;

        _playfield.SetPlayerShotPositions(positions);
    }

    private void ClearEnemyShots()
    {
        if (_enemyShots.Count == 0)
            return;

        _enemyShots.Clear();
        PushEnemyShotPositionsToPlayfield();
    }

    private void PushEnemyShotPositionsToPlayfield()
    {
        Vector2[] positions = new Vector2[_enemyShots.Count];
        for (int i = 0; i < _enemyShots.Count; i++)
            positions[i] = _enemyShots[i].Position;

        _playfield.SetEnemyShotPositions(positions);
    }

    private void RefreshPlatformerHud(string? status = null)
    {
        if (_platformerHud is null)
            return;

        if (!string.IsNullOrWhiteSpace(status))
            _platformerStatus = status;

        PlatformerProgressState progress = PlatformerRuntime.Snapshot().Progress;
        int visibleEnemies = _actors.Skip(1).Count(actor => actor.Visible && actor.AnimationSet is not null);
        _platformerHud.ApplyTelemetry(new PlatformerHudTelemetry(
            progress.Score,
            progress.Lives,
            progress.Health,
            progress.MaxHealth,
            progress.Deaths,
            visibleEnemies,
            _enemyShots.Count,
            _enemyShotRangeUnits,
            progress.Status,
            !_launchScreenActive && _playsetMode == PlaysetMode.Platformer));
    }

    private void UpdatePlayerAnimation(float inputX, bool climbing)
    {
        if (climbing)
        {
            // Crawl is the current runtime slot for imported Climb sequences.
            // A dedicated directional Climb state can replace this compatibility
            // mapping when the animation schema is expanded.
            _player.MotionState = ActorMotionState.Crawl;
            return;
        }

        if (_gunEnabled && _shootAnimSeconds > 0)
        {
            _player.MotionState = _playerOnGround ? ActorMotionState.RunShoot : ActorMotionState.JumpShoot;
            return;
        }

        if (!_playerOnGround)
        {
            _player.MotionState = _playerVelocity.Y < 0 ? ActorMotionState.JumpUp : ActorMotionState.Fall;
            return;
        }

        _player.MotionState = Mathf.Abs(inputX) > 0.05f || Mathf.Abs(_playerVelocity.X) > motionThreshold()
            ? ActorMotionState.Run
            : ActorMotionState.Idle;

        float motionThreshold() => Mathf.Max(_textUnitPixels, 6f);
    }

    private void ResolveVerticalCollisions(PlatformerWorldQuery world, ref Vector2 next)
    {
        PlatformerVerticalMotion resolved = world.ResolveVertical(
            _playerPosition,
            next,
            _playerVelocity,
            _player.Size,
            clampToTop: true);
        next = resolved.Position;
        _playerVelocity = resolved.Velocity;
        _playerOnGround = resolved.Grounded;
    }

    private static bool ResolveEnemyVerticalCollisions(PlatformerWorldQuery world, ActorView enemy, ref Vector2 next, ref Vector2 velocity)
    {
        PlatformerVerticalMotion resolved = world.ResolveVertical(
            enemy.Position,
            next,
            velocity,
            enemy.Size,
            clampToTop: false);
        next = resolved.Position;
        velocity = resolved.Velocity;
        return resolved.Grounded;
    }

    private static bool IsFlyingEnemy(ActorView enemy)
    {
        if (enemy.AiMode == ActorAiMode.Flying)
            return true;
        string name = enemy.ActorName;
        return name.Contains("Dragon", StringComparison.OrdinalIgnoreCase)
            || name.Contains("Ship", StringComparison.OrdinalIgnoreCase)
            || name.Contains("Fleet", StringComparison.OrdinalIgnoreCase)
            || name.Contains("Boss", StringComparison.OrdinalIgnoreCase)
            || name.Contains("Fly", StringComparison.OrdinalIgnoreCase);
    }

    private bool EnemyTracksPlayer(ActorView enemy)
    {
        return GroundEnemyIntentPlanner.TracksPlayer(enemy.AiMode, _enemyTracksPlayer);
    }

    private PlatformerWorldQuery CapturePlatformerWorldQuery()
    {
        WorldObject[] placed = _playfield.GetPlacedWorldObjects();
        WorldObject? start = placed.LastOrDefault(worldObject =>
            worldObject.MarkerRole == MarkerRole.Start || worldObject.Kind == WorldObjectKind.StartPoint);
        PlatformerActorCollider[] hostiles = _actors
            .Skip(1)
            .Where(actor => actor.Visible && actor.AnimationSet is not null)
            .Select(actor => new PlatformerActorCollider(actor.EntityId, actor.ActorName, EnemyHitBounds(actor)))
            .ToArray();
        PlatformerSpawnRule[] spawns = placed
            .Where(worldObject => worldObject.MarkerRole == MarkerRole.EnemySpawn
                || worldObject.Kind == WorldObjectKind.EnemySpawnPoint)
            .Select(PlatformerSpawnRule.FromWorldObject)
            .ToArray();

        return new PlatformerWorldQuery(
            _playfield.PlayBounds,
            _textUnitPixels,
            _playfield.ElapsedSeconds,
            _minLandingSupportRatio,
            GetSolidSurfaces(),
            GetLineSurfaces(),
            hostiles,
            _playfield.GetGoalBounds(),
            start?.Center,
            spawns);
    }

    private IEnumerable<Rect2> GetSolidSurfaces()
    {
        if (!_playfield.HasCapturedPage)
        {
            yield return _playfield.GetFloor();

            foreach (Rect2 platform in _playfield.GetPlatforms())
                yield return platform;

            foreach (WorldObject barricade in _playfield.GetBarricades())
                yield return barricade.Bounds(_textUnitPixels, _playfield.ElapsedSeconds);

            yield break;
        }

        if (_textTerrainEnabled)
        {
            foreach (Rect2 word in _playfield.GetTextObjectRegions(TextObjectGranularity.Word))
                yield return new Rect2(
                    word.Position + new Vector2(-_textUnitPixels * 0.18f, 2f),
                    new Vector2(word.Size.X + _textUnitPixels * 0.36f, Mathf.Max(2f, Mathf.Min(word.Size.Y, _textUnitPixels * 0.45f)))
                );
        }

        foreach (WorldObject barricade in _playfield.GetBarricades())
            yield return barricade.Bounds(_textUnitPixels, _playfield.ElapsedSeconds);

        if (_platformerSafetyFloor)
            yield return new Rect2(_playfield.PlayBounds.Position.X, _playfield.PlayBounds.End.Y - 4f, _playfield.PlayBounds.Size.X, 4f);
    }

    private IEnumerable<WorldObject> GetLineSurfaces()
    {
        foreach (WorldObject ramp in _playfield.GetRamps())
            yield return ramp;

        foreach (WorldObject conveyor in _playfield.GetConveyors())
            yield return conveyor;

        foreach (WorldObject elevator in _playfield.GetElevators())
            yield return elevator;
    }

    private void ApplyActorScale()
    {
        Vector2 playerSize = new(
            Mathf.Round(_textUnitPixels * 3.0f * _actorSizeMultiplier),
            Mathf.Round(_textUnitPixels * 4.6f * _actorSizeMultiplier)
        );
        Vector2 cardSize = new(_textUnitPixels * 6.5f, _textUnitPixels * 7f);

        for (int i = 0; i < _actors.Count; i++)
        {
            _actors[i].Size = i == 0 ? playerSize : cardSize;
            _actors[i].CustomMinimumSize = _actors[i].Size;
        }
    }

    private void SetActorSizeMultiplier(float multiplier)
    {
        if (_selectedActor is not null && !ReferenceEquals(_selectedActor, _player))
        {
            ScaleSelectedEnemy(multiplier);
            return;
        }

        _actorSizeMultiplier = multiplier;
        Vector2 playerSize = new(
            Mathf.Round(_textUnitPixels * 3.0f * _actorSizeMultiplier),
            Mathf.Round(_textUnitPixels * 4.6f * _actorSizeMultiplier)
        );
        _player.Size = playerSize;
        _player.CustomMinimumSize = playerSize;
        SnapPlayerToStart();
        _playfield.QueueRedraw();
        RefreshMotionText();
    }

    private void ScaleSelectedEnemy(float multiplier)
    {
        float baseHeight = Mathf.Max(_textUnitPixels * 7f, 1f);
        float currentBottom = _selectedActor.Position.Y + _selectedActor.Size.Y;
        float aspect = _selectedActor.Size.X > 0 && _selectedActor.Size.Y > 0
            ? _selectedActor.Size.X / _selectedActor.Size.Y
            : 1f;
        float newHeight = Mathf.Round(baseHeight * multiplier);
        float newWidth = Mathf.Round(newHeight * aspect);
        _selectedActor.Size = new Vector2(newWidth, newHeight);
        _selectedActor.CustomMinimumSize = _selectedActor.Size;
        _selectedActor.Position = new Vector2(_selectedActor.Position.X, currentBottom - newHeight);
        _selectedActor.ManualPlacement = true;
        _selectedActor.QueueRedraw();
        RefreshMotionText();
        _inspectorText.Text = $"{_selectedActor.ActorName} scaled to {multiplier:0.##}x enemy size.\n\nActor size buttons affect the selected enemy when an enemy is selected; select the player to tune the player/text ratio.";
    }

    private void UpdateCursorMode()
    {
        bool gameplayPointer = !_editorMode && PlaysetRequestsGameplayPointer();
        Input.MouseMode = _bossMode
            || _editorMode
            || gameplayPointer
            ? Input.MouseModeEnum.Visible
            : Input.MouseModeEnum.Hidden;
    }

    private bool PlaysetRequestsGameplayPointer()
    {
        // Tower Defense, drawing, or pointer-as-actor playsets can opt in here
        // when their gameplay contract is implemented. All current modes are
        // deliberately keyboard-driven and hide the Windows pointer.
        return false;
    }

    private void SnapPlayerToStart()
    {
        if (_player is null)
            return;

        ApplyActorScale();
        Vector2? editorStart = _playfield.GetEditorStartPosition(_player.Size);
        if (editorStart is not null)
            _playerPosition = editorStart.Value;
        else if (_platformerMode == PlatformerMode.Vertical)
        {
            Rect2 bounds = _playfield.PlayBounds;
            _playerPosition = new Vector2(
                bounds.Position.X + bounds.Size.X * 0.21f,
                bounds.Position.Y + bounds.Size.Y * 0.72f - _player.Size.Y);
        }
        else
            _playerPosition = _playfield.GetSpawnPosition(_player.Size);

        _player.Position = _playerPosition;
        _playerVelocity = Vector2.Zero;
        _playerOnGround = true;
        _rollingBarrelStates.Clear();
        _playfield.ClearRollingBarrelRuntimeCenters();
        ClearPlayerShots();
    }

    private void OnPlayfieldResized()
    {
        if (!_editorMode || _playfield.HasStartMarker() || !_player.ManualPlacement)
            SnapPlayerToStart();

        _playfield.QueueRedraw();
    }

    private void RefreshMotionText()
    {
        if (_motionLabel is null || _player is null)
            return;

        string mode = _platformerMode == PlatformerMode.Horizontal ? "horizontal run" : "vertical climb";
        string ground = _playerOnGround ? "grounded" : "airborne";
        _motionLabel.Text = $"{mode}  |  text unit {_textUnitPixels:0}px  |  actor {_player.Size.Y:0}px tall ({_actorSizeMultiplier:0.##}x)  |  gravity {_gravityScale:0.00}x  |  support {_minLandingSupportRatio * 100f:0}%  |  fall death {_fallDeathHeightUnits:0}u  |  {(_gunEnabled ? "gun" : "no gun")}  |  {ground}";
    }

    private void UpdateAttributeControls(WorldObject? selected)
    {
        if (_attributeText is null || _speedSlider is null || _thicknessSlider is null || _rangeSlider is null || _opacitySlider is null || _gravitySlider is null || _tintPicker is null || _customTintCheck is null)
            return;

        _updatingAttributeControls = true;
        _gravitySlider.Value = _gravityScale;
        if (selected is null)
        {
            _bindEnemySpawnButton.Visible = false;
            _clearEnemySpawnButton.Visible = false;
            _speedAttributeLabel.Text = "Speed / force";
            _thicknessAttributeLabel.Text = "Thickness / collision pad";
            _rangeAttributeLabel.Text = "Range of motion";
            _speedSlider.Editable = false;
            _thicknessSlider.Editable = false;
            _rangeSlider.Editable = false;
            _opacitySlider.Editable = false;
            _tintPicker.Disabled = true;
            _customTintCheck.Disabled = true;
            _customTintCheck.ButtonPressed = false;
            _speedSlider.MinValue = -180;
            _speedSlider.MaxValue = 180;
            _speedSlider.Step = 1;
            _speedSlider.Value = 0;
            _thicknessSlider.MinValue = 0.3;
            _thicknessSlider.MaxValue = 3.0;
            _thicknessSlider.Step = 0.1;
            _thicknessSlider.Value = 0.8;
            _rangeSlider.MinValue = 0;
            _rangeSlider.MaxValue = 80;
            _rangeSlider.Step = 0.5;
            _rangeSlider.Value = 5;
            _opacitySlider.Value = 1;
            _tintPicker.Color = new Color("#5CB8A7");
            _attributeText.Text =
                "No placed object selected.\n\n"
                + $"Gravity: {_gravityScale:0.00}x\n"
                + $"Text terrain: {(_textTerrainEnabled ? "on" : "off")}\n"
                + $"Text crawl: {(_playfield.TextCrawlEnabled ? "on" : "off")}\n"
                + $"Shot text damage: {(_textDestructionEnabled ? "on" : "off")}";
            _updatingAttributeControls = false;
            return;
        }

        bool isEnemySpawn = selected.Kind == WorldObjectKind.EnemySpawnPoint;
        _speedAttributeLabel.Text = isEnemySpawn ? "Spawn interval (seconds)" : "Speed / force";
        _thicknessAttributeLabel.Text = isEnemySpawn ? "Burst count" : "Thickness / collision pad";
        _rangeAttributeLabel.Text = isEnemySpawn ? "Maximum active copies" : "Range of motion";
        _bindEnemySpawnButton.Visible = isEnemySpawn;
        _clearEnemySpawnButton.Visible = isEnemySpawn;
        _enemySpawnBindings.TryGetValue(selected.InstanceId, out string? boundTemplateId);
        ActorView? boundTemplate = string.IsNullOrWhiteSpace(boundTemplateId)
            ? null
            : _actors.FirstOrDefault(actor => actor.EntityId == boundTemplateId && !actor.IsPlayable);
        bool canBindSelected = isEnemySpawn
            && _selectedActor is not null
            && !_selectedActor.IsPlayable
            && !_spawnedEnemies.ContainsKey(_selectedActor);
        _bindEnemySpawnButton.Disabled = !canBindSelected;
        _bindEnemySpawnButton.Text = boundTemplate is not null
            ? $"Bound: {boundTemplate.ActorName}"
            : canBindSelected
                ? $"Bind {_selectedActor?.ActorName ?? "Selected Enemy"}"
                : "Bind Selected Enemy";
        _clearEnemySpawnButton.Disabled = boundTemplate is null;
        _speedSlider.Editable = true;
        _speedSlider.MinValue = isEnemySpawn ? 1 : -180;
        _speedSlider.MaxValue = isEnemySpawn ? 10 : 180;
        _speedSlider.Step = 1;
        _thicknessSlider.Editable = true;
        _thicknessSlider.MinValue = isEnemySpawn ? 1 : 0.3;
        _thicknessSlider.MaxValue = isEnemySpawn ? 10 : selected.Kind == WorldObjectKind.Ladder ? 4.0 : 3.0;
        _thicknessSlider.Step = isEnemySpawn ? 1 : 0.1;
        _rangeSlider.Editable = selected.Kind == WorldObjectKind.Elevator || isEnemySpawn;
        _rangeSlider.MinValue = isEnemySpawn ? 1 : 0;
        _rangeSlider.MaxValue = isEnemySpawn ? 10 : 80;
        _rangeSlider.Step = isEnemySpawn ? 1 : 0.5;
        _opacitySlider.Editable = true;
        _tintPicker.Disabled = false;
        _customTintCheck.Disabled = false;
        _customTintCheck.ButtonPressed = selected.UseCustomTint;
        _speedSlider.Value = selected.SpeedUnits;
        _thicknessSlider.Value = Mathf.Clamp(selected.ThicknessUnits, 0.3f, (float)_thicknessSlider.MaxValue);
        _rangeSlider.Value = selected.RangeUnits;
        _opacitySlider.Value = selected.Opacity;
        _tintPicker.Color = selected.UseCustomTint ? selected.Tint : DefaultWorldObjectColor(selected.Kind);
        _attributeText.Text = isEnemySpawn
            ? "Enemy Spawn Point\n"
                + $"Spawn interval: {Mathf.Clamp(Mathf.Round(selected.SpeedUnits), 1f, 10f):0} sec\n"
                + $"Burst count: {Mathf.Clamp(Mathf.Round(selected.ThicknessUnits), 1f, 10f):0}\n"
                + $"Max active: {Mathf.Clamp(Mathf.Round(selected.RangeUnits), 1f, 10f):0}\n"
                + $"Opacity: {selected.Opacity * 100f:0}%\n"
                + $"Color: {(selected.UseCustomTint ? "custom" : "default")}\n"
                + "Editor-only: visible while building, hidden during play.\n"
                + $"Enemy Card: {(boundTemplate?.ActorName ?? "unbound (inert)")}\n"
                + "Select an enemy, then return to this Spawn Point and bind it. Runtime copies are pooled; counts stay small and 10 is the hard ceiling."
            : $"{selected.Kind}\n"
                + $"Speed/force: {selected.SpeedUnits:0.0}\n"
                + $"Thickness: {selected.ThicknessUnits:0.0}\n"
                + $"Range: {selected.RangeUnits:0.0} text units\n"
                + $"Opacity: {selected.Opacity * 100f:0}%\n"
                + $"Color: {(selected.UseCustomTint ? "custom" : "default")}\n"
                + $"Gravity: {_gravityScale:0.00}x\n"
                + (selected.IsEditorOnly ? "Editor-only: visible while building, hidden during play.\n" : "")
                + "A/B endpoints rotate and scale line tools. Rotate nudges most selected objects around their center. Ladders stay vertical and use thickness as climb width.";
        _updatingAttributeControls = false;
    }

    private void BindSelectedEnemyToSpawn()
    {
        WorldObject? marker = _playfield.GetSelectedWorldObject();
        if (marker is null || marker.Kind != WorldObjectKind.EnemySpawnPoint)
            return;
        if (_selectedActor is null || _selectedActor.IsPlayable || _spawnedEnemies.ContainsKey(_selectedActor))
        {
            _inspectorText.Text = "Select an authored enemy Card first, then select the Enemy Spawn Point and press Bind.";
            return;
        }

        _enemySpawnBindings[marker.InstanceId] = _selectedActor.EntityId;
        _enemySpawnScheduler.Reset();
        MarkSessionDirty($"{marker.Kind} bound to {_selectedActor.ActorName}");
        UpdateAttributeControls(marker);
        _inspectorText.Text = $"Enemy Spawn Point bound to {_selectedActor.ActorName}.\n\n"
            + "Speed is the interval in seconds; Thickness is burst count; Range is maximum active. The marker remains editor-only.";
    }

    private void ClearSelectedEnemySpawnBinding()
    {
        WorldObject? marker = _playfield.GetSelectedWorldObject();
        if (marker is null || marker.Kind != WorldObjectKind.EnemySpawnPoint)
            return;
        if (!_enemySpawnBindings.Remove(marker.InstanceId))
            return;

        _enemySpawnScheduler.Reset();
        MarkSessionDirty("Enemy Spawn Point binding cleared");
        UpdateAttributeControls(marker);
        _inspectorText.Text = "Enemy Spawn Point is unbound and inert.";
    }

    private static void EnsureInputActions()
    {
        EnsureAction("dack_left", Key.A, Key.Left);
        EnsureAction("dack_right", Key.D, Key.Right);
        EnsureAction("dack_up", Key.W, Key.Up);
        EnsureAction("dack_down", Key.S, Key.Down);
        EnsureAction("dack_jump", Key.Space);
        EnsureAction("dack_shoot", Key.J, Key.X);
    }

    private static void EnsureAction(string actionName, params Key[] keys)
    {
        StringName action = actionName;
        if (!InputMap.HasAction(action))
            InputMap.AddAction(action);

        // Defaults are a fallback, not authority. Project-defined events and
        // future user Input Profiles must survive Main's startup pass.
        if (InputMap.ActionGetEvents(action).Count > 0)
            return;

        foreach (Key key in keys)
        {
            InputMap.ActionAddEvent(action, new InputEventKey
            {
                PhysicalKeycode = key
            });
        }
    }

    private static Label Heading(string text)
    {
        Label label = new() { Text = text, ThemeTypeVariation = "DackHeading" };
        label.AddThemeColorOverride("font_color", DackUiTheme.Teal);
        label.AddThemeFontSizeOverride("font_size", 12);
        return label;
    }

    private static Button Button(string text)
    {
        Button button = new()
        {
            Text = text,
            CustomMinimumSize = new Vector2(0, 38),
            FocusMode = FocusModeEnum.None,
            SizeFlagsHorizontal = SizeFlags.ShrinkBegin
        };
        return button;
    }

    private static OptionButton SoundPicker(string tooltip)
    {
        OptionButton picker = new()
        {
            TooltipText = tooltip,
            CustomMinimumSize = new Vector2(280, 36),
            FocusMode = FocusModeEnum.None,
            SizeFlagsHorizontal = SizeFlags.ShrinkBegin
        };
        return picker;
    }

    private static HBoxContainer ButtonRow(params Button[] buttons)
    {
        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 6);
        foreach (Button button in buttons)
        {
            button.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            row.AddChild(button);
        }

        return row;
    }

    private static HBoxContainer BuildClipRangeRow(string labelText, out SpinBox start, out SpinBox end, int defaultStart, int defaultEnd, int maxFrame)
    {
        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 6);

        Label label = new()
        {
            Text = labelText,
            CustomMinimumSize = new Vector2(64, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        label.AddThemeFontSizeOverride("font_size", 12);
        label.AddThemeColorOverride("font_color", new Color("#202A34"));
        row.AddChild(label);

        start = ClipEndpointSpin(defaultStart, maxFrame);
        end = ClipEndpointSpin(defaultEnd, maxFrame);
        row.AddChild(start);
        row.AddChild(end);
        return row;
    }

    private static SpinBox ClipEndpointSpin(int value, int maxFrame)
    {
        SpinBox spin = new()
        {
            MinValue = 0,
            MaxValue = Mathf.Max(0, maxFrame),
            Value = Mathf.Clamp(value, 0, Mathf.Max(0, maxFrame)),
            Step = 1,
            CustomMinimumSize = new Vector2(58, 30),
            FocusMode = FocusModeEnum.Click
        };
        spin.AddThemeColorOverride("font_color", new Color("#202A34"));
        spin.AddThemeColorOverride("font_hover_color", new Color("#101820"));
        spin.AddThemeColorOverride("font_focus_color", new Color("#101820"));
        spin.GetLineEdit().FocusMode = FocusModeEnum.Click;
        spin.GetLineEdit().SelectAllOnFocus = true;
        StyleLightEditorLineEdit(spin.GetLineEdit());
        return spin;
    }

    private static LineEdit ClipEndpointEdit(int value, int maxFrame)
    {
        LineEdit edit = new()
        {
            Text = Mathf.Clamp(value, 0, Mathf.Max(0, maxFrame)).ToString(),
            PlaceholderText = "-",
            CustomMinimumSize = new Vector2(52, 30),
            FocusMode = FocusModeEnum.Click,
            SelectAllOnFocus = true,
            TooltipText = "Frame number, or '-' if this character does not use this animation."
        };
        edit.AddThemeFontSizeOverride("font_size", 12);
        StyleLightEditorLineEdit(edit);
        return edit;
    }

    private static void StyleLightEditorCheckBox(CheckBox checkBox)
    {
        checkBox.AddThemeColorOverride("font_color", new Color("#202A34"));
        checkBox.AddThemeColorOverride("font_hover_color", new Color("#101820"));
        checkBox.AddThemeColorOverride("font_pressed_color", new Color("#101820"));
        checkBox.AddThemeColorOverride("font_focus_color", new Color("#101820"));
        checkBox.AddThemeColorOverride("font_disabled_color", new Color("#737F8C"));
        checkBox.AddThemeFontSizeOverride("font_size", 12);
    }

    private static void StyleLightEditorLineEdit(LineEdit lineEdit)
    {
        lineEdit.AddThemeColorOverride("font_color", new Color("#202A34"));
        lineEdit.AddThemeColorOverride("font_placeholder_color", new Color("#737F8C"));
        lineEdit.AddThemeColorOverride("font_selected_color", new Color("#FFFFFF"));
        lineEdit.AddThemeColorOverride("selection_color", new Color("#4378B8"));
        lineEdit.AddThemeFontSizeOverride("font_size", 12);
    }

    private Control CharacterSlotShelf(string title, string current, string description, string? targetTab = null)
    {
        string[] acceptedKinds = title switch
        {
            "Projectile" => ["projectile"],
            "Explosion" => ["effect"],
            "AI / Behavior" => ["behavior"],
            "Sounds" => ["sound"],
            "Text Rules" => ["text-rule"],
            _ => []
        };
        CardSlot shelf = new(title, current, description, acceptedKinds);
        shelf.Activated += _ =>
        {
            if (!string.IsNullOrWhiteSpace(targetTab))
                SelectCockpitTab(targetTab);
            _inspectorText.Text = $"{title} slot\n\n{description}\n\nDrag a compatible card here or open its catalog.";
        };
        shelf.CardDropped += (slot, card) =>
        {
            string cardId = card.ContainsKey("dackCardSourceId")
                ? card["dackCardSourceId"].AsString()
                : card.ContainsKey("dackCardId") ? card["dackCardId"].AsString() : "";
            ActivateProjectileCard(cardId);
            slot.SetCurrent($"Current: {cardId}");
        };
        return shelf;
    }

    private static HSlider AttributeSlider(double min, double max, double value, double step)
    {
        HSlider slider = new()
        {
            MinValue = min,
            MaxValue = max,
            Value = value,
            Step = step,
            CustomMinimumSize = new Vector2(0, 26),
            SizeFlagsHorizontal = SizeFlags.ExpandFill
        };
        slider.FocusMode = FocusModeEnum.None;
        return slider;
    }

    private static Color DefaultWorldObjectColor(WorldObjectKind kind)
    {
        return kind switch
        {
            WorldObjectKind.Ladder => new Color("#8A5A37"),
            WorldObjectKind.Ramp => new Color("#5CB8A7"),
            WorldObjectKind.Slide => new Color("#FF5C35"),
            WorldObjectKind.Conveyor => new Color("#4378B8"),
            WorldObjectKind.Elevator => new Color("#F4C95D"),
            WorldObjectKind.StartPoint => new Color("#B56CFF"),
            WorldObjectKind.GoalPoint => new Color("#F4C95D"),
            WorldObjectKind.HiddenSwitch => new Color("#FF2BD6"),
            WorldObjectKind.EnemySpawnPoint => new Color("#FF2B2B"),
            WorldObjectKind.Checkpoint => new Color("#5CB8A7"),
            WorldObjectKind.PinballFlipper => new Color("#FF5C35"),
            WorldObjectKind.PinballBumper => new Color("#5CB8A7"),
            WorldObjectKind.PinballPlunger => new Color("#B56CFF"),
            WorldObjectKind.PinballDrain => new Color("#202A34"),
            WorldObjectKind.PinballRollover => new Color("#F4C95D"),
            WorldObjectKind.PinballGate => new Color("#5CB8FF"),
            WorldObjectKind.Coin => new Color("#F4C95D"),
            WorldObjectKind.Gem => new Color("#B56CFF"),
            WorldObjectKind.Barricade => new Color("#8A5A37"),
            WorldObjectKind.RollingBarrel => new Color("#8A5A37"),
            _ => new Color("#5CB8A7")
        };
    }

    private static PanelContainer CockpitPanel(float width)
    {
        PanelContainer panel = new()
        {
            CustomMinimumSize = new Vector2(width, 0),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        panel.AddThemeStyleboxOverride("panel", DackUiTheme.Surface(DackUiTheme.Paper.ToHtml(), "#C4CDD3", 8, 1));
        return panel;
    }

    private void OpenSnapshotWorkshop()
    {
        if (!_playfield.TryCreateSnapshotWorkshopSource(out SnapshotWorkshopSource? source) || source is null)
        {
            _inspectorText.Text = "Snapshot Workshop needs a captured playfield before it can create an editable word map.";
            return;
        }

        if (_snapshotWorkshop is null)
        {
            _snapshotWorkshop = new SnapshotWorkshop { Visible = false, Theme = _editorTheme };
            _snapshotWorkshop.CloseRequested += CloseSnapshotWorkshop;
            _snapshotWorkshop.CommitRequested += CommitSnapshotWorkshop;
            (_dualMonitorLayout && _cockpitWindow is not null ? (Node)_cockpitWindow : this).AddChild(_snapshotWorkshop);
            _snapshotWorkshop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        }

        _snapshotWorkshop.Configure(source);
        _snapshotWorkshop.Visible = true;
        _snapshotWorkshop.MoveToFront();
        if (_cockpit is not null)
            _cockpit.Visible = false;
        if (_floatingInspector is not null)
            _floatingInspector.Visible = false;
        SyncEditorModeToScene();
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    private void CloseSnapshotWorkshop()
    {
        if (_snapshotWorkshop is not null)
            _snapshotWorkshop.Visible = false;
        if (_cockpit is not null)
            _cockpit.Visible = true;
        SyncEditorModeToScene();
        Input.MouseMode = Input.MouseModeEnum.Visible;
        RefreshCockpitStatus();
    }

    private void CommitSnapshotWorkshop(SnapshotWorkshopCommit commit)
    {
        if (!_playfield.ApplyConfirmedWordRegions(commit.ApplicationBoundary, commit.Words))
        {
            _inspectorText.Text = "The Snapshot region could not be committed because it contains no usable registered words. Adjust the boundary or refresh the analysis and try again.";
            return;
        }

        _platformerSafetyFloor = commit.PlatformerFloor;
        int paragraphCount = _playfield.PromoteCreatorParagraphs(commit.Paragraphs);

        CloseSnapshotWorkshop();
        _brickbatOverlay?.ResetGame();
        _pinballOverlay?.ResetGame();
        RefreshPlayfieldProfile();
        MarkSessionDirty($"Committed Snapshot playfield region with {commit.Words.Count} registered words and {paragraphCount} paragraph objects");
        _inspectorText.Text = $"Snapshot Workshop committed the playfield boundary, {(commit.PlatformerFloor ? "a platformer floor" : "open-bottom plunge rules")}, {commit.Words.Count} automatically registered words, and {paragraphCount} transformable paragraph objects.\n\nOCR cache was refreshed. The original screenshot was not changed.";
    }

    private void PromoteAnalyzedRegion(AnalysisRegionKind kind, string label)
    {
        if (!_playfield.PromoteLargestRegion(kind))
        {
            _inspectorText.Text = $"No unused {label} candidate is available in the current Snapshot Analysis.";
            return;
        }

        MarkSessionDirty($"Promoted analyzed {label}");
        _inspectorText.Text = $"The largest unused {label} is now a clone-bound object. Drag its body to move it, the yellow corner to scale it, or the green handle to rotate it. The original source and immutable Snapshot were not edited.";
    }

    private void SaveAnalysisAssessment()
    {
        string outputPath = Path.Combine(GetSnapshotDirectory(), "analysis-assessment-latest.json");
        if (!_playfield.TrySaveAnalysisAssessment(outputPath))
        {
            _inspectorText.Text = "No active Snapshot Analysis assessment is available to save.";
            return;
        }
        _inspectorText.Text = $"Importer assessment saved.\n\n{outputPath}\n\n{_playfield.AssessmentSummary}\n\nThe record is bound to the current Snapshot ID, Analysis revision, and algorithm version so future importer results can be compared honestly.";
    }

    private void RefreshPlayfieldProfile()
    {
        if (_playfieldProfileLabel is null || _playfieldRecommendationButtons is null)
            return;

        foreach (Node child in _playfieldRecommendationButtons.GetChildren())
            child.QueueFree();

        PlayfieldProfile? profile = _playfield.Profile;
        if (profile is null)
        {
            _playfieldProfileLabel.Text = "No captured Snapshot is available. Recommendations begin after native-resolution intake.";
            return;
        }

        _playfieldProfileLabel.Text = profile.Summary();
        foreach (PlayfieldRecommendation recommendation in profile.Recommendations)
        {
            Button tryRecommendation = Button($"Try {recommendation.Playset} ({recommendation.NaturalFit:P0} fit)");
            tryRecommendation.TooltipText = $"{recommendation.Readiness}. Build cost {recommendation.ConstructionCost:P0}; confidence {recommendation.Confidence:P0}. {recommendation.Reason} {recommendation.SuggestedConstruction}";
            tryRecommendation.Pressed += () => ApplyPlayfieldRecommendation(recommendation);
            _playfieldRecommendationButtons.AddChild(tryRecommendation);
        }
    }

    private void ApplyPlayfieldRecommendation(PlayfieldRecommendation recommendation)
    {
        PlaysetMode mode = recommendation.Playset switch
        {
            "Side-View Platformer" => PlaysetMode.Platformer,
            "Brickbat" => PlaysetMode.Brickbat,
            "Pinball" => PlaysetMode.Pinball,
            _ => PlaysetMode.Overhead
        };
        SetPlaysetMode(mode);
        MarkSessionDirty($"Applied {recommendation.Playset} recommendation");
        _inspectorText.Text = $"{recommendation.Playset} selected from the Snapshot profile.\n\nNatural fit: {recommendation.NaturalFit:P0}\nConstruction cost: {recommendation.ConstructionCost:P0} ({recommendation.Readiness})\nInterpretation confidence: {recommendation.Confidence:P0}\n\nWhy: {recommendation.Reason}\n\nSuggested construction: {recommendation.SuggestedConstruction}\n\nThis recommendation is an opening move only; every toolkit remains available.";
    }

    private Control BuildActorInstanceInspector()
    {
        VBoxContainer actor = FamilySectionBody();
        actor.AddChild(CockpitHeading("SELECTED CARD INSTANCE"));
        _actorInspectorSummary = CockpitNote("Select a player or enemy on the playfield.");
        actor.AddChild(_actorInspectorSummary);

        _actorInspectorName = new LineEdit
        {
            PlaceholderText = "Actor name",
            CustomMinimumSize = new Vector2(0, 34)
        };
        StyleLightEditorLineEdit(_actorInspectorName);
        _actorInspectorName.TextSubmitted += value => ApplyActorInspectorName(value);
        _actorInspectorName.FocusExited += () => ApplyActorInspectorName(_actorInspectorName.Text);
        actor.AddChild(_actorInspectorName);

        actor.AddChild(CockpitNote("AI / behavior"));
        _actorAiPicker = new OptionButton
        {
            CustomMinimumSize = new Vector2(0, 34),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            FocusMode = FocusModeEnum.None
        };
        foreach (ActorAiMode mode in Enum.GetValues<ActorAiMode>())
            _actorAiPicker.AddItem(ActorAiModeLabel(mode), (int)mode);
        _actorAiPicker.ItemSelected += index =>
        {
            if (_updatingActorInspector || _selectedActor is null)
                return;
            _selectedActor.AiMode = (ActorAiMode)_actorAiPicker.GetItemId((int)index);
            MarkSessionDirty($"{_selectedActor.ActorName} AI changed");
            RefreshActorInspector();
        };
        actor.AddChild(_actorAiPicker);

        _actorProjectileCheck = new CheckBox { Text = "Can fire projectile", FocusMode = FocusModeEnum.None };
        _actorProjectileCheck.Toggled += enabled =>
        {
            if (_updatingActorInspector || _selectedActor is null)
                return;
            if (_selectedActor.IsPlayable)
                _gunEnabled = enabled;
            else
                _selectedActor.CanFireProjectiles = enabled;
            MarkSessionDirty($"{_selectedActor.ActorName} projectile ability changed");
            RefreshActorInspector();
        };
        _actorTextAwareCheck = new CheckBox { Text = "Text-aware movement", FocusMode = FocusModeEnum.None };
        _actorTextAwareCheck.Toggled += enabled =>
        {
            if (_updatingActorInspector || _selectedActor is null)
                return;
            _selectedActor.TextAware = enabled;
            MarkSessionDirty($"{_selectedActor.ActorName} text-awareness changed");
        };
        actor.AddChild(_actorProjectileCheck);
        actor.AddChild(_actorTextAwareCheck);

        actor.AddChild(CockpitNote("Radar / perception"));
        _actorRadarSlider = AttributeSlider(6, 90, 28, 1);
        _actorRadarSlider.ValueChanged += value =>
        {
            if (_updatingActorInspector || _selectedActor is null || _selectedActor.IsPlayable)
                return;
            _selectedActor.RadarRangeUnits = (float)value;
            MarkSessionDirty($"{_selectedActor.ActorName} radar changed");
            RefreshActorInspectorSummary();
        };
        actor.AddChild(_actorRadarSlider);

        actor.AddChild(CockpitNote("Health / regular shots to defeat"));
        _actorToughnessSlider = AttributeSlider(1, 9, 1, 1);
        _actorToughnessSlider.ValueChanged += value =>
        {
            if (_updatingActorInspector || _selectedActor is null || _selectedActor.IsPlayable)
                return;
            _selectedActor.ShotToughness = Mathf.RoundToInt(value);
            _enemyHealth.Remove(_selectedActor);
            MarkSessionDirty($"{_selectedActor.ActorName} toughness changed");
            RefreshActorInspectorSummary();
        };
        actor.AddChild(_actorToughnessSlider);

        actor.AddChild(CockpitNote("Instance scale"));
        _actorScaleSlider = AttributeSlider(0.5, 4, 1, 0.25);
        _actorScaleSlider.ValueChanged += value =>
        {
            if (_updatingActorInspector || _selectedActor is null)
                return;
            if (_selectedActor.IsPlayable)
                SetActorSizeMultiplier((float)value);
            else
                ScaleSelectedEnemy((float)value);
            MarkSessionDirty($"{_selectedActor.ActorName} scale changed");
        };
        actor.AddChild(_actorScaleSlider);

        actor.AddChild(CockpitNote("Tint / opacity"));
        _actorTintPicker = new ColorPickerButton
        {
            Text = "Actor Tint",
            Color = Colors.White,
            CustomMinimumSize = new Vector2(0, 34),
            FocusMode = FocusModeEnum.None
        };
        _actorTintPicker.ColorChanged += color =>
        {
            if (_updatingActorInspector || _selectedActor is null)
                return;
            _selectedActor.ActorTint = color;
            _selectedActor.QueueRedraw();
            MarkSessionDirty($"{_selectedActor.ActorName} tint changed");
        };
        actor.AddChild(_actorTintPicker);
        _actorOpacitySlider = AttributeSlider(0.1, 1, 1, 0.05);
        _actorOpacitySlider.ValueChanged += value =>
        {
            if (_updatingActorInspector || _selectedActor is null)
                return;
            _selectedActor.ActorOpacity = (float)value;
            _selectedActor.QueueRedraw();
            MarkSessionDirty($"{_selectedActor.ActorName} opacity changed");
        };
        actor.AddChild(_actorOpacitySlider);

        _actorVisibleCheck = new CheckBox { Text = "Visible in play", FocusMode = FocusModeEnum.None };
        _actorVisibleCheck.Toggled += enabled =>
        {
            if (_updatingActorInspector || _selectedActor is null)
                return;
            _selectedActor.Visible = enabled;
            MarkSessionDirty($"{_selectedActor.ActorName} visibility changed");
        };
        _actorShadowCheck = new CheckBox { Text = "Cast shadow", FocusMode = FocusModeEnum.None };
        _actorShadowCheck.Toggled += enabled =>
        {
            if (_updatingActorInspector || _selectedActor is null)
                return;
            _selectedActor.ShadowEnabled = enabled;
            _selectedActor.QueueRedraw();
            MarkSessionDirty($"{_selectedActor.ActorName} shadow changed");
        };
        actor.AddChild(_actorVisibleCheck);
        actor.AddChild(_actorShadowCheck);

        _actorProjectileInspectorSlot = new CardSlot("Projectile", "Current: none", "Drop a Projectile Card here to bind it to the selected actor.", "projectile");
        _actorProjectileInspectorSlot.CardDropped += (_, card) => ApplyInspectorCardDrop(card);
        actor.AddChild(_actorProjectileInspectorSlot);
        _actorEffectInspectorSlot = new CardSlot("Impact / Explosion", "Current: default", "Drop an Effect Card here to bind impact/explosion presentation.", "effect");
        _actorEffectInspectorSlot.CardDropped += (_, card) => ApplyInspectorCardDrop(card);
        actor.AddChild(_actorEffectInspectorSlot);

        Button faceLeft = Button("Face Left");
        faceLeft.Pressed += () => SetSelectedActorFacing(false);
        Button faceRight = Button("Face Right");
        faceRight.Pressed += () => SetSelectedActorFacing(true);
        actor.AddChild(ButtonRow(faceLeft, faceRight));

        Button duplicate = Button("Duplicate Instance");
        duplicate.Pressed += DuplicateSelectedActor;
        Button fork = Button("Fork Card");
        fork.Pressed += () =>
        {
            ForkSelected();
            MarkSessionDirty($"Forked {_selectedActor.ActorName}");
            _inspectorText.Text = $"{_selectedActor.ActorName} now has an independent editable sprite/card binding.";
        };
        actor.AddChild(ButtonRow(duplicate, fork));
        return actor;
    }

    private static string ActorAiModeLabel(ActorAiMode mode)
    {
        return mode switch
        {
            ActorAiMode.TrackPlayer => "Track Player",
            ActorAiMode.Stationary => "Stationary / Turret",
            ActorAiMode.Horde => "Horde / Flock",
            _ => mode.ToString()
        };
    }

    private void ApplyActorInspectorName(string value)
    {
        if (_updatingActorInspector || _selectedActor is null)
            return;
        string trimmed = value.Trim();
        if (string.IsNullOrWhiteSpace(trimmed) || trimmed == _selectedActor.ActorName)
            return;
        ActorView actor = _selectedActor;
        string before = actor.ActorName;
        _session.Execute(new ValueChangeCommand<string>(
            $"Renamed actor to {trimmed}",
            before,
            trimmed,
            name => ApplyActorName(actor, name)));
        RefreshActorInspector();
    }

    private void ApplyInspectorCardDrop(Godot.Collections.Dictionary card)
    {
        if (_selectedActor is null)
            return;
        string kind = card.ContainsKey("dackCardKind") ? card["dackCardKind"].AsString() : "";
        string cardId = card.ContainsKey("dackCardSourceId")
            ? card["dackCardSourceId"].AsString()
            : card.ContainsKey("dackCardId") ? card["dackCardId"].AsString() : "";

        if (kind == "projectile")
        {
            _selectedActor.ProjectileCardId = cardId;
            ActivateProjectileCard(cardId);
        }
        else if (kind == "effect")
        {
            _selectedActor.EffectCardId = cardId;
            ActivateProjectileCard(cardId);
        }

        MarkSessionDirty($"Bound {cardId} to {_selectedActor.ActorName}");
        RefreshActorInspector();
    }

    private void SetSelectedActorFacing(bool right)
    {
        if (_selectedActor is null)
            return;
        _selectedActor.FacingRight = right;
        _selectedActor.QueueRedraw();
        MarkSessionDirty($"{_selectedActor.ActorName} facing changed");
    }

    private void DuplicateSelectedActor()
    {
        if (_selectedActor is null)
            return;
        if (_selectedActor.IsPlayable)
        {
            _inspectorText.Text = "The Player card owns one unique player slot. Fork it to edit the definition; use an Enemy/NPC card for repeated actors.";
            return;
        }

        ActorView source = _selectedActor;
        ActorView duplicate = NextEnemySlot();
        duplicate.ActorName = $"{source.ActorName} Copy";
        duplicate.AnimationSourceId = source.AnimationSourceId;
        duplicate.AnimationSet = source.AnimationSet;
        duplicate.Model = source.Model;
        duplicate.MotionState = source.MotionState;
        duplicate.IsPlayable = false;
        duplicate.Visible = true;
        duplicate.FacingRight = source.FacingRight;
        duplicate.CanFireProjectiles = source.CanFireProjectiles;
        duplicate.ShotToughness = source.ShotToughness;
        duplicate.RadarRangeUnits = source.RadarRangeUnits;
        duplicate.AiMode = source.AiMode;
        duplicate.TextAware = source.TextAware;
        duplicate.ProjectileCardId = source.ProjectileCardId;
        duplicate.EffectCardId = source.EffectCardId;
        duplicate.ActorTint = source.ActorTint;
        duplicate.ActorOpacity = source.ActorOpacity;
        duplicate.ShadowEnabled = source.ShadowEnabled;
        duplicate.AmbientTarget = source.AmbientTarget;
        duplicate.LaserOffsetDistance = source.LaserOffsetDistance;
        duplicate.LaserOffsetAngleDegrees = source.LaserOffsetAngleDegrees;
        duplicate.NativeFacesRight = source.NativeFacesRight;
        duplicate.BashText = source.BashText;
        duplicate.WanderWhenIdle = source.WanderWhenIdle;
        duplicate.NapWhenIdle = source.NapWhenIdle;
        duplicate.ManualPlacement = true;
        duplicate.Size = source.Size;
        duplicate.CustomMinimumSize = source.CustomMinimumSize;
        duplicate.Position = ClampActorToPlayfield(source.Position + new Vector2(_textUnitPixels * 5f, _textUnitPixels * 2f), duplicate.Size);
        duplicate.HomePosition = duplicate.Position;
        duplicate.TooltipText = $"Select {duplicate.ActorName}";
        SelectActor(duplicate);
        MarkSessionDirty($"Duplicated {source.ActorName}");
        _inspectorText.Text = $"{duplicate.ActorName} created as an independent placed instance with the same card bindings and overrides.";
    }

    private void RefreshActorInspector()
    {
        if (_actorInspectorSummary is null || _selectedActor is null)
            return;
        _updatingActorInspector = true;
        _actorInspectorName.Text = _selectedActor.ActorName;
        _actorAiPicker.Select(Mathf.Clamp((int)_selectedActor.AiMode, 0, _actorAiPicker.ItemCount - 1));
        _actorAiPicker.Disabled = _selectedActor.IsPlayable;
        _actorProjectileCheck.ButtonPressed = _selectedActor.IsPlayable ? _gunEnabled : _selectedActor.CanFireProjectiles;
        _actorTextAwareCheck.ButtonPressed = _selectedActor.TextAware;
        _actorVisibleCheck.ButtonPressed = _selectedActor.Visible;
        _actorShadowCheck.ButtonPressed = _selectedActor.ShadowEnabled;
        _actorRadarSlider.Value = _selectedActor.RadarRangeUnits;
        _actorRadarSlider.Editable = !_selectedActor.IsPlayable;
        _actorToughnessSlider.Value = _selectedActor.ShotToughness;
        _actorToughnessSlider.Editable = !_selectedActor.IsPlayable;
        _actorScaleSlider.Value = EstimateActorScale(_selectedActor);
        _actorTintPicker.Color = _selectedActor.ActorTint;
        _actorOpacitySlider.Value = _selectedActor.ActorOpacity;
        _actorProjectileInspectorSlot.SetCurrent("Current: " + (string.IsNullOrWhiteSpace(_selectedActor.ProjectileCardId) ? (_selectedActor.CanFireProjectiles || _gunEnabled ? "runtime default" : "none") : _selectedActor.ProjectileCardId));
        _actorEffectInspectorSlot.SetCurrent("Current: " + (string.IsNullOrWhiteSpace(_selectedActor.EffectCardId) ? "default" : _selectedActor.EffectCardId));
        RefreshActorInspectorSummary();
        _updatingActorInspector = false;
    }

    private void RefreshActorInspectorSummary()
    {
        if (_actorInspectorSummary is null || _selectedActor is null)
            return;
        string role = _selectedActor.IsPlayable ? "Player Card instance" : "Enemy/NPC Card instance";
        string health = _selectedActor.IsPlayable ? $"HP {_playerHealth}/{_playerMaxHealth}" : $"toughness {_selectedActor.ShotToughness}";
        _actorInspectorSummary.Text = $"{role}\n{_selectedActor.AnimationSourceId}\n{ActorAiModeLabel(_selectedActor.AiMode)} | {health} | radar {_selectedActor.RadarRangeUnits:0}u";
    }

    private float EstimateActorScale(ActorView actor)
    {
        if (actor.IsPlayable)
            return _actorSizeMultiplier;
        float baseHeight = Mathf.Max(_textUnitPixels * 7f, 52f);
        return Mathf.Clamp(actor.Size.Y / baseHeight, 0.5f, 4f);
    }

    private static void AddCockpitTab(TabContainer tabs, string title, Control content)
    {
        ScrollContainer scroll = new()
        {
            Name = title,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto
        };
        content.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        content.SizeFlagsVertical = SizeFlags.ExpandFill;
        scroll.AddChild(content);
        tabs.AddChild(scroll);
    }

    private static VBoxContainer PanelVBox(PanelContainer panel)
    {
        MarginContainer margin = Margins(12, 12, 12, 12);
        panel.AddChild(margin);
        VBoxContainer box = new();
        box.AddThemeConstantOverride("separation", 8);
        margin.AddChild(box);
        return box;
    }

    private static Label CockpitHeading(string text)
    {
        Label label = Heading(text);
        label.AddThemeColorOverride("font_color", DackUiTheme.Magenta);
        return label;
    }

    private static Label CockpitNote(string text)
    {
        Label label = new()
        {
            Text = text,
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        label.ThemeTypeVariation = "DackMutedLabel";
        return label;
    }

    private static MarginContainer Margins(int left, int top, int right, int bottom)
    {
        MarginContainer margin = new();
        margin.AddThemeConstantOverride("margin_left", left);
        margin.AddThemeConstantOverride("margin_top", top);
        margin.AddThemeConstantOverride("margin_right", right);
        margin.AddThemeConstantOverride("margin_bottom", bottom);
        return margin;
    }

    private static StyleBoxFlat FlatStyle(string color, int cornerRadius = 6)
    {
        StyleBoxFlat style = new()
        {
            BgColor = new Color(color),
            CornerRadiusTopLeft = cornerRadius,
            CornerRadiusTopRight = cornerRadius,
            CornerRadiusBottomLeft = cornerRadius,
            CornerRadiusBottomRight = cornerRadius
        };
        return style;
    }

    private struct PlayerShot(Vector2 position, Vector2 velocity, float life)
    {
        public Vector2 Position = position;
        public Vector2 Velocity = velocity;
        public float Life = life;
    }

    private struct EnemyShot(Vector2 position, Vector2 velocity, float life, float age, string ownerName)
    {
        public Vector2 Position = position;
        public Vector2 Velocity = velocity;
        public float Life = life;
        public float Age = age;
        public string OwnerName = ownerName;
    }

    private struct ImpactEffect(Vector2 position, float age, EffectVisualKind kind)
    {
        public Vector2 Position = position;
        public float Age = age;
        public EffectVisualKind Kind = kind;
    }

    private sealed class DackAnimManifest
    {
        public string format { get; set; } = "dackanim";
        public int version { get; set; } = 1;
        public string sourceId { get; set; } = "";
        public int frameNumberBase { get; set; }
        public List<DackAnimLabel> labels { get; set; } = [];
    }

    private sealed class DackAnimLabel
    {
        public string name { get; set; } = "";
        public bool unavailable { get; set; }
        public int editorStart { get; set; }
        public int editorEnd { get; set; }
        public bool pingPong { get; set; }
        public bool strobe { get; set; }
        public int strobeCount { get; set; }
        public List<int> editorSequence { get; set; } = [];
        public List<int> internalSequence { get; set; } = [];
        public List<DackAnimEvent> events { get; set; } = [];
    }

    private sealed class DackAnimEvent
    {
        public int sequenceIndex { get; set; }
        public int editorPosition { get; set; }
        public string kind { get; set; } = "Custom";
        public string payload { get; set; } = "";
    }

    private sealed class DackSnapshotManifest
    {
        public string format { get; set; } = "dacksnapshot";
        public int version { get; set; } = 1;
        public string imagePath { get; set; } = "";
        public string sourceName { get; set; } = "";
        public string playsetMode { get; set; } = "";
        public int nativeWidth { get; set; }
        public int nativeHeight { get; set; }
        public string snapshotId { get; set; } = "";
        public string analysisRevisionId { get; set; } = "";
        public string analysisAlgorithmVersion { get; set; } = "";
    }

    private sealed class LegacyBundleManifest
    {
        public string sourceRoot { get; set; } = "";
        public string generatedUtc { get; set; } = "";
        public string note { get; set; } = "";
        public List<LegacyAssetBundle> bundles { get; set; } = [];
    }

    private sealed class LegacyAssetBundle
    {
        public string bundleRoot { get; set; } = "";
        public string displayName { get; set; } = "";
        public string primaryCategory { get; set; } = "";
        public string quality { get; set; } = "";
        public int imageFiles { get; set; }
        public Dictionary<string, int> categoryCounts { get; set; } = [];
        public Dictionary<string, int> animationHintCounts { get; set; } = [];
        public Dictionary<string, int> commonDimensions { get; set; } = [];
        public List<string> spriteSheets { get; set; } = [];
        public List<string> previews { get; set; } = [];
        public List<string> sampleFiles { get; set; } = [];
    }

    private sealed record TgcClipRow(
        VBoxContainer Row,
        LineEdit Name,
        LineEdit Start,
        LineEdit End,
        CheckBox PingPong,
        CheckBox Strobe,
        SpinBox StrobeCount,
        LineEdit Sequence,
        LineEdit Events
    );
}
