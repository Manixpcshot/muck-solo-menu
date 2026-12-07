[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string] $GamePath,

    [string] $BepInExPath,

    [string] $OutputPath = (Join-Path (Split-Path -Parent $PSScriptRoot) 'dist')
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$managed = Join-Path (Resolve-Path -LiteralPath $GamePath).ProviderPath 'Muck_Data\Managed'
if (-not $BepInExPath) { $BepInExPath = Join-Path $GamePath 'BepInEx' }
$core = Join-Path (Resolve-Path -LiteralPath $BepInExPath).ProviderPath 'core'
$compiler = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler -PathType Leaf)) {
    throw 'The Windows .NET Framework C# compiler is required.'
}

$gameAssemblies = @(
    'mscorlib.dll', 'System.dll', 'System.Core.dll', 'netstandard.dll',
    'Assembly-CSharp.dll', 'UnityEngine.dll', 'UnityEngine.CoreModule.dll',
    'UnityEngine.InputLegacyModule.dll', 'UnityEngine.IMGUIModule.dll',
    'UnityEngine.TextRenderingModule.dll', 'UnityEngine.UI.dll',
    'UnityEngine.UIModule.dll', 'Unity.TextMeshPro.dll'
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

$output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputPath)
[void][IO.Directory]::CreateDirectory($output)
$dll = Join-Path $output 'MuckSoloMenu.dll'
$sources = Get-ChildItem -LiteralPath (Join-Path $root 'src') -Filter '*.cs' -File | Sort-Object Name |
    ForEach-Object { $_.FullName }

& $compiler /nologo /noconfig /nostdlib+ /target:library /optimize+ /out:$dll $references $sources
if ($LASTEXITCODE -ne 0) { throw 'Plugin build failed.' }

$template = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Install-MuckSoloMenu.template'))
$payload = [Convert]::ToBase64String([IO.File]::ReadAllBytes($dll), 'InsertLineBreaks')
$content = $template.Replace('__PLUGIN__', $payload) -replace '\r?\n', "`r`n"
$installer = Join-Path $output 'Install-MuckSoloMenu.cmd'
[IO.File]::WriteAllText($installer, $content, [Text.Encoding]::ASCII)
Write-Host "Built $dll"
Write-Host "Built $installer"
