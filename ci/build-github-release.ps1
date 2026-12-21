<#
.SYNOPSIS
    Builds the GitHub release kit locally from the loader worktree.

.DESCRIPTION
    GitHub Actions no longer builds or publishes releases. This script produces the same asset
    set CI used to attach:

      bugtopia-bepinex.dll
      bugtopia-bepinex-nolink.dll
      Bugtopia-Launcher-<version>-offline.exe
      Bugtopia-Launcher-<version>-online.exe
      Bugtopia-Launcher-<version>-offline-nolink.exe
      BugtopiaMcp.dll
      HelloBugtopia.dll

    Run it from the loader worktree. The numeric version and the launcher file names come from
    the nearest tag on main, not from loader HEAD.

.PARAMETER OutputDirectory
    Where the staged files go. Defaults to release\github beside the repository.

.PARAMETER VersionFromRef
    Ref whose nearest tag names the release. Defaults to main.

.PARAMETER AllowOtherBranch
    Build even when HEAD is not loader. The default refuses, because the launcher and Themis
    commits live on loader.
#>
param(
    [string]$OutputDirectory = "",
    [string]$VersionFromRef = "main",
    [switch]$AllowOtherBranch
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot

function Invoke-Git {
    param([Parameter(ValueFromRemainingArguments = $true)][string[]]$GitArgs)
    $output = & git -C $repoRoot @GitArgs
    if ($LASTEXITCODE -ne 0) {
        throw "git $($GitArgs -join ' ') failed."
    }
    return $output
}

function Get-BepInExDir {
    $props = Join-Path $repoRoot "buddy\Directory.Build.props"
    if (Test-Path $props) {
        [xml]$xml = Get-Content -LiteralPath $props
        $dir = [string]$xml.Project.PropertyGroup.BepInExDir
        if (-not [string]::IsNullOrWhiteSpace($dir)) {
            return $dir.Trim()
        }
    }

    $queried = & dotnet msbuild (Join-Path $repoRoot "buddy\buddy.csproj") -nologo -getProperty:BepInExDir
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($queried)) {
        throw "BepInExDir is not set. Copy buddy\Directory.Build.props.example to buddy\Directory.Build.props."
    }
    return $queried.Trim()
}

function Test-TelegramNeedles {
    param(
        [string]$Path,
        [switch]$MustContainLink
    )

    $bytes = [System.IO.File]::ReadAllBytes($Path)
    $text8 = [System.Text.Encoding]::UTF8.GetString($bytes)
    $text16a = [System.Text.Encoding]::Unicode.GetString($bytes)
    $text16b = [System.Text.Encoding]::Unicode.GetString($bytes, 1, $bytes.Length - 1)
    $needles = @("t.me", "bugtopiamod", "Telegram", "Bugtopia News", "OpenURL")

    if ($MustContainLink) {
        if (-not ($text16a.Contains("bugtopiamod") -or $text16b.Contains("bugtopiamod"))) {
            throw "$Path is missing the Bugtopia News link."
        }
        return
    }

    $bad = @()
    foreach ($needle in $needles) {
        if ($text8.Contains($needle)) { $bad += "$needle (utf-8)" }
        if ($text16a.Contains($needle) -or $text16b.Contains($needle)) { $bad += "$needle (utf-16)" }
    }
    if ($bad.Count -gt 0) {
        throw "$Path still contains: $($bad -join ', ')."
    }
}

$branch = (Invoke-Git rev-parse --abbrev-ref HEAD).Trim()
if (-not $AllowOtherBranch -and $branch -ne "loader") {
    throw "GitHub release builds run on the loader branch. Current branch is '$branch'. Pass -AllowOtherBranch to override."
}

$tag = (Invoke-Git describe --tags --abbrev=0 $VersionFromRef).Trim()
if ([string]::IsNullOrWhiteSpace($tag)) {
    throw "git describe --tags --abbrev=0 $VersionFromRef failed."
}
$version = $tag -replace "^v\.?", ""

if ([string]::IsNullOrWhiteSpace($OutputDirectory)) {
    $OutputDirectory = Join-Path $repoRoot "release\github"
}

Write-Host "Repo:    $repoRoot"
Write-Host "Branch:  $branch"
Write-Host "Version: $version (tag $tag from $VersionFromRef)"
Write-Host "Output:  $OutputDirectory"

$lint = Join-Path $repoRoot "ci\crash-hardening-lint.ps1"
if (Test-Path $lint) {
    Write-Host ""
    Write-Host "== Crash-hardening lint" -ForegroundColor Cyan
    & powershell -NoProfile -ExecutionPolicy Bypass -File $lint
    if ($LASTEXITCODE -ne 0) {
        throw "Crash-hardening lint failed."
    }
}

$bepInExDir = Get-BepInExDir
$interopDir = Join-Path $bepInExDir "interop"
$coreDir = Join-Path $bepInExDir "core"
if (-not (Test-Path $interopDir) -or -not (Test-Path $coreDir)) {
    throw "BepInExDir is missing interop or core: $bepInExDir"
}

$shared = Join-Path $repoRoot "buddy\bin\BepInEx\ReleaseShip"
$noLinkStaging = Join-Path $repoRoot "buddy\bin\BepInEx\ReleaseShip-nolink"
$backup = Join-Path $noLinkStaging "previous"
New-Item -ItemType Directory -Force $backup | Out-Null
Get-ChildItem $backup -File -ErrorAction SilentlyContinue | Remove-Item -Force
foreach ($name in "bugtopia.dll", "bugtopia.pdb") {
    $file = Join-Path $shared $name
    if (Test-Path $file) { Copy-Item $file $backup -Force }
}

