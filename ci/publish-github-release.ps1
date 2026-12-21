<#
.SYNOPSIS
    Creates or updates a GitHub release from a locally built kit.

.DESCRIPTION
    Uploads the files staged by ci/build-github-release.ps1. The tag and the numeric version
    come from main. The binaries come from the loader worktree that built them.

    Does not push branches. If the tag is missing on origin, pass -PushTag after main already
    contains the tagged commit on the remote, or push main and the tag yourself first.

.PARAMETER Version
    Release version X.Y.Z or vX.Y.Z. Defaults to the nearest tag on main.

.PARAMETER AssetDirectory
    Folder with the staged kit. Defaults to release\github beside the repository.

.PARAMETER NotesPath
    Markdown file used as the release description.

.PARAMETER Repo
    GitHub repository. Defaults to origin.

.PARAMETER PushTag
    Push the local main tag to origin when the remote does not have it yet. The tagged commit
    must already be on origin/main.
#>
param(
    [string]$Version = "",
    [string]$AssetDirectory = "",
    [Parameter(Mandatory = $true)]
    [string]$NotesPath,
    [string]$Repo = "",
    [switch]$PushTag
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

if ([string]::IsNullOrWhiteSpace($Version)) {
    $Version = (Invoke-Git describe --tags --abbrev=0 main).Trim()
}
$Version = $Version.Trim()
if ($Version -notmatch "^v") {
    $tag = "v$Version"
    $numeric = $Version
}
else {
    $tag = $Version
    $numeric = $Version -replace "^v\.?", ""
}

$localTag = & git -C $repoRoot rev-parse --verify --quiet "refs/tags/$tag"
if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($localTag)) {
    throw "Local tag $tag is missing. Tags hang on main."
}

$tagCommit = (Invoke-Git rev-parse "$tag^{commit}").Trim()
$mainCommit = (Invoke-Git rev-parse main).Trim()
if ($tagCommit -ne $mainCommit) {
    Write-Warning "Tag $tag points at $tagCommit; main is $mainCommit."
}

if (-not (Test-Path -LiteralPath $NotesPath)) {
    throw "Notes file not found: $NotesPath"
}

if ([string]::IsNullOrWhiteSpace($AssetDirectory)) {
    $AssetDirectory = Join-Path $repoRoot "release\github"
}

$required = @(
    "bugtopia-bepinex.dll"
    "bugtopia-bepinex-nolink.dll"
    "Bugtopia-Launcher-$numeric-offline.exe"
    "Bugtopia-Launcher-$numeric-online.exe"
    "Bugtopia-Launcher-$numeric-offline-nolink.exe"
    "BugtopiaMcp.dll"
    "HelloBugtopia.dll"
)

$assets = @()
foreach ($name in $required) {
    $path = Join-Path $AssetDirectory $name
    if (-not (Test-Path -LiteralPath $path)) {
        throw "Release kit is missing $name in $AssetDirectory"
    }
    $assets += $path
}

if ([string]::IsNullOrWhiteSpace($Repo)) {
    $origin = (Invoke-Git remote get-url origin).Trim()
    if ($origin -match "github\.com[:/](.+?)(?:\.git)?$") {
        $Repo = $Matches[1]
    }
    else {
        throw "Could not read GitHub repo from origin: $origin"
    }
}

$gh = Get-Command gh -ErrorAction SilentlyContinue
if (-not $gh) {
    throw "gh is not on PATH."
}

$remoteTag = & git -C $repoRoot ls-remote --tags origin "refs/tags/$tag"
if ($LASTEXITCODE -ne 0) {
    throw "git ls-remote --tags origin $tag failed."
}

if ([string]::IsNullOrWhiteSpace($remoteTag)) {
    if (-not $PushTag) {
        throw "origin has no tag $tag. Push main and the tag, or pass -PushTag after main is on origin."
    }

    $remoteMain = (Invoke-Git rev-parse origin/main).Trim()
    $contains = & git -C $repoRoot merge-base --is-ancestor $tagCommit $remoteMain
    if ($LASTEXITCODE -ne 0) {
        throw "origin/main does not contain $tag ($tagCommit). Push main first."
    }

    Write-Host "Pushing tag $tag to origin..."
    & git -C $repoRoot push origin "refs/tags/$tag"
    if ($LASTEXITCODE -ne 0) {
        throw "git push origin $tag failed."
    }
}

$previousEap = $ErrorActionPreference
$ErrorActionPreference = "Continue"
$existing = & gh release view $tag --repo $Repo --json tagName 2>$null
$releaseExists = ($LASTEXITCODE -eq 0 -and $existing)
$ErrorActionPreference = $previousEap
if ($releaseExists) {
    Write-Host "Updating existing release $tag"
    & gh release edit $tag --repo $Repo --title $tag --notes-file $NotesPath
    if ($LASTEXITCODE -ne 0) { throw "gh release edit $tag failed." }
    & gh release upload $tag --repo $Repo --clobber @assets
    if ($LASTEXITCODE -ne 0) { throw "gh release upload $tag failed." }
}
else {
    Write-Host "Creating release $tag"
    & gh release create $tag --repo $Repo --title $tag --notes-file $NotesPath --verify-tag @assets
    if ($LASTEXITCODE -ne 0) { throw "gh release create $tag failed." }
}

Write-Host ""
& gh release view $tag --repo $Repo
