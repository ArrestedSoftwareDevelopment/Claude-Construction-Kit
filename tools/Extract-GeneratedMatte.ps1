param(
    [Parameter(Mandatory = $true)]
    [string] $InputPath,

    [Parameter(Mandatory = $true)]
    [string] $OutputPath,

    [ValidateRange(0, 255)]
    [int] $KeyRed = 0,

    [ValidateRange(0, 255)]
    [int] $KeyGreen = 255,

    [ValidateRange(0, 255)]
    [int] $KeyBlue = 0,

    [ValidateRange(1, 441)]
    [double] $Tolerance = 105,

    [ValidateRange(0, 255)]
    [double] $Feather = 42,

    [switch] $IncludeInteriorMatte
)

$ErrorActionPreference = 'Stop'

$source = (Resolve-Path -LiteralPath $InputPath).Path
$destination = [System.IO.Path]::GetFullPath($OutputPath)
$destinationDirectory = [System.IO.Path]::GetDirectoryName($destination)
if (-not [string]::IsNullOrWhiteSpace($destinationDirectory)) {
    [System.IO.Directory]::CreateDirectory($destinationDirectory) | Out-Null
}

Add-Type -AssemblyName System.Drawing
$drawingAssembly = [System.Drawing.Bitmap].Assembly.Location
$drawingAssemblyDirectory = [System.IO.Path]::GetDirectoryName($drawingAssembly)
$drawingReferences = @($drawingAssembly, [System.Drawing.Rectangle].Assembly.Location)
$drawingReferences += Get-ChildItem -LiteralPath $drawingAssemblyDirectory -Filter 'System.Private.Windows*.dll' |
    Select-Object -ExpandProperty FullName

