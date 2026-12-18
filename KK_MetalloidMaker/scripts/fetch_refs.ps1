$ErrorActionPreference = "Stop"

$libsDir = Join-Path $PSScriptRoot "..\libs"
$tmpDir = Join-Path $PSScriptRoot "..\.nupkg_cache"
New-Item -ItemType Directory -Force -Path $libsDir | Out-Null
New-Item -ItemType Directory -Force -Path $tmpDir | Out-Null

[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$feeds = @(
    @{ Name = "IllusionMods"; Index = "https://pkgs.dev.azure.com/IllusionMods/Nuget/_packaging/IllusionMods/nuget/v3/index.json" },
    @{ Name = "BepInEx"; Index = "https://nuget.bepinex.dev/v3/index.json" },
    @{ Name = "nuget.org"; Index = "https://api.nuget.org/v3/index.json" }
)

$baseUrls = @()
foreach ($feed in $feeds) {
    try {
        $idx = Invoke-RestMethod -Uri $feed.Index -TimeoutSec 15
        $pkgBase = ($idx.resources | Where-Object { $_."@type" -eq "PackageBaseAddress/3.0.0" } | Select-Object -First 1)."@id"
        if ($pkgBase) {
            if (-not $pkgBase.EndsWith("/")) { $pkgBase += "/" }
            $baseUrls += @{ Name = $feed.Name; Base = $pkgBase }
            Write-Host "Feed $($feed.Name): $pkgBase"
        }
    } catch {
        Write-Warning "Failed to read feed $($feed.Name): $_"
    }
}

$packages = @(
    "IllusionLibs.BepInEx",
    "IllusionLibs.BepInEx.Harmony",
    "IllusionLibs.Koikatu.Assembly-CSharp",
    "IllusionLibs.Koikatu.Assembly-CSharp-firstpass",
    "IllusionLibs.Koikatu.UnityEngine",
    "IllusionLibs.Koikatu.UnityEngine.UI",
    "IllusionLibs.Koikatu.UniRx",
    "IllusionModdingAPI.KKAPI",
    "ExtensibleSaveFormat.Koikatu",
    "IllusionLibs.Koikatu.MessagePack"
)

function Resolve-Package($pkgId) {
    $idLower = $pkgId.ToLowerInvariant()
    foreach ($f in $baseUrls) {
        $verUrl = "$($f.Base)$idLower/index.json"
        try {
            $resp = Invoke-RestMethod -Uri $verUrl -TimeoutSec 15
            if ($resp.versions -and $resp.versions.Count -gt 0) {
                # Pick highest stable version (Azure DevOps returns descending, nuget.org ascending)
                $stable = $resp.versions | Where-Object { $_ -notmatch "-" }
                $candidates = if ($stable.Count -gt 0) { $stable } else { $resp.versions }
                $ver = ($candidates | Sort-Object {
                    $clean = ($_ -split "-")[0]
                    $parts = $clean -split "\."
                    while ($parts.Count -lt 4) { $parts += "0" }
                    [Version]($parts[0..3] -join ".")
                })[-1]
                return @{
                    Version = $ver
                    Url = "$($f.Base)$idLower/$ver/$idLower.$ver.nupkg"
                    Source = $f.Name
                }
            }
        } catch {
            # Not in this feed
        }
    }
    return $null
}

foreach ($pkg in $packages) {
    Write-Host "Resolving $pkg ..."
    $info = Resolve-Package $pkg
    if ($null -eq $info) {
        Write-Warning "Could not resolve $pkg"
        continue
    }
    $ver = $info.Version
    Write-Host "  Found $pkg $ver ($($info.Source))"
    $zipPath = Join-Path $tmpDir "$pkg.$ver.zip"
    $extractDir = Join-Path $tmpDir "$pkg.$ver"
    if (-not (Test-Path $zipPath)) {
        Invoke-WebRequest -Uri $info.Url -OutFile $zipPath -TimeoutSec 30
    }
    if (Test-Path $extractDir) { Remove-Item -Recurse -Force $extractDir }
    Expand-Archive -Path $zipPath -DestinationPath $extractDir -Force

    $dlls = @()
    $preferredDirs = @("lib\net35", "lib\net35-client", "lib\net40", "lib\net45", "lib\net46", "lib")
    foreach ($sub in $preferredDirs) {
        $cand = Join-Path $extractDir $sub
        if (Test-Path $cand) {
            $found = Get-ChildItem -Path $cand -Filter "*.dll" -File
            if ($found.Count -gt 0) {
                $dlls = $found
                break
            }
        }
    }
    if ($dlls.Count -eq 0) {
        $dlls = Get-ChildItem -Path $extractDir -Filter "*.dll" -Recurse -File
    }
    foreach ($dll in $dlls) {
        Copy-Item -Path $dll.FullName -Destination (Join-Path $libsDir $dll.Name) -Force
        Write-Host "    Copied $($dll.Name)"
    }
}

Write-Host "Done! DLLs in ${libsDir}:"
Get-ChildItem -Path $libsDir -Filter "*.dll" | Select-Object Name, Length
