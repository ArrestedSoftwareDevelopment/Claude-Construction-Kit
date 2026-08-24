param(
    [Parameter(Mandatory = $true)]
    [string] $InputPath,

    [Parameter(Mandatory = $true)]
    [string] $OutputPath,

    [string] $DarkColor = '#1C2026',

    [string] $LightColor = '#FFFFFF'
)

$ErrorActionPreference = 'Stop'
$sourcePath = (Resolve-Path -LiteralPath $InputPath).Path
$destination = [System.IO.Path]::GetFullPath($OutputPath)
$destinationDirectory = [System.IO.Path]::GetDirectoryName($destination)
if (-not [string]::IsNullOrWhiteSpace($destinationDirectory)) {
    [System.IO.Directory]::CreateDirectory($destinationDirectory) | Out-Null
}

Add-Type -AssemblyName System.Drawing

$source = [System.Drawing.Bitmap]::new($sourcePath)
try {
    $preview = [System.Drawing.Bitmap]::new(
        $source.Width * 2,
        $source.Height,
        [System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
    try {
        $graphics = [System.Drawing.Graphics]::FromImage($preview)
        try {
            $darkBrush = [System.Drawing.SolidBrush]::new(
                [System.Drawing.ColorTranslator]::FromHtml($DarkColor))
            $lightBrush = [System.Drawing.SolidBrush]::new(
                [System.Drawing.ColorTranslator]::FromHtml($LightColor))
            try {
                $graphics.FillRectangle($darkBrush, 0, 0, $source.Width, $source.Height)
                $graphics.FillRectangle($lightBrush, $source.Width, 0, $source.Width, $source.Height)
                $graphics.DrawImageUnscaled($source, 0, 0)
                $graphics.DrawImageUnscaled($source, $source.Width, 0)
            }
            finally {
                $darkBrush.Dispose()
                $lightBrush.Dispose()
            }
        }
        finally {
            $graphics.Dispose()
        }

        $preview.Save($destination, [System.Drawing.Imaging.ImageFormat]::Png)
    }
    finally {
        $preview.Dispose()
    }
}
finally {
    $source.Dispose()
}

Get-Item -LiteralPath $destination | Select-Object FullName, Length
