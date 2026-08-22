using System;
using System.Collections.Generic;
using System.Linq;

namespace Dack;

public readonly record struct LevelSourceIdentity(
    string Mode,
    string SnapshotPath,
    string SnapshotName)
{
    public bool HasFrozenSnapshot => !string.IsNullOrWhiteSpace(SnapshotPath);
}

public readonly record struct LevelActorIdentity(
    string EntityId,
    string Name,
    string AnimationSourceId,
    ActorAiMode AiMode,
    bool Playable);

/// <summary>
/// Immutable authoritative level recipe. Serialization DTOs are copied at the
/// boundary so UI, load dialogs, and callers cannot mutate the bound document.
/// Runtime play state remains outside this document.
/// </summary>
public sealed class LevelDocument
{
    private readonly DackLevelManifest _snapshot;
    private readonly Dictionary<string, LevelWorldObject> _worldById;
    private readonly Dictionary<string, LevelActor> _actorsById;
    private readonly Dictionary<string, LevelEnemySpawnBinding> _spawnBindingsByMarkerId;

    public int Version => _snapshot.version;
    public string Name => _snapshot.name;
    public LevelSourceIdentity Source { get; }
    public PlaysetMode Playset { get; }
    public PlatformerMode Platformer { get; }
    public int WorldObjectCount => _snapshot.worldObjects.Count;
    public int ActorCount => _snapshot.actors.Count;
    public int EnemySpawnBindingCount => _snapshot.enemySpawnBindings.Count;

    private LevelDocument(DackLevelManifest snapshot)
    {
        _snapshot = snapshot;
        Source = new LevelSourceIdentity(
            snapshot.sourceMode,
            snapshot.sourceSnapshotPath,
            snapshot.sourceSnapshotName);
        Playset = Enum.TryParse(snapshot.playsetMode, true, out PlaysetMode playset)
            ? playset
            : PlaysetMode.Platformer;
        Platformer = Enum.TryParse(snapshot.platformerMode, true, out PlatformerMode platformer)
            ? platformer
            : PlatformerMode.Horizontal;
        _worldById = IndexUnique(snapshot.worldObjects, item => item.instanceId, "world object");
        _actorsById = IndexUnique(snapshot.actors, item => item.entityId, "actor");
        _spawnBindingsByMarkerId = IndexUnique(snapshot.enemySpawnBindings, item => item.markerId, "enemy spawn binding");
        ValidateSpawnBindings();
    }

    public static LevelDocument FromManifest(DackLevelManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        // Reuse the versioned codec as a defensive deep-copy and validation
        // boundary. No caller retains mutable collection ownership.
        string json = DackLevelCodec.Serialize(manifest);
        if (!DackLevelCodec.TryDeserialize(json, out DackLevelManifest? copy, out string error) || copy is null)
            throw new InvalidOperationException("Could not create LevelDocument: " + error);
        return new LevelDocument(copy);
    }

    public DackLevelManifest ToManifest()
    {
        string json = DackLevelCodec.Serialize(_snapshot);
        if (!DackLevelCodec.TryDeserialize(json, out DackLevelManifest? copy, out string error) || copy is null)
            throw new InvalidOperationException("Could not project LevelDocument: " + error);
        return copy;
    }

    public bool TryGetWorldObject(string instanceId, out WorldObject? worldObject)
    {
        if (_worldById.TryGetValue(instanceId ?? "", out LevelWorldObject? stored))
        {
            worldObject = WorldObjectLevelAdapter.Resolve(stored);
            return true;
        }
        worldObject = null;
        return false;
    }

    public IReadOnlyList<WorldObject> WorldObjects()
        => WorldObjectLevelAdapter.ResolveAll(_snapshot.worldObjects);

    public LevelDocument WithWorldObject(WorldObject worldObject)
    {
        ArgumentNullException.ThrowIfNull(worldObject);
        DackLevelManifest next = ToManifest();
        int index = next.worldObjects.FindIndex(item => item.instanceId.Equals(worldObject.InstanceId, StringComparison.Ordinal));
        LevelWorldObject stored = WorldObjectLevelAdapter.Capture(worldObject);
        if (index >= 0)
            next.worldObjects[index] = stored;
        else
            next.worldObjects.Add(stored);
        return FromManifest(next);
    }

    public LevelDocument WithoutWorldObject(string instanceId)
    {
        if (string.IsNullOrWhiteSpace(instanceId) || !_worldById.ContainsKey(instanceId))
            return this;
        DackLevelManifest next = ToManifest();
        next.worldObjects.RemoveAll(item => item.instanceId.Equals(instanceId, StringComparison.Ordinal));
        next.enemySpawnBindings.RemoveAll(item => item.markerId.Equals(instanceId, StringComparison.Ordinal));
        return FromManifest(next);
    }

    public LevelDocument WithWorldObjects(IEnumerable<WorldObject> worldObjects)
    {
        ArgumentNullException.ThrowIfNull(worldObjects);
        DackLevelManifest next = ToManifest();
        next.worldObjects = WorldObjectLevelAdapter.CaptureAll(worldObjects);
        HashSet<string> retainedIds = next.worldObjects.Select(item => item.instanceId).ToHashSet(StringComparer.Ordinal);
        next.enemySpawnBindings.RemoveAll(item => !retainedIds.Contains(item.markerId));
        return FromManifest(next);
    }

