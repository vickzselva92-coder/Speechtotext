<#
.SYNOPSIS
  Downloads the LGPL FFmpeg build used by Speechtotext, verifies its SHA-256
  checksum, and installs it into Speechtotext\tools\ffmpeg.

.PARAMETER ZipPath
  Install from an already downloaded win64-lgpl-shared zip instead of
  downloading one. The checksum is not checked in this mode.
#>
param([string]$ZipPath)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
[Net.ServicePointManager]::SecurityProtocol =
    [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12

$assetName = 'ffmpeg-master-latest-win64-lgpl-shared.zip'
$baseUrl = 'https://github.com/FFmpeg-Builds/FFmpeg-Builds/releases/download/latest'
$target = Join-Path $PSScriptRoot 'Speechtotext\tools\ffmpeg'
$work = Join-Path ([IO.Path]::GetTempPath()) ("speechtotext-ffmpeg-" + [Guid]::NewGuid().ToString('N'))

New-Item -ItemType Directory -Path $work | Out-Null
try {
    if ($ZipPath) {
        $zip = (Resolve-Path -LiteralPath $ZipPath).Path
    }
    else {
        $zip = Join-Path $work $assetName
        $sums = Join-Path $work 'checksums.sha256'
        Write-Host "Downloading $assetName (about 85 MB)..."
        Invoke-WebRequest "$baseUrl/checksums.sha256" -OutFile $sums -UseBasicParsing
        Invoke-WebRequest "$baseUrl/$assetName" -OutFile $zip -UseBasicParsing

        $pattern = '^([0-9a-fA-F]{64})\s+\*?' + [regex]::Escape($assetName) + '\s*$'
        $line = Get-Content -LiteralPath $sums | Where-Object { $_ -match $pattern } | Select-Object -First 1
        if (-not $line) { throw "No published checksum found for $assetName." }
        $expected = ($line -split '\s+')[0]
        $actual = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
        if ($actual -ne $expected) { throw 'Checksum mismatch; FFmpeg was not installed. Try again later.' }
        Write-Host 'Checksum verified.'
    }

    $extracted = Join-Path $work 'extracted'
    Expand-Archive -LiteralPath $zip -DestinationPath $extracted
    $ffmpeg = Get-ChildItem -LiteralPath $extracted -Recurse -Filter 'ffmpeg.exe' | Select-Object -First 1
    if (-not $ffmpeg) { throw 'ffmpeg.exe was not found in the archive.' }
    $root = $ffmpeg.Directory.Parent.FullName

    New-Item -ItemType Directory -Force -Path (Join-Path $target 'bin') | Out-Null
    Copy-Item -Path (Join-Path $root 'bin\*') -Destination (Join-Path $target 'bin') -Force
    Copy-Item -LiteralPath (Join-Path $root 'LICENSE.txt') -Destination $target -Force
    Write-Host "FFmpeg installed to $target"
}
finally {
    Remove-Item -LiteralPath $work -Recurse -Force
}
