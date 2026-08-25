using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Dack;

/// <summary>
/// Fast, generated regression fixtures for importer/animation/grid foundations.
/// No third-party artwork is read or copied by this audit.
/// </summary>
public static class FoundationFixtureAudit
{
    public const string CommandLineSwitch = "--audit-foundations";

    public static bool IsRequested()
        => OS.GetCmdlineUserArgs().Any(argument =>
            argument.Equals(CommandLineSwitch, StringComparison.OrdinalIgnoreCase));

    public static void Run()
    {
        AuditNineteenCellStrip();
        AuditArbitraryAnimationSequence();
        AuditSeededMaze();
        AuditTextSurfaceRoutes();
        AuditPlatformerLocomotion();
        AuditOverheadProfilesAndLocomotion();
        AuditPointerVisibilityPolicy();
        AuditGroundEnemyIntent();
        AuditPlatformerRuntimeSession();
        AuditPlatformerWorldQuery();
        AuditEnemySpawnScheduler();
        AuditLevelPersistence();
        AuditSessionStateSeams();
        AuditWorkspaceRegistry();
        AuditScreenPuzzleBoard();
        GD.Print("FOUNDATION FIXTURE AUDIT PASS: sprite grid, animation sequence/events, seeded maze, text-surface routes, platformer locomotion/enemy intent/runtime/world query/spawning, overhead profiles/locomotion/perception/intent, fail-visible pointer policy, level persistence, session/history, presentation safety, workspace registry, screen-reassembly puzzles");
    }

    private static void AuditNineteenCellStrip()
    {
        const int cellSize = 16;
        const int cellCount = 19;
        Image fixture = Image.CreateEmpty(cellSize * cellCount, cellSize, false, Image.Format.Rgba8);
        fixture.Fill(Colors.Transparent);
        for (int index = 0; index < cellCount; index++)
        {
            Color marker = Color.FromHsv(index / (float)cellCount, 0.8f, 1f);
            fixture.SetPixel((index * cellSize) + 2, 2, marker);
            fixture.SetPixel((index * cellSize) + 13, 13, marker);
        }

        IReadOnlyList<Rect2I> cells = SpriteSheetSlicer.CalculateCells(
            fixture.GetSize(),
            new SpriteSheetGridSpec(new Vector2I(cellSize, cellSize), Vector2I.Zero, Vector2I.Zero)
        );
        Require(cells.Count == cellCount, $"Expected {cellCount} cells, found {cells.Count}.");
        Require(cells[0] == new Rect2I(0, 0, cellSize, cellSize), "First source cell is misaligned.");
        Require(cells[^1] == new Rect2I(288, 0, cellSize, cellSize), "Last source cell is misaligned.");
        Require(cells.All(cell => SpriteSheetSlicer.HasVisiblePixels(fixture, cell)), "A marked fixture cell was lost.");
        for (int index = 1; index < cells.Count; index++)
            Require(!cells[index - 1].Intersects(cells[index]), "Adjacent source cells overlap.");
    }

    private static void AuditArbitraryAnimationSequence()
    {
        int[] source = Enumerable.Range(0, 19).ToArray();
        int[] expected = [2, 7, 8, 9, 10, 11, 12, 13, 14, 8];
        AnimationClipDefinition clip = new(
            "PixelMob attack",
            expected,
            12f,
            false,
            [new AnimationTimelineEvent(3, AnimationTimelineEventKind.Projectile, "default-shot")]
        );

        Require(clip.Resolve(source).SequenceEqual(expected), "Arbitrary animation sequence did not round-trip.");
        Require(clip.Events.Count == 1 && clip.Events[0].SequenceIndex == 3, "Timeline event was not retained.");
        Require(
            AnimationClipDefinition.ExpandRange(0, 2, true).SequenceEqual(new[] { 0, 1, 2, 1, 0 }),
            "Ping-pong range expansion regressed."
        );
    }

    private static void AuditSeededMaze()
    {
        GeneratedGrid first = GridGenerationService.GenerateMaze(31, 21, 8675309);
        GeneratedGrid second = GridGenerationService.GenerateMaze(31, 21, 8675309);
        GeneratedGrid different = GridGenerationService.GenerateMaze(31, 21, 42);
        Require(first.Signature() == second.Signature(), "Identical maze seeds produced different output.");
        Require(first.Signature() != different.Signature(), "Different maze seeds produced identical output.");
        Require(first.IsWalkable(first.Entrance) && first.IsWalkable(first.Exit), "Maze endpoints are blocked.");

        HashSet<Vector2I> visited = [];
        Queue<Vector2I> open = new();
        open.Enqueue(first.Entrance);
        visited.Add(first.Entrance);
        Vector2I[] directions = [Vector2I.Left, Vector2I.Right, Vector2I.Up, Vector2I.Down];
        while (open.Count > 0)
        {
            Vector2I current = open.Dequeue();
            foreach (Vector2I direction in directions)
            {
                Vector2I next = current + direction;
                if (!first.IsWalkable(next) || !visited.Add(next))
                    continue;
                open.Enqueue(next);
            }
        }

        Require(visited.Contains(first.Exit), "Maze exit cannot be reached from its entrance.");
        for (int x = 0; x < first.Width; x++)
            Require(!first.IsWalkable(new Vector2I(x, 0)) && !first.IsWalkable(new Vector2I(x, first.Height - 1)), "Maze opened its horizontal boundary.");
        for (int y = 0; y < first.Height; y++)
            Require(!first.IsWalkable(new Vector2I(0, y)) && !first.IsWalkable(new Vector2I(first.Width - 1, y)), "Maze opened its vertical boundary.");
    }

    private static void AuditTextSurfaceRoutes()
    {
        Rect2[] surfaces =
        [
            new Rect2(100f, 500f, 200f, 8f),
            new Rect2(340f, 430f, 160f, 8f),
            new Rect2(460f, 370f, 160f, 8f),
            new Rect2(1000f, 100f, 100f, 8f)
        ];
        TextSurfaceRoutePlanner planner = new(surfaces, new Rect2(0f, 700f, 900f, 4f));

        Require(
            planner.TryPlan(new Vector2(220f, 500f), new Vector2(560f, 362f), 40f, out TextSurfaceRouteStep upward),
            "A reachable multi-step text route was not found.");
        Require(upward.Traversal == TextSurfaceTraversal.Jump, "The first upward route step should cross the nearby gap.");
        Require(upward.RemainingSteps >= 2, "The planner collapsed a staged route into an implausible direct move.");

        Require(
            planner.TryPlan(new Vector2(560f, 370f), new Vector2(500f, 700f), 40f, out TextSurfaceRouteStep downward)
                && downward.Traversal == TextSurfaceTraversal.Drop,
            "A safe downward route did not begin with a drop.");
        Require(
            !planner.TryPlan(new Vector2(220f, 500f), new Vector2(1050f, 92f), 40f, out _),
            "The planner crossed an intentionally unreachable route fixture.");
    }

