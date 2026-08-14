using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace Dack;

public sealed record SpriteArchiveEntry(
    string Path,
    long CompressedBytes,
    long UncompressedBytes,
    Vector2I? PngSize
);

public sealed record SpriteArchiveInspection(
    string ArchiveName,
    IReadOnlyList<SpriteArchiveEntry> Entries,
    IReadOnlyList<string> LicenseCandidates,
    long TotalUncompressedBytes
)
{
    public IReadOnlyList<SpriteArchiveEntry> PngEntries
        => Entries.Where(entry => entry.PngSize is not null).ToArray();
}

/// <summary>
/// Bounded, read-only ZIP inspection for creator-supplied sprite sources. It
/// reads PNG headers in place and never extracts archive paths to disk, avoiding
/// Windows path-length trouble and path-traversal risks.
/// </summary>
public static class SpriteArchiveInspector
{
    public const int MaximumEntries = 10_000;
    public const long MaximumEntryBytes = 64L * 1024L * 1024L;
    public const long MaximumArchiveBytes = 512L * 1024L * 1024L;

    public static SpriteArchiveInspection Inspect(string archivePath)
    {
        using ZipArchive archive = ZipFile.OpenRead(archivePath);
        if (archive.Entries.Count > MaximumEntries)
            throw new InvalidDataException($"Archive has {archive.Entries.Count} entries; limit is {MaximumEntries}.");

        List<SpriteArchiveEntry> entries = new(archive.Entries.Count);
        List<string> licenseCandidates = [];
        long totalBytes = 0;
        foreach (ZipArchiveEntry entry in archive.Entries)
        {
            if (string.IsNullOrEmpty(entry.Name))
                continue;
            ValidateLogicalPath(entry.FullName);
            if (entry.Length > MaximumEntryBytes)
                throw new InvalidDataException($"Archive entry exceeds the {MaximumEntryBytes / (1024 * 1024)} MiB limit: {entry.FullName}");
            checked { totalBytes += entry.Length; }
            if (totalBytes > MaximumArchiveBytes)
                throw new InvalidDataException($"Archive expands beyond the {MaximumArchiveBytes / (1024 * 1024)} MiB limit.");

            Vector2I? pngSize = entry.Name.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                ? TryReadPngSize(entry)
                : null;
            entries.Add(new SpriteArchiveEntry(entry.FullName, entry.CompressedLength, entry.Length, pngSize));
            if (LooksLikeLicense(entry.Name))
                licenseCandidates.Add(entry.FullName);
        }

        return new SpriteArchiveInspection(
            Path.GetFileName(archivePath),
            entries,
            licenseCandidates,
            totalBytes
        );
    }

    public static byte[] ReadPng(string archivePath, string entryPath)
    {
        using ZipArchive archive = ZipFile.OpenRead(archivePath);
        ZipArchiveEntry entry = archive.GetEntry(entryPath)
            ?? throw new FileNotFoundException("PNG entry was not found in the archive.", entryPath);
        ValidateLogicalPath(entry.FullName);
        if (!entry.Name.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Requested archive entry is not a PNG file.");
        if (entry.Length > MaximumEntryBytes)
            throw new InvalidDataException("PNG entry exceeds the bounded import size.");

        using Stream source = entry.Open();
        using MemoryStream buffer = new((int)entry.Length);
        source.CopyTo(buffer);
        return buffer.ToArray();
    }

    private static Vector2I? TryReadPngSize(ZipArchiveEntry entry)
    {
        if (entry.Length < 24)
            return null;

        Span<byte> header = stackalloc byte[24];
        using Stream stream = entry.Open();
        int read = 0;
        while (read < header.Length)
        {
            int amount = stream.Read(header[read..]);
            if (amount == 0)
                return null;
            read += amount;
        }

        ReadOnlySpan<byte> signature = [137, 80, 78, 71, 13, 10, 26, 10];
        if (!header[..8].SequenceEqual(signature))
            return null;
        int width = ReadBigEndianInt32(header[16..20]);
        int height = ReadBigEndianInt32(header[20..24]);
        return width > 0 && height > 0 ? new Vector2I(width, height) : null;
    }

    private static int ReadBigEndianInt32(ReadOnlySpan<byte> bytes)
        => (bytes[0] << 24) | (bytes[1] << 16) | (bytes[2] << 8) | bytes[3];

    private static void ValidateLogicalPath(string path)
    {
        string normalized = path.Replace('\\', '/');
        if (normalized.StartsWith("/", StringComparison.Ordinal)
            || normalized.Contains(":/", StringComparison.Ordinal)
            || normalized.Split('/').Any(segment => segment == ".."))
        {
            throw new InvalidDataException($"Unsafe archive path: {path}");
        }
    }

    private static bool LooksLikeLicense(string fileName)
    {
        string stem = Path.GetFileNameWithoutExtension(fileName).ToLowerInvariant();
        return stem.Contains("license", StringComparison.Ordinal)
            || stem.Contains("licence", StringComparison.Ordinal)
            || stem.Contains("terms", StringComparison.Ordinal)
            || stem.Contains("copying", StringComparison.Ordinal)
            || stem.Contains("readme", StringComparison.Ordinal)
            || stem.Contains("credits", StringComparison.Ordinal);
    }
}