if (-not ('DackTools.GeneratedMatteExtractor' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace DackTools
{
    public sealed class MatteExtractionResult
    {
        public int Width { get; set; }
        public int Height { get; set; }
        public int BackgroundPixels { get; set; }
        public double BackgroundFraction { get; set; }
        public string OutputPath { get; set; } = string.Empty;
    }

    public static class GeneratedMatteExtractor
    {
        public static MatteExtractionResult Extract(
            string inputPath,
            string outputPath,
            byte keyRed,
            byte keyGreen,
            byte keyBlue,
            double tolerance,
            double feather,
            bool includeInteriorMatte)
        {
            using var source = new Bitmap(inputPath);
            int width = source.Width;
            int height = source.Height;
            if (width < 3 || height < 3)
                throw new InvalidDataException("Input is too small for border-connected matte extraction.");

            using var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                graphics.DrawImageUnscaled(source, 0, 0);
            }

            Rectangle bounds = new Rectangle(0, 0, width, height);
            BitmapData data = bitmap.LockBits(bounds, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            int stride = data.Stride;
            int byteCount = Math.Abs(stride) * height;
            byte[] pixels = new byte[byteCount];
            Marshal.Copy(data.Scan0, pixels, 0, byteCount);

            int count = width * height;
            byte[] visited = new byte[count];
            int[] queue = new int[count];
            int head = 0;
            int tail = 0;
            double toleranceSquared = tolerance * tolerance;

            Action<int, int> seed = (x, y) =>
            {
                int index = y * width + x;
                if (visited[index] != 0)
                    return;
                if (!Matches(pixels, stride, x, y, keyRed, keyGreen, keyBlue, toleranceSquared))
                    return;
                visited[index] = 1;
                queue[tail++] = index;
            };

            for (int x = 0; x < width; x++)
            {
                seed(x, 0);
                seed(x, height - 1);
            }
            for (int y = 1; y < height - 1; y++)
            {
                seed(0, y);
                seed(width - 1, y);
            }

            while (head < tail)
            {
                int index = queue[head++];
                int x = index % width;
                int y = index / width;
                TryVisit(x - 1, y, width, height, pixels, stride, visited, queue, ref tail,
                    keyRed, keyGreen, keyBlue, toleranceSquared);
                TryVisit(x + 1, y, width, height, pixels, stride, visited, queue, ref tail,
                    keyRed, keyGreen, keyBlue, toleranceSquared);
                TryVisit(x, y - 1, width, height, pixels, stride, visited, queue, ref tail,
                    keyRed, keyGreen, keyBlue, toleranceSquared);
                TryVisit(x, y + 1, width, height, pixels, stride, visited, queue, ref tail,
                    keyRed, keyGreen, keyBlue, toleranceSquared);
            }

            // Controlled chroma masters may contain matte islands completely
            // enclosed by the subject (paperclip loops, wheel wells, gaps
            // between limbs). Border flood-fill intentionally preserves those
            // by default. The opt-in pass is safe only when the intake recipe
            // explicitly forbids the key color inside the subject.
            if (includeInteriorMatte)
            {
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        int index = y * width + x;
                        if (visited[index] == 0 && Matches(
                            pixels, stride, x, y,
                            keyRed, keyGreen, keyBlue, toleranceSquared))
                        {
                            visited[index] = 1;
                        }
                    }
                }
            }

            double hardDistance = Math.Max(0.0, tolerance - feather);
            int backgroundPixels = 0;
            for (int index = 0; index < count; index++)
            {
                if (visited[index] == 0)
                    continue;

                backgroundPixels++;
                int x = index % width;
                int y = index / width;
                int offset = y * stride + x * 4;
                byte blue = pixels[offset + 0];
                byte green = pixels[offset + 1];
                byte red = pixels[offset + 2];
                double distance = ColorDistance(red, green, blue, keyRed, keyGreen, keyBlue);
                double alpha = feather <= 0.0 || distance <= hardDistance
                    ? 0.0
                    : Math.Min(1.0, (distance - hardDistance) / feather);

                pixels[offset + 3] = (byte)Math.Round(alpha * 255.0);
                if (alpha > 0.02 && alpha < 1.0)
                {
                    pixels[offset + 2] = Unspill(red, keyRed, alpha);
                    pixels[offset + 1] = Unspill(green, keyGreen, alpha);
                    pixels[offset + 0] = Unspill(blue, keyBlue, alpha);
                }
            }

            double fraction = backgroundPixels / (double)count;
            if (fraction < 0.01)
                throw new InvalidDataException("Less than 1% of the image matched the border matte; refusing a misleading extraction.");
            if (fraction > 0.92)
                throw new InvalidDataException("More than 92% of the image matched the border matte; the key likely overlaps the subject.");

            Marshal.Copy(pixels, 0, data.Scan0, byteCount);
            bitmap.UnlockBits(data);
            bitmap.Save(outputPath, ImageFormat.Png);

            return new MatteExtractionResult
            {
                Width = width,
                Height = height,
                BackgroundPixels = backgroundPixels,
                BackgroundFraction = fraction,
                OutputPath = outputPath
            };
        }

        private static void TryVisit(
            int x,
            int y,
            int width,
            int height,
            byte[] pixels,
            int stride,
            byte[] visited,
            int[] queue,
            ref int tail,
            byte keyRed,
            byte keyGreen,
            byte keyBlue,
            double toleranceSquared)
        {
            if (x < 0 || y < 0 || x >= width || y >= height)
                return;
            int index = y * width + x;
            if (visited[index] != 0)
                return;
            if (!Matches(pixels, stride, x, y, keyRed, keyGreen, keyBlue, toleranceSquared))
                return;
            visited[index] = 1;
            queue[tail++] = index;
        }

        private static bool Matches(
            byte[] pixels,
            int stride,
            int x,
            int y,
            byte keyRed,
            byte keyGreen,
            byte keyBlue,
            double toleranceSquared)
        {
            int offset = y * stride + x * 4;
            int blue = pixels[offset + 0];
            int green = pixels[offset + 1];
            int red = pixels[offset + 2];
            int dr = red - keyRed;
            int dg = green - keyGreen;
            int db = blue - keyBlue;
            return dr * dr + dg * dg + db * db <= toleranceSquared;
        }

        private static double ColorDistance(byte red, byte green, byte blue, byte keyRed, byte keyGreen, byte keyBlue)
        {
            double dr = red - keyRed;
            double dg = green - keyGreen;
            double db = blue - keyBlue;
            return Math.Sqrt(dr * dr + dg * dg + db * db);
        }

        private static byte Unspill(byte observed, byte key, double alpha)
        {
            double foreground = (observed - (1.0 - alpha) * key) / alpha;
            return (byte)Math.Clamp((int)Math.Round(foreground), 0, 255);
        }
    }
}
'@ -ReferencedAssemblies $drawingReferences
}

$result = [DackTools.GeneratedMatteExtractor]::Extract(
    $source,
    $destination,
    [byte] $KeyRed,
    [byte] $KeyGreen,
    [byte] $KeyBlue,
    $Tolerance,
    $Feather,
    [bool] $IncludeInteriorMatte)

[pscustomobject]@{
    Input = $source
    Output = $result.OutputPath
    Size = "$($result.Width)x$($result.Height)"
    BackgroundPixels = $result.BackgroundPixels
    BackgroundPercent = [Math]::Round($result.BackgroundFraction * 100.0, 2)
}