    private static void AuditPlatformerLocomotion()
    {
        Rect2 bounds = new(0, 0, 800, 600);
        PlatformerLocomotionContext grounded = new(
            new Vector2(100, 300),
            Vector2.Zero,
            new Vector2(24, 48),
            bounds,
            10,
            1,
            true,
            false,
            false,
            0,
            false,
            Vector2.Zero,
            Vector2.Zero,
            true,
            PlatformerLocomotionTuning.PlayerDefault);
        PlatformerLocomotionResult jump = PlatformerLocomotion.Step(
            new PlatformerIntent(1, 0, true, false),
            grounded,
            1f / 60f);
        Require(jump.JumpStarted && jump.Velocity.Y < 0 && jump.Velocity.X > 0, "Platformer intent did not produce deterministic run/jump motion.");
        Require(jump.FacingRight && jump.ProposedPosition.X > grounded.Position.X, "Platformer locomotion did not project facing and horizontal motion.");

        PlatformerLocomotionContext ladder = grounded with
        {
            OnGround = false,
            OnLadder = true,
            OnPlacedLadder = true,
            LadderCenterX = 200,
            OnTextClimbSurface = true
        };
        PlatformerLocomotionResult climb = PlatformerLocomotion.Step(
            new PlatformerIntent(0, -1, false, false),
            ladder,
            1f / 60f);
        Require(climb.IsClimbing && climb.CrawlingText && climb.Velocity.Y < 0, "Text-aware ladder intent did not produce climb motion.");
        Require(climb.ProposedPosition.X > ladder.Position.X, "Placed-ladder alignment did not move toward its centerline.");

        PlatformerLocomotionResult conveyor = PlatformerLocomotion.Step(
            new PlatformerIntent(0, 0, false, false),
            grounded with { ConveyorVelocity = new Vector2(300, 0) },
            0.1f);
        Require(conveyor.Velocity.X > 0, "Environmental conveyor motion was not applied independently of player input.");

        PlatformerLocomotionResult enemyClimb = PlatformerLocomotion.Step(
            new PlatformerIntent(-1, -1, false, false),
            grounded with
            {
                OnGround = false,
                OnLadder = true,
                OnTextClimbSurface = false,
                Tuning = PlatformerLocomotionTuning.GroundEnemy(5.2f)
            },
            1f / 60f);
        Require(enemyClimb.IsClimbing && enemyClimb.Velocity.Y < 0, "Ground-enemy intent could not use the shared ladder locomotion.");
        Require(Mathf.IsEqualApprox(enemyClimb.Velocity.X, -52f), "Ground-enemy direct patrol tuning was not preserved by shared locomotion.");
    }

    private static void AuditOverheadProfilesAndLocomotion()
    {
        Rect2 bounds = new(0, 0, 800, 600);
        OverheadLocomotionContext freeContext = new(
            new Vector2(100, 100),
            Vector2.Zero,
            0f,
            new Vector2(24, 24),
            bounds,
            10f,
            OverheadMovementProfile.FreeEightWay);
        OverheadLocomotionResult free = OverheadLocomotion.Step(
            new OverheadIntent(Vector2.Right, Vector2.Right, false),
            freeContext,
            0.1f);
        Require(free.Position.X > freeContext.Position.X && free.Velocity.X > 0f, "Free 8-way Overhead intent did not move right.");

        OverheadLocomotionResult tankTurn = OverheadLocomotion.Step(
            new OverheadIntent(new Vector2(1f, -1f), Vector2.Right, false),
            freeContext with { Profile = OverheadMovementProfile.Tank },
            0.2f);
        Require(tankTurn.Heading > 0f && tankTurn.Velocity.LengthSquared() > 0f, "Tank steering did not turn and drive independently.");

        OverheadLocomotionContext thrustContext = freeContext with
        {
            Velocity = new Vector2(80f, 0f),
            Profile = OverheadMovementProfile.Thrust
        };
        OverheadLocomotionResult coast = OverheadLocomotion.Step(
            new OverheadIntent(Vector2.Zero, Vector2.Right, false),
            thrustContext,
            0.1f);
        Require(coast.Position.X > thrustContext.Position.X && coast.Velocity.X > 70f, "Thrust / inertia motion failed to coast without input.");

        OverheadPerceptionProfile cone = new(OverheadPerceptionMode.ViewCone, 20f, Mathf.Pi * 0.5f);
        Require(cone.CanPerceive(Vector2.Zero, 0f, new Vector2(100f, 0f), 10f), "View-cone perception missed a target directly ahead.");
        Require(!cone.CanPerceive(Vector2.Zero, 0f, new Vector2(-100f, 0f), 10f), "View-cone perception saw directly behind itself.");

        OverheadIntent chase = OverheadIntentPlanner.Plan(new OverheadIntentContext(
            Vector2.Zero,
            Vector2.Zero,
            new Vector2(100f, 0f),
            0f,
            10f,
            ActorAiMode.TrackPlayer,
            new OverheadPerceptionProfile(OverheadPerceptionMode.Radar, 20f, Mathf.Tau),
            0));
        OverheadIntent flee = OverheadIntentPlanner.Plan(new OverheadIntentContext(
            Vector2.Zero,
            Vector2.Zero,
            new Vector2(100f, 0f),
            0f,
            10f,
            ActorAiMode.Flee,
            new OverheadPerceptionProfile(OverheadPerceptionMode.Radar, 20f, Mathf.Tau),
            0));
        Require(chase.Move.X > 0f && flee.Move.X < 0f, "Track and flee AI did not produce opposing reusable intents.");

        OverheadActorProfile ground = OverheadProfileLibrary.Player(OverheadMovementModel.TankSteer);
        OverheadActorProfile air = ground with { Altitude = OverheadAltitude.LowAir };
        Require(!ground.CanPhysicallyCollideWith(air), "Ground and low-air altitude layers collided without an explicit cross-layer rule.");
        Require(air.CanPhysicallyCollideWith(air), "Actors on the same altitude layer did not collide.");

        OverheadSpawnProfile normalizedSpawn = new OverheadSpawnProfile(0.1f, 99, 0).Normalized();
        Require(normalizedSpawn.IntervalSeconds == 1f && normalizedSpawn.BurstSize == 10 && normalizedSpawn.MaximumActive == 1,
            "Overhead spawn limits escaped their designer-safe 1-10 bounds.");

        OverheadRuntimeSession runtime = new();
        int changed = 0;
        runtime.Changed += _ => changed++;
        runtime.MovementModel = OverheadMovementModel.RotateThrustCoast;
        runtime.Heading = 1.25f;
        Require(runtime.Snapshot().MovementModel == OverheadMovementModel.RotateThrustCoast && Mathf.IsEqualApprox(runtime.Snapshot().Heading, 1.25f) && changed == 1,
            "Overhead runtime state did not retain its selected movement profile and transient heading.");
    }

    private static void AuditPointerVisibilityPolicy()
    {
        PointerVisibilityContext keyboardPlay = new(
            ApplicationFocused: true,
            BossActive: false,
            EditorMode: false,
            LaunchActive: false,
            DesktopParked: false,
            InteractiveSurfaceVisible: false,
            DesktopOverlayInteraction: false,
            GameplayPointerRequested: false);
        Require(!PointerVisibilityPolicy.ShouldShow(keyboardPlay), "Unobstructed keyboard gameplay did not hide the pointer.");
        Require(PointerVisibilityPolicy.ShouldShow(keyboardPlay with { EditorMode = true }), "Build mode did not restore the pointer.");
        Require(PointerVisibilityPolicy.ShouldShow(keyboardPlay with { InteractiveSurfaceVisible = true }), "A Play-mode cockpit/dialog did not restore the pointer.");
        Require(PointerVisibilityPolicy.ShouldShow(keyboardPlay with { LaunchActive = true }), "The launch surface inherited Play's hidden pointer.");
        Require(PointerVisibilityPolicy.ShouldShow(keyboardPlay with { DesktopParked = true }), "Desktop parking inherited Play's hidden pointer.");
        Require(PointerVisibilityPolicy.ShouldShow(keyboardPlay with { DesktopOverlayInteraction = true }), "Live Overlay interaction did not expose the pointer.");
        Require(PointerVisibilityPolicy.ShouldShow(keyboardPlay with { GameplayPointerRequested = true }), "A pointer-driven playset did not expose the pointer.");
        Require(PointerVisibilityPolicy.ShouldShow(keyboardPlay with { ApplicationFocused = false }), "Focus loss did not fail visibly.");
        Require(PointerVisibilityPolicy.ShouldShow(keyboardPlay with { BossActive = true }), "Boss safety did not restore the pointer.");
    }

