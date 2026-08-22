using System;
using System.Collections.Generic;
using System.Linq;

namespace Dack;

public enum DackWorkspaceId
{
    Overview,
    Player,
    Actors,
    World,
    Logic,
    Effects,
    Assets,
    Understand
}

public sealed record WorkspaceDescriptor(
    DackWorkspaceId Id,
    string Title,
    string Purpose,
    int Order);

public sealed record WorkspaceContributionDescriptor(
    string Id,
    string FamilyId,
    DackWorkspaceId Workspace,
    string SectionTitle,
    int Order,
    bool ExpandedByDefault = false);

/// <summary>
/// Stable task-workspace catalog plus family contribution metadata. Factories
/// are attached during Phase B; Phase A establishes deterministic identity,
/// ordering, filtering, and duplicate validation without replacing RAD UI.
/// </summary>
public sealed class WorkspaceRegistry
{
    private readonly Dictionary<DackWorkspaceId, WorkspaceDescriptor> _workspaces = [];
    private readonly Dictionary<string, WorkspaceContributionDescriptor> _contributions = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<WorkspaceDescriptor> Workspaces => _workspaces.Values.OrderBy(item => item.Order).ToArray();

    public void RegisterWorkspace(WorkspaceDescriptor descriptor)
    {
        if (!_workspaces.TryAdd(descriptor.Id, descriptor))
            throw new InvalidOperationException($"Workspace '{descriptor.Id}' is already registered.");
    }

    public void RegisterContribution(WorkspaceContributionDescriptor descriptor)
    {
        if (!_workspaces.ContainsKey(descriptor.Workspace))
            throw new InvalidOperationException($"Contribution '{descriptor.Id}' targets unregistered workspace '{descriptor.Workspace}'.");
        if (string.IsNullOrWhiteSpace(descriptor.Id) || string.IsNullOrWhiteSpace(descriptor.FamilyId))
            throw new ArgumentException("Workspace contributions require stable IDs and family IDs.");
        string key = $"{descriptor.FamilyId}:{descriptor.Workspace}:{descriptor.Id}";
        if (!_contributions.TryAdd(key, descriptor))
            throw new InvalidOperationException($"Workspace contribution '{key}' is already registered.");
    }

