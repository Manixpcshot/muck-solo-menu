[CmdletBinding(DefaultParameterSetName = 'Plugin')]
param(
    [Parameter(Mandatory, ParameterSetName = 'Plugin')]
    [string] $GamePath,

    [Parameter(ParameterSetName = 'Plugin')]
    [string] $BepInExPath,

    [Parameter(ParameterSetName = 'Plugin')]
    [string] $MuckSaveGamePath,

    [Parameter(Mandatory, ParameterSetName = 'Online')]
    [switch] $OnlineOnly,

    [string] $OutputPath = (Join-Path (Split-Path -Parent $PSScriptRoot) 'dist')
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputPath)
[void][IO.Directory]::CreateDirectory($output)
$template = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Install-MuckSoloMenu.template'))

function Write-Installer([string] $Name, [string] $Mode, [string] $Payload) {
    $content = $template.Replace('__MODE__', $Mode).Replace('__PLUGIN__', $Payload) -replace '\r?\n', "`r`n"
    $installer = Join-Path $output $Name
    [IO.File]::WriteAllText($installer, $content, [Text.Encoding]::ASCII)
    Write-Host "Built $installer"
}

Write-Installer 'Install-MuckFieldKit-Online.cmd' 'online' ''
if ($OnlineOnly) { return }

$managed = Join-Path (Resolve-Path -LiteralPath $GamePath).ProviderPath 'Muck_Data\Managed'
if (-not $BepInExPath) { $BepInExPath = Join-Path $GamePath 'BepInEx' }
$core = Join-Path (Resolve-Path -LiteralPath $BepInExPath).ProviderPath 'core'
$compiler = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler -PathType Leaf)) {
    throw 'The Windows .NET Framework C# compiler is required.'
}

$gameAssemblies = @(
    'mscorlib.dll', 'System.dll', 'System.Core.dll', 'System.Runtime.Serialization.dll', 'System.Xml.dll', 'System.Xml.Linq.dll', 'netstandard.dll',
    'Assembly-CSharp.dll', 'UnityEngine.dll', 'UnityEngine.CoreModule.dll',
    'UnityEngine.InputLegacyModule.dll', 'UnityEngine.IMGUIModule.dll', 'UnityEngine.ImageConversionModule.dll',
    'UnityEngine.TextRenderingModule.dll', 'UnityEngine.UI.dll',
    'UnityEngine.UIModule.dll', 'UnityEngine.PhysicsModule.dll', 'Unity.TextMeshPro.dll', 'Facepunch.Steamworks.Win64.dll'
)
$assemblies = @(
    foreach ($assembly in $gameAssemblies) { Join-Path $managed $assembly }
    Join-Path $core 'BepInEx.dll'
    Join-Path $core '0Harmony.dll'
)
if (-not $MuckSaveGamePath) {
    $dependency = Join-Path $output 'dependencies'
    [void][IO.Directory]::CreateDirectory($dependency)
    $MuckSaveGamePath = Join-Path $dependency 'MuckSaveGame.dll'
    if (-not (Test-Path -LiteralPath $MuckSaveGamePath -PathType Leaf)) {
        $archive = Join-Path $dependency 'MuckSaveGame-0.9.1.zip'
        Invoke-WebRequest -UseBasicParsing -TimeoutSec 60 -Uri 'https://thunderstore.io/package/download/MichMcb/MuckSaveGame/0.9.1/' -OutFile $archive
        if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne '3DFB4F91BB6FDB193297D418F5CBF9F3761748FE5CA5E1766062988B2BFD6535') {
            throw 'The downloaded MuckSaveGame archive failed verification.'
        }
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $zip = [IO.Compression.ZipFile]::OpenRead($archive)
        try {
            [IO.Compression.ZipFileExtensions]::ExtractToFile($zip.GetEntry('MuckSaveGame.dll'), $MuckSaveGamePath)
        } finally {
            $zip.Dispose()
        }
    }
}
if ((Get-FileHash -LiteralPath $MuckSaveGamePath -Algorithm SHA256).Hash -ne '99A17D114D7AA8A302E86A87B0D843CF10779426799CFC6BF0FD617B95FEE2C0') {
    throw 'Build requires the verified MuckSaveGame 0.9.1 assembly.'
}
$assemblies += (Resolve-Path -LiteralPath $MuckSaveGamePath).ProviderPath
$references = foreach ($assembly in $assemblies) {
    if (-not (Test-Path -LiteralPath $assembly -PathType Leaf)) {
        throw "Missing reference assembly: $assembly"
    }
    '/r:' + $assembly
}

$dll = Join-Path $output 'MuckSoloMenu.dll'
$atlas = (Resolve-Path -LiteralPath (Join-Path $root 'assets\field-kit-icons.png')).ProviderPath
$actions = (Resolve-Path -LiteralPath (Join-Path $root 'assets\field-kit-actions.png')).ProviderPath
$sources = Get-ChildItem -LiteralPath (Join-Path $root 'src') -Filter '*.cs' -File | Sort-Object Name |
    ForEach-Object { $_.FullName }

& $compiler /nologo /noconfig /nostdlib+ /target:library /optimize+ /out:$dll `
    "/resource:$atlas,MuckFieldKit.Icons" "/resource:$actions,MuckFieldKit.Actions" $references $sources
if ($LASTEXITCODE -ne 0) { throw 'Plugin build failed.' }

$payload = [Convert]::ToBase64String([IO.File]::ReadAllBytes($dll), 'InsertLineBreaks')
Write-Host "Built $dll"
Write-Installer 'Install-MuckSoloMenu.cmd' 'bundled' $payload
