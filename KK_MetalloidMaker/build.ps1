$ErrorActionPreference = "Stop"

$projectDir = $PSScriptRoot
$libsDir = Join-Path $projectDir "libs"
$srcDir = Join-Path $projectDir "src"
$distDir = Join-Path $projectDir "dist"
New-Item -ItemType Directory -Force -Path $distDir | Out-Null

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    throw "Could not find C# compiler at $csc"
}

$net20Dir = "C:\Windows\Microsoft.NET\Framework64\v2.0.50727"
$sysCoreCandidates = @(
    "C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\v3.5\System.Core.dll",
    "C:\Program Files\Reference Assemblies\Microsoft\Framework\v3.5\System.Core.dll",
    "C:\Windows\assembly\GAC_MSIL\System.Core\3.5.0.0__b77a5c561934e089\System.Core.dll"
)
$sysCore = $sysCoreCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $sysCore) {
    throw "Could not locate .NET 3.5 System.Core.dll"
}

$outDll = Join-Path $distDir "KK_MetalloidMaker.dll"

$refs = @(
    (Join-Path $net20Dir "mscorlib.dll"),
    (Join-Path $net20Dir "System.dll"),
    $sysCore,
    (Join-Path $libsDir "BepInEx.dll"),
    (Join-Path $libsDir "0Harmony.dll"),
    (Join-Path $libsDir "UnityEngine.dll"),
    (Join-Path $libsDir "UnityEngine.UI.dll"),
    (Join-Path $libsDir "Assembly-CSharp.dll"),
    (Join-Path $libsDir "Assembly-CSharp-firstpass.dll"),
    (Join-Path $libsDir "ExtensibleSaveFormat.dll"),
    (Join-Path $libsDir "KKAPI.dll")
)

$sources = Get-ChildItem -Path $srcDir -Filter "*.cs" | ForEach-Object { $_.FullName }

$argsList = @(
    "/nologo",
    "/noconfig",
    "/nostdlib",
    "/target:library",
    "/optimize+",
    "/debug:pdbonly",
    "/out:$outDll"
)

foreach ($r in $refs) {
    $argsList += "/reference:$r"
}
foreach ($s in $sources) {
    $argsList += $s
}

Write-Host "Compiling KK_MetalloidMaker.dll (targeting .NET 3.5 / CLR v2.0.50727 for Koikatsu)..."
& $csc @argsList
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

$bytes = [System.IO.File]::ReadAllBytes($outDll)
$ascii = [System.Text.Encoding]::ASCII.GetString($bytes)
$clrHeader = if ($ascii -match "v\d\.\d\.\d+") { $Matches[0] } else { "unknown" }

Write-Host "Build succeeded! CLR Header: $clrHeader"
Get-Item $outDll | Select-Object FullName, Length, LastWriteTime