    private static void AuditGroundEnemyIntent()
    {
        GroundEnemyIntentContext context = new(
            ActorAiMode.TrackPlayer,
            new Vector2(100, 300),
            new Vector2(24, 48),
            new Vector2(100, 300),
            new Vector2(260, 180),
            new Vector2(24, 48),
            false,
            -1,
            true,
            false,
            true,
            10);
        GroundEnemyIntentDecision track = GroundEnemyIntentPlanner.Plan(context);
        Require(track.TracksPlayer && track.Intent.Horizontal > 0 && track.Intent.Vertical < 0, "Tracking AI did not emit pursuit/ladder intent toward the player.");

        GroundEnemyIntentDecision flee = GroundEnemyIntentPlanner.Plan(context with { Mode = ActorAiMode.Flee });
        Require(!flee.TracksPlayer && flee.Intent.Horizontal < 0 && Mathf.IsZeroApprox(flee.Intent.Vertical), "Flee AI did not emit intent away from the player.");

        GroundEnemyIntentDecision defend = GroundEnemyIntentPlanner.Plan(context with
        {
            Mode = ActorAiMode.Defend,
            PlayerInRadar = false,
            EnemyPosition = new Vector2(200, 300),
            HomePosition = new Vector2(100, 300),
            PreviousDirection = 1
        });
        Require(defend.PatrolRangeUnits == 6f && defend.Intent.Horizontal < 0, "Defend AI did not honor its tighter home patrol area.");

        GroundEnemyIntentDecision horde = GroundEnemyIntentPlanner.Plan(context with { Mode = ActorAiMode.Horde });
        Require(horde.PatrolSpeedUnits > track.PatrolSpeedUnits, "Horde AI did not retain its faster movement role.");
    }

