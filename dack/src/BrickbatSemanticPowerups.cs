using System;
using System.Collections.Generic;
using System.Linq;

namespace Dack;

public enum BrickbatPowerupKind
{
    None,
    Duplicate,
    Redact,
    DeadlineExtension,
    ReturnArc,
    WideMargins
}

public readonly record struct BrickbatSemanticPowerup(
    BrickbatPowerupKind Kind,
    string DisplayName,
    string TriggerWord);

/// <summary>
/// Converts imported document vocabulary into Brickbat rules. The resolver is
/// deterministic, culture-independent, and has no OCR or scene dependency.
/// </summary>
public static class BrickbatSemanticPowerups
{
    private static readonly IReadOnlyDictionary<BrickbatPowerupKind, string[]> Vocabulary =
        new Dictionary<BrickbatPowerupKind, string[]>
        {
            [BrickbatPowerupKind.Duplicate] = ["COPY", "CLONE", "DUPLICATE", "MULTI", "MULTIPLE"],
            [BrickbatPowerupKind.Redact] = ["DELETE", "EDIT", "LASER", "REDACT", "REMOVE", "ZAP"],
            [BrickbatPowerupKind.DeadlineExtension] = ["DEADLINE", "DUE", "EXTEND", "EXTENSION", "LATE", "OVERTIME"],
            [BrickbatPowerupKind.ReturnArc] = ["ARC", "CURVE", "JAI", "RETURN", "SLING", "SWING"],
            [BrickbatPowerupKind.WideMargins] = ["EXPAND", "MARGIN", "WIDE", "WIDTH"]
        };

    public static BrickbatSemanticPowerup Resolve(string? label)
    {
        foreach (string token in Tokens(label))
        {
            foreach ((BrickbatPowerupKind kind, string[] words) in Vocabulary)
            {
                if (!words.Contains(token, StringComparer.Ordinal))
                    continue;
                return new BrickbatSemanticPowerup(kind, DisplayName(kind), token);
            }
        }
        return new BrickbatSemanticPowerup(BrickbatPowerupKind.None, "", "");
    }

    public static string DisplayName(BrickbatPowerupKind kind) => kind switch
    {
        BrickbatPowerupKind.Duplicate => "DUPLICATE COPY",
        BrickbatPowerupKind.Redact => "REDACTION BEAM",
        BrickbatPowerupKind.DeadlineExtension => "DEADLINE EXTENSION",
        BrickbatPowerupKind.ReturnArc => "CURVED RETURN",
        BrickbatPowerupKind.WideMargins => "WIDE MARGINS",
        _ => ""
    };

    private static string[] Tokens(string? label)
    {
        if (string.IsNullOrWhiteSpace(label))
            return [];
        char[] normalized = label
            .Select(character => char.IsLetterOrDigit(character) ? char.ToUpperInvariant(character) : ' ')
            .ToArray();
        return new string(normalized).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
