using Godot;
using System;
using System.Collections.Generic;
using System.IO;

namespace Dack;

/// <summary>Developer-only intake checks against the ignored local New vault.</summary>
public static class NewAssetIntakeAudit
{
    private const string VaultPath = "res://../raw base assets/New";

    public static void Run()
    {
        string root = ProjectSettings.GlobalizePath(VaultPath);
        if (!Directory.Exists(root))
            throw new DirectoryNotFoundException(root);

        AuditCat(Path.Combine(root, "CATS", "Cat Sprite Sheet.png"));
        AuditMattzCat(Path.Combine(root, "CATS", "FREE_Cat 2D Pixel Art", "FREE_Cat 2D Pixel Art"));
        AuditToffeeCatUi(ProjectSettings.GlobalizePath("res://assets/third_party/toffeecraft-cat-ui/cat-ui-free.png"));
        AuditUrizen(Path.Combine(root, "urizen_onebit_tileset__v2d0.png"));
        AuditArchive(Path.Combine(root, "Tiny RPG Character Asset Pack 01 v2.0 -Free Soldier&Orc.zip"), 34);
        AuditArchive(Path.Combine(root, "Tiny RPG Character Asset Pack 02 v1.01-Free Demon_A&Blood Monster_A.zip"), 28);
        GD.Print("NEW ASSET INTAKE AUDIT PASS: Elthen mixed cat grid, Mattz named-strip actor, ToffeeCraft cat UI, Urizen gutter grid, two direct ZIP sources");
    }

    private static void AuditCat(string path)
    {
        Image image = LoadImage(path);
        Require(image.GetSize() == new Vector2I(256, 320), "Cat sheet dimensions changed.");
        IReadOnlyList<Rect2I> cells = SpriteSheetSlicer.CalculateCells(
            image.GetSize(),
            new SpriteSheetGridSpec(new Vector2I(32, 32), Vector2I.Zero, Vector2I.Zero)
        );
        int occupied = 0;
        foreach (Rect2I cell in cells)
        {
            if (SpriteSheetSlicer.HasVisiblePixels(image, cell))
                occupied++;
        }
        Require(cells.Count == 80, "Cat sheet should expose an 8x10 candidate grid.");
        Require(occupied > 20 && occupied < cells.Count, "Cat sheet should contain both animation frames and deliberate blank cells.");
        GD.Print($"NEW ASSET | Elthen Cat | grid=8x10 | occupied={occupied}/80 | license=raw-local/no-redistribution");
    }