    private static void AuditLevelPersistence()
    {
        WorldObject ladder = new(
            WorldObjectKind.Ladder,
            new Vector2(120, 500),
            new Vector2(120, 260),
            2.5f,
            0,
            0,
            0,
            MarkerRole.None,
            true,
            true,
            new Color("#5CB8A7"),
            0.8f)
        {
            InstanceId = "ladder-fixture"
        };
        WorldObject barrel = new(
            WorldObjectKind.RollingBarrel,
            new Vector2(420, 180),
            new Vector2(450, 180),
            1.2f,
            18f)
        {
            InstanceId = "barrel-fixture"
        };
        WorldObject enemySpawn = new(
            WorldObjectKind.EnemySpawnPoint,
            new Vector2(520, 420),
            new Vector2(520, 470),
            2,
            4,
            0,
            3,
            MarkerRole.EnemySpawn,
            false)
        {
            InstanceId = "spawn-fixture"
        };
        DackLevelManifest source = new()
        {
            name = "Generated Office Platformer Fixture",
            sourceMode = "generated-test-snapshot",
            sourceSnapshotPath = "res://snapshots/levels/generated-office-fixture.png",
            sourceSnapshotName = "Office Platformer Document",
            playsetMode = PlaysetMode.Platformer.ToString(),
            platformerMode = PlatformerMode.Vertical.ToString(),
            safetyFloor = true,
            textTerrainEnabled = true,
            textDestructionEnabled = true,
            enemyAiEnabled = true,
            worldObjects =
            [
                WorldObjectLevelAdapter.Capture(ladder),
                WorldObjectLevelAdapter.Capture(barrel),
                WorldObjectLevelAdapter.Capture(enemySpawn)
            ],
            actors =
            [
                new LevelActor
                {
                    index = 0,
                    entityId = "player-fixture",
                    name = "Dungeon Runner",
                    animationSourceId = "8-bit-dungeon-runner",
                    animationSource = "8-bit-dungeon-runner",
                    playable = true,
                    visible = true,
                    aiMode = ActorAiMode.Default.ToString(),
                    width = 32,
                    height = 48
                },
                new LevelActor
                {
                    index = 1,
                    entityId = "guard-fixture",
                    name = "Blue Guard",
                    animationSourceId = "tgc-blue-guard",
                    animationSource = "tgc-blue-guard",
                    visible = true,
                    aiMode = ActorAiMode.Defend.ToString(),
                    textAware = true,
                    canFireProjectiles = true,
                    radarRangeUnits = 34,
                    shotToughness = 4,
                    width = 32,
                    height = 48
                }
            ],
            enemySpawnBindings =
            [
                LevelEnemySpawnBinding.FromBinding(new EnemySpawnBinding("spawn-fixture", "guard-fixture"))
            ]
        };

        string json = DackLevelCodec.Serialize(source);
        if (!DackLevelCodec.TryDeserialize(json, out DackLevelManifest? restored, out string error) || restored is null)
            throw new InvalidOperationException("FOUNDATION FIXTURE AUDIT FAIL: Generated dacklevel did not deserialize: " + error);
        Require(restored.worldObjects.Count == 3 && restored.actors.Count == 2, "Level round-trip lost actors or construction objects.");
        Require(restored.sourceSnapshotPath == source.sourceSnapshotPath
            && restored.sourceSnapshotName == source.sourceSnapshotName,
            "Frozen Snapshot identity did not round-trip with the level.");
        WorldObject restoredLadder = WorldObjectLevelAdapter.Resolve(restored.worldObjects[0]);
        WorldObject restoredBarrel = WorldObjectLevelAdapter.Resolve(restored.worldObjects[1]);
        Require(restoredLadder.InstanceId == ladder.InstanceId
            && restoredLadder.Kind == WorldObjectKind.Ladder
            && restoredLadder.Start.IsEqualApprox(ladder.Start)
            && Mathf.IsEqualApprox(restoredLadder.Opacity, ladder.Opacity),
            "Ladder identity, geometry, or appearance did not round-trip.");
        Require(restoredBarrel.InstanceId == barrel.InstanceId
            && restoredBarrel.Kind == WorldObjectKind.RollingBarrel
            && Mathf.IsEqualApprox(restoredBarrel.SpeedUnits, barrel.SpeedUnits),
            "Rolling-barrel identity or speed did not round-trip.");

        string recoveryPath = Path.Combine(Path.GetTempPath(), $"dack-level-recovery-{Guid.NewGuid():N}.dacklevel");
        string recoveryBackupPath = recoveryPath + ".bak";
        try
        {
            DackLevelCodec.SaveAtomic(recoveryPath, source);
            DackLevelManifest newer = DackLevelCodec.TryDeserialize(json, out DackLevelManifest? cloned, out _)
                && cloned is not null
                    ? cloned
                    : throw new InvalidOperationException("Could not clone recovery fixture.");
            newer.name = "Newer Fixture";
            DackLevelCodec.SaveAtomic(recoveryPath, newer);
            File.WriteAllText(recoveryPath, "{ deliberately damaged level");
            Require(DackLevelCodec.TryLoad(recoveryPath, out DackLevelManifest? recovered, out string recoveryNotice)
                    && recovered is not null
                    && recovered.name == source.name
                    && recoveryNotice.Contains("last-known-good backup", StringComparison.OrdinalIgnoreCase),
                "Level repository did not recover the previous atomic save from its last-known-good backup.");
        }
        finally
        {
            if (File.Exists(recoveryPath))
                File.Delete(recoveryPath);
            if (File.Exists(recoveryBackupPath))
                File.Delete(recoveryBackupPath);
        }
        LevelActor restoredGuard = restored.actors[1];
        Require(restoredGuard.entityId == "guard-fixture"
            && restoredGuard.aiMode == ActorAiMode.Defend.ToString()
            && restoredGuard.animationSourceId == "tgc-blue-guard"
            && restoredGuard.canFireProjectiles == true
            && restoredGuard.shotToughness == 4,
            "Enemy identity, role, animation, weapon, or toughness did not round-trip.");
        Require(restored.actorInstances.Count == 2,
            "Legacy expanded actors were not upgraded to source-linked actor instances in memory.");
        LevelActorInstance sparseGuard = restored.actorInstances.Single(actor => actor.entityId == "guard-fixture");
        Require(sparseGuard.baseCardId == "tgc-blue-guard"
            && sparseGuard.overrides.shotToughness == 4
            && sparseGuard.overrides.radarRangeUnits == 34
            && sparseGuard.overrides.aiMode is null
            && sparseGuard.overrides.name is null,
            "Sparse enemy migration did not retain only values that differ from the Blue Guard Card defaults.");
        DackLevelManifest sparseAuthoritative = restored;
        sparseAuthoritative.actorInstances.Single(actor => actor.entityId == "guard-fixture").overrides.aiMode = ActorAiMode.TrackPlayer.ToString();
        sparseAuthoritative.actors.Single(actor => actor.entityId == "guard-fixture").aiMode = ActorAiMode.Defend.ToString();
        string sparseJson = DackLevelCodec.Serialize(sparseAuthoritative);
        Require(sparseJson.Contains("\"baseCardId\": \"tgc-blue-guard\"", StringComparison.Ordinal)
            && !sparseJson.Contains("\"name\": null", StringComparison.Ordinal),
            "Sparse actor JSON omitted its base Card or serialized null override noise.");
        Require(DackLevelCodec.TryDeserialize(sparseJson, out DackLevelManifest? sparseRestored, out string sparseError)
            && sparseRestored is not null
            && sparseRestored.actors.Single(actor => actor.entityId == "guard-fixture").aiMode == ActorAiMode.TrackPlayer.ToString(),
            "Sparse actor instances were not authoritative over the expanded compatibility projection: " + sparseError);
        Require(restored.enemySpawnBindings.Count == 1
            && restored.enemySpawnBindings[0].markerId == "spawn-fixture"
            && restored.enemySpawnBindings[0].enemyTemplateId == "guard-fixture",
            "Enemy-spawn binding did not round-trip with stable marker/template identities.");

        LevelDocument document = LevelDocument.FromManifest(source);
        source.name = "MUTATED CALLER NAME";
        source.worldObjects[0].instanceId = "mutated-caller-id";
        Require(document.Name == "Generated Office Platformer Fixture"
            && document.Playset == PlaysetMode.Platformer
            && document.Platformer == PlatformerMode.Vertical
            && document.Source.SnapshotPath == "res://snapshots/levels/generated-office-fixture.png",
            "LevelDocument did not retain typed immutable identity/state.");
        Require(document.TryGetWorldObject("ladder-fixture", out WorldObject? indexedLadder)
            && indexedLadder is not null
            && indexedLadder.Kind == WorldObjectKind.Ladder,
            "LevelDocument did not resolve a stable world-object identity.");
        Require(document.TryGetActor("guard-fixture", out LevelActorIdentity indexedGuard)
            && indexedGuard.AiMode == ActorAiMode.Defend
            && indexedGuard.AnimationSourceId == "tgc-blue-guard",
            "LevelDocument did not resolve a typed stable actor identity.");
        Require(document.EnemySpawnBindingCount == 1
            && document.TryGetEnemySpawnBinding("spawn-fixture", out EnemySpawnBinding indexedSpawn)
            && indexedSpawn.EnemyTemplateId == "guard-fixture",
            "LevelDocument did not index the enemy-spawn binding.");
        WorldObject editedLadder = indexedLadder! with { SpeedUnits = 19f };
        LevelDocument editedDocument = document.WithWorldObject(editedLadder);
        Require(editedDocument.TryGetWorldObject("ladder-fixture", out WorldObject? liveEditedLadder)
            && liveEditedLadder is not null
            && Mathf.IsEqualApprox(liveEditedLadder.SpeedUnits, 19f)
            && document.TryGetWorldObject("ladder-fixture", out WorldObject? immutableOriginalLadder)
            && immutableOriginalLadder is not null
            && !Mathf.IsEqualApprox(immutableOriginalLadder.SpeedUnits, 19f),
            "Copy-on-write world editing mutated the prior LevelDocument or lost the replacement.");
        WorldObject addedCoin = new(WorldObjectKind.Coin, new Vector2(40, 40), new Vector2(48, 48))
        {
            InstanceId = "coin-live-fixture"
        };
        LevelDocument addedDocument = editedDocument.WithWorldObject(addedCoin);
        Require(addedDocument.WorldObjectCount == document.WorldObjectCount + 1
            && addedDocument.TryGetWorldObject("coin-live-fixture", out _),
            "Live LevelDocument world insertion did not retain the new stable identity.");
        LevelDocument removedSpawnDocument = addedDocument.WithoutWorldObject("spawn-fixture");
        Require(removedSpawnDocument.WorldObjectCount == document.WorldObjectCount
            && removedSpawnDocument.EnemySpawnBindingCount == 0,
            "Removing a live world object did not prune its dependent spawn binding.");
        LevelActor guardEdit = document.ToManifest().actors.Single(actor => actor.entityId == "guard-fixture");
        guardEdit.radarRangeUnits = 77f;
        LevelDocument actorEditedDocument = document.WithActor(guardEdit);
        Require(actorEditedDocument.TryGetActor("guard-fixture", out LevelActorIdentity actorEditedIdentity)
            && actorEditedIdentity.EntityId == "guard-fixture"
            && document.TryGetActor("guard-fixture", out _),
            "Copy-on-write actor editing lost its stable identity or mutated the prior document.");
        LevelDocument removedActorDocument = actorEditedDocument.WithoutActor("guard-fixture");
        Require(removedActorDocument.ActorCount == document.ActorCount - 1
            && removedActorDocument.EnemySpawnBindingCount == 0,
            "Removing a live actor did not prune its dependent spawn binding.");
        LevelDocument unboundDocument = document.WithoutEnemySpawnBinding("spawn-fixture");
        Require(unboundDocument.EnemySpawnBindingCount == 0
            && document.EnemySpawnBindingCount == 1,
            "Copy-on-write spawn unbinding mutated the prior document or retained the binding.");
        LevelDocument reboundDocument = unboundDocument.WithEnemySpawnBinding(
            new EnemySpawnBinding("spawn-fixture", "guard-fixture"));
        Require(reboundDocument.TryGetEnemySpawnBinding("spawn-fixture", out EnemySpawnBinding reboundSpawn)
            && reboundSpawn.EnemyTemplateId == "guard-fixture",
            "Live spawn rebinding did not restore the marker/template identities.");
        DackSession documentSession = new();
        bool documentScopePublished = false;
        documentSession.Changed += change => documentScopePublished |= change.Scope == DackSessionChange.LevelDocument;
        documentSession.Level.Bind(document);
        Require(ReferenceEquals(documentSession.Level.Current, document) && documentScopePublished,
            "DackSession did not bind or publish its authoritative LevelDocument.");

        DackLevelManifest duplicateIdentity = document.ToManifest();
        duplicateIdentity.worldObjects.Add(duplicateIdentity.worldObjects[0]);
        bool rejectedDuplicate = false;
        try
        {
            LevelDocument.FromManifest(duplicateIdentity);
        }
        catch (InvalidOperationException)
        {
            rejectedDuplicate = true;
        }
        Require(rejectedDuplicate, "LevelDocument admitted duplicate stable world-object identities.");
        DackLevelManifest duplicateSpawnBinding = document.ToManifest();
        duplicateSpawnBinding.enemySpawnBindings.Add(duplicateSpawnBinding.enemySpawnBindings[0]);
        bool rejectedDuplicateSpawnBinding = false;
        try
        {
            LevelDocument.FromManifest(duplicateSpawnBinding);
        }
        catch (InvalidOperationException)
        {
            rejectedDuplicateSpawnBinding = true;
        }
        Require(rejectedDuplicateSpawnBinding, "LevelDocument admitted duplicate enemy-spawn bindings for one marker.");
        DackLevelManifest danglingSpawnBinding = document.ToManifest();
        danglingSpawnBinding.enemySpawnBindings[0].enemyTemplateId = "missing-enemy";
        bool rejectedDanglingSpawnBinding = false;
        try
        {
            LevelDocument.FromManifest(danglingSpawnBinding);
        }
        catch (InvalidOperationException)
        {
            rejectedDanglingSpawnBinding = true;
        }
        Require(rejectedDanglingSpawnBinding, "LevelDocument admitted an enemy-spawn binding with a missing template.");
        Require(!DackLevelCodec.TryDeserialize("{\"format\":\"unknown\",\"version\":1}", out _, out _),
            "Level codec admitted an unsupported format.");
    }