    public IReadOnlyList<WorkspaceContributionDescriptor> ContributionsFor(DackWorkspaceId workspace, string familyId)
        => _contributions.Values
            .Where(item => item.Workspace == workspace
                && (item.FamilyId == "*" || item.FamilyId.Equals(familyId, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(item => item.Order)
            .ThenBy(item => item.SectionTitle, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    public static WorkspaceRegistry CreateDefault()
    {
        WorkspaceRegistry registry = new();
        registry.RegisterWorkspace(new(DackWorkspaceId.Overview, "Overview", "Source, page/profile, preset, readiness, and session summary", 0));
        registry.RegisterWorkspace(new(DackWorkspaceId.Player, "Player", "Playable actor, controls, movement, and profile", 10));
        registry.RegisterWorkspace(new(DackWorkspaceId.Actors, "Actors", "Actor shelf, outliner, instance selection, and batch editing", 20));
        registry.RegisterWorkspace(new(DackWorkspaceId.World, "World", "Terrain, objects, markers, geometry, and placement", 30));
        registry.RegisterWorkspace(new(DackWorkspaceId.Logic, "Logic", "Rules, conditions/actions, AI, goals, and activity events", 40));
        registry.RegisterWorkspace(new(DackWorkspaceId.Effects, "Effects", "Sound, visual effects, projectiles, chains, and HUD placement", 50));
        registry.RegisterWorkspace(new(DackWorkspaceId.Assets, "Assets", "Sprite intake, manifests, animation assembly, palettes, and pixel pad", 60));
        registry.RegisterWorkspace(new(DackWorkspaceId.Understand, "Understand", "Analysis overlays, authority, corrections, and semantic status", 70));

        RegisterFamily(registry, "platformer",
            (DackWorkspaceId.Player, "movement-profile", "Movement / Climb / Crawl", 10),
            (DackWorkspaceId.Actors, "platform-actors", "Enemies / Patrol / Perception", 10),
            (DackWorkspaceId.World, "platform-construction", "Platforms / Ladders / Elevators / Routes", 10),
            (DackWorkspaceId.Logic, "platform-rules", "Goals / Spawns / Damage / Falls", 10),
            (DackWorkspaceId.Effects, "platform-effects", "Weapons / Impacts / Sound", 10),
            (DackWorkspaceId.Understand, "platform-analysis", "Text Floors / Gutters / Climb Bands", 10));
        RegisterFamily(registry, "brickbat",
            (DackWorkspaceId.Player, "paddle-profile", "Paddle / Rebound / Input Edge", 10),
            (DackWorkspaceId.Actors, "brickbat-targets", "Animated Targets / Enemies", 10),
            (DackWorkspaceId.World, "target-wall", "Target Wall / Regions / Objects", 10),
            (DackWorkspaceId.Logic, "brickbat-rules", "Reserves / Bonuses / Completion", 10),
            (DackWorkspaceId.Effects, "brickbat-effects", "Laser / Multiball / Literary Bursts", 10),
            (DackWorkspaceId.Understand, "brickbat-analysis", "Words / Erasure / Collision", 10));
        RegisterFamily(registry, "pinball",
            (DackWorkspaceId.Player, "ball-launch", "Ball / Plunger / Nudge", 10),
            (DackWorkspaceId.Actors, "pinball-actors", "Animated Targets / Hazards", 10),
            (DackWorkspaceId.World, "table-parts", "Table Shell / Flippers / Bumpers / Drains", 10),
            (DackWorkspaceId.Logic, "table-logic", "Switches / Lanes / Locks / Jackpots", 10),
            (DackWorkspaceId.Effects, "pinball-effects", "Lights / Impacts / Backglass / Sound", 10),
            (DackWorkspaceId.Understand, "pinball-analysis", "Bounds / Underlay / Text Pierce", 10));
        RegisterFamily(registry, "overhead",
            (DackWorkspaceId.Player, "overhead-movement", "Heading / Steering / Thrust / Inertia", 10),
            (DackWorkspaceId.Actors, "overhead-actors", "Teams / Perception / Flocks / Hordes", 10),
            (DackWorkspaceId.World, "overhead-world", "Arena / Grid / Routes / Cover", 10),
            (DackWorkspaceId.Logic, "overhead-missions", "Objectives / Waves / Escort / Defense", 10),
            (DackWorkspaceId.Effects, "overhead-effects", "Weapons / Engines / Impacts", 10),
            (DackWorkspaceId.Understand, "overhead-analysis", "Navigation / Regions / Cover", 10));
        RegisterFamily(registry, "reassembly",
            (DackWorkspaceId.Overview, "screen-puzzle-preset", "Tile Swap / Sliding Numbers / Grid", 10),
            (DackWorkspaceId.World, "screen-slices", "Native Screen Slices / Slots / Shapes", 10),
            (DackWorkspaceId.Logic, "screen-puzzle-rules", "Moves / Completion / Shuffle", 10),
            (DackWorkspaceId.Effects, "placement-effects", "Glow / Glitter / Explosions / Lasers", 10),
            (DackWorkspaceId.Understand, "screen-puzzle-analysis", "Source Bounds / Slice Registration", 10));
        return registry;
    }

    private static void RegisterFamily(
        WorkspaceRegistry registry,
        string familyId,
        params (DackWorkspaceId Workspace, string Id, string Title, int Order)[] contributions)
    {
        foreach ((DackWorkspaceId workspace, string id, string title, int order) in contributions)
            registry.RegisterContribution(new(id, familyId, workspace, title, order));
    }
}
