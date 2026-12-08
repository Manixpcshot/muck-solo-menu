[CmdletBinding(DefaultParameterSetName = 'Plugin')]
param(
    [Parameter(Mandatory, ParameterSetName = 'Plugin')]
    [string] $GamePath,

    [Parameter(ParameterSetName = 'Plugin')]
    [string] $BepInExPath,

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
    'mscorlib.dll', 'System.dll', 'System.Core.dll', 'System.Runtime.Serialization.dll', 'System.Xml.dll', 'netstandard.dll',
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