    private static void AuditPlatformerRuntimeSession()
    {
        PlatformerRuntimeSession runtime = new();
        int progressNotifications = 0;
        runtime.ProgressChanged += _ => progressNotifications++;

        runtime.SetMotion(new Vector2(42, 84), new Vector2(12, -6), false);
        Require(runtime.Snapshot().Player == new PlatformerPlayerRuntimeState(
                new Vector2(42, 84),
                new Vector2(12, -6),
                false),
            "Platformer runtime did not retain one atomic motion state.");
        Require(progressNotifications == 0,
            "Frame-rate Platformer motion leaked into progress telemetry.");

        runtime.RestoreProgress(250, 2, 7, 9, 1, "PLAY");
        Require(runtime.Snapshot().Progress == new PlatformerProgressState(250, 2, 7, 9, 1, "PLAY", false),
            "Platformer runtime did not restore a coherent progress state.");
        Require(progressNotifications == 1,
            "Restoring Platformer progress did not publish exactly one snapshot.");

        runtime.ContactInvulnerabilitySeconds = 0.5;
        runtime.HazardArmDelaySeconds = 0.25;
        runtime.DeathPreviewSeconds = 0.75;
        runtime.ShootAnimationSeconds = 0.1;
        runtime.AdvanceTimers(1.0);
        PlatformerRuntimeTimers timers = runtime.Snapshot().Timers;
        Require(timers.ContactInvulnerabilitySeconds == 0
            && timers.HazardArmDelaySeconds == 0
            && timers.DeathPreviewSeconds == 0
            && timers.ShootAnimationSeconds == 0,
            "Platformer runtime countdowns did not clamp at zero.");
        Require(progressNotifications == 1,
            "Frame-rate Platformer timers leaked into progress telemetry.");

        Require(runtime.TryCompleteGoal(1000), "First Platformer goal transition was rejected.");
        Require(!runtime.TryCompleteGoal(1000), "Platformer goal awarded its score more than once.");
        Require(runtime.Score == 1250 && runtime.GoalReached && runtime.Status == "GOAL!",
            "Platformer goal transition did not atomically update score/status.");

        PlatformerRuntimeSession combat = new();
        combat.RestoreProgress(0, 2, 3, 3, 0, "PLAY");
        PlatformerDamageResult hurt = combat.TryApplyDamage("DRAGON SHOT", 1, partialDamage: true);
        Require(hurt.Outcome == PlatformerDamageOutcome.Hurt
            && hurt.Health == 2
            && hurt.Lives == 2
            && combat.Deaths == 0,
            "Partial player damage did not retain the current life.");
        Require(combat.TryApplyDamage("DRAGON SHOT", 1, partialDamage: true).Outcome == PlatformerDamageOutcome.Ignored,
            "Player damage ignored its invulnerability interval.");
        combat.AdvanceTimers(0.55, includeDeathPreview: false);
        PlatformerDamageResult lost = combat.TryApplyDamage("GUARD CONTACT", 2, partialDamage: true);
        Require(lost.Outcome == PlatformerDamageOutcome.LifeLost
            && lost.Health == 3
            && lost.Lives == 1
            && combat.Deaths == 1
            && combat.DeathPreviewSeconds > 0,
            "Fatal partial damage did not atomically start a death/respawn transition.");
        Require(combat.AdvanceDeathPreview(1.0) == PlatformerDeathPreviewResult.Active,
            "Death preview ended before its configured duration.");
        Require(combat.AdvanceDeathPreview(0.55) == PlatformerDeathPreviewResult.RespawnReady,
            "Death preview did not release the player for respawn.");

        PlatformerRuntimeSession lastLife = new();
        lastLife.RestoreProgress(50, 1, 3, 3, 2, "PLAY");
        Require(lastLife.TryApplyDamage("FALL DEATH", 1, partialDamage: false).Lives == 0,
            "Instant-death damage did not consume the last life.");
        Require(lastLife.AdvanceDeathPreview(2.0) == PlatformerDeathPreviewResult.RespawnReady
            && lastLife.Lives == 3
            && lastLife.Health == 3
            && lastLife.Status == "TRY AGAIN",
            "Last-life respawn did not establish the next three-life run.");
        lastLife.ResetForNewRun();
        Require(lastLife.Score == 0
            && lastLife.Lives == 3
            && lastLife.Deaths == 0
            && !lastLife.GoalReached
            && lastLife.Status == "RESET",
            "New-run reset did not restore the complete Platformer progress contract.");
    }

    private static void AuditPlatformerWorldQuery()
    {
        Rect2[] solids = [new Rect2(0, 100, 160, 4)];
        WorldObject line = new(
            WorldObjectKind.Ramp,
            new Vector2(180, 100),
            new Vector2(300, 100),
            0.8f);
        PlatformerActorCollider guard = new(
            "guard-fixture",
            "Blue Guard",
            new Rect2(50, 50, 20, 20));
        WorldObject spawnMarker = new(
            WorldObjectKind.EnemySpawnPoint,
            new Vector2(320, 70),
            new Vector2(320, 100),
            12,
            0,
            0,
            22,
            MarkerRole.EnemySpawn,
            false)
        {
            InstanceId = "spawn-fixture"
        };
        PlatformerWorldQuery world = new(
            new Rect2(0, 0, 640, 360),
            8,
            0,
            0.45f,
            solids,
            [line],
            [guard],
            new Rect2(560, 40, 30, 40),
            new Vector2(20, 90),
            [PlatformerSpawnRule.FromWorldObject(spawnMarker)]);

        solids[0] = new Rect2(0, 300, 10, 4);
        PlatformerVerticalMotion solidLanding = world.ResolveVertical(
            new Vector2(40, 80),
            new Vector2(40, 96),
            new Vector2(0, 80),
            new Vector2(20, 10),
            clampToTop: true);
        Require(solidLanding.Grounded
            && solidLanding.Position.IsEqualApprox(new Vector2(40, 90))
            && Mathf.IsZeroApprox(solidLanding.Velocity.Y),
            "World query did not resolve a solid-surface landing from its immutable snapshot.");

        PlatformerVerticalMotion lineLanding = world.ResolveVertical(
            new Vector2(210, 80),
            new Vector2(210, 96),
            new Vector2(0, 80),
            new Vector2(20, 10),
            clampToTop: false);
        Require(lineLanding.Grounded && Mathf.IsEqualApprox(lineLanding.Position.Y, 90),
            "World query did not resolve a line/ramp landing.");

        PlatformerActorContact? contact = world.FindHostileContact(new Rect2(54, 54, 16, 16));
        Require(contact is PlatformerActorContact { ActorId: "guard-fixture", ActorName: "Blue Guard" },
            "World query did not identify the contacting hostile actor.");
        Require(world.FindHostileContact(new Rect2(68, 68, 16, 16)) is null,
            "World query admitted a trivial corner overlap as enemy contact.");
        Require(world.ReachedGoal(new Rect2(565, 45, 10, 10))
            && !world.ReachedGoal(new Rect2(500, 45, 10, 10)),
            "World query goal intersection regressed.");
        Require(world.HasGroundSupportAhead(new Rect2(20, 90, 20, 10), 1),
            "World query did not find support ahead on a continuous floor.");
        Require(world.StartMarkerCenter == new Vector2(20, 90),
            "World query lost the authored player-start marker.");
        Require(world.SpawnRules.Count == 1
            && world.SpawnRules[0] == new PlatformerSpawnRule("spawn-fixture", new Vector2(320, 85), 1, 10, 10),
            "Enemy-spawn marker values were not normalized to the 1-10 authoring contract.");
    }