Write-Host ""
Write-Host "== Mod without the Telegram link" -ForegroundColor Cyan
& dotnet build (Join-Path $repoRoot "buddy\buddy.csproj") `
    -c ReleaseShip `
    -p:Loader=BepInEx `
    -p:Telegram=false `
    -p:ContinuousIntegrationBuild=true `
    -p:BuildPlugins=false `
    -p:VersionFromRef=$VersionFromRef `
    --nologo
if ($LASTEXITCODE -ne 0) { throw "No-link mod build failed." }

New-Item -ItemType Directory -Force $noLinkStaging | Out-Null
$noLinkDll = Join-Path $noLinkStaging "bugtopia.dll"
Copy-Item (Join-Path $shared "bugtopia.dll") $noLinkDll -Force
Test-TelegramNeedles -Path $noLinkDll

foreach ($name in "bugtopia.dll", "bugtopia.pdb") {
    $saved = Join-Path $backup $name
    $file = Join-Path $shared $name
    if (Test-Path $saved) { Copy-Item $saved $file -Force }
    elseif (Test-Path $file) { Remove-Item $file -Force }
}

Write-Host ""
Write-Host "== Mod ReleaseShip" -ForegroundColor Cyan
& dotnet build (Join-Path $repoRoot "buddy\buddy.csproj") `
    -c ReleaseShip `
    -p:Loader=BepInEx `
    -p:ContinuousIntegrationBuild=true `
    -p:BuildPlugins=false `
    -p:VersionFromRef=$VersionFromRef `
    --nologo
if ($LASTEXITCODE -ne 0) { throw "ReleaseShip mod build failed." }

$modDll = Join-Path $shared "bugtopia.dll"
Test-TelegramNeedles -Path $modDll -MustContainLink

Write-Host ""
Write-Host "== Native bootstrap" -ForegroundColor Cyan
& cmd /c "`"$(Join-Path $repoRoot 'launcher\BugtopiaInject\build.bat')`""
if ($LASTEXITCODE -ne 0) { throw "Bootstrap build failed." }

Write-Host ""
Write-Host "== Interop shim" -ForegroundColor Cyan
& dotnet build (Join-Path $repoRoot "launcher\BugtopiaInterop\BugtopiaInterop.csproj") -c Release --nologo
if ($LASTEXITCODE -ne 0) { throw "Interop shim build failed." }

if (Test-Path $OutputDirectory) {
    Get-ChildItem $OutputDirectory -File -ErrorAction SilentlyContinue | Remove-Item -Force
}
New-Item -ItemType Directory -Force $OutputDirectory | Out-Null

Copy-Item $modDll (Join-Path $OutputDirectory "bugtopia-bepinex.dll") -Force
Copy-Item $noLinkDll (Join-Path $OutputDirectory "bugtopia-bepinex-nolink.dll") -Force

$trackedProjects = @(
    Invoke-Git ls-files "plugins/*/*.csproj" |
        ForEach-Object { $_.Trim() } |
        Where-Object { $_ }
)
if ($trackedProjects.Count -eq 0) {
    throw "No tracked plugins/*/*.csproj to build."
}

$stagedMod = Join-Path $OutputDirectory "bugtopia-bepinex.dll"
foreach ($rel in $trackedProjects) {
    $proj = Join-Path $repoRoot $rel
    Write-Host ""
    Write-Host "== Plugin $rel" -ForegroundColor Cyan
    & dotnet build $proj -c Release --nologo `
        -p:BugtopiaDll="$stagedMod" `
        -p:InteropDir="$interopDir" `
        -p:BepInExCore="$coreDir"
    if ($LASTEXITCODE -ne 0) { throw "Plugin build failed: $rel" }

    $outDir = Join-Path (Split-Path $proj -Parent) "bin\Release\net6.0"
    $built = @(Get-ChildItem $outDir -Filter *.dll)
    if ($built.Count -ne 1) {
        throw "Expected one dll in $outDir, found $($built.Count)."
    }
    Copy-Item $built[0].FullName (Join-Path $OutputDirectory $built[0].Name) -Force
}

Write-Host ""
Write-Host "== Launchers" -ForegroundColor Cyan
& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $repoRoot "ci\publish-launcher.ps1") `
    -OutputDirectory $OutputDirectory `
    -PluginDll $stagedMod `
    -NoLinkPluginDll $noLinkDll `
    -VersionLabel $version `
    -VersionFromRef $VersionFromRef
if ($LASTEXITCODE -ne 0) { throw "Launcher publish failed." }

$required = @(
    "bugtopia-bepinex.dll"
    "bugtopia-bepinex-nolink.dll"
    "Bugtopia-Launcher-$version-offline.exe"
    "Bugtopia-Launcher-$version-online.exe"
    "Bugtopia-Launcher-$version-offline-nolink.exe"
    "BugtopiaMcp.dll"
    "HelloBugtopia.dll"
)

$missing = @()
foreach ($name in $required) {
    $path = Join-Path $OutputDirectory $name
    if (-not (Test-Path $path)) { $missing += $name }
}
if ($missing.Count -gt 0) {
    throw "Release kit is missing: $($missing -join ', ')"
}

Write-Host ""
Write-Host "GitHub release kit $version" -ForegroundColor Green
Get-ChildItem $OutputDirectory -File | Sort-Object Name | ForEach-Object {
    "{0}`t{1}" -f $_.Name, $_.Length
}