    public bool TryGetActor(string entityId, out LevelActorIdentity actor)
    {
        if (_actorsById.TryGetValue(entityId ?? "", out LevelActor? stored))
        {
            ActorAiMode aiMode = Enum.TryParse(stored.aiMode, true, out ActorAiMode parsed)
                ? parsed
                : ActorAiMode.Default;
            actor = new LevelActorIdentity(
                stored.entityId,
                stored.name,
                string.IsNullOrWhiteSpace(stored.animationSourceId) ? stored.animationSource : stored.animationSourceId,
                aiMode,
                stored.playable);
            return true;
        }
        actor = default;
        return false;
    }

    public LevelDocument WithActor(LevelActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (string.IsNullOrWhiteSpace(actor.entityId))
            throw new InvalidOperationException("A live level actor requires a stable entity ID.");
        DackLevelManifest next = ToManifest();
        int index = next.actors.FindIndex(item => item.entityId.Equals(actor.entityId, StringComparison.Ordinal));
        if (index >= 0)
            next.actors[index] = actor;
        else
            next.actors.Add(actor);
        LevelActorInstance sparse = LevelActorInstance.FromResolved(actor);
        int sparseIndex = next.actorInstances.FindIndex(item => item.entityId.Equals(actor.entityId, StringComparison.Ordinal));
        if (sparseIndex >= 0)
            next.actorInstances[sparseIndex] = sparse;
        else
            next.actorInstances.Add(sparse);
        return FromManifest(next);
    }

    public LevelDocument WithoutActor(string entityId)
    {
        if (string.IsNullOrWhiteSpace(entityId) || !_actorsById.ContainsKey(entityId))
            return this;
        DackLevelManifest next = ToManifest();
        next.actors.RemoveAll(item => item.entityId.Equals(entityId, StringComparison.Ordinal));
        next.actorInstances.RemoveAll(item => item.entityId.Equals(entityId, StringComparison.Ordinal));
        next.enemySpawnBindings.RemoveAll(item => item.enemyTemplateId.Equals(entityId, StringComparison.Ordinal));
        return FromManifest(next);
    }

    public bool TryGetEnemySpawnBinding(string markerId, out EnemySpawnBinding binding)
    {
        if (_spawnBindingsByMarkerId.TryGetValue(markerId ?? "", out LevelEnemySpawnBinding? stored))
        {
            binding = stored.ToBinding();
            return true;
        }
        binding = default;
        return false;
    }

    public LevelDocument WithEnemySpawnBinding(EnemySpawnBinding binding)
    {
        if (string.IsNullOrWhiteSpace(binding.MarkerId) || string.IsNullOrWhiteSpace(binding.EnemyTemplateId))
            throw new InvalidOperationException("An enemy spawn binding requires both a marker and an enemy template.");
        DackLevelManifest next = ToManifest();
        LevelEnemySpawnBinding stored = LevelEnemySpawnBinding.FromBinding(binding);
        int index = next.enemySpawnBindings.FindIndex(item => item.markerId.Equals(binding.MarkerId, StringComparison.Ordinal));
        if (index >= 0)
            next.enemySpawnBindings[index] = stored;
        else
            next.enemySpawnBindings.Add(stored);
        return FromManifest(next);
    }

    public LevelDocument WithoutEnemySpawnBinding(string markerId)
    {
        if (string.IsNullOrWhiteSpace(markerId) || !_spawnBindingsByMarkerId.ContainsKey(markerId))
            return this;
        DackLevelManifest next = ToManifest();
        next.enemySpawnBindings.RemoveAll(item => item.markerId.Equals(markerId, StringComparison.Ordinal));
        return FromManifest(next);
    }

    private void ValidateSpawnBindings()
    {
        foreach (LevelEnemySpawnBinding binding in _spawnBindingsByMarkerId.Values)
        {
            if (!_worldById.TryGetValue(binding.markerId, out LevelWorldObject? marker)
                || (!string.Equals(marker.kind, WorldObjectKind.EnemySpawnPoint.ToString(), StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(marker.markerRole, MarkerRole.EnemySpawn.ToString(), StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException($"Enemy spawn binding '{binding.markerId}' does not reference an Enemy Spawn marker.");
            if (!_actorsById.TryGetValue(binding.enemyTemplateId, out LevelActor? actor) || actor.playable)
                throw new InvalidOperationException($"Enemy spawn binding '{binding.markerId}' does not reference a non-player actor template.");
        }
    }

    private static Dictionary<string, T> IndexUnique<T>(
        IEnumerable<T> values,
        Func<T, string> identity,
        string kind)
    {
        Dictionary<string, T> index = new(StringComparer.Ordinal);
        foreach (T value in values)
        {
            string id = identity(value) ?? "";
            if (string.IsNullOrWhiteSpace(id))
                continue;
            if (!index.TryAdd(id, value))
                throw new InvalidOperationException($"Duplicate {kind} identity '{id}' in level document.");
        }
        return index;
    }
}

public static class LevelRepository
{
    public static void SaveAtomic(string path, LevelDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        DackLevelCodec.SaveAtomic(path, document.ToManifest());
    }

    public static bool TryLoad(string path, out LevelDocument? document, out string error)
    {
        if (!DackLevelCodec.TryLoad(path, out DackLevelManifest? manifest, out error) || manifest is null)
        {
            document = null;
            return false;
        }
        try
        {
            document = LevelDocument.FromManifest(manifest);
            error = "";
            return true;
        }
        catch (Exception exception)
        {
            document = null;
            error = exception.Message;
            return false;
        }
    }
}