    private static void AuditEnemySpawnScheduler()
    {
        EnemySpawnScheduler scheduler = new();
        PlatformerSpawnRule rule = new("spawn-a", new Vector2(200, 160), 2, 2, 3);
        Dictionary<string, string> bindings = new(StringComparer.Ordinal)
        {
            ["spawn-a"] = "guard-template"
        };
        Dictionary<string, int> active = new(StringComparer.Ordinal);

        IReadOnlyList<EnemySpawnRequest> first = scheduler.Advance(0.1, [rule], bindings, active);
        Require(first.Count == 2
            && first[0] == new EnemySpawnRequest("spawn-a", "guard-template", new Vector2(200, 160), 1)
            && first[1].Ordinal == 2,
            "Bound spawn marker did not emit its deterministic initial burst.");

        active["spawn-a"] = 2;
        Require(scheduler.Advance(1.0, [rule], bindings, active).Count == 0,
            "Spawn marker fired before its interval elapsed.");
        IReadOnlyList<EnemySpawnRequest> capacityLimited = scheduler.Advance(0.9, [rule], bindings, active);
        Require(capacityLimited.Count == 1 && capacityLimited[0].Ordinal == 3,
            "Spawn marker did not respect max-active capacity across a burst.");

        active["spawn-a"] = 3;
        Require(scheduler.Advance(4.0, [rule], bindings, active).Count == 0,
            "Spawn marker exceeded its maximum active count after timer catch-up.");
        bindings.Clear();
        scheduler.Reset();
        Require(scheduler.Advance(10.0, [rule], bindings, new Dictionary<string, int>()).Count == 0,
            "Unbound spawn marker emitted runtime enemies.");
    }