    private static void AuditMattzCat(string root)
    {
        Dictionary<string, (int Frames, string Hash)> expected = new(StringComparer.OrdinalIgnoreCase)
        {
            ["IDLE.png"] = (8, "770E87328D8CA77F733FB31866D94FAF02E2CD976499764E1A13F7ECA16EF01B"),
            ["WALK.png"] = (12, "0E107FD77CCA3420130314D197D0F31BB7A1C29A5104F0477F780E2A3F7F43F7"),
            ["RUN.png"] = (8, "9FA7112DAEA54DE664F8DA0E59A0D7F3D44EF2FFF15537CAAF61C02FF98929C8"),
            ["ATTACK 1.png"] = (8, "679FA027E97BB462C81CEEE46224FFC210C47BE303E60DB3CA0ACD5B0C51599F"),
            ["HURT.png"] = (4, "9625D845AEFFED700F1642AECBE2F039522CF48E85BADF644D24DA6DF218B246"),
            ["JUMP.png"] = (3, "B0E8A68BE4E3341E6A93C2DAC3ECB0171DADBF94566215339B0BD616384934B1"),
            ["RUNNING JUMP.png"] = (3, "7A8EAC170DD3F56DA3DB715BF51815B7CA65258F4F4401BD5D7F9624AFDDD743")
        };

        foreach ((string fileName, (int frameCount, string expectedHash)) in expected)
        {
            string path = Path.Combine(root, "Sprites", fileName);
            Image image = LoadImage(path);
            Require(image.GetHeight() == 64 && image.GetWidth() == frameCount * 80,
                $"Mattz {fileName} no longer matches its 80x64 named-strip geometry.");
            string actualHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path)));
            Require(actualHash.Equals(expectedHash, StringComparison.OrdinalIgnoreCase),
                $"Mattz {fileName} hash changed; re-review source and license before packaging.");
        }

        SpriteAnimationSet? actor = SpriteAnimationSet.TryLoadMattzCat();
        if (actor is null)
            throw new InvalidOperationException("NEW ASSET INTAKE AUDIT FAIL: Admitted Mattz Desk Cat runtime profile did not load.");
        Require(actor.GetFrameCount(ActorMotionState.Idle) == 8, "Desk Cat idle mapping changed.");
        Require(actor.GetFrameCount(ActorMotionState.Crawl) == 12, "Desk Cat walk mapping changed.");
        Require(actor.GetFrameCount(ActorMotionState.Run) == 8, "Desk Cat run mapping changed.");
        Require(actor.GetFrameCount(ActorMotionState.Punch) == 8, "Desk Cat paw/attack mapping changed.");
        Require(actor.GetFrameCount(ActorMotionState.Pounce) == 3, "Desk Cat pounce mapping changed.");
        Require(actor.GetFrameCount(ActorMotionState.Hurt) == 4, "Desk Cat hurt mapping changed.");
        Require(actor.GetFrame(ActorMotionState.Pounce, 0).SourceRegion.Size == new Vector2(64, 40),
            "Desk Cat stable crop changed.");
        Require(SpriteAnimationSet.TryLoadMattzCatEditorFrames(out SpriteFrame[] editorFrames) && editorFrames.Length == 46,
            "Desk Cat editable animation sequence did not retain all 46 frames.");
        GD.Print("NEW ASSET | Mattz Desk Cat | strips=7 | frames=46 | stable-crop=64x40 | card=Ambient/Desk Pets | export=no-loose-art");
    }

    private static void AuditToffeeCatUi(string path)
    {
        Image image = LoadImage(path);
        Require(image.GetSize() == new Vector2I(256, 128), "ToffeeCraft Cat UI atlas dimensions changed.");
        string hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path)));
        Require(hash.Equals("00ABEAFF7EBE15875A366C206D887EDA5831CE350CD3208A683E45F48911C57B", StringComparison.OrdinalIgnoreCase),
            "ToffeeCraft Cat UI hash changed; re-review source and license before packaging.");
        GD.Print("NEW ASSET | ToffeeCraft Cat UI | atlas=256x128 | role=embedded behavior-card skin | export=no-standalone-ui");
    }

    private static void AuditUrizen(string path)
    {
        Image image = LoadImage(path);
        Require(image.GetSize() == new Vector2I(2679, 651), "Urizen atlas dimensions changed.");
        IReadOnlyList<Rect2I> cells = SpriteSheetSlicer.CalculateCells(
            image.GetSize(),
            new SpriteSheetGridSpec(new Vector2I(12, 12), Vector2I.One, Vector2I.One, 206, 50)
        );
        int occupied = 0;
        foreach (Rect2I cell in cells)
        {
            if (HasNonBlackPixel(image, cell))
                occupied++;
        }
        Require(cells.Count == 10_300, "Urizen should expose a 206x50 gutter grid.");
        Require(occupied >= 5_500 && occupied < cells.Count, "Urizen occupied-cell count is implausible.");
        GD.Print($"NEW ASSET | Urizen | grid=206x50 | occupied={occupied}/10300 | license=CC0");
    }

    private static void AuditArchive(string path, int expectedPngs)
    {
        SpriteArchiveInspection inspection = SpriteArchiveInspector.Inspect(path);
        Require(inspection.PngEntries.Count == expectedPngs,
            $"{inspection.ArchiveName} expected {expectedPngs} PNG entries, found {inspection.PngEntries.Count}.");
        Require(inspection.LicenseCandidates.Count == 0,
            $"{inspection.ArchiveName} unexpectedly changed its embedded license-note set; review it manually.");
        SpriteArchiveEntry sample = inspection.PngEntries[0];
        Image decoded = new();
        Error decodeError = decoded.LoadPngFromBuffer(SpriteArchiveInspector.ReadPng(path, sample.Path));
        Require(decodeError == Error.Ok && sample.PngSize == decoded.GetSize(),
            $"{inspection.ArchiveName} could not decode a selected PNG directly from ZIP.");
        GD.Print($"NEW ASSET | {inspection.ArchiveName} | png={inspection.PngEntries.Count} | entries={inspection.Entries.Count} | direct-zip=yes | license=external/local-only");
    }

    private static Image LoadImage(string path)
    {
        Image image = Image.LoadFromFile(path);
        if (image is null || image.IsEmpty())
            throw new InvalidDataException($"Could not decode {path}");
        image.Convert(Image.Format.Rgba8);
        return image;
    }

    private static bool HasNonBlackPixel(Image image, Rect2I cell)
    {
        for (int y = cell.Position.Y; y < cell.End.Y; y++)
        {
            for (int x = cell.Position.X; x < cell.End.X; x++)
            {
                Color pixel = image.GetPixel(x, y);
                if (pixel.A > 0.03f && (pixel.R > 0.03f || pixel.G > 0.03f || pixel.B > 0.03f))
                    return true;
            }
        }
        return false;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException("NEW ASSET INTAKE AUDIT FAIL: " + message);
    }
}
