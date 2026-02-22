#!/usr/bin/env pwsh
$ErrorActionPreference = "Stop"

# Download the latest Greenshot 1.3.x portable/no-installer zip and copy DLLs into lib/.

if (-not (Get-Command gh -ErrorAction SilentlyContinue)) {
    throw "GitHub CLI ('gh') is required."
}

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$libDir = Join-Path $repoRoot "lib"

$tempRoot = Join-Path ([System.IO.Path]::GetTempPath()) ("greenshot-download-" + [guid]::NewGuid().ToString("N"))
$zipPath = Join-Path $tempRoot "greenshot.zip"
$extractDir = Join-Path $tempRoot "greenshot_extracted"

New-Item -ItemType Directory -Path $tempRoot | Out-Null
New-Item -ItemType Directory -Path $extractDir | Out-Null
New-Item -ItemType Directory -Path $libDir -Force | Out-Null

try {
    $assetUrl = gh api repos/greenshot/greenshot/releases --jq '
      map(select(.tag_name | test("^v?1\\.3\\.")))
      | .[0].assets
      | map(select((.name | test("(PORTABLE|NO-INSTALLER)"; "i")) and (.name | test("\\.zip$"; "i"))))
      | .[0].browser_download_url // empty
    '

    if ([string]::IsNullOrWhiteSpace($assetUrl)) {
        throw "Could not find a Greenshot 1.3.x portable/no-installer zip asset."
    }

    Write-Host "Downloading: $assetUrl"
    Invoke-WebRequest -Uri $assetUrl -OutFile $zipPath
    Expand-Archive -Path $zipPath -DestinationPath $extractDir -Force

    $dlls = Get-ChildItem -Path $extractDir -Filter *.dll -File
    if (-not $dlls) {
        throw "No DLL files found in downloaded asset."
    }

    foreach ($dll in $dlls) {
        Copy-Item -Path $dll.FullName -Destination $libDir -Force
    }

    Write-Host "Greenshot 1.3.x DLLs copied to: $libDir"
}
finally {
    if (Test-Path $tempRoot) {
        Remove-Item -Path $tempRoot -Recurse -Force
    }
}