    private static void AuditSessionStateSeams()
    {
        IntakeRecipe defaultIntake = IntakeRecipe.Empty("profile-fixture");
        Require(defaultIntake.OcrProfile == OcrImportProfile.Balanced,
            "New intake recipes did not default to Balanced OCR quality.");
        Require((defaultIntake with { OcrProfile = OcrImportProfile.Thorough }).OcrProfile == OcrImportProfile.Thorough,
            "Intake recipes did not retain an explicit OCR quality choice.");

        DackSession session = new();
        DackSessionChange observed = DackSessionChange.None;
        session.Changed += change => observed |= change.Scope;

        session.Play.SetPlayset(PlaysetMode.Pinball);
        session.Play.EnterPlay();
        session.Selection.Select(new SelectionRef(SelectionKind.Actor, "actor-fixture", "Fixture Actor", 3));
        session.Workspace.MarkDirty("Fixture property changed");
        session.PlatformerRuntime.Score = 10;

        int alreadyAppliedValue = 9;
        DackSession gestureSession = new();
        AuthoringGestureCoordinator<int> gesture = new();
        Require(gesture.Begin("fixture", "Moved fixture", 2),
            "Authoring gesture coordinator did not begin a stable-ID edit.");
        Require(!gesture.Begin("fixture", "Duplicate fixture edit", 4),
            "Authoring gesture coordinator allowed a duplicate edit for one stable ID.");
        Require(gesture.TryCommit("fixture", 9, value => alreadyAppliedValue = value, out IWorkspaceCommand? gestureCommand)
                && gestureCommand is not null
                && !gesture.AnyActive,
            "Authoring gesture coordinator did not produce one completed command.");
        gestureSession.RecordExecuted(gestureCommand!);
        Require(alreadyAppliedValue == 9 && gestureSession.History.UndoCount == 1,
            "Recording a completed gesture replayed it or failed to create one history entry.");
        Require(gestureSession.History.TryUndo() && alreadyAppliedValue == 2,
            "Completed authoring gesture did not undo to its captured baseline.");
        Require(gestureSession.History.TryRedo() && alreadyAppliedValue == 9,
            "Completed authoring gesture did not redo its final value.");
        Require(gesture.Begin("no-op", "No-op fixture edit", 9)
                && !gesture.TryCommit("no-op", 9, value => alreadyAppliedValue = value, out _)
                && !gesture.AnyActive,
            "Authoring gesture coordinator retained or recorded a no-op edit.");

        Require(BrickbatSemanticPowerups.Resolve("deadline").Kind == BrickbatPowerupKind.DeadlineExtension,
            "Brickbat semantic vocabulary did not recognize a deadline extension.");
        Require(BrickbatSemanticPowerups.Resolve("Please duplicate this copy").Kind == BrickbatPowerupKind.Duplicate,
            "Brickbat semantic vocabulary did not preserve deterministic reading-order priority.");
        Require(BrickbatSemanticPowerups.Resolve("ordinary prose").Kind == BrickbatPowerupKind.None,
            "Brickbat semantic vocabulary promoted an ordinary word to a power-up.");

        Require(session.Play.State.Phase == PlaySessionPhase.Play, "Play session phase projection is inconsistent.");
        session.Play.EnterEdit();
        Require(session.Play.State.Phase == PlaySessionPhase.Build
            && session.Play.EditorMode
            && session.Play.SimulationFrozen
            && !session.Play.SimulationStopped,
            "Definitive Edit transition did not atomically freeze authoring state.");
        session.Play.EnterPlay();
        Require(session.Play.State.Phase == PlaySessionPhase.Play
            && !session.Play.EditorMode
            && !session.Play.SimulationFrozen
            && !session.Play.SimulationStopped,
            "Definitive Play transition did not atomically start runtime state.");

        SpriteFrame[] studioFrames =
        [
            new SpriteFrame(null!, new Rect2(0, 0, 8, 8), new Vector2(8, 8)),
            new SpriteFrame(null!, new Rect2(8, 0, 8, 8), new Vector2(8, 8)),
            new SpriteFrame(null!, new Rect2(16, 0, 8, 8), new Vector2(8, 8))
        ];
        session.SpriteStudio.BindTarget("actor-fixture", studioFrames);
        session.SpriteStudio.FocusClip("Run", studioFrames);
        Require(session.SpriteStudio.StepFocusedFrame(1) == 0, "Sprite Studio did not enter focused frame inspection.");
        Require(session.SpriteStudio.StepFocusedFrame(-1) == 2, "Sprite Studio frame stepping did not wrap backward.");
        session.SpriteStudio.MarkDirty("Fixture sequence changed");
        Require(session.SpriteStudio.IsDirty && session.SpriteStudio.DirtyReason == "Fixture sequence changed", "Sprite Studio draft ownership did not retain its dirty reason.");
        session.SpriteStudio.CommitDraft();
        Require(!session.SpriteStudio.IsDirty, "Sprite Studio draft did not become clean after commit.");

        EditableSpriteModel pixelModel = EditableSpriteModel.CreateProcedural();
        SpritePadDraftSession pixelDraft = session.SpriteStudio.PixelPad;
        Require(pixelDraft.TryBind("actor-fixture", pixelModel), "Live pixel draft did not bind its actor/model target.");
        Vector2I pixelCell = new(0, 0);
        Color originalPixel = pixelModel.Pixels.GetPixelv(pixelCell);
        Color draftPixel = new("#FF5C35");
        pixelModel.SetPixel(pixelCell, draftPixel);
        Require(pixelDraft.IsDirty && pixelModel.Pixels.GetPixelv(pixelCell).IsEqualApprox(draftPixel), "Live pixel edit did not become an immediate dirty preview.");
        Require(pixelDraft.Cancel() && pixelModel.Pixels.GetPixelv(pixelCell).IsEqualApprox(originalPixel), "Cancelling a live pixel draft did not restore its exact baseline.");
        pixelModel.SetPixel(pixelCell, draftPixel);
        IWorkspaceCommand pixelCommand = pixelDraft.CreateApplyCommand()
            ?? throw new InvalidOperationException("FOUNDATION FIXTURE AUDIT FAIL: Dirty pixel draft did not produce a command.");
        DackSession pixelSession = new();
        pixelSession.Execute(pixelCommand);
        Require(!pixelDraft.IsDirty && pixelModel.Pixels.GetPixelv(pixelCell).IsEqualApprox(draftPixel), "Applying live pixels did not commit a clean preview.");
        Require(pixelSession.History.TryUndo() && pixelModel.Pixels.GetPixelv(pixelCell).IsEqualApprox(originalPixel), "Undo did not restore the pre-draft sprite pixels.");
        Require(pixelSession.History.TryRedo() && pixelModel.Pixels.GetPixelv(pixelCell).IsEqualApprox(draftPixel), "Redo did not restore the applied sprite pixels.");

        ActorView editorBoundaryActor = new() { ActorName = "Scout 8" };
        Require(editorBoundaryActor.MouseFilter == Control.MouseFilterEnum.Stop
                && editorBoundaryActor.TooltipText == "Select Scout 8",
            "Actor editor interaction did not expose its selection affordance in Build.");
        editorBoundaryActor.EditorMode = false;
        Require(editorBoundaryActor.MouseFilter == Control.MouseFilterEnum.Ignore
                && string.IsNullOrEmpty(editorBoundaryActor.TooltipText),
            "Actor selection tooltip or pointer authority leaked into Play.");
        editorBoundaryActor.EditorMode = true;
        Require(editorBoundaryActor.MouseFilter == Control.MouseFilterEnum.Stop
                && editorBoundaryActor.TooltipText == "Select Scout 8",
            "Actor editor interaction did not recover after returning to Build.");

        ActorView projectedActor = new();
        LevelActor projectedSource = new()
        {
            index = 3,
            entityId = "adapter-guard",
            name = "Hunting Guard",
            animationSourceId = "fixture-source",
            animationSource = "fixture-source",
            motionState = ActorMotionState.Run.ToString(),
            visible = true,
            facingRight = false,
            manualPlacement = true,
            shotToughness = 5,
            radarRangeUnits = 63f,
            aiMode = ActorAiMode.TrackPlayer.ToString(),
            textAware = true,
            canFireProjectiles = true,
            projectileCardId = "enemy-fireball",
            effectCardId = "explosion-pack-b",
            tint = "55aaff",
            opacity = 0.75f,
            shadowEnabled = false,
            x = 120f,
            y = 80f,
            width = 40f,
            height = 52f
        };
        ActorLevelAdapter.Apply(projectedActor, projectedSource, pixelModel, homePositionOverride: new Vector2(100f, 80f), playableOverride: false);
        LevelActor projectedRoundTrip = ActorLevelAdapter.Capture(projectedActor, 3, "fixture-source");
        Require(projectedActor.EntityId == "adapter-guard"
            && projectedActor.AiMode == ActorAiMode.TrackPlayer
            && projectedActor.HomePosition.IsEqualApprox(new Vector2(100f, 80f))
            && projectedRoundTrip.name == "Hunting Guard"
            && projectedRoundTrip.projectileCardId == "enemy-fireball"
            && Mathf.IsEqualApprox(projectedRoundTrip.radarRangeUnits, 63f)
            && projectedRoundTrip.width == 40f,
            "ActorLevelAdapter did not preserve resolved actor identity, overrides, placement, or bindings.");
        projectedActor.Free();
        ActorView sparseProjectedActor = new();
        LevelActorInstance sparseProjected = LevelActorInstance.FromResolved(projectedRoundTrip);
        ActorLevelAdapter.Apply(sparseProjectedActor, sparseProjected, pixelModel, playableOverride: false);
        Require(sparseProjectedActor.EntityId == "adapter-guard"
            && sparseProjectedActor.ActorName == "Hunting Guard"
            && sparseProjectedActor.AiMode == ActorAiMode.TrackPlayer
            && sparseProjectedActor.Position.IsEqualApprox(new Vector2(120f, 80f)),
            "ActorLevelAdapter did not apply the canonical sparse actor instance directly.");
        sparseProjectedActor.Free();

        PresentationSafetyService safety = session.PresentationSafety;
        Require(!safety.TryArmInteraction(20), "Desktop interaction armed without an active overlay.");
        safety.EnterOverlay();
        Require(safety.OverlayActive && !safety.BossActive, "Entering the desktop overlay did not establish a normal safety state.");
        Require(safety.TryArmInteraction(20) && safety.InteractionArmed, "Desktop interaction did not arm under a valid overlay.");
        Require(safety.TryBeginRefresh(2) && safety.RefreshInProgress && !safety.InteractionArmed, "Snapshot refresh did not atomically release pointer ownership.");
        Require(!safety.AdvanceRefreshCaptureDelay() && safety.AdvanceRefreshCaptureDelay(), "Snapshot capture delay did not advance deterministically.");
        Require(safety.SetBoss(true) && safety.BossActive && !safety.InteractionArmed && !safety.RefreshInProgress, "Boss safety did not cancel transient presentation ownership.");
        safety.SetBoss(false);
        Require(safety.TryArmInteraction(0.1) && safety.ShouldExpireInteraction(0.2), "Desktop interaction timeout was not owned by the safety service.");
        safety.ReleaseInteraction("Fixture timeout");
        safety.ExitOverlay(false);
        Require(!safety.OverlayActive && !safety.BossActive, "Exiting the desktop overlay did not return to a safe normal state.");

        OverlaySessionCoordinator overlay = session.Overlay;
        Require(overlay.State.Phase == OverlaySessionPhase.Off, "Overlay coordinator did not project the safe Off phase.");
        Require(!overlay.ArmInteraction(20).Accepted, "Overlay coordinator armed interaction while Off.");
        Require(overlay.EnterOverlay().Accepted && overlay.State.Phase == OverlaySessionPhase.Passive, "Overlay coordinator did not enter Passive phase.");
        Require(overlay.ArmInteraction(0.1).Accepted && overlay.State.Phase == OverlaySessionPhase.InteractionArmed, "Overlay coordinator did not enter InteractionArmed phase.");
        Require(overlay.TickInteraction(0.2).Accepted && overlay.State.InteractionSecondsRemaining <= 0, "Overlay coordinator timeout did not become due deterministically.");
        Require(overlay.ReleaseInteraction("Fixture coordinator timeout").Accepted && overlay.State.Phase == OverlaySessionPhase.Passive, "Overlay coordinator timeout release did not return to Passive phase.");
        Require(overlay.BeginRefresh(2).Accepted && overlay.State.Phase == OverlaySessionPhase.RefreshCapturing, "Overlay coordinator did not enter RefreshCapturing phase.");
        Require(overlay.AdvanceRefreshCaptureDelay(out bool firstCaptureDue).Accepted && !firstCaptureDue, "Overlay coordinator capture delay skipped its first frame.");
        Require(overlay.AdvanceRefreshCaptureDelay(out bool secondCaptureDue).Accepted && secondCaptureDue && overlay.State.Phase == OverlaySessionPhase.Passive, "Overlay coordinator did not publish capture due deterministically.");
        Require(overlay.SetBoss(true).Accepted && overlay.State.Phase == OverlaySessionPhase.BossSuspended, "Overlay coordinator did not enter BossSuspended phase.");
        Require(overlay.Shutdown().Accepted && overlay.State.Phase == OverlaySessionPhase.Off, "Overlay coordinator shutdown did not restore Off phase.");
        Require((observed & DackSessionChange.SpriteStudio) != 0, "DackSession did not publish Sprite Studio changes.");
        Require((observed & DackSessionChange.PresentationSafety) != 0, "DackSession did not publish presentation-safety changes.");
        Require((observed & DackSessionChange.RuntimeTelemetry) != 0, "DackSession did not publish Platformer progress telemetry.");
        Require(session.Selection.Current.Id == "actor-fixture", "Stable selection identity was not retained.");
        Require(session.Workspace.IsDirty && session.Workspace.DirtyReason == "Fixture property changed", "Workspace dirty ownership regressed.");
        Require((observed & (DackSessionChange.Play | DackSessionChange.Selection | DackSessionChange.Workspace))
            == (DackSessionChange.Play | DackSessionChange.Selection | DackSessionChange.Workspace), "Session aggregate did not publish each state scope.");

        int value = 0;
        session.Execute(new FixtureCommand("Set fixture value", () => value = 7, () => value = 0));
        Require(value == 7 && session.History.UndoCount == 1, "Session command did not execute or enter history.");
        Require(session.History.TryUndo() && value == 0, "Session undo did not restore the prior value.");
        Require(session.History.TryRedo() && value == 7, "Session redo did not reapply the value.");
        session.Workspace.MarkClean();
        Require(!session.Workspace.IsDirty, "Workspace clean transition failed.");

        WorldObject world = new(WorldObjectKind.Platform, new Vector2(10f, 20f), new Vector2(80f, 20f));
        WorldObject moved = world.Translated(new Vector2(5f, 0f));
        Require(!string.IsNullOrWhiteSpace(world.InstanceId) && moved.InstanceId == world.InstanceId, "World-object identity changed during an immutable edit.");
    }

