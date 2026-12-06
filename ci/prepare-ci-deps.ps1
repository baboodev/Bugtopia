# Packages the build reference assemblies from a local Heartopia install into ci/unified-ci-deps.zip
# for GitHub Actions. CI builds Loader=BepInEx, so the zip carries BepInEx\core + BepInEx\interop.
# No game assemblies (Assembly-CSharp / Client / EcsClient): the mod references zero typed game symbols.
# Requires an install that has BepInEx.
param(
    [string]$HeartopiaDir = $env:HEARTOPIA_DIR,
    [string]$OutputZip = (Join-Path $PSScriptRoot "unified-ci-deps.zip")
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($HeartopiaDir)) {
    $HeartopiaDir = "C:\Program Files (x86)\Steam\steamapps\common\Heartopia"
}

if (-not (Test-Path $HeartopiaDir)) {
    throw "HeartopiaDir not found: $HeartopiaDir. Pass -HeartopiaDir or set HEARTOPIA_DIR."
}

$bepinexCoreDlls = @(
    "0Harmony.dll",
    "MonoMod.RuntimeDetour.dll",
    "MonoMod.Utils.dll",
    "Il2CppInterop.Common.dll",
    "Il2CppInterop.Runtime.dll",
    "BepInEx.Core.dll",
    "BepInEx.Unity.IL2CPP.dll"
)
$interopDlls = @(
    "Il2Cppmscorlib.dll",
    "UnityEngine.dll",
    "UnityEngine.AIModule.dll",
    "UnityEngine.AnimationModule.dll",
    "UnityEngine.AssetBundleModule.dll",
    "UnityEngine.CoreModule.dll",
    "UnityEngine.ImageConversionModule.dll",
    "UnityEngine.IMGUIModule.dll",
    "UnityEngine.InputLegacyModule.dll",
    "UnityEngine.PhysicsModule.dll",
    "UnityEngine.SharedInternalsModule.dll",
    "UnityEngine.TextRenderingModule.dll",
    "UnityEngine.UI.dll",
    "UnityEngine.UIModule.dll",
    "Unity.TextMeshPro.dll",
    "Unity.InputSystem.dll"
)

$staging = Join-Path $env:TEMP ("heartopia-ci-deps-" + [guid]::NewGuid().ToString("N"))
$bepinexCoreOut = Join-Path $staging "BepInEx\core"
$bepinexInteropOut = Join-Path $staging "BepInEx\interop"
New-Item -ItemType Directory -Force -Path $bepinexCoreOut, $bepinexInteropOut | Out-Null

function Copy-Deps([string]$SrcDir, [string[]]$Names, [string]$DestDir) {
    if (-not (Test-Path $SrcDir)) {
        throw "Dependency source directory not found: $SrcDir (does this install have BepInEx?)."
    }
    foreach ($dll in $Names) {
        $src = Join-Path $SrcDir $dll
        if (-not (Test-Path $src)) {
            throw "Missing required dependency: $src"
        }
        Copy-Item $src (Join-Path $DestDir $dll)
    }
}

Copy-Deps (Join-Path $HeartopiaDir "BepInEx\core") $bepinexCoreDlls $bepinexCoreOut
Copy-Deps (Join-Path $HeartopiaDir "BepInEx\interop") $interopDlls $bepinexInteropOut

if (Test-Path $OutputZip) {
    Remove-Item $OutputZip -Force
}

Compress-Archive -Path (Join-Path $staging "BepInEx") -DestinationPath $OutputZip -Force
Remove-Item $staging -Recurse -Force

Write-Host "Created $OutputZip"
Write-Host "Upload it as an asset named unified-ci-deps.zip on the GitHub release tagged 'deps', or set repo secret CI_DEPS_URL to a direct download URL."