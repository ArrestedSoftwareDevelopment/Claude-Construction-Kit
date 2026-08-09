using System;

namespace Dack;

/// <summary>
/// Shared short-form comic vocabulary used by gameplay, effects, and UI feedback.
/// Keeping the words in one catalog makes the creator-facing toggle and future
/// localization/theme packs apply consistently across toolkits.
/// </summary>
public static class OnomatopoeiaVocabulary
{
    private static readonly string[] BrickbatImpact =
    [
        "BANG", "POW", "BOOM", "KABOOM", "KAPOW", "WHAM", "BLAM", "ZAP", "THWACK", "SMACK", "PEW PEW"
    ];

    private static readonly string[] Defeat =
    [
        "BOOM", "KABOOM", "KAPOW", "WHAM", "BLAMMO", "CRASH", "SPLAT"
    ];

    private static readonly string[] Hit =
    [
        "BANG", "POW", "THWACK", "ZAP", "SMACK", "BONK", "PEW PEW", "KRAK"
    ];

    private static readonly string[] Hurt =
    [
        "OUCH", "OOF", "OW", "YIPE", "BONK", "THUD", "WHUMP"
    ];

    private static readonly string[] Goal =
    [
        "YES!", "NICE!", "TA-DA!", "SCORE!", "BINGO!", "GOAL!"
    ];

    private static readonly string[] Pickup =
    [
        "DING!", "PING!", "CHIME!", "SPARK!", "YOINK!", "SWOOP!"
    ];

    private static readonly string[] Ui =
    [
        "CLICK!", "POP!", "TICK!", "WHOOSH!", "READY!", "GO!"
    ];

    public static string Pick(string category, int seed)
    {
        string[] words = category.ToLowerInvariant() switch
        {
            "brickbat" or "brickbat-impact" => BrickbatImpact,
            "defeat" or "enemy-defeat" => Defeat,
            "hit" or "impact" => Hit,
            "hurt" or "damage" => Hurt,
            "goal" or "win" => Goal,
            "pickup" or "bonus" => Pickup,
            "ui" or "interface" => Ui,
            _ => Hit
        };

        int index = seed == int.MinValue ? 0 : Math.Abs(seed);
        return words[index % words.Length];
    }
}