    private static void AuditWorkspaceRegistry()
    {
        WorkspaceRegistry registry = WorkspaceRegistry.CreateDefault();
        Require(registry.Workspaces.Count == 8, "The stable task-workspace registry does not contain exactly eight workspaces.");
        Require(registry.Workspaces.Select(item => item.Id).SequenceEqual(Enum.GetValues<DackWorkspaceId>()), "Workspace order or identity drifted.");
        Require(registry.ContributionsFor(DackWorkspaceId.World, "platformer").Any(item => item.Id == "platform-construction"), "Platformer World contribution is missing.");
        Require(registry.ContributionsFor(DackWorkspaceId.Effects, "brickbat").Any(item => item.Id == "brickbat-effects"), "Brickbat Effects contribution is missing.");
        Require(registry.ContributionsFor(DackWorkspaceId.World, "brickbat").All(item => item.FamilyId is "*" or "brickbat"), "Family contribution filtering leaked another toolkit.");
        Require(registry.ContributionsFor(DackWorkspaceId.Effects, "reassembly").Any(item => item.Id == "placement-effects"), "Reassembly placement-effects contribution is missing.");

        UiWorkspaceState ui = new();
        ui.GoToWorkspace(DackWorkspaceId.World);
        ui.GoToWorkspace(DackWorkspaceId.Assets);
        Require(ui.TryReturnWorkspace() && ui.ActiveWorkspace == DackWorkspaceId.World, "Workspace ownership stack did not restore the calling workspace.");
        Require(ui.TryReturnWorkspace() && ui.ActiveWorkspace == DackWorkspaceId.Overview, "Workspace ownership stack did not return to Overview.");

        EditorShellController shell = new(ui);
        Require(shell.ResolveEscape(new EditorShellContext(false)) == EditorShellEscapeAction.ToggleEditor, "Esc did not retain independent interface visibility authority.");
        Require(shell.ResolveEscape(new EditorShellContext(true)) == EditorShellEscapeAction.ReleaseDesktopInteraction, "Esc did not retain its live-desktop pointer safety escape.");
    }

    private static void AuditScreenPuzzleBoard()
    {
        ScreenPuzzleRecipe swapRecipe = new(ScreenPuzzlePreset.TileSwap, 2, 2, 42);
        ScreenPuzzleBoard first = new();
        ScreenPuzzleBoard second = new();
        first.Reset(swapRecipe);
        second.Reset(swapRecipe);
        Require(first.Layout.SequenceEqual(second.Layout), "Identical Reassembly seeds produced different tile layouts.");
        Require(!first.Completed && first.Layout.OrderBy(value => value).SequenceEqual(new[] { 0, 1, 2, 3 }), "Tile Swap shuffle is solved or lost a source piece.");

        first.Restore(swapRecipe, new[] { 1, 0, 2, 3 });
        Require(!first.Activate(0).Changed, "The first Tile Swap selection mutated the board.");
        ScreenPuzzleMoveResult solvedSwap = first.Activate(1);
        Require(solvedSwap.Changed && solvedSwap.Completed && first.Completed, "A final Tile Swap did not complete the board.");

        ScreenPuzzleRecipe slidingRecipe = new(ScreenPuzzlePreset.SlidingNumbers, 4, 3, 8675309);
        first.Reset(slidingRecipe);
        second.Reset(slidingRecipe);
        Require(first.Layout.SequenceEqual(second.Layout), "Identical sliding-puzzle seeds produced different layouts.");
        Require(!first.Completed && first.Layout.Count(value => value == -1) == 1, "Sliding shuffle was solved or lost its single vacancy.");
        int vacancy = Array.IndexOf(first.Layout, -1);
        int adjacent = vacancy % slidingRecipe.Columns > 0 ? vacancy - 1 : vacancy + 1;
        Require(first.Activate(adjacent).Changed, "A tile adjacent to the sliding vacancy did not move.");

        ScreenPuzzleRecipe jigsawRecipe = new(ScreenPuzzlePreset.Jigsaw, 2, 2, 314159);
        first.Restore(jigsawRecipe, new[] { 1, 0, 2, 3 });
        Require(!first.MovePiece(2, 3).Changed, "Jigsaw moved an already locked correct piece.");
        ScreenPuzzleMoveResult solvedJigsaw = first.MovePiece(0, 1);
        Require(solvedJigsaw.Changed && solvedJigsaw.Completed, "Dragging the last Jigsaw piece home did not complete the board.");

        ScreenPuzzleRecipe shapeRecipe = new(ScreenPuzzlePreset.Jigsaw, 3, 3, 271828);
        Rect2 shapeBounds = new(100, 100, 180, 140);
        Vector2[] firstShape = JigsawPieceGeometry.BuildPolygon(4, shapeRecipe, shapeBounds);
        Vector2[] secondShape = JigsawPieceGeometry.BuildPolygon(4, shapeRecipe, shapeBounds);
        Require(firstShape.Length >= 28 && firstShape.SequenceEqual(secondShape), "Jigsaw edge geometry is incomplete or non-deterministic.");
        Require(firstShape.Any(point =>
                !Mathf.IsEqualApprox(point.X, shapeBounds.Position.X)
                && !Mathf.IsEqualApprox(point.X, shapeBounds.End.X)
                && !Mathf.IsEqualApprox(point.Y, shapeBounds.Position.Y)
                && !Mathf.IsEqualApprox(point.Y, shapeBounds.End.Y)),
            "An interior Jigsaw piece did not produce a curved tab/socket contour.");
    }

    private sealed class FixtureCommand(string description, Action execute, Action undo) : IWorkspaceCommand
    {
        public string Description { get; } = description;
        public void Execute() => execute();
        public void Undo() => undo();
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException("FOUNDATION FIXTURE AUDIT FAIL: " + message);
    }
}
