using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Dack;

public enum AnalysisAssessmentVerdict
{
    Accepted,
    Rejected,
    Reclassified,
    Adjusted,
    MissedRegion
}

public sealed record AnalysisAssessmentDecision(
    string Id,
    string? RegionId,
    AnalysisRegionKind DetectedKind,
    AnalysisRegionKind AssessedKind,
    Rect2I DetectedBounds,
    Rect2I AssessedBounds,
    AnalysisAssessmentVerdict Verdict,
    string Note,
    DateTimeOffset AssessedAt
);

public sealed class AnalysisAssessmentSession
{
    private readonly Dictionary<string, AnalysisAssessmentDecision> _byRegion = [];
    private readonly List<AnalysisAssessmentDecision> _missed = [];

    public AnalysisAssessmentSession(string snapshotId, string analysisRevisionId, string algorithmVersion)
    {
        SnapshotId = snapshotId;
        AnalysisRevisionId = analysisRevisionId;
        AlgorithmVersion = algorithmVersion;
    }

    public string Format { get; } = "dack-analysis-assessment";
    public int Version { get; } = 1;
    public string SnapshotId { get; }
    public string AnalysisRevisionId { get; }
    public string AlgorithmVersion { get; }
    public IReadOnlyList<AnalysisAssessmentDecision> Decisions => _byRegion.Values.Concat(_missed).OrderBy(item => item.AssessedAt).ToArray();

    public bool IsReviewed(string regionId) => _byRegion.ContainsKey(regionId);

    public void Assess(AnalysisRegion region, AnalysisAssessmentVerdict verdict, AnalysisRegionKind? assessedKind = null, Rect2I? assessedBounds = null, string note = "")
    {
        _byRegion[region.Id] = new AnalysisAssessmentDecision(
            $"assessment-{Guid.NewGuid():N}",
            region.Id,
            region.Kind,
            assessedKind ?? region.Kind,
            region.Bounds,
            assessedBounds ?? region.Bounds,
            verdict,
            note,
            DateTimeOffset.Now);
    }

    public void AddMissedRegion(AnalysisRegionKind kind, Rect2I bounds, string note = "")
    {
        _missed.Add(new AnalysisAssessmentDecision(
            $"assessment-{Guid.NewGuid():N}",
            null,
            kind,
            kind,
            new Rect2I(),
            bounds,
            AnalysisAssessmentVerdict.MissedRegion,
            note,
            DateTimeOffset.Now));
    }

    public string Summary()
    {
        int reviewed = _byRegion.Count;
        int accepted = _byRegion.Values.Count(item => item.Verdict == AnalysisAssessmentVerdict.Accepted);
        int rejected = _byRegion.Values.Count(item => item.Verdict == AnalysisAssessmentVerdict.Rejected);
        int corrected = reviewed - accepted - rejected;
        float agreement = reviewed == 0 ? 0f : accepted / (float)reviewed;
        return $"Reviewed {reviewed}  •  agreement {agreement:P0}  •  accepted {accepted}  •  rejected {rejected}  •  corrected {corrected}  •  missed {_missed.Count}";
    }
}
